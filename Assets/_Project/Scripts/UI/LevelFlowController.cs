using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelFlowController : MonoBehaviour
{
    [Header("Level Info")]
    [Tooltip("Mevcut bolumun sira numarasi (Prototip sahnesi icin 0).")]
    [SerializeField] private int levelNumber = 1;
    [Tooltip("Yerellestirme bulunamazsa kullanilacak yedek bolum basligi.")]
    [SerializeField] private string levelTitle = "LEVEL 1 - TEST CHAMBER";
    [Tooltip("Bolum tamamlandiginda gecilecek bir sonraki sahnenin adi.")]
    [SerializeField] private string nextSceneName = "Level2";
    [Tooltip("Oyuncunun baslangicta dogacagi nokta. Bos ise oyuncunun sahnedeki konumu kullanilir.")]
    [SerializeField] private Transform initialSpawnPoint;

    [Header("Scene References")]
    [Tooltip("Sahnedeki birinci sahis oyuncu kontrolcusu. Bos ise otomatik bulunur.")]
    [SerializeField] private FirstPersonController playerController;
    [Tooltip("Oyuncunun elindeki ozellik aktarma silahi. Bos ise otomatik bulunur.")]
    [SerializeField] private PropertyGun propertyGun;
    [SerializeField] private GameObject staticScenePlayer;

    [Header("Top-Left HUD")]
    [Tooltip("Silah haznesindeki ozelligin rengini gosteren vurgu seridi.")]
    [SerializeField] private Image gunStatusAccent;
    [Tooltip("Silah haznesindeki aktif ozellik adini gosteren metin.")]
    [SerializeField] private TextMeshProUGUI gunStatusText;

    [Header("Top-Right Hint")]
    [Tooltip("Sag ust kosedeki tus ipuclari metni.")]
    [SerializeField] private TextMeshProUGUI controlsHintText;

    [Header("HUD & Crosshair")]
    [SerializeField] private RectTransform hudRoot;
    [SerializeField] private RectTransform crosshairRoot;
    [SerializeField] private GameObject crosshairDot;
    [SerializeField] private GameObject crosshairCross;
    [SerializeField] private GameObject crosshairCircle;

    [Header("Pause Overlay")]
    [Tooltip("ESC tusuna basildiginda acilan duraklatma paneli.")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Duraklatma paneli ana baslik metni.")]
    [SerializeField] private TextMeshProUGUI pauseTitleText;
    [Tooltip("Duraklatma paneli alt baslik (bolum adi) metni.")]
    [SerializeField] private TextMeshProUGUI pauseSubText;
    [Tooltip("Oyuna devam et butonu.")]
    [SerializeField] private Button resumeButton;
    [Tooltip("Devam et butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI resumeButtonLabel;
    [Tooltip("Bolumu yeniden baslat butonu.")]
    [SerializeField] private Button pauseRestartButton;
    [Tooltip("Yeniden baslat butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI pauseRestartButtonLabel;
    [Tooltip("Ana menuye don butonu.")]
    [SerializeField] private Button pauseMenuButton;
    [Tooltip("Ana menuye don butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI pauseMenuButtonLabel;
    [Tooltip("Duraklatma menusundeki ayarlar butonu.")]
    [SerializeField] private Button pauseSettingsButton;
    [Tooltip("Duraklatma menusundeki ayarlar butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI pauseSettingsButtonLabel;
    [Tooltip("Ayarlar menusu UI bileseni.")]
    [SerializeField] private SettingsMenuUI settingsMenuUI;

    [Header("Complete Overlay")]
    [Tooltip("Bolum tamamlandiginda acilan tebrik paneli.")]
    [SerializeField] private GameObject completePanel;
    [Tooltip("Bolum tamamlandi ana baslik metni.")]
    [SerializeField] private TextMeshProUGUI completeTitleText;
    [Tooltip("Tamamlanan bolumun adini gosteren metin.")]
    [SerializeField] private TextMeshProUGUI completeLevelNameText;
    [Tooltip("Bolumun bitirilme suresini gosteren metin.")]
    [SerializeField] private TextMeshProUGUI completeTimeText;
    [Tooltip("Sonraki bolume gecis butonu.")]
    [SerializeField] private Button nextLevelButton;
    [Tooltip("Sonraki bolum butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI nextLevelButtonLabel;
    [Tooltip("Bolumu tekrar oyna butonu.")]
    [SerializeField] private Button completeReplayButton;
    [Tooltip("Tekrar oyna butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI completeReplayButtonLabel;
    [Tooltip("Tamamlandi ekranindaki ana menuye don butonu.")]
    [SerializeField] private Button completeMenuButton;
    [Tooltip("Ana menuye don butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI completeMenuButtonLabel;

    private Vector3 activeSpawnPosition;
    private Quaternion activeSpawnRotation;
    private bool hasCheckpoint;
    private CheckpointZone[] sceneCheckpoints;
    private int activeCheckpointIndex = -1;
    private float elapsedSeconds;
    private int lastDisplayedSecond = -1;
    private TextMeshProUGUI hudTimerText;
    private RectTransform hudTimerFallbackRoot;
    private bool isPaused;
    private bool isCompleted;

    public bool IsPaused => isPaused;

    private static string savedCheckpointScene;
    private static Vector3 savedCheckpointPosition;
    private static Quaternion savedCheckpointRotation;
    private static bool hasSavedCheckpoint;
    private static bool restartFromCheckpoint;

    private static LevelFlowController activeInstance;

    public static void BindLocalPropertyGun(PropertyGun gun)
    {
        if (activeInstance == null)
        {
            return;
        }

        activeInstance.RebindPropertyGun(gun);
    }

    public static void NotifyLocalPlayerSpawned(FirstPersonController spawnedLocalPlayer)
    {
        if (activeInstance == null || spawnedLocalPlayer == null)
        {
            return;
        }

        activeInstance.BindAndPositionMultiplayerPlayer(spawnedLocalPlayer);
    }

    private void RebindPropertyGun(PropertyGun gun)
    {
        if (propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged -= HandleStoredPropertyChanged;
        }

        propertyGun = gun;

        if (isActiveAndEnabled && propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged += HandleStoredPropertyChanged;
        }

        HandleStoredPropertyChanged(propertyGun != null ? propertyGun.StoredProperty : null);
    }

    private void Awake()
    {
        activeInstance = this;
        Time.timeScale = 1f;
        RuntimeUIBuilder.EnsureEventSystem();

        ConfigureStaticScenePlayer(out Vector3 fallbackSpawnPos, out Quaternion fallbackSpawnRot, out bool hasFallbackSpawn);
        ResolveLocalPlayerController();

        if (propertyGun == null && !IsMultiplayerActive())
        {
            propertyGun = FindAnyObjectByType<PropertyGun>();
        }

        if (initialSpawnPoint != null)
        {
            activeSpawnPosition = initialSpawnPoint.position;
            activeSpawnRotation = initialSpawnPoint.rotation;
        }
        else if (hasFallbackSpawn)
        {
            activeSpawnPosition = fallbackSpawnPos;
            activeSpawnRotation = fallbackSpawnRot;
        }
        else if (playerController != null)
        {
            activeSpawnPosition = playerController.transform.position;
            activeSpawnRotation = playerController.transform.rotation;
        }
        else
        {
            activeSpawnPosition = new Vector3(0f, 1f, 0f);
            activeSpawnRotation = Quaternion.identity;
        }

        ResolveSceneDefaults();
        CacheSceneCheckpoints();
        if (restartFromCheckpoint && hasSavedCheckpoint && savedCheckpointScene == SceneManager.GetActiveScene().name)
        {
            activeSpawnPosition = savedCheckpointPosition;
            activeSpawnRotation = savedCheckpointRotation;
            hasCheckpoint = true;
            RespawnPlayer();
        }
        restartFromCheckpoint = false;
        BindButtons();
        EnsureHudTimer();
        ApplyHudSettings();
        RefreshLocalizedTexts();

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (completePanel != null)
        {
            completePanel.SetActive(false);
        }
    }

    private void ConfigureStaticScenePlayer(out Vector3 spawnPos, out Quaternion spawnRot, out bool hasSpawn)
    {
        spawnPos = Vector3.zero;
        spawnRot = Quaternion.identity;
        hasSpawn = false;
        bool multiplayer = IsMultiplayerActive();
        Scene currentScene = SceneManager.GetActiveScene();

        if (staticScenePlayer == null)
        {
            FirstPersonController[] allControllers = FindObjectsByType<FirstPersonController>(FindObjectsInactive.Include);
            for (int i = 0; i < allControllers.Length; i++)
            {
                FirstPersonController candidate = allControllers[i];
                if (candidate != null && !candidate.IsSpawned && candidate.gameObject.scene == currentScene)
                {
                    staticScenePlayer = candidate.gameObject;
                    break;
                }
            }
        }

        if (staticScenePlayer != null)
        {
            spawnPos = staticScenePlayer.transform.position;
            spawnRot = staticScenePlayer.transform.rotation;
            hasSpawn = true;

            if (multiplayer)
            {
                if (staticScenePlayer.activeSelf)
                {
                    staticScenePlayer.SetActive(false);
                }
                if (playerController != null && playerController.gameObject == staticScenePlayer)
                {
                    playerController = null;
                }
                if (propertyGun != null && propertyGun.transform.IsChildOf(staticScenePlayer.transform))
                {
                    propertyGun = null;
                }
            }
            else if (!staticScenePlayer.activeSelf)
            {
                staticScenePlayer.SetActive(true);
            }
        }
    }

    private void OnEnable()
    {
        if (propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged += HandleStoredPropertyChanged;
        }

        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        SettingsManager.OnHudSettingsChanged += ApplyHudSettings;
        ApplyHudSettings();
    }

    private void OnDisable()
    {
        if (propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged -= HandleStoredPropertyChanged;
        }

        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
        SettingsManager.OnHudSettingsChanged -= ApplyHudSettings;
    }

    private void Start()
    {
        Time.timeScale = 1f;

        FirstPersonController localPlayer = ResolveLocalPlayerController();
        if (localPlayer != null)
        {
            if (IsMultiplayerActive())
            {
                BindAndPositionMultiplayerPlayer(localPlayer);
            }
            else
            {
                localPlayer.AllowEscapeCursorToggle = false;
                localPlayer.SetCursorLock(true);
            }
        }

        HandleStoredPropertyChanged(propertyGun != null ? propertyGun.StoredProperty : null);
    }

    private void BindAndPositionMultiplayerPlayer(FirstPersonController localPlayer)
    {
        playerController = localPlayer;
        localPlayer.AllowEscapeCursorToggle = false;
        Vector3 spawnPos = ComputeMultiplayerSpawnPosition(activeSpawnPosition, activeSpawnRotation);
        localPlayer.TeleportTo(spawnPos, activeSpawnRotation);
        localPlayer.RefreshSceneActivationState();
    }

    private Vector3 ComputeMultiplayerSpawnPosition(Vector3 basePos, Quaternion baseRot)
    {
        if (!IsMultiplayerActive() || NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer)
        {
            return basePos;
        }

        Vector3 right = baseRot * Vector3.right;
        Vector3 back = baseRot * Vector3.back;
        Vector3[] candidates =
        {
            basePos + right * 0.9f,
            basePos - right * 0.9f,
            basePos + back * 0.95f
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            Vector3 p0 = candidates[i] + Vector3.up * 0.45f;
            Vector3 p1 = candidates[i] + Vector3.up * 1.45f;
            if (!Physics.CheckCapsule(p0, p1, 0.32f, ~0, QueryTriggerInteraction.Ignore))
            {
                return candidates[i];
            }
        }

        return basePos;
    }

    private void Update()
    {
        if (!isPaused && !isCompleted)
        {
            elapsedSeconds += Time.deltaTime;
            UpdateHudTimer();
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (!isCompleted && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsMenuUI != null && settingsMenuUI.IsOpen)
            {
                settingsMenuUI.Close();
                return;
            }
            SetPaused(!isPaused);
        }
        else if (!isPaused && !isCompleted && Keyboard.current.rKey.wasPressedThisFrame)
        {
            if (IsMultiplayerActive())
            {
                AudioManager.Play(SfxId.Respawn);
                RespawnPlayer();
                return;
            }

            AudioManager.Play(SfxId.Respawn);
            restartFromCheckpoint = hasCheckpoint;
            if (hasCheckpoint)
            {
                TutorialPanelController.RestoreCheckpointOnNextLoad();
            }
            ExecuteRestartCurrentLevel();
        }
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
        Time.timeScale = 1f;
    }

    private void ResolveSceneDefaults()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == SceneFlowManager.TestScene)
        {
            levelNumber = 0;
            nextSceneName = string.Empty;
            return;
        }

        if (!string.IsNullOrEmpty(sceneName)
            && sceneName.StartsWith("Level", System.StringComparison.OrdinalIgnoreCase)
            && int.TryParse(sceneName.Substring(5), out int parsedLevel)
            && parsedLevel > 0)
        {
            levelNumber = parsedLevel;
            string candidateNext = SceneFlowManager.GetLevelSceneName(parsedLevel + 1);
            if (string.IsNullOrEmpty(nextSceneName)
                || !SceneFlowManager.IsSceneInBuild(nextSceneName)
                || (parsedLevel > 1 && nextSceneName == SceneFlowManager.Level1Scene))
            {
                nextSceneName = SceneFlowManager.IsSceneInBuild(candidateNext) ? candidateNext : string.Empty;
            }
        }
    }

    private void BindButtons()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SetPaused(false); });
            UiButtonHoverSfx.Attach(resumeButton);
        }

        if (pauseRestartButton != null)
        {
            pauseRestartButton.onClick.RemoveAllListeners();
            pauseRestartButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ExecuteRestartCurrentLevel(); });
            UiButtonHoverSfx.Attach(pauseRestartButton);
        }

        if (pauseMenuButton != null)
        {
            pauseMenuButton.onClick.RemoveAllListeners();
            pauseMenuButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ExecuteReturnToMainMenu(); });
            UiButtonHoverSfx.Attach(pauseMenuButton);
        }

        if (pauseSettingsButton != null)
        {
            pauseSettingsButton.onClick.RemoveAllListeners();
            pauseSettingsButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.UiClick);
                if (settingsMenuUI != null)
                {
                    settingsMenuUI.Open();
                }
            });
            UiButtonHoverSfx.Attach(pauseSettingsButton);
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveAllListeners();
            nextLevelButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.UiClick);
                string targetScene = !string.IsNullOrEmpty(nextSceneName) ? nextSceneName : SceneFlowManager.Level1Scene;
                ExecuteLoadTargetLevel(targetScene);
            });
            UiButtonHoverSfx.Attach(nextLevelButton);
        }

        if (completeReplayButton != null)
        {
            completeReplayButton.onClick.RemoveAllListeners();
            completeReplayButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ExecuteRestartCurrentLevel(); });
            UiButtonHoverSfx.Attach(completeReplayButton);
        }

        if (completeMenuButton != null)
        {
            completeMenuButton.onClick.RemoveAllListeners();
            completeMenuButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ExecuteReturnToMainMenu(); });
            UiButtonHoverSfx.Attach(completeMenuButton);
        }
    }

    private bool IsNetworkHostOrServer()
    {
        return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsServer;
    }

    private void ExecuteLoadTargetLevel(string targetScene)
    {
        if (string.IsNullOrEmpty(targetScene))
        {
            return;
        }

        ClearSavedCheckpoint();
        Time.timeScale = 1f;

        if (IsMultiplayerActive())
        {
            if (IsNetworkHostOrServer() && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.LoadScene(targetScene, LoadSceneMode.Single);
            }
            return;
        }

        SceneFlowManager.LoadScene(targetScene);
    }

    private void ExecuteRestartCurrentLevel()
    {
        Time.timeScale = 1f;

        if (IsMultiplayerActive())
        {
            if (IsNetworkHostOrServer() && NetworkManager.Singleton.SceneManager != null)
            {
                string currentSceneName = SceneManager.GetActiveScene().name;
                if (!string.IsNullOrEmpty(currentSceneName))
                {
                    NetworkManager.Singleton.SceneManager.LoadScene(currentSceneName, LoadSceneMode.Single);
                }
            }
            return;
        }

        SceneFlowManager.RestartCurrentScene();
    }

    private void ExecuteReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (IsMultiplayerActive())
        {
            if (RelayLobbyManager.Instance != null)
            {
                RelayLobbyManager.Instance.ShutdownSession();
            }
            else if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }
        SceneFlowManager.LoadMainMenu();
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshLocalizedTexts();
        HandleStoredPropertyChanged(propertyGun != null ? propertyGun.StoredProperty : null);
    }

    private void EnsureHudTimer()
    {
        if (levelNumber < 1 || hudTimerText != null)
        {
            return;
        }

        Transform parent = hudRoot;
        if (parent == null)
        {
            GameObject canvasGo = new GameObject("HudTimerCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            hudTimerFallbackRoot = canvasGo.GetComponent<RectTransform>();
            parent = hudTimerFallbackRoot;
        }

        GameObject timerGo = new GameObject("HudTimerText");
        timerGo.transform.SetParent(parent, false);

        RectTransform rt = timerGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -18f);
        rt.sizeDelta = new Vector2(180f, 40f);

        hudTimerText = timerGo.AddComponent<TextMeshProUGUI>();
        hudTimerText.alignment = TextAlignmentOptions.Center;
        hudTimerText.fontSize = 26f;
        hudTimerText.color = Color.white;
        hudTimerText.raycastTarget = false;

        if (controlsHintText != null)
        {
            hudTimerText.font = controlsHintText.font;
            hudTimerText.fontSharedMaterial = controlsHintText.fontSharedMaterial;
            hudTimerText.color = controlsHintText.color;
        }

        UpdateHudTimer();
    }

    private void UpdateHudTimer()
    {
        if (hudTimerText == null)
        {
            return;
        }

        int totalSeconds = Mathf.FloorToInt(elapsedSeconds);
        if (totalSeconds == lastDisplayedSecond)
        {
            return;
        }

        lastDisplayedSecond = totalSeconds;
        int mins = totalSeconds / 60;
        int secs = totalSeconds % 60;
        hudTimerText.text = $"{mins:00}:{secs:00}";
    }

    private void ApplyHudSettings()
    {
        SettingsManager.EnsureInitialized();

        if (hudRoot != null)
        {
            hudRoot.gameObject.SetActive(SettingsManager.HudVisible);
            hudRoot.localScale = Vector3.one * SettingsManager.HudScale;
        }

        if (hudTimerFallbackRoot != null)
        {
            hudTimerFallbackRoot.gameObject.SetActive(SettingsManager.HudVisible);
            hudTimerFallbackRoot.localScale = Vector3.one * SettingsManager.HudScale;
        }

        if (crosshairDot != null) crosshairDot.SetActive(SettingsManager.CrosshairShapeIndex == 0);
        if (crosshairCross != null) crosshairCross.SetActive(SettingsManager.CrosshairShapeIndex == 1);
        if (crosshairCircle != null) crosshairCircle.SetActive(SettingsManager.CrosshairShapeIndex == 2);

        if (crosshairRoot != null)
        {
            crosshairRoot.localScale = Vector3.one * SettingsManager.CrosshairSize;
            Color c = SettingsManager.GetCrosshairColor(SettingsManager.CrosshairColorIndex);
            Graphic[] graphics = crosshairRoot.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].color = c;
            }
        }
    }

    public void RefreshLocalizedTexts()
    {
        string localizedTitle = GetLocalizedLevelTitle();

        if (controlsHintText != null)
        {
            controlsHintText.text = LocalizationManager.Get("hud_controls_hint");
        }

        if (pauseTitleText != null)
        {
            pauseTitleText.text = LocalizationManager.Get("pause_title");
        }

        if (pauseSubText != null)
        {
            pauseSubText.text = localizedTitle;
        }

        if (resumeButtonLabel != null)
        {
            resumeButtonLabel.text = LocalizationManager.Get("pause_resume");
        }

        bool isClientOnly = IsMultiplayerActive() && !IsNetworkHostOrServer();

        if (pauseRestartButton != null)
        {
            pauseRestartButton.interactable = !isClientOnly;
        }

        if (pauseRestartButtonLabel != null)
        {
            pauseRestartButtonLabel.text = isClientOnly
                ? LocalizationManager.Get("relay_wait_host_btn")
                : LocalizationManager.Get("pause_restart");
        }

        if (pauseMenuButtonLabel != null)
        {
            pauseMenuButtonLabel.text = LocalizationManager.Get("pause_menu");
        }

        if (pauseSettingsButtonLabel != null)
        {
            pauseSettingsButtonLabel.text = LocalizationManager.Get("settings_btn");
        }

        bool hasNext = !string.IsNullOrEmpty(nextSceneName);

        if (completeTitleText != null)
        {
            completeTitleText.text = hasNext
                ? LocalizationManager.Format("complete_header_fmt", levelNumber)
                : LocalizationManager.Get("complete_all_header");
        }

        if (completeLevelNameText != null)
        {
            completeLevelNameText.text = localizedTitle;
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.interactable = !isClientOnly;
        }

        if (nextLevelButtonLabel != null)
        {
            nextLevelButtonLabel.text = isClientOnly
                ? LocalizationManager.Get("relay_wait_host_btn")
                : (hasNext ? LocalizationManager.Get("complete_next") : LocalizationManager.Get("complete_from_start"));
        }

        if (completeReplayButton != null)
        {
            completeReplayButton.interactable = !isClientOnly;
        }

        if (completeReplayButtonLabel != null)
        {
            completeReplayButtonLabel.text = isClientOnly
                ? LocalizationManager.Get("relay_wait_host_btn")
                : LocalizationManager.Get("complete_replay");
        }

        if (completeMenuButtonLabel != null)
        {
            completeMenuButtonLabel.text = LocalizationManager.Get("pause_menu");
        }
    }

    private void CacheSceneCheckpoints()
    {
        sceneCheckpoints = FindObjectsByType<CheckpointZone>(FindObjectsInactive.Include);
        if (sceneCheckpoints == null || sceneCheckpoints.Length <= 1)
        {
            return;
        }

        System.Array.Sort(sceneCheckpoints, (a, b) =>
        {
            int nameCmp = string.CompareOrdinal(a.gameObject.name, b.gameObject.name);
            if (nameCmp != 0) return nameCmp;
            int xCmp = a.transform.position.x.CompareTo(b.transform.position.x);
            if (xCmp != 0) return xCmp;
            int yCmp = a.transform.position.y.CompareTo(b.transform.position.y);
            if (yCmp != 0) return yCmp;
            return a.transform.position.z.CompareTo(b.transform.position.z);
        });
    }

    public int GetCheckpointIndex(CheckpointZone zone)
    {
        if (zone == null || sceneCheckpoints == null)
        {
            return -1;
        }

        for (int i = 0; i < sceneCheckpoints.Length; i++)
        {
            if (sceneCheckpoints[i] == zone)
            {
                return i;
            }
        }

        return -1;
    }

    public void ApplySharedCheckpoint(int checkpointIndex, Vector3 position, Quaternion rotation, bool playSfx)
    {
        if (hasCheckpoint && checkpointIndex >= 0 && checkpointIndex == activeCheckpointIndex)
        {
            return;
        }

        activeCheckpointIndex = checkpointIndex;
        SetCheckpoint(position, rotation);

        if (sceneCheckpoints != null && checkpointIndex >= 0 && checkpointIndex < sceneCheckpoints.Length && sceneCheckpoints[checkpointIndex] != null)
        {
            sceneCheckpoints[checkpointIndex].MarkActivatedFromNetwork();
        }

        if (playSfx)
        {
            AudioManager.Play(SfxId.Checkpoint);
        }
    }

    public void SetCheckpoint(Vector3 position, Quaternion rotation)
    {
        activeSpawnPosition = position;
        activeSpawnRotation = rotation;
        hasCheckpoint = true;
        savedCheckpointScene = SceneManager.GetActiveScene().name;
        savedCheckpointPosition = position;
        savedCheckpointRotation = rotation;
        hasSavedCheckpoint = true;
        TutorialPanelController.SaveCheckpointState();
    }

    public static void ClearSavedCheckpoint()
    {
        hasSavedCheckpoint = false;
        savedCheckpointScene = null;
    }

    private bool IsMultiplayerActive()
    {
        return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
    }

    private FirstPersonController ResolveLocalPlayerController()
    {
        if (IsMultiplayerActive())
        {
            if (playerController != null && playerController.IsOwner)
            {
                playerController.AllowEscapeCursorToggle = false;
                return playerController;
            }

            FirstPersonController[] controllers = FindObjectsByType<FirstPersonController>();
            for (int i = 0; i < controllers.Length; i++)
            {
                if (controllers[i] != null && controllers[i].IsOwner)
                {
                    playerController = controllers[i];
                    playerController.AllowEscapeCursorToggle = false;
                    return playerController;
                }
            }

            playerController = null;
            return null;
        }

        if (playerController == null)
        {
            playerController = FindAnyObjectByType<FirstPersonController>();
        }

        return playerController;
    }

    public void RespawnPlayer()
    {
        FirstPersonController localPlayer = ResolveLocalPlayerController();
        if (localPlayer != null)
        {
            Vector3 spawnPos = ComputeMultiplayerSpawnPosition(activeSpawnPosition, activeSpawnRotation);
            localPlayer.TeleportTo(spawnPos, activeSpawnRotation);
        }
    }

    public void SetPaused(bool paused)
    {
        if (isCompleted)
        {
            return;
        }

        if (isPaused != paused)
        {
            AudioManager.Play(paused ? SfxId.PauseOpen : SfxId.PauseClose);
            if (paused)
            {
                AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
            }
        }

        isPaused = paused;
        Time.timeScale = IsMultiplayerActive() ? 1f : (paused ? 0f : 1f);

        if (pausePanel != null)
        {
            pausePanel.SetActive(paused);
        }

        FirstPersonController localPlayer = ResolveLocalPlayerController();
        if (localPlayer != null)
        {
            localPlayer.SetCursorLock(!paused);
        }
        else
        {
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }
    }

    public void CompleteLevel()
    {
        if (isCompleted)
        {
            return;
        }

        isCompleted = true;
        bool playedNewRecord = false;
        if (levelNumber >= 1)
        {
            MainMenuController.UnlockLevel(levelNumber + 1);
        }
        isPaused = false;
        Time.timeScale = IsMultiplayerActive() ? 1f : 0f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (completeTimeText != null)
        {
            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            string timeLine = LocalizationManager.Format("complete_time_fmt", mins, secs);

            if (levelNumber >= 1)
            {
                string bestKey = "Puzzy_BestTime_" + levelNumber;
                float previousBest = PlayerPrefs.GetFloat(bestKey, 0f);
                bool isNewRecord = previousBest <= 0f || elapsedSeconds < previousBest;
                float bestToShow = isNewRecord ? elapsedSeconds : previousBest;

                if (isNewRecord)
                {
                    playedNewRecord = true;
                    PlayerPrefs.SetFloat(bestKey, elapsedSeconds);
                    PlayerPrefs.Save();
                }

                int bestMins = Mathf.FloorToInt(bestToShow / 60f);
                int bestSecs = Mathf.FloorToInt(bestToShow % 60f);
                string bestLine = LocalizationManager.Format("complete_best_fmt", bestMins, bestSecs);
                if (isNewRecord)
                {
                    bestLine += " - " + LocalizationManager.Get("complete_new_record");
                }

                completeTimeText.text = timeLine + "\n" + bestLine;
            }
            else
            {
                completeTimeText.text = timeLine;
            }
        }

        AudioManager.Play(playedNewRecord ? SfxId.NewRecord : SfxId.LevelComplete);

        if (completePanel != null)
        {
            completePanel.SetActive(true);
        }

        FirstPersonController localPlayer = ResolveLocalPlayerController();
        if (localPlayer != null)
        {
            localPlayer.SetCursorLock(false);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void HandleStoredPropertyChanged(PropertyDefinition prop)
    {
        if (gunStatusText == null || gunStatusAccent == null)
        {
            return;
        }

        if (prop == null || prop.propertyType == ObjectPropertyType.None)
        {
            gunStatusText.text = LocalizationManager.Get("hud_gun_empty");
            gunStatusText.color = new Color(0.8f, 0.85f, 0.92f, 1f);
            gunStatusAccent.color = new Color(0.35f, 0.42f, 0.52f, 1f);
            return;
        }

        string label = LocalizationManager.GetPropertyUpperName(prop.propertyType, prop.displayName);
        gunStatusText.text = LocalizationManager.Format("hud_gun_fmt", label);
        gunStatusText.color = Color.white;
        gunStatusAccent.color = prop.propertyColor;
    }

    private string GetLocalizedLevelTitle()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == SceneFlowManager.TestScene)
        {
            return LocalizationManager.Get("level_title_test");
        }

        if (levelNumber >= 1)
        {
            string key = $"level_title_{levelNumber}";
            if (LocalizationManager.HasKey(key))
            {
                return LocalizationManager.Get(key);
            }
        }

        return levelTitle;
    }
}