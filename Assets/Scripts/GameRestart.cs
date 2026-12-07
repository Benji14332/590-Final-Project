using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

// restarts the whole run by reloading the scene, so every door, fire, pickup and score starts fresh
// lives across the reload so it can fade back in on the other side
public sealed class GameRestart : MonoBehaviour
{
    private const string OverlayName = "restart fade";
    // drawn above the fail fade and its message
    private const int OverlayOrder = 50;
    private const float HoldSeconds = 3f;
    private const float FadeOutSeconds = 0.5f;
    private const float BlackHoldSeconds = 0.4f;
    private const float FadeInSeconds = 0.6f;

    private static GameRestart instance;

    private InputAction holdAction;
    private float held;
    private int shownSeconds = -1;
    private bool isRestarting;
    private bool waitForRelease;
    private float volumeBefore = 1f;

    public static bool IsRestarting => instance != null && instance.isRestarting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null)
            return;

        var go = new GameObject("Game Restart");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameRestart>();
    }

    // used by the restart button on the end board
    public static void Request()
    {
        if (instance != null)
            instance.Begin();
    }

    private void Awake()
    {
        // hold the left menu button on the headset, or backspace in the editor
        holdAction = new InputAction("Hold To Restart", InputActionType.Button);
        holdAction.AddBinding("<XRController>{LeftHand}/{MenuButton}");
        holdAction.AddBinding("<Keyboard>/backspace");
        holdAction.Enable();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (holdAction != null)
        {
            holdAction.Disable();
            holdAction.Dispose();
        }
    }

    private void OnApplicationPause(bool paused) => ClearHold();

    private void Update()
    {
        if (isRestarting)
            return;

        bool pressed = holdAction.IsPressed();

        // after a restart the button has to come up once before it counts again
        if (waitForRelease)
        {
            if (!pressed)
                waitForRelease = false;
            return;
        }

        if (!pressed)
        {
            if (held > 0f)
                ClearHold();
            return;
        }

        // capped so a long frame cannot finish the hold by itself
        held += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (held >= HoldSeconds)
        {
            Begin();
            return;
        }

        // a short tap shows nothing
        if (held < 0.4f)
            return;

        int seconds = Mathf.CeilToInt(HoldSeconds - held);
        if (seconds == shownSeconds)
            return;

        shownSeconds = seconds;
        var overlay = ScreenOverlay.Get(OverlayName, OverlayOrder);
        if (overlay != null)
            overlay.ShowMessage($"Restarting in {seconds}\nLet go to cancel");
        Buzz(0.3f, 0.08f);
    }

    private void ClearHold()
    {
        held = 0f;
        if (shownSeconds < 0)
            return;

        shownSeconds = -1;
        var overlay = ScreenOverlay.Get(OverlayName, OverlayOrder);
        if (overlay != null)
            overlay.ShowMessage(null);
    }

    private void Begin()
    {
        if (isRestarting)
            return;

        int index = SceneManager.GetActiveScene().buildIndex;
        if (index < 0)
        {
            Debug.LogWarning("restart needs the scene to be in the build settings");
            ClearHold();
            return;
        }

        isRestarting = true;
        StartCoroutine(RestartRoutine(index));
    }

    private IEnumerator RestartRoutine(int sceneIndex)
    {
        Debug.Log("restarting the run");
        ClearHold();
        Buzz(0.6f, 0.15f);

        var fade = ScreenOverlay.Get(OverlayName, OverlayOrder);
        if (fade != null)
            fade.FadeTo(Color.black, FadeOutSeconds);

        // looping sounds would be cut at the unload, so fade them out first
        volumeBefore = AudioListener.volume;
        for (float t = 0f; t < FadeOutSeconds; t += Time.unscaledDeltaTime)
        {
            AudioListener.volume = Mathf.Lerp(volumeBefore, 0f, t / FadeOutSeconds);
            yield return null;
        }
        AudioListener.volume = 0f;

        // make sure a fully black frame is on the headset before the load hitch
        yield return null;
        yield return null;

        var load = SceneManager.LoadSceneAsync(sceneIndex, LoadSceneMode.Single);
        while (load != null && !load.isDone)
            yield return null;

        // let every start run and the audio load while the view is still black
        yield return new WaitForSecondsRealtime(BlackHoldSeconds);

        fade = ScreenOverlay.Get(OverlayName, OverlayOrder);
        if (fade != null)
            fade.FadeTo(Color.clear, FadeInSeconds);

        for (float t = 0f; t < FadeInSeconds; t += Time.unscaledDeltaTime)
        {
            AudioListener.volume = Mathf.Lerp(0f, volumeBefore, t / FadeInSeconds);
            yield return null;
        }
        AudioListener.volume = volumeBefore;

        held = 0f;
        waitForRelease = true;
        isRestarting = false;
    }

    // runs after the new scene has woken up and before it is drawn
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!isRestarting)
            return;

        // the old overlay was on the old camera, so the new camera needs its own black one
        var fade = ScreenOverlay.Get(OverlayName, OverlayOrder);
        if (fade != null)
            fade.Set(Color.black);

        // the old rig switches the shared input actions off when it is destroyed
        var input = FindAnyObjectByType<InputActionManager>();
        if (input != null)
            input.EnableInput();
    }

    private static void Buzz(float amplitude, float seconds)
    {
        var device = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (device.isValid)
            device.SendHapticImpulse(0, amplitude, seconds);
    }
}
