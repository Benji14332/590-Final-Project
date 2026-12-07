using System.Collections;
using UnityEngine;

// floor 2: the first time the player steps into the hallway the elevator dings by itself and its light flickers
public sealed class ElevatorLure : MonoBehaviour
{
    [SerializeField] private int floor = 2;
    [SerializeField] private float hallNorth = -0.95f;
    [SerializeField] private float delay = 0.8f;

    private GameManager gameManager;
    private Camera head;
    private GameObject gapLight;
    private AudioSource audioSource;
    private bool done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = GameObject.Find("Floor 2 - Noah");
        if (root != null && root.GetComponent<ElevatorLure>() == null)
            root.AddComponent<ElevatorLure>();
    }

    private void Start()
    {
        var gap = transform.Find("Elevator/Door Gap Light");
        gapLight = gap != null ? gap.gameObject : null;
        var anchor = transform.Find("Elevator/Elevator Ding Audio Anchor");
        var holder = new GameObject("Lure Audio");
        holder.transform.SetParent(anchor != null ? anchor : transform, false);
        audioSource = holder.AddComponent<AudioSource>();
        audioSource.clip = Resources.Load<AudioClip>("Audio/Elevator/ding");
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 1.5f;
        audioSource.maxDistance = 18f;
    }

    private void OnEnable() => GameManager.FloorStarted += OnFloorStarted;
    private void OnDisable() => GameManager.FloorStarted -= OnFloorStarted;

    // once per try
    private void OnFloorStarted(int started) => done = false;

    private void Update()
    {
        if (gameManager == null)
            gameManager = FindAnyObjectByType<GameManager>();
        if (head == null)
            head = ScreenOverlay.PlayerCamera();
        if (done || gameManager == null || head == null)
            return;
        if (!gameManager.IsStarted || gameManager.IsFailing || gameManager.CurrentFloor != floor)
            return;

        Vector3 p = transform.InverseTransformPoint(head.transform.position);
        if (p.z > hallNorth || p.z < -2.42f)
            return;

        done = true;
        StartCoroutine(LureRoutine());
    }

    private IEnumerator LureRoutine()
    {
        yield return new WaitForSeconds(delay);
        if (audioSource.clip != null)
            audioSource.Play();
        if (gapLight == null)
            yield break;

        for (int i = 0; i < 3; i++)
        {
            gapLight.SetActive(false);
            yield return new WaitForSeconds(0.09f);
            gapLight.SetActive(true);
            yield return new WaitForSeconds(0.16f);
        }
    }
}
