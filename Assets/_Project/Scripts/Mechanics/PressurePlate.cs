using System.Collections.Generic;
using UnityEngine;

public class PressurePlate : MonoBehaviour
{
    [Header("Target Mechanism")]
    [Tooltip("Plakaya basildiginda tetiklenecek IActivatable mekanizmasi (orn. SlidingDoor).")]
    [SerializeField] private MonoBehaviour targetActivatable;

    [Header("Weight Settings")]
    [Tooltip("Plakayi aktif etmek icin gereken minimum kutle (kg).")]
    [SerializeField] private float minimumRequiredMass = 1.5f;
    [Tooltip("Oyuncu plakanin uzerine ciktiginda varsayilan kutlesi.")]
    [SerializeField] private float playerSimulatedMass = 70f;

    [Header("Visual Feedback")]
    [Tooltip("Basildiginda asagi dogru hareket edecek plaka gorseli.")]
    [SerializeField] private Transform plateVisual;
    [Tooltip("Plakanin basildiginda ne kadar asagi inecegi (metre).")]
    [SerializeField] private float pressDepth = 0.08f;
    [Tooltip("Plakanin inip kalkma animasyon hizi.")]
    [SerializeField] private float pressSpeed = 10f;
    [Tooltip("Duruma gore rengi degisecek plaka renderer bileseni.")]
    [SerializeField] private Renderer plateRenderer;
    [Tooltip("Plaka basili degilken gorunecek renk.")]
    [SerializeField] private Color inactiveColor = Color.red;
    [Tooltip("Plaka aktifken gorunecek renk.")]
    [SerializeField] private Color activeColor = Color.green;

    private IActivatable activatable;
    private readonly HashSet<Collider> validObjectsOnPlate = new HashSet<Collider>();
    private Vector3 initialVisualLocalPos;
    private bool isPressed;
    private Material plateMaterial;
    public bool IsPressed => isPressed;

    private void Awake()
    {
        if (targetActivatable != null)
        {
            activatable = targetActivatable as IActivatable;
        }

        if (plateVisual != null)
        {
            initialVisualLocalPos = plateVisual.localPosition;
        }

        if (plateRenderer != null)
        {
            plateMaterial = plateRenderer.material;
        }

        UpdateVisualColor(false);
    }

    private void OnDestroy()
    {
        if (plateMaterial != null)
        {
            Destroy(plateMaterial);
        }
    }

    private void Update()
    {
        PruneInvalidObjects();

        if (plateVisual != null)
        {
            Vector3 targetPos = isPressed
                ? initialVisualLocalPos + Vector3.down * pressDepth
                : initialVisualLocalPos;

            plateVisual.localPosition = Vector3.Lerp(plateVisual.localPosition, targetPos, Time.deltaTime * pressSpeed);
        }
    }

    private void PruneInvalidObjects()
    {
        if (validObjectsOnPlate.Count == 0)
        {
            return;
        }

        validObjectsOnPlate.RemoveWhere(col => col == null || !col.enabled || !col.gameObject.activeInHierarchy);
        if (isPressed && validObjectsOnPlate.Count == 0)
        {
            SetPressedState(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger || !HasEnoughWeight(other))
        {
            return;
        }

        bool wasEmpty = validObjectsOnPlate.Count == 0;
        if (validObjectsOnPlate.Add(other) && wasEmpty)
        {
            SetPressedState(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (validObjectsOnPlate.Remove(other) && validObjectsOnPlate.Count == 0)
        {
            SetPressedState(false);
        }
    }

    private bool HasEnoughWeight(Collider other)
    {
        if (other.attachedRigidbody != null)
        {
            return other.attachedRigidbody.mass >= minimumRequiredMass;
        }

        if (other.TryGetComponent(out CharacterController _))
        {
            return playerSimulatedMass >= minimumRequiredMass;
        }

        return false;
    }

    private void SetPressedState(bool pressed)
    {
        isPressed = pressed;
        UpdateVisualColor(pressed);

        if (activatable == null) return;

        if (pressed)
        {
            AudioManager.PlayAt(SfxId.PlateDown, transform.position);
            activatable.Activate();
        }
        else
        {
            AudioManager.PlayAt(SfxId.PlateUp, transform.position);
            activatable.Deactivate();
        }
    }

    private void UpdateVisualColor(bool active)
    {
        if (plateMaterial != null)
        {
            plateMaterial.color = active ? activeColor : inactiveColor;
        }
    }
}
