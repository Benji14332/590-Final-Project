using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using TMPro;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private XRSimpleInteractable startButton;
    [SerializeField] private float startingPointHeight = 0.703f;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField, Min(1f)] private float timeLimit = 180f;

    private TeleportationProvider teleportationProvider;
    private int currentFloor = 5;
    private bool isStarted;
    private bool hasEnded;
    private int totalScore;
    private float timeRemaining;

    private void Awake()
    {
        teleportationProvider = FindAnyObjectByType<TeleportationProvider>();
        timeRemaining = timeLimit;
        UpdateTimerDisplay();
        UpdateScoreDisplay();
    }

    private void OnEnable()
    {
        startButton.selectEntered.AddListener(OnStartSelected);
    }

    private void OnDisable()
    {
        startButton.selectEntered.RemoveListener(OnStartSelected);
    }

    private void OnStartSelected(SelectEnterEventArgs args)
    {
        StartGame();
    }

    public void StartGame()
    {
        
        if (isStarted || hasEnded)
            return;

        isStarted = true;
        totalScore = 0;
        timeRemaining = timeLimit;
        UpdateTimerDisplay();
        UpdateScoreDisplay();
        Debug.Log("game started");
    }

    private void UpdateScoreDisplay()
    {
        if (scoreText != null)
            scoreText.text = $"Score {totalScore}";
    }

    private void UpdateTimerDisplay(){
    if (timerText == null)
        return;

    int totalSeconds = Mathf.CeilToInt(timeRemaining);
    int minutes = totalSeconds / 60;
    int seconds = totalSeconds % 60;

    timerText.text = $"Time {minutes:00}:{seconds:00}";
    }
    public bool TryAddScore(int points)
    {
        if (!isStarted)
            return false;

        totalScore += points;
        UpdateScoreDisplay();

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
    if (!isStarted || timeRemaining <= 0f)
        return;

    timeRemaining = Mathf.Max(
        0f,
        timeRemaining - Time.deltaTime
    );

    UpdateTimerDisplay();
    }
}
