using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UiButtonHoverSfx : MonoBehaviour, IPointerEnterHandler
{
    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && !selectable.interactable)
        {
            return;
        }

        AudioManager.Play(SfxId.UiHover);
    }

    public static void Attach(Selectable target)
    {
        if (target == null)
        {
            return;
        }

        if (!target.TryGetComponent<UiButtonHoverSfx>(out _))
        {
            target.gameObject.AddComponent<UiButtonHoverSfx>();
        }
    }
}
