using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Etkilesim hedefi degisikliklerini dinleyen oyuncu bileseni.")]
    [SerializeField] private PlayerInteraction playerInteraction;
    [Tooltip("Silah aksiyon metinlerini bildiren PropertyGun bileseni.")]
    [SerializeField] private PropertyGun propertyGun;
    [Tooltip("Ekran ortasindaki nisan noktasi (crosshair) gorseli.")]
    [SerializeField] private Image crosshairImage;

    [Header("Bottom-Left Interaction Panel")]
    [Tooltip("Sol altta etkilesim tuslarini gosteren UI paneli.")]
    [SerializeField] private GameObject interactionPanel;
    [Tooltip("Sol alt paneldeki etkilesim ve ozellik aciklama metni.")]
    [SerializeField] private TextMeshProUGUI promptText;

    [Header("Bottom-Right Gun Action Panel")]
    [Tooltip("Sag altta silah aksiyonlarini (Absorb/Release/Swap) gosteren UI paneli.")]
    [SerializeField] private GameObject gunActionPanel;
    [Tooltip("Sag alt paneldeki silah aksiyon metni.")]
    [SerializeField] private TextMeshProUGUI gunPromptText;

    [Header("Crosshair Style")]
    [Tooltip("Herhangi bir hedefe bakilmiyorken crosshair rengi.")]
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.6f);
    [Tooltip("Etkilesime girilebilir bir nesneye bakilirken crosshair rengi.")]
    [SerializeField] private Color interactColor = new Color(1f, 0.85f, 0.2f, 1f);
    [Tooltip("Normal durumda crosshair olcegi.")]
    [SerializeField] private float normalScale = 1f;
    [Tooltip("Etkilesim hedefi uzerindeyken crosshair olcegi.")]
    [SerializeField] private float interactScale = 1.6f;

    private static InteractionUI activeInstance;

    private void Awake()
    {
        activeInstance = this;
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
    }

    public static void BindLocalPlayer(PlayerInteraction interaction, PropertyGun gun)
    {
        if (activeInstance == null)
        {
            return;
        }

        activeInstance.Rebind(interaction, gun);
    }

    private void Rebind(PlayerInteraction interaction, PropertyGun gun)
    {
        if (playerInteraction != null)
        {
            playerInteraction.OnTargetChanged -= UpdateInteractionUI;
        }

        if (propertyGun != null)
        {
            propertyGun.OnGunPromptChanged -= UpdateGunActionUI;
        }

        playerInteraction = interaction;
        propertyGun = gun;

        if (isActiveAndEnabled)
        {
            if (playerInteraction != null)
            {
                playerInteraction.OnTargetChanged += UpdateInteractionUI;
            }

            if (propertyGun != null)
            {
                propertyGun.OnGunPromptChanged += UpdateGunActionUI;
            }
        }

        UpdateInteractionUI(null);
        UpdateGunActionUI(string.Empty);
    }

    private void OnEnable()
    {
        if (playerInteraction != null)
        {
            playerInteraction.OnTargetChanged += UpdateInteractionUI;
        }

        if (propertyGun != null)
        {
            propertyGun.OnGunPromptChanged += UpdateGunActionUI;
        }
    }

    private void OnDisable()
    {
        if (playerInteraction != null)
        {
            playerInteraction.OnTargetChanged -= UpdateInteractionUI;
        }

        if (propertyGun != null)
        {
            propertyGun.OnGunPromptChanged -= UpdateGunActionUI;
        }
    }

    private void Start()
    {
        UpdateInteractionUI(null);
        UpdateGunActionUI(string.Empty);
    }

    private void UpdateInteractionUI(IInteractable target)
    {
        bool hasTarget = target != null;

        if (crosshairImage != null)
        {
            crosshairImage.color = hasTarget ? interactColor : normalColor;
            crosshairImage.transform.localScale = Vector3.one * (hasTarget ? interactScale : normalScale);
        }

        if (hasTarget)
        {
            if (promptText != null)
            {
                promptText.text = target.InteractionPrompt;
                promptText.gameObject.SetActive(true);
            }

            if (interactionPanel != null)
            {
                interactionPanel.SetActive(true);
            }
        }
        else
        {
            if (promptText != null)
            {
                promptText.gameObject.SetActive(false);
            }

            if (interactionPanel != null)
            {
                interactionPanel.SetActive(false);
            }
        }
    }

    private void UpdateGunActionUI(string actionText)
    {
        bool hasAction = !string.IsNullOrEmpty(actionText);

        if (gunPromptText != null)
        {
            gunPromptText.text = actionText;
            gunPromptText.gameObject.SetActive(hasAction);
        }

        if (gunActionPanel != null)
        {
            gunActionPanel.SetActive(hasAction);
        }
    }
}
