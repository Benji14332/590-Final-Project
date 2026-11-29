using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using TMPro;

public sealed class GameManager : MonoBehaviour
{
    private const double StartAnnouncementDuration = 2d;
    private const double FloorAnnouncementDuration = 3.5d;

    [SerializeField] private XRSimpleInteractable startButton;
    [SerializeField] private float startingPointHeight = 0.703f;
    [FormerlySerializedAs("startMessage")]
    [SerializeField] private TMP_Text announcementText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private InputActionAsset xrInputActions;

    // raised with the floor number when the player starts a floor, floor scripts listen to this
    public static event System.Action<int> FloorStarted;

    private TeleportationProvider teleportationProvider;
    private InputAction toggleStatsAction;
    private int currentFloor = 5;
    private int? pendingFloor;
    private bool isStarted;
    private bool showStats;
    private int totalScore;
    private int displayedSeconds = -1;
    private double startTime;
    private double hideAnnouncementAt;

    public int CurrentFloor => currentFloor;
    public bool IsStarted => isStarted;

    private void Awake()
    {
        teleportationProvider = FindAnyObjectByType<TeleportationProvider>();
        if (teleportationProvider != null)
            teleportationProvider.locomotionEnded += OnTeleportationEnded;

        toggleStatsAction = xrInputActions != null ? xrInputActions.FindAction("XRI Left/Toggle Stats") : null;
    }

    private void OnDestroy()
    {
        if (teleportationProvider != null)
            teleportationProvider.locomotionEnded -= OnTeleportationEnded;
    }

    private void OnEnable()
    {
        startButton.selectEntered.AddListener(OnStartSelected);

        if (toggleStatsAction != null)
            toggleStatsAction.performed += OnToggleStatsPerformed;
        else
            Debug.LogWarning("[HUD] XRI Left/Toggle Stats action is missing.", this);
    }

    private void OnDisable()
    {
        startButton.selectEntered.RemoveListener(OnStartSelected);

        if (toggleStatsAction != null)
            toggleStatsAction.performed -= OnToggleStatsPerformed;
    }

    private void OnStartSelected(SelectEnterEventArgs args)
    {
        StartGame();
    }

    private void OnToggleStatsPerformed(InputAction.CallbackContext context)
    {
        showStats = !showStats;
        Debug.Log($"[HUD] Y pressed: {context.control.path}", this);
        UpdateHud();
    }

    public void StartGame()
    {
        if (isStarted)
            return;

        isStarted = true;
        totalScore = 0;
        startTime = Time.timeAsDouble;
        ShowAnnouncement(StartAnnouncementDuration);
        Debug.Log("game started");

        if (toggleStatsAction != null)
            Debug.Log($"[HUD] Toggle Stats enabled={toggleStatsAction.enabled}, controls={toggleStatsAction.controls.Count}", this);

        FloorStarted?.Invoke(currentFloor);
    }

    private void ShowAnnouncement(double duration)
    {
        hideAnnouncementAt = Time.unscaledTimeAsDouble + duration;
        UpdateHud();
    }

    private void UpdateHud()
    {
        bool showAnnouncement = isStarted && Time.unscaledTimeAsDouble < hideAnnouncementAt;
        if (announcementText != null && announcementText.gameObject.activeSelf != showAnnouncement)
            announcementText.gameObject.SetActive(showAnnouncement);

        if (statsText == null)
            return;

        bool showStatsNow = showStats && !showAnnouncement;
        bool statsWereVisible = statsText.gameObject.activeSelf;
        if (showStatsNow)
        {
            int elapsedSeconds = GetElapsedSeconds();
            if (!statsWereVisible || elapsedSeconds != displayedSeconds)
                UpdateStatsDisplay(elapsedSeconds);
        }

        if (showStatsNow != statsWereVisible)
        {
            statsText.gameObject.SetActive(showStatsNow);
            Debug.Log($"[HUD] HUD visible={statsText.gameObject.activeInHierarchy}", this);
        }
    }

    private int GetElapsedSeconds() => isStarted ? (int)(Time.timeAsDouble - startTime) : 0;

    private void UpdateStatsDisplay(int elapsedSeconds)
    {
        displayedSeconds = elapsedSeconds;
        int minutes = elapsedSeconds / 60;
        int seconds = elapsedSeconds % 60;
        statsText.text = $"Time spent: {minutes:00}:{seconds:00}\nScore: {totalScore}";
    }

    public bool TryAddScore(int points)
    {
        if (!isStarted)
            return false;

        totalScore += points;
        if (statsText != null && statsText.gameObject.activeSelf)
            UpdateStatsDisplay(GetElapsedSeconds());

        Debug.Log($"Score change {points}, total {totalScore}");
        return true;
    }

    public void TryAdvance(int floor, Transform nextStartingPoint)
    {
        if (!isStarted || currentFloor != floor || pendingFloor.HasValue ||
            teleportationProvider == null || nextStartingPoint == null)
            return;

        var request = new TeleportRequest
        {
            destinationPosition = nextStartingPoint.position - Vector3.up * startingPointHeight,
            destinationRotation = nextStartingPoint.rotation,
            matchOrientation = MatchOrientation.None,
            requestTime = Time.time
        };

        if (teleportationProvider.QueueTeleportRequest(request))
            pendingFloor = floor - 1;
    }

    private void OnTeleportationEnded(LocomotionProvider provider)
    {
        if (pendingFloor is not int arrivedFloor)
            return;

        pendingFloor = null;
        currentFloor = arrivedFloor;

        if (announcementText != null)
        {
            string floorName = arrivedFloor switch
            {
                1 => "ground floor",
                2 => "2nd floor",
                3 => "3rd floor",
                _ => $"{arrivedFloor}th floor",
            };
            announcementText.text = $"<size=42>You are now at\nthe {floorName}</size>";
        }

        ShowAnnouncement(FloorAnnouncementDuration);
        FloorStarted?.Invoke(arrivedFloor);
    }

    private void Update()
    {
        UpdateHud();
    }
}
