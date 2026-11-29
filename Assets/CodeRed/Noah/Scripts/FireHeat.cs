using UnityEngine;

// floor 3: the fire at the west end crackles, the view turns orange near it, and standing right at it fails the floor
public sealed class FireHeat : MonoBehaviour
{
    [SerializeField] private int floor = 3;
    [SerializeField] private float warnDistance = 2.2f;
    [SerializeField] private float burnDistance = 1.3f;
    [SerializeField] private float secondsToFail = 1.2f;

    private GameManager gameManager;
    private Camera head;
    private Transform fire;
    private AudioSource crackle;
    private ScreenOverlay overlay;
    private float burning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 3 - Noah");
        if (root != null && root.GetComponent<FireHeat>() == null)
            root.AddComponent<FireHeat>();
    }

    private void Start()
    {
        fire = transform.Find("Fire West End/Fire Audio Anchor");
        if (fire == null)
        {
            enabled = false;
            return;
        }

        crackle = fire.gameObject.AddComponent<AudioSource>();
        crackle.clip = Resources.Load<AudioClip>("Audio/Fire/fire");
        crackle.loop = true;
        crackle.playOnAwake = false;
        crackle.spatialBlend = 1f;
        crackle.rolloffMode = AudioRolloffMode.Linear;
        crackle.minDistance = 1f;
        crackle.maxDistance = 14f;
    }

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (gameManager == null || head == null)
            return;

        bool onFloor = gameManager.IsStarted && gameManager.CurrentFloor == floor;
        if (crackle.clip != null && onFloor != crackle.isPlaying)
        {
            if (onFloor) crackle.Play();
            else crackle.Stop();
        }

        // distance along the floor, height does not matter for heat here
        Vector3 d = head.transform.position - fire.position;
        d.y = 0f;
        float distance = d.magnitude;
        bool active = onFloor && !gameManager.IsFailing;

        if (overlay == null)
            overlay = ScreenOverlay.Get("heat", 6);
        if (overlay != null)
        {
            float heat = active ? Mathf.InverseLerp(warnDistance, burnDistance, distance) : 0f;
            overlay.Set(new Color(1f, 0.35f, 0.05f, heat * 0.45f));
        }

        burning = active && distance < burnDistance ? burning + Time.deltaTime : 0f;
        if (burning < secondsToFail)
            return;

        burning = 0f;
        gameManager.FailFloor(floor, "You got too close to the fire.\nThat way is not a way out.");
    }
}
