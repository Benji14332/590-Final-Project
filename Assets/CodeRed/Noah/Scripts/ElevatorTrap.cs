using System.Collections;
using UnityEngine;

// floor 2: stepping into the elevator shuts the doors, kills the power, fills it with smoke and fails the floor
public sealed class ElevatorTrap : MonoBehaviour
{
    [SerializeField] private int floor = 2;
    // how far past the door line the head has to be, so leaning in to look does not count
    [SerializeField] private float insideZ = -3.1f;
    [SerializeField] private float halfWidth = 0.85f;
    [SerializeField] private float secondsInside = 0.35f;

    private GameManager gameManager;
    private ElevatorCall elevator;
    private Camera head;
    private GameObject cabLight, gapLight;
    private Light lobbyLight;
    private AudioSource audioSource;
    private AudioClip slam, powerDown;
    private float inside;
    private bool trapped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 2 - Noah");
        if (root != null && root.GetComponent<ElevatorTrap>() == null)
            root.AddComponent<ElevatorTrap>();
    }

    private void Start()
    {
        var panel = transform.Find("Elevator/Cab/Cab Light Panel");
        var gap = transform.Find("Elevator/Door Gap Light");
        var lobby = transform.Find("Elevator/Elevator Lobby Light");
        cabLight = panel != null ? panel.gameObject : null;
        gapLight = gap != null ? gap.gameObject : null;
        lobbyLight = lobby != null ? lobby.GetComponent<Light>() : null;

        slam = Resources.Load<AudioClip>("Audio/ElevatorTrap/slam");
        powerDown = Resources.Load<AudioClip>("Audio/ElevatorTrap/power down");
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private void OnEnable() => GameManager.FloorStarted += OnFloorStarted;
    private void OnDisable() => GameManager.FloorStarted -= OnFloorStarted;

    private void OnFloorStarted(int started)
    {
        StopAllCoroutines();
        trapped = false;
        inside = 0f;
        SetPower(true);
        var smoke = ScreenOverlay.Get("elevator smoke", 7);
        if (smoke != null)
            smoke.Set(Color.clear);
    }

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (elevator == null)
            elevator = GetComponent<ElevatorCall>();
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (trapped || gameManager == null || elevator == null || head == null)
            return;
        if (!gameManager.IsStarted || gameManager.IsFailing || gameManager.CurrentFloor != floor)
            return;

        Vector3 p = transform.InverseTransformPoint(head.transform.position);
        bool isInside = elevator.IsOpen && Mathf.Abs(p.x) < halfWidth && p.z < insideZ && p.z > -4.5f && p.y < 2.4f;
        inside = isInside ? inside + Time.deltaTime : 0f;
        if (inside >= secondsInside)
            StartCoroutine(TrapRoutine());
    }

    private IEnumerator TrapRoutine()
    {
        trapped = true;
        elevator.HoldOpen = true;
        if (slam != null)
            audioSource.PlayOneShot(slam);
        yield return elevator.Slide(0.02f, 0.7f);

        // lights flicker and die
        for (int i = 0; i < 3; i++)
        {
            SetPower(false);
            yield return new WaitForSeconds(0.08f);
            SetPower(true);
            yield return new WaitForSeconds(0.12f);
        }
        SetPower(false);
        if (powerDown != null)
            audioSource.PlayOneShot(powerDown);

        var smoke = ScreenOverlay.Get("elevator smoke", 7);
        if (smoke != null)
            smoke.FadeTo(new Color(0.12f, 0.11f, 0.1f, 0.9f), 2.2f);
        yield return new WaitForSeconds(2.6f);

        gameManager.FailFloor(floor, "The elevator lost power and filled with smoke.\nWas there another way down?");
    }

    private void SetPower(bool on)
    {
        if (cabLight != null) cabLight.SetActive(on);
        if (gapLight != null) gapLight.SetActive(on);
        if (lobbyLight != null) lobbyLight.enabled = on;
    }
}
