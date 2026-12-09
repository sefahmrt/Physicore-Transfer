using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SettingsManager
{
    private const string DisplayModeKey = "Puzzy_DisplayMode";
    private const string ResWidthKey = "Puzzy_ResWidth";
    private const string ResHeightKey = "Puzzy_ResHeight";
    private const string VSyncKey = "Puzzy_VSync";
    private const string FpsLimitKey = "Puzzy_FpsLimit";
    private const string QualityLevelKey = "Puzzy_QualityLevel";
    private const string MasterVolumeKey = "Puzzy_MasterVolume";
    private const string SfxVolumeKey = "Puzzy_SfxVolume";
    private const string MusicVolumeKey = "Puzzy_MusicVolume";
    private const string MouseSensitivityKey = "Puzzy_MouseSensitivity";
    private const string InvertYKey = "Puzzy_InvertY";
    private const string BaseFovKey = "Puzzy_BaseFov";
    private const string DynamicFovKey = "Puzzy_DynamicFov";
    private const string BrightnessKey = "Puzzy_Brightness";
    private const string SprintModeKey = "Puzzy_SprintMode";
    private const string HeadBobKey = "Puzzy_HeadBob";
    private const string CrosshairShapeKey = "Puzzy_CrosshairShape";
    private const string CrosshairSizeKey = "Puzzy_CrosshairSize";
    private const string CrosshairColorKey = "Puzzy_CrosshairColor";
    private const string HudVisibleKey = "Puzzy_HudVisible";
    private const string HudScaleKey = "Puzzy_HudScale";

    // PropertyTransition shader'indaki ortam isigi bu global degerle carpilir.
    private static readonly int BrightnessShaderId = Shader.PropertyToID("_PuzzyBrightness");

    public const float DefaultMasterVolume = 1f;
    public const float DefaultSfxVolume = 1f;
    public const float DefaultMusicVolume = 1f;
    public const float DefaultMouseSensitivity = 0.15f;
    public const bool DefaultInvertY = false;
    public const int DefaultDisplayModeIndex = 0;
    public const bool DefaultVSync = true;
    public const int DefaultFpsLimitIndex = 1;
    public const float DefaultBaseFov = 70f;
    public const bool DefaultDynamicFov = true;
    public const float DefaultBrightness = 1f;
    public const int DefaultSprintModeIndex = 0;
    public const bool DefaultHeadBob = true;
    public const int DefaultCrosshairShapeIndex = 0;
    public const float DefaultCrosshairSize = 1f;
    public const int DefaultCrosshairColorIndex = 0;
    public const bool DefaultHudVisible = true;
    public const float DefaultHudScale = 1f;

    // FOV slider'i (SettingsMenuUI) ile ayni aralik: 60 - 100.
    public const float MinBaseFov = 60f;
    public const float MaxBaseFov = 100f;

    private static bool initialized;

    public static int DisplayModeIndex { get; private set; } = DefaultDisplayModeIndex;
    public static int ResolutionWidth { get; private set; }
    public static int ResolutionHeight { get; private set; }
    public static bool VSyncEnabled { get; private set; } = DefaultVSync;
    public static int FpsLimitIndex { get; private set; } = DefaultFpsLimitIndex;
    public static int QualityLevelIndex { get; private set; }

    public static float MasterVolume { get; private set; } = DefaultMasterVolume;
    public static float SfxVolume { get; private set; } = DefaultSfxVolume;
    public static float MusicVolume { get; private set; } = DefaultMusicVolume;

    public static float MouseSensitivity { get; private set; } = DefaultMouseSensitivity;
    public static bool InvertY { get; private set; } = DefaultInvertY;
    public static float BaseFov { get; private set; } = DefaultBaseFov;
    public static bool DynamicFovEnabled { get; private set; } = DefaultDynamicFov;
    public static float Brightness { get; private set; } = DefaultBrightness;
    public static int SprintModeIndex { get; private set; } = DefaultSprintModeIndex;
    public static bool HeadBobEnabled { get; private set; } = DefaultHeadBob;
    public static int CrosshairShapeIndex { get; private set; } = DefaultCrosshairShapeIndex;
    public static float CrosshairSize { get; private set; } = DefaultCrosshairSize;
    public static int CrosshairColorIndex { get; private set; } = DefaultCrosshairColorIndex;
    public static bool HudVisible { get; private set; } = DefaultHudVisible;
    public static float HudScale { get; private set; } = DefaultHudScale;

    public static event Action OnAudioSettingsChanged;
    public static event Action OnControlsSettingsChanged;
    public static event Action OnHudSettingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        EnsureInitialized();
    }

    public static void EnsureInitialized()
    {
        if (initialized)
        {
            return;
        }

        initialized = true;

        // RenderSettings sahneye aittir; her sahne yuklenince sahnenin kendi degerine doner.
        // Bu yuzden parlakligi her sahne yuklemesinde yeniden uyguluyoruz.
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;

        LoadAndApplyAll();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyBrightness();
    }

    private static void ApplyBrightness()
    {
        RenderSettings.ambientIntensity = Brightness;
        Shader.SetGlobalFloat(BrightnessShaderId, Brightness);
    }

    public static void LoadAndApplyAll()
    {
        Resolution currentRes = Screen.currentResolution;
        DisplayModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(DisplayModeKey, DefaultDisplayModeIndex), 0, 2);
        ResolutionWidth = PlayerPrefs.GetInt(ResWidthKey, currentRes.width);
        ResolutionHeight = PlayerPrefs.GetInt(ResHeightKey, currentRes.height);
        VSyncEnabled = PlayerPrefs.GetInt(VSyncKey, DefaultVSync ? 1 : 0) == 1;
        FpsLimitIndex = Mathf.Clamp(PlayerPrefs.GetInt(FpsLimitKey, DefaultFpsLimitIndex), 0, 3);

        int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
        QualityLevelIndex = Mathf.Clamp(PlayerPrefs.GetInt(QualityLevelKey, QualitySettings.GetQualityLevel()), 0, maxQuality);

        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume));
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume));

        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(MouseSensitivityKey, DefaultMouseSensitivity), 0.02f, 1.0f);
        InvertY = PlayerPrefs.GetInt(InvertYKey, DefaultInvertY ? 1 : 0) == 1;

        BaseFov = Mathf.Clamp(PlayerPrefs.GetFloat(BaseFovKey, DefaultBaseFov), MinBaseFov, MaxBaseFov);
        DynamicFovEnabled = PlayerPrefs.GetInt(DynamicFovKey, DefaultDynamicFov ? 1 : 0) == 1;
        Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey, DefaultBrightness), 0.5f, 1.5f);
        SprintModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(SprintModeKey, DefaultSprintModeIndex), 0, 1);
        HeadBobEnabled = PlayerPrefs.GetInt(HeadBobKey, DefaultHeadBob ? 1 : 0) == 1;
        CrosshairShapeIndex = Mathf.Clamp(PlayerPrefs.GetInt(CrosshairShapeKey, DefaultCrosshairShapeIndex), 0, 2);
        CrosshairSize = Mathf.Clamp(PlayerPrefs.GetFloat(CrosshairSizeKey, DefaultCrosshairSize), 0.5f, 2.5f);
        CrosshairColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(CrosshairColorKey, DefaultCrosshairColorIndex), 0, 4);
        HudVisible = PlayerPrefs.GetInt(HudVisibleKey, DefaultHudVisible ? 1 : 0) == 1;
        HudScale = Mathf.Clamp(PlayerPrefs.GetFloat(HudScaleKey, DefaultHudScale), 0.7f, 1.5f);

        ApplyAll();
    }

    public static void ApplyDisplay(int displayModeIndex, int width, int height, bool vSync, int fpsLimitIndex, int qualityLevel)
    {
        DisplayModeIndex = Mathf.Clamp(displayModeIndex, 0, 2);
        ResolutionWidth = Mathf.Max(640, width);
        ResolutionHeight = Mathf.Max(480, height);
        VSyncEnabled = vSync;
        FpsLimitIndex = Mathf.Clamp(fpsLimitIndex, 0, 3);

        int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
        QualityLevelIndex = Mathf.Clamp(qualityLevel, 0, maxQuality);

        ApplyDisplayInternal();
    }

    public static void ApplyAudio(float master, float sfx, float music)
    {
        MasterVolume = Mathf.Clamp01(master);
        SfxVolume = Mathf.Clamp01(sfx);
        MusicVolume = Mathf.Clamp01(music);

        ApplyAudioInternal();
    }

    public static void ApplyControls(float sensitivity, bool invertY, int sprintModeIndex, bool headBob)
    {
        MouseSensitivity = Mathf.Clamp(sensitivity, 0.02f, 1.0f);
        InvertY = invertY;
        SprintModeIndex = Mathf.Clamp(sprintModeIndex, 0, 1);
        HeadBobEnabled = headBob;

        OnControlsSettingsChanged?.Invoke();
    }

    public static void ApplyGameplayVisuals(float baseFov, bool dynamicFov, float brightness)
    {
        BaseFov = Mathf.Clamp(baseFov, MinBaseFov, MaxBaseFov);
        DynamicFovEnabled = dynamicFov;
        Brightness = Mathf.Clamp(brightness, 0.5f, 1.5f);

        ApplyBrightness();
        OnControlsSettingsChanged?.Invoke();
    }

    public static void ApplyHud(int crosshairShapeIndex, float crosshairSize, int crosshairColorIndex, bool hudVisible, float hudScale)
    {
        CrosshairShapeIndex = Mathf.Clamp(crosshairShapeIndex, 0, 2);
        CrosshairSize = Mathf.Clamp(crosshairSize, 0.5f, 2.5f);
        CrosshairColorIndex = Mathf.Clamp(crosshairColorIndex, 0, 4);
        HudVisible = hudVisible;
        HudScale = Mathf.Clamp(hudScale, 0.7f, 1.5f);

        OnHudSettingsChanged?.Invoke();
    }

    public static Color GetCrosshairColor(int index)
    {
        return index switch
        {
            1 => new Color(0.22f, 0.74f, 0.97f, 1f),
            2 => new Color(0.29f, 0.87f, 0.50f, 1f),
            3 => new Color(0.98f, 0.44f, 0.52f, 1f),
            4 => new Color(0.98f, 0.80f, 0.08f, 1f),
            _ => Color.white
        };
    }

    public static void SaveAll()
    {
        PlayerPrefs.SetInt(DisplayModeKey, DisplayModeIndex);
        PlayerPrefs.SetInt(ResWidthKey, ResolutionWidth);
        PlayerPrefs.SetInt(ResHeightKey, ResolutionHeight);
        PlayerPrefs.SetInt(VSyncKey, VSyncEnabled ? 1 : 0);
        PlayerPrefs.SetInt(FpsLimitKey, FpsLimitIndex);
        PlayerPrefs.SetInt(QualityLevelKey, QualityLevelIndex);

        PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
        PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);

        PlayerPrefs.SetFloat(MouseSensitivityKey, MouseSensitivity);
        PlayerPrefs.SetInt(InvertYKey, InvertY ? 1 : 0);
        PlayerPrefs.SetFloat(BaseFovKey, BaseFov);
        PlayerPrefs.SetInt(DynamicFovKey, DynamicFovEnabled ? 1 : 0);
        PlayerPrefs.SetFloat(BrightnessKey, Brightness);
        PlayerPrefs.SetInt(SprintModeKey, SprintModeIndex);
        PlayerPrefs.SetInt(HeadBobKey, HeadBobEnabled ? 1 : 0);
        PlayerPrefs.SetInt(CrosshairShapeKey, CrosshairShapeIndex);
        PlayerPrefs.SetFloat(CrosshairSizeKey, CrosshairSize);
        PlayerPrefs.SetInt(CrosshairColorKey, CrosshairColorIndex);
        PlayerPrefs.SetInt(HudVisibleKey, HudVisible ? 1 : 0);
        PlayerPrefs.SetFloat(HudScaleKey, HudScale);

        PlayerPrefs.Save();
    }

    public static void ResetToDefaults()
    {
        Resolution currentRes = Screen.currentResolution;
        DisplayModeIndex = DefaultDisplayModeIndex;
        ResolutionWidth = currentRes.width;
        ResolutionHeight = currentRes.height;
        VSyncEnabled = DefaultVSync;
        FpsLimitIndex = DefaultFpsLimitIndex;
        QualityLevelIndex = Mathf.Clamp(QualitySettings.names.Length - 1, 0, Mathf.Max(0, QualitySettings.names.Length - 1));

        MasterVolume = DefaultMasterVolume;
        SfxVolume = DefaultSfxVolume;
        MusicVolume = DefaultMusicVolume;

        MouseSensitivity = DefaultMouseSensitivity;
        InvertY = DefaultInvertY;
        BaseFov = DefaultBaseFov;
        DynamicFovEnabled = DefaultDynamicFov;
        Brightness = DefaultBrightness;
        SprintModeIndex = DefaultSprintModeIndex;
        HeadBobEnabled = DefaultHeadBob;
        CrosshairShapeIndex = DefaultCrosshairShapeIndex;
        CrosshairSize = DefaultCrosshairSize;
        CrosshairColorIndex = DefaultCrosshairColorIndex;
        HudVisible = DefaultHudVisible;
        HudScale = DefaultHudScale;

        LocalizationManager.SetLanguage(Language.Turkish);

        ApplyAll();
        SaveAll();
    }

    private static void ApplyAll()
    {
        ApplyDisplayInternal();
        ApplyAudioInternal();
        ApplyBrightness();
        OnControlsSettingsChanged?.Invoke();
        OnHudSettingsChanged?.Invoke();
    }

    private static void ApplyDisplayInternal()
    {
        FullScreenMode mode = DisplayModeIndex switch
        {
            1 => FullScreenMode.ExclusiveFullScreen,
            2 => FullScreenMode.Windowed,
            _ => FullScreenMode.FullScreenWindow
        };

        Screen.SetResolution(ResolutionWidth, ResolutionHeight, mode);
        QualitySettings.SetQualityLevel(QualityLevelIndex, true);
        QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;

        Application.targetFrameRate = FpsLimitIndex switch
        {
            0 => 30,
            1 => 60,
            2 => 120,
            _ => -1
        };
    }

    private static void ApplyAudioInternal()
    {
        AudioListener.volume = MasterVolume;
        OnAudioSettingsChanged?.Invoke();
    }
}