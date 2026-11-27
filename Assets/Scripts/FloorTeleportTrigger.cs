using UnityEngine;

public sealed class FloorTeleportTrigger : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private int floor;
    [SerializeField] private Transform nextStartingPoint;

    private void OnTriggerEnter(Collider other)
    {
        if (other is CharacterController)
            gameManager.TryAdvance(floor, nextStartingPoint);
    }
}
