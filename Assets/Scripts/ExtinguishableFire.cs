using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ExtinguishableFire : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float secondsToExtinguish = 2f;
    [SerializeField] private GameObject[] obstacles;
    [SerializeField] private HingedDoor doorToUnlock;

    private ParticleSystem[] flames;
    private float[] originalEmissionRates;
    private float remaining = 1f;

    public bool IsExtinguished => remaining <= 0f;

    private void Awake()
    {
        flames = GetComponentsInChildren<ParticleSystem>();
        originalEmissionRates = new float[flames.Length];

        for (int i = 0; i < flames.Length; i++)
        {
            originalEmissionRates[i] = flames[i].emission.rateOverTimeMultiplier;
        }
    }

    public void ApplySpray(float seconds)
    {
        if (IsExtinguished)
            return;

        remaining = Mathf.MoveTowards(remaining, 0f, seconds / secondsToExtinguish);

        for (int i = 0; i < flames.Length; i++)
        {
            var emission = flames[i].emission;
            emission.rateOverTimeMultiplier = originalEmissionRates[i] * remaining;

            if (IsExtinguished)
                flames[i].Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        if (!IsExtinguished)
            return;

        GetComponent<BoxCollider>().enabled = false;
        if (doorToUnlock != null){
            doorToUnlock.Unlock();
            }
            

        foreach (GameObject obstacle in obstacles)
        {
            if (obstacle != null)
                obstacle.SetActive(false);
        }
    }
}
