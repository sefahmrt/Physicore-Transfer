using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LevelCardView : MonoBehaviour, IPointerClickHandler
{
    [Header("Card UI References")]
    [Tooltip("Kartin ustunde bolum numarasini (orn. BOLUM 1) gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI levelNumText;
    [Tooltip("Bolumun ana basligini gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI titleText;
    [Tooltip("Bolum kilitliyken karti karartmak icin kullanilan yarim saydam panel objesi.")]
    [SerializeField] private GameObject lockOverlay;
    [Tooltip("Bolum kilitliyken kart ortasinda gorunecek kilit simgesi objesi.")]
    [SerializeField] private GameObject lockIcon;
    [Tooltip("Bolumu baslatan buton bileseni.")]
    [SerializeField] private Button loadButton;

    private bool unlocked;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!unlocked)
        {
            AudioManager.Play(SfxId.UiLockedClick);
        }
    }

    public void Bind(
        string levelLabel,
        string title,
        bool isUnlocked,
        UnityAction onClickAction)
    {
        unlocked = isUnlocked;
        if (levelNumText != null)
        {
            levelNumText.alignment = TextAlignmentOptions.Center;
            levelNumText.text = levelLabel;
        }

        if (titleText != null)
        {
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.text = title;
        }

        if (lockOverlay != null)
        {
            lockOverlay.SetActive(!isUnlocked);
        }

        if (lockIcon != null)
        {
            lockIcon.SetActive(!isUnlocked);
        }

        if (loadButton != null)
        {
            loadButton.interactable = isUnlocked;
            if (loadButton.targetGraphic != null)
            {
                loadButton.targetGraphic.color = isUnlocked
                    ? new Color(0.05f, 0.45f, 0.85f, 1f)
                    : new Color(0.22f, 0.27f, 0.35f, 0.65f);
            }
            loadButton.onClick.RemoveAllListeners();
            if (isUnlocked && onClickAction != null)
            {
                loadButton.onClick.AddListener(onClickAction);
            }
            UiButtonHoverSfx.Attach(loadButton);
        }
    }
}