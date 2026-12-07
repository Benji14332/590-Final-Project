using UnityEngine;

public sealed class GtaPickup : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private int points;
    [SerializeField] private bool hideAfterScoring = true;
    [field: SerializeField]

    
    public bool ispicked { get; private set; }

    private void OnTriggerEnter(Collider other)
    {
        if (ispicked || other is not CharacterController)
        return;

        if (gameManager == null)
            return;

        if (!gameManager.TryAddScore(points))
            return;

        ispicked = true;

        if (hideAfterScoring){
            gameObject.SetActive(false);
        }
            
        }
}
