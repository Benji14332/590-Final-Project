using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private XRSimpleInteractable startButton;
    [SerializeField] private float startingPointHeight = 0.703f;

    private TeleportationProvider teleportationProvider;
    private int currentFloor = 5;
    private bool isStarted;
    public bool HasWon { get; private set; }
    public bool CanReportFire => isStarted && currentFloor == 1 && !HasWon;

    public bool CompleteFireReport()
    {
        if (!CanReportFire)
            return false;

        HasWon = true;
        Debug.Log("Game complete: fire and building address reported.");
        return true;
    }

    private void Awake()
    {
        teleportationProvider = FindAnyObjectByType<TeleportationProvider>();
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
        if (isStarted)
            return;

        isStarted = true;
        Debug.Log("game started");
    }

    public void TryAdvance(int floor, Transform nextStartingPoint)
    {
        if (HasWon || !isStarted || currentFloor != floor || floor <= 1 || teleportationProvider == null)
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
}
