using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using TMPro;

public sealed class GameManager : MonoBehaviour
{
    private const double StartMessageDuration = 2d;

    [SerializeField] private XRSimpleInteractable startButton;
    [SerializeField] private float startingPointHeight = 0.703f;
    [SerializeField] private TMP_Text startMessage;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private InputActionAsset xrInputActions;

    private TeleportationProvider teleportationProvider;
    private InputAction toggleStatsAction;
    private int currentFloor = 5;
    private bool isStarted;
    private bool showStats;
    private int totalScore;
    private int displayedSeconds = -1;
    private double startTime;
    private double hideStartMessageAt;

    private void Awake()
    {
        teleportationProvider = FindAnyObjectByType<TeleportationProvider>();
        toggleStatsAction = xrInputActions != null ? xrInputActions.FindAction("XRI Left/Toggle Stats") : null;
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
        hideStartMessageAt = Time.unscaledTimeAsDouble + StartMessageDuration;
        UpdateHud();
        Debug.Log("game started");

        if (toggleStatsAction != null)
            Debug.Log($"[HUD] Toggle Stats enabled={toggleStatsAction.enabled}, controls={toggleStatsAction.controls.Count}", this);
    }

    private void UpdateHud()
    {
        bool showStartMessage = isStarted && Time.unscaledTimeAsDouble < hideStartMessageAt;
        if (startMessage != null && startMessage.gameObject.activeSelf != showStartMessage)
            startMessage.gameObject.SetActive(showStartMessage);

        if (statsText == null)
            return;

        bool showStatsNow = showStats && !showStartMessage;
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
        if (!isStarted || currentFloor != floor || teleportationProvider == null)
            return;

        var request = new TeleportRequest
        {
            destinationPosition = nextStartingPoint.position - Vector3.up * startingPointHeight,
            destinationRotation = nextStartingPoint.rotation,
            matchOrientation = MatchOrientation.None,
            requestTime = Time.time
        };

        if (teleportationProvider.QueueTeleportRequest(request))
            currentFloor = floor - 1;
    }

    private void Update()
    {
        UpdateHud();
    }
}
