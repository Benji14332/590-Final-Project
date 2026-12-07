using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// a building announcement plays once the first time the player reaches the floor, and stops when they leave it
public sealed class EvacAnnouncement : MonoBehaviour
{
    // the first copy on a floor speaks, so two copies on the same floor never talk over each other
    private static readonly Dictionary<int, EvacAnnouncement> speakers = new Dictionary<int, EvacAnnouncement>();

    [SerializeField] private int floor;
    [SerializeField] private float delay = 2f;
    [SerializeField] private float volume = 0.9f;

    private AudioSource source;
    private bool played;
    private Coroutine routine;

    // called by FloorFeatureInstaller after every scene load
    internal static void Install()
    {
        Add("Floor 3 - Noah", 3);
        Add("Floor 2 - Noah", 2);
    }

    private static void Add(string rootName, int floorNumber)
    {
        var root = GameObject.Find(rootName);
        if (root != null && root.GetComponent<EvacAnnouncement>() == null)
            root.AddComponent<EvacAnnouncement>().floor = floorNumber;
    }

    private void Start()
    {
        var anchor = transform.Find("Alarm/Alarm Horn Strobe/Alarm Audio Anchor");
        var holder = new GameObject("Announcement Audio");
        holder.transform.SetParent(anchor != null ? anchor : transform, false);
        source = holder.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>("Audio/Announcement/evacuation");
        source.playOnAwake = false;
        source.volume = volume;
        source.spatialBlend = 0.6f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 3f;
        source.maxDistance = 30f;
    }

    private void OnEnable() => GameManager.FloorStarted += OnFloorStarted;
    private void OnDisable() => GameManager.FloorStarted -= OnFloorStarted;

    private void OnFloorStarted(int started)
    {
        if (started != floor)
        {
            // the player moved on, so this floor goes quiet
            if (routine != null)
                StopCoroutine(routine);
            routine = source != null && source.isPlaying ? StartCoroutine(FadeOut()) : null;
            return;
        }

        // not again on a retry of the same floor
        if (played || source == null || source.clip == null)
            return;

        played = true;
        if (speakers.TryGetValue(floor, out var speaker) && speaker != null && speaker != this)
            return;

        speakers[floor] = this;
        routine = StartCoroutine(PlayLater());
    }

    private IEnumerator PlayLater()
    {
        yield return new WaitForSeconds(delay);
        source.volume = volume;
        source.Play();
        routine = null;
    }

    private IEnumerator FadeOut()
    {
        float start = source.volume;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            source.volume = Mathf.Lerp(start, 0f, t / 0.6f);
            yield return null;
        }
        source.Stop();
        source.volume = volume;
        routine = null;
    }
}
