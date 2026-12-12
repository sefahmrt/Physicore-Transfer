using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuRelayUI : MonoBehaviour
{
    [SerializeField] private Button hostOrStartButton;
    [SerializeField] private Image hostOrStartButtonImage;
    [SerializeField] private TextMeshProUGUI hostOrStartButtonLabel;

    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private TextMeshProUGUI joinCodePlaceholder;
    [SerializeField] private Button joinButton;
    [SerializeField] private TextMeshProUGUI joinButtonLabel;

    [SerializeField] private TextMeshProUGUI roomCodeDisplayLabel;
    [SerializeField] private Button copyCodeButton;
    [SerializeField] private TextMeshProUGUI copyCodeButtonLabel;
    [SerializeField] private Button leaveSessionButton;
    [SerializeField] private TextMeshProUGUI leaveSessionButtonLabel;
    [SerializeField] private TextMeshProUGUI statusLabel;

    private static readonly Color HostIdleColor = new Color(0.114f, 0.388f, 0.322f, 1f);
    private static readonly Color HostStartColor = new Color(0.145f, 0.490f, 0.298f, 1f);

    private float copiedFeedbackUntil;

    private void Awake()
    {
        if (joinCodeInput != null)
        {
            joinCodeInput.characterLimit = 6;
            joinCodeInput.onValueChanged.RemoveAllListeners();
            joinCodeInput.onValueChanged.AddListener(HandleCodeInputChanged);
        }

        if (hostOrStartButton != null)
        {
            hostOrStartButton.onClick.RemoveAllListeners();
            hostOrStartButton.onClick.AddListener(HandleHostOrStartClicked);
            UiButtonHoverSfx.Attach(hostOrStartButton);
        }

        if (joinButton != null)
        {
            joinButton.onClick.RemoveAllListeners();
            joinButton.onClick.AddListener(HandleJoinClicked);
            UiButtonHoverSfx.Attach(joinButton);
        }

        if (copyCodeButton != null)
        {
            copyCodeButton.onClick.RemoveAllListeners();
            copyCodeButton.onClick.AddListener(HandleCopyClicked);
            UiButtonHoverSfx.Attach(copyCodeButton);
        }

        if (leaveSessionButton != null)
        {
            leaveSessionButton.onClick.RemoveAllListeners();
            leaveSessionButton.onClick.AddListener(HandleLeaveClicked);
            UiButtonHoverSfx.Attach(leaveSessionButton);
        }
    }

    private void OnEnable()
    {
        RelayLobbyManager.Instance.OnStateChanged += RefreshUI;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        RefreshUI();
    }

    private void OnDisable()
    {
        if (RelayLobbyManager.Instance != null)
        {
            RelayLobbyManager.Instance.OnStateChanged -= RefreshUI;
        }
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Update()
    {
        if (copiedFeedbackUntil > 0f && Time.unscaledTime >= copiedFeedbackUntil)
        {
            copiedFeedbackUntil = 0f;
            RefreshUI();
        }
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshUI();
    }

    private void HandleCodeInputChanged(string value)
    {
        if (joinCodeInput == null || string.IsNullOrEmpty(value))
        {
            return;
        }

        string upper = value.Trim().ToUpperInvariant();
        if (upper != value)
        {
            joinCodeInput.SetTextWithoutNotify(upper);
        }
    }

    private async void HandleHostOrStartClicked()
    {
        AudioManager.Play(SfxId.UiClick);
        RelayLobbyManager lobby = RelayLobbyManager.Instance;
        if (lobby.IsBusy)
        {
            return;
        }

        if (lobby.IsHostSession)
        {
            lobby.StartMultiplayerGame(SceneFlowManager.Level1Scene);
            return;
        }

        await lobby.StartHostWithRelayAsync();
    }

    private async void HandleJoinClicked()
    {
        AudioManager.Play(SfxId.UiClick);
        RelayLobbyManager lobby = RelayLobbyManager.Instance;
        if (lobby.IsBusy || lobby.IsMultiplayerActive)
        {
            return;
        }

        string code = joinCodeInput != null ? joinCodeInput.text : string.Empty;
        await lobby.JoinWithRelayCodeAsync(code);
    }

    private void HandleCopyClicked()
    {
        AudioManager.Play(SfxId.UiClick);
        if (RelayLobbyManager.Instance.CopyJoinCodeToClipboard())
        {
            copiedFeedbackUntil = Time.unscaledTime + 1.5f;
            RefreshUI();
        }
    }

    private void HandleLeaveClicked()
    {
        AudioManager.Play(SfxId.UiClick);
        copiedFeedbackUntil = 0f;
        RelayLobbyManager.Instance.ShutdownSession();
    }

    public void RefreshUI()
    {
        RelayLobbyManager lobby = RelayLobbyManager.Instance;
        bool busy = lobby.IsBusy;
        bool isHost = lobby.IsHostSession;
        bool isClient = lobby.IsClientSession;
        bool isConnected = lobby.IsMultiplayerActive;
        bool hasCode = !string.IsNullOrEmpty(lobby.CurrentJoinCode);

        if (hostOrStartButton != null)
        {
            hostOrStartButton.interactable = !busy && !isClient;
        }

        if (hostOrStartButtonImage != null)
        {
            hostOrStartButtonImage.color = isHost ? HostStartColor : HostIdleColor;
        }

        if (hostOrStartButtonLabel != null)
        {
            hostOrStartButtonLabel.text = isHost
                ? LocalizationManager.Get("relay_start_btn")
                : LocalizationManager.Get("relay_host_btn");
        }

        if (joinCodePlaceholder != null)
        {
            joinCodePlaceholder.text = LocalizationManager.Get("relay_code_placeholder");
        }

        if (joinCodeInput != null)
        {
            joinCodeInput.interactable = !busy && !isConnected;
        }

        if (joinButton != null)
        {
            joinButton.interactable = !busy && !isConnected;
        }

        if (joinButtonLabel != null)
        {
            joinButtonLabel.text = LocalizationManager.Get("relay_join_btn");
        }

        if (roomCodeDisplayLabel != null)
        {
            roomCodeDisplayLabel.text = hasCode
                ? LocalizationManager.Format("relay_code_fmt", lobby.CurrentJoinCode)
                : LocalizationManager.Get("relay_code_empty");
        }

        if (copyCodeButton != null)
        {
            copyCodeButton.interactable = hasCode;
        }

        if (copyCodeButtonLabel != null)
        {
            bool showCopied = copiedFeedbackUntil > Time.unscaledTime;
            copyCodeButtonLabel.text = LocalizationManager.Get(showCopied ? "relay_copied_btn" : "relay_copy_btn");
        }

        if (leaveSessionButton != null)
        {
            leaveSessionButton.gameObject.SetActive(isConnected);
            leaveSessionButton.interactable = !busy;
        }

        if (leaveSessionButtonLabel != null)
        {
            leaveSessionButtonLabel.text = LocalizationManager.Get("relay_leave_btn");
        }

        if (statusLabel != null)
        {
            statusLabel.text = lobby.GetLocalizedStatusText();
        }
    }
}
