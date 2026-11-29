using System.Collections;
using UnityEngine;

// floors 3 and 2: a building announcement plays once the first time the player reaches the floor
public sealed class EvacAnnouncement : MonoBehaviour
{
    [SerializeField] private int floor;
    [SerializeField] private float delay = 2f;
    [SerializeField] private float volume = 0.9f;

    private AudioSource source;
    private bool played;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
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
        // not again on a retry of the same floor
        if (started != floor || played || source == null || source.clip == null)
            return;

        played = true;
        StartCoroutine(PlayLater());
    }

    private IEnumerator PlayLater()
    {
        yield return new WaitForSeconds(delay);
        source.Play();
    }
}
