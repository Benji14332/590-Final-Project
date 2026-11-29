using UnityEngine;

// floor 3: when the players head is up in the smoke layer the view turns to smoke, it clears again below it
public sealed class SmokeBlindness : MonoBehaviour
{
    [SerializeField] private int floor = 3;
    [SerializeField] private float smokeHeight = 1.3f;
    [SerializeField] private float hallHalfLength = 6.7f;
    [SerializeField] private float hallSouth = -2.42f;
    [SerializeField] private float hallNorth = -0.9f;
    [SerializeField] private Color smokeColor = new Color(0.13f, 0.12f, 0.11f, 0.94f);

    private GameManager gameManager;
    private Camera head;
    private ScreenOverlay overlay;
    private bool blind;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 3 - Noah");
        if (root != null && root.GetComponent<SmokeBlindness>() == null)
            root.AddComponent<SmokeBlindness>();
    }

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (gameManager == null || head == null)
            return;
        if (overlay == null)
            overlay = ScreenOverlay.Get("smoke view", 5);
        if (overlay == null)
            return;

        bool active = gameManager.IsStarted && gameManager.CurrentFloor == floor;
        Vector3 p = transform.InverseTransformPoint(head.transform.position);
        bool inHall = Mathf.Abs(p.x) <= hallHalfLength && p.z >= hallSouth && p.z <= hallNorth;
        // a few cm of slack so it does not flicker right at the smoke line
        float line = blind ? smokeHeight - 0.04f : smokeHeight + 0.04f;
        bool now = active && inHall && p.y > line;
        if (now == blind)
            return;

        blind = now;
        if (blind)
            overlay.FadeTo(smokeColor, 0.35f);
        else
            overlay.FadeTo(new Color(smokeColor.r, smokeColor.g, smokeColor.b, 0f), 0.2f);
    }
}
