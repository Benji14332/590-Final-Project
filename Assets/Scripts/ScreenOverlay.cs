using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;

// a tint over the whole view, parented to the player camera. used for fades and other full view effects
public sealed class ScreenOverlay : MonoBehaviour
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly Dictionary<string, ScreenOverlay> overlays = new Dictionary<string, ScreenOverlay>();
    private static AudioSource blackoutAudio;

    private Material material;
    private Color current = Color.clear;
    private Color target = Color.clear;
    private float speed;
    private TextMeshPro message;

    public Material Material => material;

    public static Camera PlayerCamera()
    {
        var origin = FindAnyObjectByType<XROrigin>();
        if (origin != null && origin.Camera != null)
            return origin.Camera;
        return Camera.main;
    }

    // higher order draws on top of lower order
    public static ScreenOverlay Get(string name, int order = 0)
    {
        if (overlays.TryGetValue(name, out var existing) && existing != null)
            return existing;

        var cam = PlayerCamera();
        var source = Resources.Load<Material>("ScreenOverlay");
        if (cam == null || source == null)
            return null;

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Screen Overlay - " + name;
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, 0.3f);
        quad.transform.localScale = new Vector3(3f, 3f, 1f);

        var overlay = quad.AddComponent<ScreenOverlay>();
        overlay.material = new Material(source);
        overlay.material.renderQueue = 4000 + order;
        overlay.material.SetColor(ColorId, Color.clear);
        var renderer = quad.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = overlay.material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.enabled = false;
        overlays[name] = overlay;
        return overlay;
    }

    public void Set(Color color)
    {
        current = target = color;
        Apply();
    }

    public void FadeTo(Color color, float seconds)
    {
        bool startsBlackout = color == Color.black && target != Color.black;
        target = color;
        speed = seconds <= 0f ? float.MaxValue : 1f / seconds;

        if (startsBlackout)
            PlayBlackoutSound();
    }

    private static void PlayBlackoutSound()
    {
        var game = FindAnyObjectByType<GameManager>();
        if (game == null || !game.IsStarted || game.HasWon)
            return;

        if (blackoutAudio == null)
        {
            var clip = Resources.Load<AudioClip>("PUBG Death Sound");
            if (clip == null)
                return;

            // Keep the sound playing through the restart's audio fade and scene reload.
            var sound = new GameObject("Blackout Sound");
            DontDestroyOnLoad(sound);
            blackoutAudio = sound.AddComponent<AudioSource>();
            blackoutAudio.ignoreListenerVolume = true;
            blackoutAudio.clip = clip;
        }

        blackoutAudio.volume = AudioListener.volume;
        blackoutAudio.Play();
    }

    // white text in front of the overlay, pass null to hide it
    public void ShowMessage(string text)
    {
        if (message == null)
        {
            var go = new GameObject("Message");
            go.transform.SetParent(transform.parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.6f);
            message = go.AddComponent<TextMeshPro>();
            message.rectTransform.sizeDelta = new Vector2(0.55f, 0.3f);
            message.fontSize = 0.32f;
            message.alignment = TextAlignmentOptions.Center;
            message.textWrappingMode = TextWrappingModes.Normal;
            message.color = Color.white;
            message.fontMaterial.renderQueue = material.renderQueue + 10;
        }

        message.text = text ?? string.Empty;
        message.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    private void Update()
    {
        if (current == target)
            return;

        float step = speed * Time.unscaledDeltaTime;
        current.r = Mathf.MoveTowards(current.r, target.r, step);
        current.g = Mathf.MoveTowards(current.g, target.g, step);
        current.b = Mathf.MoveTowards(current.b, target.b, step);
        current.a = Mathf.MoveTowards(current.a, target.a, step);
        Apply();
    }

    private void Apply()
    {
        material.SetColor(ColorId, current);
        GetComponent<MeshRenderer>().enabled = current.a > 0.001f;
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }
}
