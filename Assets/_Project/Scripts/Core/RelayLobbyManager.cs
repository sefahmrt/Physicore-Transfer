using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RelayLobbyManager : MonoBehaviour
{
    public const int MaxPeerConnections = 1;

    private static RelayLobbyManager instance;
    public static RelayLobbyManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<RelayLobbyManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("RelayLobbyManager");
                    instance = go.AddComponent<RelayLobbyManager>();
                }
            }
            return instance;
        }
    }

    public event Action OnStateChanged;

    private string currentJoinCode = string.Empty;
    private string statusKey = "relay_status_idle";
    private string statusCustomArg = string.Empty;
    private bool isBusy;
    private bool callbacksBound;
    private NetworkManager boundNetworkManager;

    private Canvas hostHudCanvas;
    private GameObject hostHudBadge;
    private TextMeshProUGUI hostHudCodeText;

    public string CurrentJoinCode => currentJoinCode;
    public bool IsBusy => isBusy;
    public bool IsMultiplayerActive => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
    public bool IsHostSession => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsHost;
    public bool IsClientSession => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost;

    public int ConnectedPlayerCount
    {
        get
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                return 0;
            }

            if (NetworkManager.Singleton.IsServer)
            {
                return Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsIds.Count);
            }

            return NetworkManager.Singleton.IsConnectedClient ? 2 : 1;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureHostCornerHud();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        SettingsManager.OnHudSettingsChanged += RefreshHostCornerHud;
        TryBindNetworkCallbacks();
        RefreshHostCornerHud();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnHudSettingsChanged -= RefreshHostCornerHud;
        UnbindNetworkCallbacks();
    }

    private void Update()
    {
        if (!callbacksBound && NetworkManager.Singleton != null)
        {
            TryBindNetworkCallbacks();
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBindNetworkCallbacks();
        RefreshHostCornerHud();
        OnStateChanged?.Invoke();
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshHostCornerHud();
        OnStateChanged?.Invoke();
    }

    private void TryBindNetworkCallbacks()
    {
        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (callbacksBound && boundNetworkManager == NetworkManager.Singleton)
        {
            return;
        }

        UnbindNetworkCallbacks();
        boundNetworkManager = NetworkManager.Singleton;
        boundNetworkManager.OnClientConnectedCallback += HandleClientConnected;
        boundNetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
        callbacksBound = true;
    }

    private void UnbindNetworkCallbacks()
    {
        if (boundNetworkManager != null)
        {
            boundNetworkManager.OnClientConnectedCallback -= HandleClientConnected;
            boundNetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        boundNetworkManager = null;
        callbacksBound = false;
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (IsHostSession)
        {
            int count = ConnectedPlayerCount;
            statusKey = count >= 2 ? "relay_status_host_ready_fmt" : "relay_status_host_waiting_fmt";
            statusCustomArg = count.ToString();
        }
        else if (IsClientSession)
        {
            statusKey = "relay_status_client_connected";
            statusCustomArg = string.Empty;
        }

        RefreshHostCornerHud();
        OnStateChanged?.Invoke();
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        if (IsHostSession)
        {
            int count = ConnectedPlayerCount;
            statusKey = count >= 2 ? "relay_status_host_ready_fmt" : "relay_status_host_waiting_fmt";
            statusCustomArg = count.ToString();
            RefreshHostCornerHud();
            OnStateChanged?.Invoke();
            return;
        }

        bool wasRemoteDisconnect = NetworkManager.Singleton == null
            || !NetworkManager.Singleton.IsServer
            || clientId == NetworkManager.Singleton.LocalClientId;

        if (wasRemoteDisconnect)
        {
            ShutdownSession();
            if (SceneManager.GetActiveScene().name != SceneFlowManager.MainMenuScene)
            {
                SceneFlowManager.LoadMainMenu();
            }
        }
    }

    public string GetLocalizedStatusText()
    {
        if (statusKey == "relay_status_host_waiting_fmt" || statusKey == "relay_status_host_ready_fmt")
        {
            int count = Mathf.Max(1, ConnectedPlayerCount);
            string key = count >= 2 ? "relay_status_host_ready_fmt" : "relay_status_host_waiting_fmt";
            return LocalizationManager.Format(key, count);
        }

        if (statusKey == "relay_status_error_fmt")
        {
            return LocalizationManager.Format("relay_status_error_fmt", statusCustomArg);
        }

        return LocalizationManager.Get(statusKey);
    }

    private async Task EnsureServicesInitializedAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            InitializationOptions options = new InitializationOptions();
#if !UNITY_EDITOR
            string profileName = "p_" + System.Diagnostics.Process.GetCurrentProcess().Id;
            if (profileName.Length > 30)
            {
                profileName = profileName.Substring(0, 30);
            }
            options.SetProfile(profileName);
#endif
            await UnityServices.InitializeAsync(options);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public async Task<bool> StartHostWithRelayAsync()
    {
        if (isBusy)
        {
            return false;
        }

        if (NetworkManager.Singleton == null)
        {
            SetErrorStatus("NetworkManager missing");
            return false;
        }

        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport == null)
        {
            SetErrorStatus("UnityTransport missing");
            return false;
        }

        isBusy = true;
        statusKey = "relay_status_creating";
        statusCustomArg = string.Empty;
        OnStateChanged?.Invoke();

        try
        {
            if (NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
                await Task.Yield();
            }

            await EnsureServicesInitializedAsync();

            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxPeerConnections);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            RelayServerData relayData = BuildHostRelayServerData(allocation);
            transport.SetRelayServerData(relayData);

            TryBindNetworkCallbacks();
            bool started = NetworkManager.Singleton.StartHost();
            if (!started)
            {
                SetErrorStatus("StartHost failed");
                return false;
            }

            currentJoinCode = string.IsNullOrEmpty(joinCode) ? string.Empty : joinCode.Trim().ToUpperInvariant();
            statusKey = "relay_status_host_waiting_fmt";
            statusCustomArg = "1";
            return true;
        }
        catch (Exception ex)
        {
            currentJoinCode = string.Empty;
            SetErrorStatus(ShortenMessage(ex.Message));
            return false;
        }
        finally
        {
            isBusy = false;
            RefreshHostCornerHud();
            OnStateChanged?.Invoke();
        }
    }

    public async Task<bool> JoinWithRelayCodeAsync(string rawJoinCode)
    {
        if (isBusy)
        {
            return false;
        }

        string cleanCode = string.IsNullOrWhiteSpace(rawJoinCode)
            ? string.Empty
            : rawJoinCode.Trim().ToUpperInvariant();

        if (cleanCode.Length != 6)
        {
            statusKey = "relay_status_invalid_code";
            statusCustomArg = string.Empty;
            OnStateChanged?.Invoke();
            return false;
        }

        if (NetworkManager.Singleton == null)
        {
            SetErrorStatus("NetworkManager missing");
            return false;
        }

        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport == null)
        {
            SetErrorStatus("UnityTransport missing");
            return false;
        }

        isBusy = true;
        statusKey = "relay_status_joining";
        statusCustomArg = string.Empty;
        OnStateChanged?.Invoke();

        try
        {
            if (NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
                await Task.Yield();
            }

            await EnsureServicesInitializedAsync();

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(cleanCode);
            RelayServerData relayData = BuildClientRelayServerData(joinAllocation);
            transport.SetRelayServerData(relayData);

            TryBindNetworkCallbacks();
            bool started = NetworkManager.Singleton.StartClient();
            if (!started)
            {
                SetErrorStatus("StartClient failed");
                return false;
            }

            currentJoinCode = cleanCode;
            statusKey = "relay_status_client_connected";
            statusCustomArg = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            currentJoinCode = string.Empty;
            SetErrorStatus(ShortenMessage(ex.Message));
            return false;
        }
        finally
        {
            isBusy = false;
            RefreshHostCornerHud();
            OnStateChanged?.Invoke();
        }
    }

    public void StartMultiplayerGame(string targetSceneName = SceneFlowManager.Level1Scene)
    {
        if (!IsHostSession || NetworkManager.Singleton == null || NetworkManager.Singleton.SceneManager == null)
        {
            return;
        }

        string sceneToLoad = string.IsNullOrEmpty(targetSceneName) ? SceneFlowManager.Level1Scene : targetSceneName;
        LevelFlowController.ClearSavedCheckpoint();
        Time.timeScale = 1f;
        NetworkManager.Singleton.SceneManager.LoadScene(sceneToLoad, LoadSceneMode.Single);
    }

    public bool CopyJoinCodeToClipboard()
    {
        if (string.IsNullOrEmpty(currentJoinCode))
        {
            return false;
        }

        GUIUtility.systemCopyBuffer = currentJoinCode;
        return true;
    }

    public void ShutdownSession()
    {
        currentJoinCode = string.Empty;
        statusKey = "relay_status_idle";
        statusCustomArg = string.Empty;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        RefreshHostCornerHud();
        OnStateChanged?.Invoke();
    }

    private void SetErrorStatus(string reason)
    {
        statusKey = "relay_status_error_fmt";
        statusCustomArg = string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason;
    }

    private static string ShortenMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "Unknown";
        }

        int lineBreak = message.IndexOfAny(new[] { '\r', '\n' });
        string singleLine = lineBreak >= 0 ? message.Substring(0, lineBreak) : message;
        return singleLine.Length > 72 ? singleLine.Substring(0, 72) + "..." : singleLine;
    }

    private static RelayServerData BuildHostRelayServerData(Allocation allocation)
    {
        ResolveEndpoint(allocation.ServerEndpoints, allocation.RelayServer, out string host, out ushort port, out bool isSecure);
        return new RelayServerData(
            host,
            port,
            allocation.AllocationIdBytes,
            allocation.ConnectionData,
            allocation.ConnectionData,
            allocation.Key,
            isSecure);
    }

    private static RelayServerData BuildClientRelayServerData(JoinAllocation allocation)
    {
        ResolveEndpoint(allocation.ServerEndpoints, allocation.RelayServer, out string host, out ushort port, out bool isSecure);
        return new RelayServerData(
            host,
            port,
            allocation.AllocationIdBytes,
            allocation.ConnectionData,
            allocation.HostConnectionData,
            allocation.Key,
            isSecure);
    }

    private static void ResolveEndpoint(List<RelayServerEndpoint> endpoints, RelayServer fallbackServer, out string host, out ushort port, out bool isSecure)
    {
        RelayServerEndpoint chosen = null;

        if (endpoints != null)
        {
            for (int i = 0; i < endpoints.Count; i++)
            {
                if (endpoints[i] != null && string.Equals(endpoints[i].ConnectionType, "dtls", StringComparison.OrdinalIgnoreCase))
                {
                    chosen = endpoints[i];
                    break;
                }
            }

            if (chosen == null)
            {
                for (int i = 0; i < endpoints.Count; i++)
                {
                    if (endpoints[i] != null && string.Equals(endpoints[i].ConnectionType, "udp", StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = endpoints[i];
                        break;
                    }
                }
            }
        }

        if (chosen != null)
        {
            host = chosen.Host;
            port = (ushort)chosen.Port;
            isSecure = chosen.Secure;
            return;
        }

        host = fallbackServer != null ? fallbackServer.IpV4 : "127.0.0.1";
        port = fallbackServer != null ? (ushort)fallbackServer.Port : (ushort)7777;
        isSecure = false;
    }

    private void EnsureHostCornerHud()
    {
        if (hostHudCanvas != null)
        {
            return;
        }

        hostHudCanvas = RuntimeUIBuilder.CreateOverlayCanvas("RelayHostCodeHudCanvas", 15);
        DontDestroyOnLoad(hostHudCanvas.gameObject);

        GraphicRaycaster raycaster = hostHudCanvas.GetComponent<GraphicRaycaster>();
        if (raycaster != null)
        {
            raycaster.enabled = false;
        }

        Image panel = RuntimeUIBuilder.CreatePanel("HostCodeBadge", hostHudCanvas.transform, new Color(0.06f, 0.09f, 0.16f, 0.86f));
        panel.raycastTarget = false;
        RectTransform badgeRect = panel.rectTransform;
        badgeRect.anchorMin = new Vector2(1f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-24f, -66f);
        badgeRect.sizeDelta = new Vector2(268f, 38f);

        Image accent = RuntimeUIBuilder.CreatePanel("AccentBar", panel.transform, new Color(0.224f, 1f, 0.078f, 0.95f));
        accent.raycastTarget = false;
        RectTransform accentRect = accent.rectTransform;
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(4f, 0f);

        hostHudCodeText = RuntimeUIBuilder.CreateText(
            "RoomCodeText",
            panel.transform,
            string.Empty,
            17f,
            FontStyles.Bold,
            new Color(0.9f, 0.95f, 1f, 1f),
            TextAlignmentOptions.Center);
        hostHudCodeText.rectTransform.anchorMin = Vector2.zero;
        hostHudCodeText.rectTransform.anchorMax = Vector2.one;
        hostHudCodeText.rectTransform.offsetMin = new Vector2(10f, 4f);
        hostHudCodeText.rectTransform.offsetMax = new Vector2(-8f, -4f);

        hostHudBadge = panel.gameObject;
        hostHudBadge.SetActive(false);
    }

    public void RefreshHostCornerHud()
    {
        EnsureHostCornerHud();
        if (hostHudBadge == null)
        {
            return;
        }

        SettingsManager.EnsureInitialized();
        bool inGameplayScene = SceneManager.GetActiveScene().name != SceneFlowManager.MainMenuScene;
        bool shouldShow = IsHostSession
            && !string.IsNullOrEmpty(currentJoinCode)
            && inGameplayScene
            && SettingsManager.HudVisible;

        hostHudBadge.SetActive(shouldShow);
        if (shouldShow && hostHudCodeText != null)
        {
            hostHudCodeText.text = LocalizationManager.Format("relay_hud_code_fmt", currentJoinCode);
            hostHudBadge.transform.localScale = Vector3.one * SettingsManager.HudScale;
        }
    }
}
