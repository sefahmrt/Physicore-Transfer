using UnityEngine;

public class InteractableOutline : MonoBehaviour
{
    [Tooltip("Nesneye bakildiginda aktif edilecek dis cizgi (outline) objesi.")]
    [SerializeField] private GameObject outlineObject;

    private void Awake()
    {
        if (outlineObject != null)
        {
            outlineObject.SetActive(false);
        }
    }

    public void SetOutline(bool active)
    {
        if (outlineObject != null && outlineObject.activeSelf != active)
        {
            outlineObject.SetActive(active);
        }
    }
}
