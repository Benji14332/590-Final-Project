using System.Collections;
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

    // raised with the floor number and the reason when the player fails a floor
    public static event System.Action<int, string> FloorFailed;

    [SerializeField] private float failMessageSeconds = 3.5f;

    private TeleportationProvider teleportationProvider;
    private InputAction toggleStatsAction;
    private int currentFloor = 5;
    private int? pendingFloor;
    private bool isStarted;
    private bool isFailing;
    private bool showStats;
    private int totalScore;
    private int displayedSeconds = -1;
    private double startTime;
    private double? completionTime;
    private double hideAnnouncementAt;

    public int CurrentFloor => currentFloor;
    public bool IsStarted => isStarted;
    public bool IsFailing => isFailing;

    // read by the leaderboard and the end board
    public int Score => totalScore;
    public double ElapsedSeconds => isStarted ? (completionTime ?? Time.timeAsDouble) - startTime : 0d;
    public Transform StartButton => startButton != null ? startButton.transform : null;

    public bool HasWon { get; private set; }
    public bool CanReportFire => isStarted && currentFloor == 1 && !HasWon && !isFailing && !pendingFloor.HasValue;

    public bool CompleteFireReport()
    {
        if (!CanReportFire)
            return false;

        completionTime = Time.timeAsDouble;
        HasWon = true;
        UpdateHud();
        Debug.Log("Game complete: fire and building address reported.");
        return true;
    }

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
        completionTime = null;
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

    private int GetElapsedSeconds() => isStarted ? (int)((completionTime ?? Time.timeAsDouble) - startTime) : 0;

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
        if (HasWon || floor <= 1 || !isStarted || isFailing || currentFloor != floor || pendingFloor.HasValue ||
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

    // fade out, show why, put the player back at the start of the same floor and start it again
    public void FailFloor(int floor, string message)
    {
        if (HasWon || !isStarted || isFailing || currentFloor != floor || pendingFloor.HasValue)
            return;

        StartCoroutine(FailRoutine(floor, message));
    }

    private IEnumerator FailRoutine(int floor, string message)
    {
        isFailing = true;
        Debug.Log($"floor {floor} failed: {message}");
        FloorFailed?.Invoke(floor, message);

        var fade = ScreenOverlay.Get("fail fade", 20);
        if (fade != null)
            fade.FadeTo(Color.black, 0.6f);
        yield return new WaitForSeconds(0.7f);

        var start = GameObject.Find($"Floor {floor} - Starting Point");
        if (start != null && teleportationProvider != null)
        {
            teleportationProvider.QueueTeleportRequest(new TeleportRequest
            {
                destinationPosition = start.transform.position - Vector3.up * startingPointHeight,
                destinationRotation = start.transform.rotation,
                matchOrientation = MatchOrientation.None,
                requestTime = Time.time
            });
        }

        if (fade != null)
            fade.ShowMessage(message + "\n\nTry this floor again.");
        yield return new WaitForSeconds(failMessageSeconds);

        if (fade != null)
        {
            fade.ShowMessage(null);
            fade.FadeTo(Color.clear, 0.6f);
        }

        isFailing = false;
        FloorStarted?.Invoke(floor);
    }

    private void Update()
    {
        UpdateHud();
    }
}
