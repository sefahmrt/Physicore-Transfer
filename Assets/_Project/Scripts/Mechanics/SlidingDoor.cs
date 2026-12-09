using UnityEngine;

public class SlidingDoor : MonoBehaviour, IActivatable
{
    [Header("Movement Settings")]
    [Tooltip("Kapi acildiginda baslangic konumuna gore gidecegi yon ve mesafe.")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);
    [Tooltip("Kapinin acilma ve kapanma hizi.")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Trigger Logic")]
    [Tooltip("Kapinin acilmasi icin ayni anda aktif olmasi gereken tetikleyici sayisi.")]
    [SerializeField] private int requiredActivations = 1;

    [Header("Status Light")]
    [Tooltip("Kapinin kilitli veya acik oldugunu gosteren isik/ekran renderer bileseni.")]
    [SerializeField] private Renderer statusLightRenderer;
    [Tooltip("Kapi kilitliyken yanacak renk.")]
    [SerializeField] private Color lockedColor = Color.red;
    [Tooltip("Kapi acildiginda yanacak renk.")]
    [SerializeField] private Color unlockedColor = Color.green;

    private Vector3 closedPosition;
    private Vector3 targetPosition;
    private int currentActivations;

    private void Awake()
    {
        closedPosition = transform.position;
        targetPosition = closedPosition;
        UpdateStatusLight(false);
    }

    private void Update()
    {
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSpeed);
    }

    public void Activate()
    {
        currentActivations++;
        UpdateDoorState();
    }

    public void Deactivate()
    {
        currentActivations = Mathf.Max(0, currentActivations - 1);
        UpdateDoorState();
    }

    private void UpdateDoorState()
    {
        bool isOpen = currentActivations >= requiredActivations;
        targetPosition = isOpen ? closedPosition + openOffset : closedPosition;
        UpdateStatusLight(isOpen);
    }

    private void UpdateStatusLight(bool isOpen)
    {
        if (statusLightRenderer == null) return;

        Color targetColor = isOpen ? unlockedColor : lockedColor;
        statusLightRenderer.material.color = targetColor;

        if (statusLightRenderer.material.HasProperty("_EmissionColor"))
        {
            statusLightRenderer.material.SetColor("_EmissionColor", targetColor * 2f);
        }
    }
}
