using System.Collections;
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

    // raised with the floor number and the reason when the player fails a floor
    public static event System.Action<int, string> FloorFailed;

    [SerializeField] private float failMessageSeconds = 3.5f;

    private TeleportationProvider teleportationProvider;
    private int currentFloor = 5;
    private bool isStarted;
    private bool isFailing;

    public int CurrentFloor => currentFloor;
    public bool IsStarted => isStarted;
    public bool IsFailing => isFailing;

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
        if (!isStarted || isFailing || currentFloor != floor || teleportationProvider == null)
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

    // fade out, show why, put the player back at the start of the same floor and start it again
    public void FailFloor(int floor, string message)
    {
        if (!isStarted || isFailing || currentFloor != floor)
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
}
