using UnityEngine;

public sealed class FireHeat : MonoBehaviour
{
    [System.Serializable]
    private sealed class FireSource
    {
        public Transform anchor;
        public ExtinguishableFire extinguishableFire;

        [System.NonSerialized] public AudioSource crackle;
        [System.NonSerialized] public float burning;
    }

    [SerializeField] private int floor = 3;
    [SerializeField] private float warnDistance = 2.2f;
    [SerializeField] private float burnDistance = 1.3f;
    [SerializeField] private float secondsToFail = 1.2f;
    [SerializeField] private FireSource[] sources;
    [SerializeField, TextArea] private string failureMessage = "You got too close to the fire.\nThat way is not a way out.";

    private GameManager gameManager;
    private Camera head;
    private ScreenOverlay overlay;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 3 - Noah");
        if (root != null && root.GetComponent<FireHeat>() == null)
            root.AddComponent<FireHeat>();
    }

    private void Start()
    {
        if (sources == null || sources.Length == 0)
        {
            var anchor = transform.Find("Fire West End/Fire Audio Anchor");
            if (anchor == null)
            {
                enabled = false;
                return;
            }

            sources = new[] { new FireSource { anchor = anchor } };
        }

        var clip = Resources.Load<AudioClip>("Audio/Fire/fire");
        foreach (var source in sources)
        {
            if (source.anchor == null)
                continue;

            var crackle = source.anchor.gameObject.AddComponent<AudioSource>();
            crackle.clip = clip;
            crackle.loop = true;
            crackle.playOnAwake = false;
            crackle.spatialBlend = 1f;
            crackle.rolloffMode = AudioRolloffMode.Linear;
            crackle.minDistance = 1f;
            crackle.maxDistance = 14f;
            source.crackle = crackle;
        }
    }

    // Evaluate heat after ExtinguisherSpray.Update has applied this frame's spray.
    private void LateUpdate()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (gameManager == null || head == null)
            return;

        bool onFloor = gameManager.IsStarted && gameManager.CurrentFloor == floor;
        bool active = onFloor && !gameManager.IsFailing;
        float heat = 0f;
        bool failed = false;

        foreach (var source in sources)
        {
            var crackle = source.crackle;
            if (crackle == null)
                continue;

            bool lit = source.extinguishableFire == null || !source.extinguishableFire.IsExtinguished;
            bool playCrackle = onFloor && lit;
            if (crackle.clip != null && playCrackle != crackle.isPlaying)
            {
                if (playCrackle) crackle.Play();
                else crackle.Stop();
            }

            if (!active || !lit)
            {
                source.burning = 0f;
                continue;
            }

            Vector3 offset = head.transform.position - source.anchor.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            heat = Mathf.Max(heat, Mathf.InverseLerp(warnDistance, burnDistance, distance));

            source.burning = distance < burnDistance ? source.burning + Time.deltaTime : 0f;
            if (source.burning >= secondsToFail)
            {
                source.burning = 0f;
                failed = true;
            }
        }

        if (overlay == null && heat > 0f)
            overlay = ScreenOverlay.Get($"heat - Floor {floor}", 6);
        if (overlay != null)
            overlay.Set(new Color(1f, 0.35f, 0.05f, heat * 0.45f));

        if (failed)
            gameManager.FailFloor(floor, failureMessage);
    }

    private void OnDisable()
    {
        if (overlay != null)
            overlay.Set(Color.clear);
        if (sources == null)
            return;

        foreach (var source in sources)
        {
            if (source.crackle != null)
                source.crackle.Stop();
            source.burning = 0f;
        }
    }
}
