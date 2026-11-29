using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private XRSimpleInteractable startButton;
    [SerializeField] private float startingPointHeight = 0.703f;

    // raised with the floor number when the player starts a floor, floor scripts listen to this
    public static event System.Action<int> FloorStarted;

    private TeleportationProvider teleportationProvider;
    private int currentFloor = 5;
    private bool isStarted;

    public int CurrentFloor => currentFloor;
    public bool IsStarted => isStarted;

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
        FloorStarted?.Invoke(currentFloor);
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
        {
            currentFloor = floor - 1;
            FloorStarted?.Invoke(currentFloor);
        }
    }
}
