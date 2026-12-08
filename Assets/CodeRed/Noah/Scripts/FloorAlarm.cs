using UnityEngine;

// floors 3 and 2: the wall alarm sounds and its strobe blinks while the player is on that floor
public sealed class FloorAlarm : MonoBehaviour
{
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private int floor;
    [SerializeField] private float volume = 0.35f;

    private GameManager gameManager;
    private AudioSource source;
    private Renderer strobe;
    private MaterialPropertyBlock block;

    // called by FloorFeatureInstaller after every scene load
    internal static void Install()
    {
        Add("Floor 3 - Noah", 3);
        Add("Floor 2 - Noah", 2);
    }

    private static void Add(string rootName, int floorNumber)
    {
        var root = GameObject.Find(rootName);
        if (root != null && root.GetComponent<FloorAlarm>() == null)
            root.AddComponent<FloorAlarm>().floor = floorNumber;
    }

    private void Start()
    {
        var device = transform.Find("Alarm/Alarm Horn Strobe");
        if (device == null)
        {
            enabled = false;
            return;
        }

        var lens = device.Find("Strobe Lens");
        strobe = lens != null ? lens.GetComponent<Renderer>() : null;
        block = new MaterialPropertyBlock();

        source = device.gameObject.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Audio/Alarm/alarm");
        source.loop = true;
        source.playOnAwake = false;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 25f;
    }

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (gameManager == null)
            return;

        bool on = gameManager.IsStarted && !gameManager.HasWon && gameManager.CurrentFloor == floor;
        if (source.clip != null && on != source.isPlaying)
        {
            if (on) source.Play();
            else source.Stop();
        }

        if (strobe == null)
            return;

        // short flash once a second
        bool flash = on && Mathf.Repeat(Time.time, 1f) < 0.12f;
        strobe.GetPropertyBlock(block);
        block.SetColor(EmissionId, flash ? Color.white * 4f : Color.black);
        strobe.SetPropertyBlock(block);
    }
}
