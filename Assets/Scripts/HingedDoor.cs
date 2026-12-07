using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class HingedDoor : MonoBehaviour
{
    [SerializeField] private float openAngle = 90f;
    [SerializeField, Min(0.01f)] private float duration = 0.6f;

    [SerializeField] private bool startsLocked;
    [SerializeField] private GameManager scoreManager;
    [SerializeField] private int firstOpenScore;

    private bool isLocked;

    private XRSimpleInteractable interactable;
    private Quaternion closedRotation;
    private float progress;
    private bool isOpen;
    private bool hasAppliedFirstOpenScore;

    public float OpenAngle
    {
        get => openAngle;
        set => openAngle = value;
    }

    private void Awake()
    {
        isLocked = startsLocked;
        closedRotation = transform.localRotation;
        interactable = GetComponent<XRSimpleInteractable>();
    }

    private void OnEnable()
    {
        if (interactable == null)
            interactable = GetComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(OnSelected);
    }

    private void OnDisable()
    {
        if (interactable != null)
            interactable.selectEntered.RemoveListener(OnSelected);
    }

    private void OnSelected(SelectEnterEventArgs args) => Toggle();

    public void Toggle()
    {
        if (isOpen){
            Close();
        }
        else{
            Open();
        }
    }

    public void Open()
    {
        if (isLocked || isOpen)
            return;

        isOpen = true;

        if (!hasAppliedFirstOpenScore && scoreManager != null)
            hasAppliedFirstOpenScore = scoreManager.TryAddScore(firstOpenScore);
    }
    public void Unlock() => isLocked = false;

    public void Close() => isOpen = false;

    private void Update()
    {
        float target;
        if (isOpen)
        {
            target = 1f;
        }
        else
        {
            target = 0f;
        }
        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / duration);
        transform.localRotation = closedRotation * Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, progress), 0f);
    }
}
