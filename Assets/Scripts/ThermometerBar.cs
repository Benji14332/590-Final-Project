using UnityEngine;

public class ThermometerBar : MonoBehaviour
{
    [SerializeField] private Transform rayOrigin;
    [SerializeField] private Transform barPivot;
    [SerializeField] private float range = 5f;
    [SerializeField] private LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField] private float minTemperature = 20f;
    [SerializeField] private float maxTemperature = 100f;

    private Vector3 fullScale;

    private void Awake()
    {
        fullScale = barPivot.localScale;
    }

    private void Update()
    {
        float fill = 0f;

        if (Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit,
                range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            DoorTemperature door = hit.collider.GetComponentInParent<DoorTemperature>();

            if (door != null)
            {
                fill = Mathf.InverseLerp(minTemperature, maxTemperature, door.Temperature);
            }
        }

        barPivot.localScale = new Vector3(fullScale.x, fullScale.y * fill, fullScale.z);
    }
}
