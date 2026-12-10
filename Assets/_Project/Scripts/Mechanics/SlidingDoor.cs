using UnityEngine;

public class SlidingDoor : MonoBehaviour, IActivatable
{
    [Header("Movement Settings")]
    [Tooltip("Kapi acildiginda baslangic konumuna gore gidecegi yon ve mesafe.")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);
    [Tooltip("Kapinin acilma ve kapanma hizi (saniyede birim).")]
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
    private Material statusLightMaterial;

    private void Awake()
    {
        closedPosition = transform.position;
        targetPosition = closedPosition;
        if (statusLightRenderer != null)
        {
            statusLightMaterial = statusLightRenderer.material;
        }
        UpdateStatusLight(false);
    }

    private void OnDestroy()
    {
        if (statusLightMaterial != null)
        {
            Destroy(statusLightMaterial);
        }
    }

    private void Update()
    {
        if (transform.position == targetPosition) return;
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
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
        Vector3 newTarget = isOpen ? closedPosition + openOffset : closedPosition;
        if (newTarget != targetPosition)
        {
            targetPosition = newTarget;
            AudioManager.PlayAt(isOpen ? SfxId.DoorOpen : SfxId.DoorClose, transform.position);
        }
        UpdateStatusLight(isOpen);
    }

    private void UpdateStatusLight(bool isOpen)
    {
        if (statusLightMaterial == null) return;

        Color targetColor = isOpen ? unlockedColor : lockedColor;
        statusLightMaterial.color = targetColor;

        if (statusLightMaterial.HasProperty("_EmissionColor"))
        {
            statusLightMaterial.SetColor("_EmissionColor", targetColor * 2f);
        }
    }
}
