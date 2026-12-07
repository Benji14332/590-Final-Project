using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

// lets a player who can not kneel get low: hold the A button on the right controller (or C on a keyboard) to crouch
public sealed class CrouchButton : MonoBehaviour
{
    [SerializeField] private float crouchDrop = 0.65f;
    [SerializeField] private float secondsToCrouch = 0.25f;

    private Transform offset;
    private float standingY;
    private float amount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var origin = FindAnyObjectByType<XROrigin>();
        if (origin != null && origin.GetComponent<CrouchButton>() == null)
            origin.gameObject.AddComponent<CrouchButton>();
    }

    private void Start()
    {
        var origin = GetComponent<XROrigin>();
        offset = origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : null;
        if (offset == null)
            enabled = false;
        else
            standingY = offset.localPosition.y;
    }

    private void LateUpdate()
    {
        bool held = Keyboard.current != null && Keyboard.current.cKey.isPressed;
        var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (right.isValid && right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool pressed) && pressed)
            held = true;

        float target = held ? 1f : 0f;
        if (Mathf.Approximately(amount, target))
            return;

        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / secondsToCrouch);
        var p = offset.localPosition;
        p.y = standingY - crouchDrop * Mathf.SmoothStep(0f, 1f, amount);
        offset.localPosition = p;
    }
}
