using UnityEngine;

public sealed class GtaPickup : MonoBehaviour
{
    [field: SerializeField]
    public bool ispicked { get; private set; }

    private void OnTriggerEnter(Collider other)
    {
        if (ispicked || other is not CharacterController)
            return;

        ispicked = true;
        gameObject.SetActive(false);
    }
}
