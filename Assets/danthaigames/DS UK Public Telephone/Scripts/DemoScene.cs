using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DemoScene : MonoBehaviour
{
    public KeyCode toggleDoorKey = KeyCode.E;
    public DSUKPhoneBox phoneBox;

    private void Update()
    {
        if (phoneBox == null)
            return;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        var key = keyboard.FindKeyOnCurrentKeyboardLayout(
            toggleDoorKey.ToString().ToLowerInvariant());
        if (key != null && key.wasReleasedThisFrame)
            phoneBox.ToggleDoor();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyUp(toggleDoorKey))
            phoneBox.ToggleDoor();
#endif
    }
}
