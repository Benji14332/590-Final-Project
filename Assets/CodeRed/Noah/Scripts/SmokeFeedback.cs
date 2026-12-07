using UnityEngine;
using UnityEngine.XR;

// floor 3: coughing, heartbeat, a darker view and controller buzz that get worse as the smoke exposure goes up
public sealed class SmokeFeedback : MonoBehaviour
{
    [SerializeField] private float coughFrom = 0.22f;
    [SerializeField] private float heartbeatFrom = 0.45f;

    private AudioSource coughSource;
    private AudioSource heartSource;
    private AudioClip[] coughs;
    private ScreenOverlay overlay;
    private float nextCough;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 3 - Noah");
        if (root != null && root.GetComponent<SmokeFeedback>() == null)
            root.AddComponent<SmokeFeedback>();
    }

    private void Start()
    {
        coughs = Resources.LoadAll<AudioClip>("Audio/Smoke/Coughs");
        coughSource = gameObject.AddComponent<AudioSource>();
        coughSource.playOnAwake = false;
        coughSource.spatialBlend = 0f;

        heartSource = gameObject.AddComponent<AudioSource>();
        heartSource.clip = Resources.Load<AudioClip>("Audio/Smoke/heartbeat");
        heartSource.loop = true;
        heartSource.playOnAwake = false;
        heartSource.spatialBlend = 0f;
        heartSource.volume = 0f;
    }

    private void Update()
    {
        float level = SmokeExposure.Level;

        if (overlay == null)
            overlay = ScreenOverlay.Get("smoke harm", 8);
        if (overlay != null)
        {
            // slow pulse so it reads as the player struggling, not as a flat filter
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
            overlay.Set(new Color(0.05f, 0f, 0f, Mathf.Clamp01(level * 0.55f * pulse)));
        }

        if (heartSource.clip != null)
        {
            float target = Mathf.InverseLerp(heartbeatFrom, 1f, level);
            heartSource.volume = Mathf.MoveTowards(heartSource.volume, target, Time.deltaTime * 1.5f);
            if (heartSource.volume > 0.01f && !heartSource.isPlaying)
                heartSource.Play();
            else if (heartSource.volume <= 0.01f && heartSource.isPlaying)
                heartSource.Stop();
        }

        if (level < coughFrom || Time.time < nextCough)
            return;

        // coughs come closer together the worse it gets
        nextCough = Time.time + Mathf.Lerp(1.7f, 0.8f, level);
        if (coughs != null && coughs.Length > 0)
            coughSource.PlayOneShot(coughs[Random.Range(0, coughs.Length)], Mathf.Lerp(0.6f, 1f, level));
        Buzz(XRNode.LeftHand, level);
        Buzz(XRNode.RightHand, level);
    }

    private static void Buzz(XRNode node, float level)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (device.isValid)
            device.SendHapticImpulse(0, Mathf.Lerp(0.25f, 0.8f, level), 0.15f);
    }
}
