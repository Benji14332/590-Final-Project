using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// floor 2: pressing the call button dings and slides the elevator doors open for a few seconds
public sealed class ElevatorCall : MonoBehaviour
{
    [SerializeField] private int floor = 2;
    [SerializeField] private float arriveSeconds = 1.2f;
    [SerializeField] private float doorSeconds = 1.5f;
    [SerializeField] private float openSeconds = 7f;
    [SerializeField] private float pokeDistance = 0.07f;

    private GameManager gameManager;
    private Transform button;
    private Transform leftDoor, rightDoor;
    private Vector3 leftPos, rightPos, leftScale, rightScale;
    private Collider[] doorColliders;
    private Collider shaftCollider;
    private Renderer shaftRenderer, gapLightRenderer;
    private AudioSource audioSource;
    private AudioClip ding, doorClip, click;
    private Coroutine routine;
    private float opened;

    public bool IsOpen => opened > 0.95f;
    public bool IsBusy => routine != null;
    // another script can keep the doors from closing on their own
    public bool HoldOpen { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 2 - Noah");
        if (root != null && root.GetComponent<ElevatorCall>() == null)
            root.AddComponent<ElevatorCall>();
    }

    private void Start()
    {
        button = transform.Find("Elevator/Call Button Lit");
        var l = GameObject.Find("S52_Elevator_F2_L");
        var r = GameObject.Find("S52_Elevator_F2_R");
        if (button == null || l == null || r == null)
        {
            enabled = false;
            return;
        }

        leftDoor = l.transform; rightDoor = r.transform;
        leftPos = leftDoor.position; rightPos = rightDoor.position;
        leftScale = leftDoor.localScale; rightScale = rightDoor.localScale;
        doorColliders = new[] { l.GetComponent<Collider>(), r.GetComponent<Collider>() };
        var core = GameObject.Find("W3DW_ElevatorShaft_Core");
        shaftCollider = core != null ? core.GetComponent<Collider>() : null;
        shaftRenderer = core != null ? core.GetComponent<Renderer>() : null;
        gapLightRenderer = transform.Find("Elevator/Door Gap Light")?.GetComponent<Renderer>();

        ding = Resources.Load<AudioClip>("Audio/Elevator/ding");
        doorClip = Resources.Load<AudioClip>("Audio/Elevator/door");
        click = Resources.Load<AudioClip>("Audio/Elevator/click");
        var anchor = transform.Find("Elevator/Elevator Ding Audio Anchor");
        audioSource = (anchor != null ? anchor.gameObject : gameObject).AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1.5f;
        audioSource.maxDistance = 18f;

        // same way the doors and the start button are used: point at it and grab
        var press = new GameObject("Call Button Press Area");
        press.transform.SetParent(button, false);
        press.transform.position = button.position;
        press.transform.rotation = Quaternion.identity;
        var box = press.AddComponent<BoxCollider>();
        box.size = new Vector3(0.2f, 0.34f, 0.1f);
        box.isTrigger = true;
        press.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(OnSelected);
    }

    private void OnEnable() => GameManager.FloorStarted += OnFloorStarted;

    private void OnDisable()
    {
        GameManager.FloorStarted -= OnFloorStarted;
        ResetDoors();
    }

    private void OnFloorStarted(int started) => ResetDoors();

    private void ResetDoors()
    {
        // every new try starts with the doors shut
        if (routine != null)
            StopCoroutine(routine);
        routine = null;
        HoldOpen = false;
        if (leftDoor != null && rightDoor != null)
            SetDoors(0f);
    }

    private void OnSelected(SelectEnterEventArgs args) => Call();

    private void Update()
    {
        if (button == null || IsBusy)
            return;

        // touching the button with a controller also works
        var origin = FindAnyObjectByType<XROrigin>();
        if (origin == null || origin.CameraFloorOffsetObject == null)
            return;
        foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid || !device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 local))
                continue;
            Vector3 world = origin.CameraFloorOffsetObject.transform.TransformPoint(local);
            if (Vector3.Distance(world, button.position) < pokeDistance)
                Call();
        }
    }

    public void Call()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (IsBusy || gameManager == null || !gameManager.IsStarted || gameManager.IsFailing || gameManager.CurrentFloor != floor)
            return;

        routine = StartCoroutine(CallRoutine());
    }

    private IEnumerator CallRoutine()
    {
        Play(click);
        yield return new WaitForSeconds(arriveSeconds);
        Play(ding);
        yield return new WaitForSeconds(0.5f);
        yield return Slide(1f, doorSeconds);

        float wait = 0f;
        while (wait < openSeconds || HoldOpen)
        {
            wait += Time.deltaTime;
            yield return null;
        }

        yield return Slide(0f, doorSeconds);
        routine = null;
    }

    // used by the trap to slam the doors
    public IEnumerator Slide(float target, float seconds)
    {
        Play(doorClip);
        float from = opened;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            SetDoors(Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        SetDoors(target);
    }

    private void SetDoors(float open)
    {
        opened = open;
        // each panel shrinks toward its outer edge, which reads as sliding into the wall
        float keep = Mathf.Lerp(1f, 0.04f, open);
        Squash(leftDoor, leftPos, leftScale, keep, 1f);
        Squash(rightDoor, rightPos, rightScale, keep, -1f);

        bool passable = open > 0.6f;
        foreach (var c in doorColliders)
            if (c != null) c.enabled = !passable;
        // The shared shaft sits between these doors and the cab. Reveal the cab as the doors part.
        bool closed = open < 0.01f;
        if (shaftCollider != null)
            shaftCollider.enabled = closed;
        if (shaftRenderer != null)
            shaftRenderer.forceRenderingOff = !closed;
        if (gapLightRenderer != null)
            gapLightRenderer.forceRenderingOff = !closed;
    }

    private static void Squash(Transform door, Vector3 pos, Vector3 scale, float keep, float side)
    {
        const float width = 0.8f;
        door.localScale = new Vector3(scale.x * keep, scale.y, scale.z);
        door.position = pos + Vector3.right * side * width * (1f - keep) * 0.5f;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}
