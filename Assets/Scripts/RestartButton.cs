using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// a red button on a short stand, hold a controller on it or grab it to restart the run
public sealed class RestartButton : MonoBehaviour
{
    private const float HoldSeconds = 0.8f;
    private const float TouchRadius = 0.1f;
    private const float HeadRange = 1.6f;
    private const float StandHeight = 0.86f;

    private static readonly Color Idle = new Color(0.75f, 0.08f, 0.06f);
    private static readonly Color Waiting = new Color(0.25f, 0.06f, 0.05f);
    private static readonly Color Pressed = new Color(1f, 0.75f, 0.55f);

    private Transform cap;
    private Renderer capRenderer;
    private Vector3 capRest;
    private TextMeshPro label;
    private AudioSource click;
    private XROrigin origin;
    private Camera head;
    private float armedAt;
    private float held;
    private float shown = -2f;
    private bool fired;

    // floor point is where the stand touches the ground, the label faces back along forward
    public static RestartButton Create(Vector3 floorPoint, Quaternion rotation, float armDelay)
    {
        var go = new GameObject("Restart Button");
        go.transform.SetPositionAndRotation(floorPoint, rotation);
        var button = go.AddComponent<RestartButton>();
        button.armedAt = Time.unscaledTime + armDelay;
        button.Build();
        return button;
    }

    private void Build()
    {
        LeaderboardBoard.Slab(transform, "Stand", new Vector3(0f, StandHeight * 0.5f, 0f), new Vector3(0.22f, StandHeight, 0.22f), new Color(0.08f, 0.09f, 0.1f));

        // the cap keeps a solid collider on the default layer, that is what the hands of this rig can grab
        var capObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        capObject.name = "Cap";
        cap = capObject.transform;
        cap.SetParent(transform, false);
        cap.localScale = new Vector3(0.14f, 0.05f, 0.14f);
        capRest = new Vector3(0f, StandHeight + 0.025f, 0f);
        cap.localPosition = capRest;
        capRenderer = capObject.GetComponent<Renderer>();
        var material = Resources.Load<Material>("LeaderboardPanel");
        if (material != null)
            capRenderer.sharedMaterial = material;
        capObject.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(OnSelected);

        var text = new GameObject("Label");
        text.transform.SetParent(transform, false);
        text.transform.localPosition = new Vector3(0f, StandHeight - 0.16f, -0.112f);
        label = text.AddComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = new Vector2(0.22f, 0.2f);
        label.fontSize = 0.36f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.text = "RESTART\n<size=60%>press and hold</size>";

        click = gameObject.AddComponent<AudioSource>();
        click.playOnAwake = false;
        click.spatialBlend = 1f;
        click.minDistance = 1f;
        click.maxDistance = 8f;
        click.clip = Resources.Load<AudioClip>("Audio/Elevator/click");
    }

    private void OnSelected(SelectEnterEventArgs args)
    {
        if (Ready())
            Fire();
    }

    // not right after the win, and only for someone standing at the button
    private bool Ready()
    {
        if (fired || GameRestart.IsRestarting || Time.unscaledTime < armedAt)
            return false;
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (head == null)
            return false;

        Vector3 offset = head.transform.position - cap.position;
        offset.y = 0f;
        return offset.magnitude <= HeadRange;
    }

    private void Update()
    {
        if (fired)
            return;

        bool ready = Ready();
        bool touching = ready && ControllerOnCap();
        if (touching && held == 0f)
            Buzz(0.3f, 0.05f);
        held = touching ? held + Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 0f;

        // the cap sinks and lights up while it is held, and stays dark until it can be used
        float amount = Mathf.Clamp01(held / HoldSeconds);
        float look = ready ? amount : -1f;
        if (!Mathf.Approximately(look, shown))
        {
            shown = look;
            cap.localPosition = capRest - Vector3.up * 0.03f * amount;
            LeaderboardBoard.Tint(capRenderer, ready ? Color.Lerp(Idle, Pressed, amount) : Waiting);
        }

        if (held >= HoldSeconds)
            Fire();
    }

    private bool ControllerOnCap()
    {
        if (origin == null)
            origin = FindAnyObjectByType<XROrigin>();
        if (origin == null || origin.CameraFloorOffsetObject == null)
            return false;

        var space = origin.CameraFloorOffsetObject.transform;
        return NodeOnCap(space, XRNode.LeftHand) || NodeOnCap(space, XRNode.RightHand);
    }

    private bool NodeOnCap(Transform space, XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid || !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 local))
            return false;
        return Vector3.Distance(space.TransformPoint(local), cap.position) < TouchRadius;
    }

    private void Fire()
    {
        fired = true;
        cap.localPosition = capRest - Vector3.up * 0.03f;
        LeaderboardBoard.Tint(capRenderer, Pressed);
        label.text = "RESTARTING";
        if (click.clip != null)
            click.Play();
        Buzz(0.7f, 0.15f);
        GameRestart.Request();
    }

    private static void Buzz(float amplitude, float seconds)
    {
        foreach (var node in new[] { XRNode.LeftHand, XRNode.RightHand })
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.isValid)
                device.SendHapticImpulse(0, amplitude, seconds);
        }
    }
}
