using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class LevelCardView : MonoBehaviour
{
    [Header("Card UI References")]
    [Tooltip("Kartin ustunde bolum numarasini (orn. BOLUM 1) gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI levelNumText;
    [Tooltip("Bolumun ana basligini gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI titleText;
    [Tooltip("Bolumdeki ozellik etiketlerini veya kisa alt satiri gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI tagsText;
    [Tooltip("Bolumun kisa aciklama metnini gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI descText;
    [Tooltip("Bolum kilitliyken karti karartmak icin kullanilan yarim saydam panel objesi.")]
    [SerializeField] private GameObject lockOverlay;
    [Tooltip("Bolum kilitliyken kart ortasinda gorunecek kilit simgesi objesi.")]
    [SerializeField] private GameObject lockIcon;
    [Tooltip("Bolumu baslatan buton bileseni.")]
    [SerializeField] private Button loadButton;
    [Tooltip("Bolum butonunun icindeki yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI loadButtonLabel;

    public void Bind(
        string levelLabel,
        string title,
        string tags,
        string desc,
        string buttonText,
        bool isUnlocked,
        UnityAction onClickAction)
    {
        if (levelNumText != null)
        {
            levelNumText.text = levelLabel;
        }

        if (titleText != null)
        {
            titleText.text = title;
        }

        if (tagsText != null)
        {
            tagsText.text = tags;
        }

        if (descText != null)
        {
            descText.text = desc;
        }

        if (lockOverlay != null)
        {
            lockOverlay.SetActive(!isUnlocked);
        }

        if (lockIcon != null)
        {
            lockIcon.SetActive(!isUnlocked);
        }

        if (loadButtonLabel != null)
        {
            loadButtonLabel.text = buttonText;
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
        }
    }
}