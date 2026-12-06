using UnityEngine;

public class ExtinguisherSpray : MonoBehaviour
{
    [SerializeField] private ParticleSystem spray;
    [SerializeField] private Transform sprayAim;
    [SerializeField] private float range = 1.6f;
    [SerializeField] private LayerMask sprayHitLayers;

    private bool spraying;

    public void StartSpray()
    {
        spraying = true;
        spray.Play();
    }

    public void StopSpray()
    {
        spraying = false;
        spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Update()
    {
        if (!spraying)
            return;

        if (Physics.Raycast(sprayAim.position, sprayAim.forward, out RaycastHit hit,
                range, sprayHitLayers, QueryTriggerInteraction.Collide)
            && hit.collider.TryGetComponent(out ExtinguishableFire fire))
        {
            fire.ApplySpray(Time.deltaTime);
        }
    }
}