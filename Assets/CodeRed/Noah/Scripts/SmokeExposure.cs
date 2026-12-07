using UnityEngine;

// floor 3: counts how long the players head has been up in the hallway smoke and fails the floor when it is too long
public sealed class SmokeExposure : MonoBehaviour
{
    [SerializeField] private int floor = 3;
    [SerializeField] private float smokeHeight = 1.3f;
    [SerializeField] private float hallHalfLength = 6.7f;
    [SerializeField] private float hallSouth = -2.42f;
    [SerializeField] private float hallNorth = -0.9f;
    [SerializeField] private float secondsToFail = 2f;
    [SerializeField] private float recoverPerSecond = 0.5f;

    private GameManager gameManager;
    private Camera head;
    private float exposure;

    // 0 is fine, 1 is the point where the floor fails. other scripts read this for feedback
    public static float Level { get; private set; }
    public static bool HeadInSmoke { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 3 - Noah");
        if (root != null && root.GetComponent<SmokeExposure>() == null)
            root.AddComponent<SmokeExposure>();
    }

    private void OnEnable() => GameManager.FloorStarted += OnFloorStarted;

    private void OnDisable()
    {
        GameManager.FloorStarted -= OnFloorStarted;
        Level = 0f;
        HeadInSmoke = false;
    }

    private void OnFloorStarted(int started)
    {
        exposure = 0f;
        Level = 0f;
    }

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (gameManager == null || head == null)
            return;

        bool active = gameManager.IsStarted && !gameManager.IsFailing && gameManager.CurrentFloor == floor;
        Vector3 p = transform.InverseTransformPoint(head.transform.position);
        HeadInSmoke = active && Mathf.Abs(p.x) <= hallHalfLength && p.z >= hallSouth && p.z <= hallNorth && p.y > smokeHeight;

        if (HeadInSmoke)
            exposure += Time.deltaTime;
        else
            exposure = Mathf.Max(0f, exposure - recoverPerSecond * Time.deltaTime);

        Level = Mathf.Clamp01(exposure / secondsToFail);
        if (!active || exposure < secondsToFail)
            return;

        exposure = 0f;
        Level = 0f;
        gameManager.FailFloor(floor, "You breathed in too much smoke.\nWhere was the air still clear?");
    }
}
