using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenuUI : MonoBehaviour
{
    [Header("Root Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private TextMeshProUGUI titleText;

    [Header("Tab Buttons")]
    [SerializeField] private Button graphicsTabButton;
    [SerializeField] private TextMeshProUGUI graphicsTabLabel;
    [SerializeField] private Button audioTabButton;
    [SerializeField] private TextMeshProUGUI audioTabLabel;
    [SerializeField] private Button controlsTabButton;
    [SerializeField] private TextMeshProUGUI controlsTabLabel;
    [SerializeField] private Button generalTabButton;
    [SerializeField] private TextMeshProUGUI generalTabLabel;

    [Header("Tab Panels")]
    [SerializeField] private GameObject graphicsTabPanel;
    [SerializeField] private GameObject audioTabPanel;
    [SerializeField] private GameObject controlsTabPanel;
    [SerializeField] private GameObject generalTabPanel;

    [Header("Graphics / Display")]
    [SerializeField] private TextMeshProUGUI displayModeLabel;
    [SerializeField] private TMP_Dropdown displayModeDropdown;
    [SerializeField] private TextMeshProUGUI resolutionLabel;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TextMeshProUGUI vSyncLabel;
    [SerializeField] private Toggle vSyncToggle;
    [SerializeField] private TextMeshProUGUI fpsLimitLabel;
    [SerializeField] private TMP_Dropdown fpsLimitDropdown;
    [SerializeField] private TextMeshProUGUI qualityLabel;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private TextMeshProUGUI baseFovLabel;
    [SerializeField] private Slider baseFovSlider;
    [SerializeField] private TextMeshProUGUI baseFovValueText;
    [SerializeField] private TextMeshProUGUI dynamicFovLabel;
    [SerializeField] private Toggle dynamicFovToggle;
    [SerializeField] private TextMeshProUGUI brightnessLabel;
    [SerializeField] private Slider brightnessSlider;
    [SerializeField] private TextMeshProUGUI brightnessValueText;

    [Header("Audio")]
    [SerializeField] private TextMeshProUGUI masterVolumeLabel;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TextMeshProUGUI masterVolumeValueText;
    [SerializeField] private TextMeshProUGUI sfxVolumeLabel;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TextMeshProUGUI sfxVolumeValueText;
    [SerializeField] private TextMeshProUGUI musicVolumeLabel;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TextMeshProUGUI musicVolumeValueText;

    [Header("Controls / Camera")]
    [SerializeField] private TextMeshProUGUI mouseSensitivityLabel;
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private TextMeshProUGUI mouseSensitivityValueText;
    [SerializeField] private TextMeshProUGUI invertYLabel;
    [SerializeField] private Toggle invertYToggle;
    [SerializeField] private TextMeshProUGUI sprintModeLabel;
    [SerializeField] private TMP_Dropdown sprintModeDropdown;
    [SerializeField] private TextMeshProUGUI headBobLabel;
    [SerializeField] private Toggle headBobToggle;

    [Header("General")]
    [SerializeField] private TextMeshProUGUI languageLabel;
    [SerializeField] private TMP_Dropdown languageDropdown;
    [SerializeField] private TextMeshProUGUI crosshairShapeLabel;
    [SerializeField] private TMP_Dropdown crosshairShapeDropdown;
    [SerializeField] private TextMeshProUGUI crosshairSizeLabel;
    [SerializeField] private Slider crosshairSizeSlider;
    [SerializeField] private TextMeshProUGUI crosshairSizeValueText;
    [SerializeField] private TextMeshProUGUI crosshairColorLabel;
    [SerializeField] private TMP_Dropdown crosshairColorDropdown;
    [SerializeField] private TextMeshProUGUI hudVisibleLabel;
    [SerializeField] private Toggle hudVisibleToggle;
    [SerializeField] private TextMeshProUGUI hudScaleLabel;
    [SerializeField] private Slider hudScaleSlider;
    [SerializeField] private TextMeshProUGUI hudScaleValueText;

    [Header("Bottom Actions")]
    [SerializeField] private Button applyButton;
    [SerializeField] private TextMeshProUGUI applyButtonLabel;
    [SerializeField] private Button resetDefaultsButton;
    [SerializeField] private TextMeshProUGUI resetDefaultsButtonLabel;
    [SerializeField] private Button closeButton;
    [SerializeField] private TextMeshProUGUI closeButtonLabel;

    public event Action OnClosed;

    private readonly List<Resolution> availableResolutions = new List<Resolution>();
    private bool isPopulating;

    private void Awake()
    {
        SettingsManager.EnsureInitialized();
        BindEvents();
        PopulateStaticOptions();
        RefreshLocalizedTexts();
        ShowTab(0);

        if (settingsPanel != null && settingsPanel != gameObject)
        {
            settingsPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        RefreshLocalizedTexts();
        SyncUIFromSettings();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    public void Open()
    {
        SettingsManager.EnsureInitialized();
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }
        else
        {
            gameObject.SetActive(true);
        }

        ShowTab(0);
        SyncUIFromSettings();
        RefreshLocalizedTexts();
    }

    public void Close()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }

        OnClosed?.Invoke();
    }

    public bool IsOpen
    {
        get
        {
            if (settingsPanel != null)
            {
                return settingsPanel.activeSelf;
            }
            return gameObject.activeSelf;
        }
    }

    private void BindEvents()
    {
        if (graphicsTabButton != null) { graphicsTabButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ShowTab(0); }); UiButtonHoverSfx.Attach(graphicsTabButton); }
        if (audioTabButton != null) { audioTabButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ShowTab(1); }); UiButtonHoverSfx.Attach(audioTabButton); }
        if (controlsTabButton != null) { controlsTabButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ShowTab(2); }); UiButtonHoverSfx.Attach(controlsTabButton); }
        if (generalTabButton != null) { generalTabButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ShowTab(3); }); UiButtonHoverSfx.Attach(generalTabButton); }

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.AddListener(val =>
            {
                if (masterVolumeValueText != null) masterVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                if (!isPopulating) { ApplyLiveAudio(); PlaySliderTick(); }
            });
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.AddListener(val =>
            {
                if (sfxVolumeValueText != null) sfxVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                if (!isPopulating) { ApplyLiveAudio(); PlaySliderTick(); }
            });
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.onValueChanged.AddListener(val =>
            {
                if (musicVolumeValueText != null) musicVolumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                if (!isPopulating) { ApplyLiveAudio(); PlaySliderTick(); }
            });
        }

        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.minValue = 0.02f;
            mouseSensitivitySlider.maxValue = 1.0f;
            mouseSensitivitySlider.onValueChanged.AddListener(val =>
            {
                if (mouseSensitivityValueText != null) mouseSensitivityValueText.text = val.ToString("0.00");
                if (!isPopulating) PlaySliderTick();
            });
        }

        if (baseFovSlider != null)
        {
            baseFovSlider.minValue = SettingsManager.MinBaseFov;
            baseFovSlider.maxValue = SettingsManager.MaxBaseFov;
            baseFovSlider.wholeNumbers = true;
            baseFovSlider.onValueChanged.AddListener(val =>
            {
                if (baseFovValueText != null) baseFovValueText.text = $"{Mathf.RoundToInt(val)}°";
                if (!isPopulating) { ApplyLiveGameplayVisuals(); PlaySliderTick(); }
            });
        }

        if (brightnessSlider != null)
        {
            brightnessSlider.minValue = 0.5f;
            brightnessSlider.maxValue = 1.5f;
            brightnessSlider.onValueChanged.AddListener(val =>
            {
                if (brightnessValueText != null) brightnessValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                if (!isPopulating) { ApplyLiveGameplayVisuals(); PlaySliderTick(); }
            });
        }

        if (crosshairSizeSlider != null)
        {
            crosshairSizeSlider.minValue = 0.5f;
            crosshairSizeSlider.maxValue = 2.5f;
            crosshairSizeSlider.onValueChanged.AddListener(val =>
            {
                if (crosshairSizeValueText != null) crosshairSizeValueText.text = $"{val:0.0}x";
                if (!isPopulating) { ApplyLiveHud(); PlaySliderTick(); }
            });
        }

        if (hudScaleSlider != null)
        {
            hudScaleSlider.minValue = 0.7f;
            hudScaleSlider.maxValue = 1.5f;
            hudScaleSlider.onValueChanged.AddListener(val =>
            {
                if (hudScaleValueText != null) hudScaleValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                if (!isPopulating) { ApplyLiveHud(); PlaySliderTick(); }
            });
        }

        if (languageDropdown != null)
        {
            languageDropdown.onValueChanged.AddListener(index =>
            {
                if (isPopulating) return;
                LocalizationManager.SetLanguage(index == 1 ? Language.English : Language.Turkish);
            });
        }

        if (applyButton != null) { applyButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ApplyAndSave(); }); UiButtonHoverSfx.Attach(applyButton); }
        if (resetDefaultsButton != null) { resetDefaultsButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ResetToDefaults(); }); UiButtonHoverSfx.Attach(resetDefaultsButton); }
        if (closeButton != null) { closeButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); Close(); }); UiButtonHoverSfx.Attach(closeButton); }
    }

    private float nextSliderTickTime;

    private void PlaySliderTick()
    {
        if (Time.unscaledTime < nextSliderTickTime)
        {
            return;
        }

        nextSliderTickTime = Time.unscaledTime + 0.06f;
        AudioManager.Play(SfxId.UiSliderTick);
    }

    private void ShowTab(int index)
    {
        if (graphicsTabPanel != null) graphicsTabPanel.SetActive(index == 0);
        if (audioTabPanel != null) audioTabPanel.SetActive(index == 1);
        if (controlsTabPanel != null) controlsTabPanel.SetActive(index == 2);
        if (generalTabPanel != null) generalTabPanel.SetActive(index == 3);
    }

    private void PopulateStaticOptions()
    {
        isPopulating = true;

        availableResolutions.Clear();
        Resolution[] allRes = Screen.resolutions;
        HashSet<string> seen = new HashSet<string>();
        List<string> resOptions = new List<string>();

        for (int i = 0; i < allRes.Length; i++)
        {
            string key = $"{allRes[i].width}x{allRes[i].height}";
            if (seen.Add(key))
            {
                availableResolutions.Add(allRes[i]);
                resOptions.Add($"{allRes[i].width} x {allRes[i].height}");
            }
        }

        if (availableResolutions.Count == 0)
        {
            Resolution fallback = Screen.currentResolution;
            availableResolutions.Add(fallback);
            resOptions.Add($"{fallback.width} x {fallback.height}");
        }

        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(resOptions);
        }

        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
        }

        isPopulating = false;
    }

    private void SyncUIFromSettings()
    {
        isPopulating = true;

        if (displayModeDropdown != null)
        {
            displayModeDropdown.SetValueWithoutNotify(SettingsManager.DisplayModeIndex);
        }

        if (resolutionDropdown != null && availableResolutions.Count > 0)
        {
            int matchIndex = availableResolutions.Count - 1;
            for (int i = 0; i < availableResolutions.Count; i++)
            {
                if (availableResolutions[i].width == SettingsManager.ResolutionWidth &&
                    availableResolutions[i].height == SettingsManager.ResolutionHeight)
                {
                    matchIndex = i;
                    break;
                }
            }
            resolutionDropdown.SetValueWithoutNotify(matchIndex);
        }

        if (vSyncToggle != null) vSyncToggle.SetIsOnWithoutNotify(SettingsManager.VSyncEnabled);
        if (fpsLimitDropdown != null) fpsLimitDropdown.SetValueWithoutNotify(SettingsManager.FpsLimitIndex);
        if (qualityDropdown != null) qualityDropdown.SetValueWithoutNotify(SettingsManager.QualityLevelIndex);

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(SettingsManager.MasterVolume);
            if (masterVolumeValueText != null) masterVolumeValueText.text = $"{Mathf.RoundToInt(SettingsManager.MasterVolume * 100f)}%";
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.SetValueWithoutNotify(SettingsManager.SfxVolume);
            if (sfxVolumeValueText != null) sfxVolumeValueText.text = $"{Mathf.RoundToInt(SettingsManager.SfxVolume * 100f)}%";
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.SetValueWithoutNotify(SettingsManager.MusicVolume);
            if (musicVolumeValueText != null) musicVolumeValueText.text = $"{Mathf.RoundToInt(SettingsManager.MusicVolume * 100f)}%";
        }

        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.SetValueWithoutNotify(SettingsManager.MouseSensitivity);
            if (mouseSensitivityValueText != null) mouseSensitivityValueText.text = SettingsManager.MouseSensitivity.ToString("0.00");
        }

        if (invertYToggle != null) invertYToggle.SetIsOnWithoutNotify(SettingsManager.InvertY);

        if (languageDropdown != null)
        {
            languageDropdown.SetValueWithoutNotify(LocalizationManager.CurrentLanguage == Language.English ? 1 : 0);
        }

        if (baseFovSlider != null)
        {
            baseFovSlider.SetValueWithoutNotify(SettingsManager.BaseFov);
            if (baseFovValueText != null) baseFovValueText.text = $"{Mathf.RoundToInt(SettingsManager.BaseFov)}°";
        }
        if (dynamicFovToggle != null) dynamicFovToggle.SetIsOnWithoutNotify(SettingsManager.DynamicFovEnabled);
        if (brightnessSlider != null)
        {
            brightnessSlider.SetValueWithoutNotify(SettingsManager.Brightness);
            if (brightnessValueText != null) brightnessValueText.text = $"{Mathf.RoundToInt(SettingsManager.Brightness * 100f)}%";
        }

        if (sprintModeDropdown != null) sprintModeDropdown.SetValueWithoutNotify(SettingsManager.SprintModeIndex);
        if (headBobToggle != null) headBobToggle.SetIsOnWithoutNotify(SettingsManager.HeadBobEnabled);

        if (crosshairShapeDropdown != null) crosshairShapeDropdown.SetValueWithoutNotify(SettingsManager.CrosshairShapeIndex);
        if (crosshairSizeSlider != null)
        {
            crosshairSizeSlider.SetValueWithoutNotify(SettingsManager.CrosshairSize);
            if (crosshairSizeValueText != null) crosshairSizeValueText.text = $"{SettingsManager.CrosshairSize:0.0}x";
        }
        if (crosshairColorDropdown != null) crosshairColorDropdown.SetValueWithoutNotify(SettingsManager.CrosshairColorIndex);
        if (hudVisibleToggle != null) hudVisibleToggle.SetIsOnWithoutNotify(SettingsManager.HudVisible);
        if (hudScaleSlider != null)
        {
            hudScaleSlider.SetValueWithoutNotify(SettingsManager.HudScale);
            if (hudScaleValueText != null) hudScaleValueText.text = $"{Mathf.RoundToInt(SettingsManager.HudScale * 100f)}%";
        }

        isPopulating = false;
    }

    private void ApplyLiveAudio()
    {
        float master = masterVolumeSlider != null ? masterVolumeSlider.value : SettingsManager.MasterVolume;
        float sfx = sfxVolumeSlider != null ? sfxVolumeSlider.value : SettingsManager.SfxVolume;
        float music = musicVolumeSlider != null ? musicVolumeSlider.value : SettingsManager.MusicVolume;
        SettingsManager.ApplyAudio(master, sfx, music);
    }

    public void ApplyAndSave()
    {
        int displayMode = displayModeDropdown != null ? displayModeDropdown.value : SettingsManager.DisplayModeIndex;

        int resWidth = SettingsManager.ResolutionWidth;
        int resHeight = SettingsManager.ResolutionHeight;
        if (resolutionDropdown != null && resolutionDropdown.value >= 0 && resolutionDropdown.value < availableResolutions.Count)
        {
            resWidth = availableResolutions[resolutionDropdown.value].width;
            resHeight = availableResolutions[resolutionDropdown.value].height;
        }

        bool vSync = vSyncToggle != null ? vSyncToggle.isOn : SettingsManager.VSyncEnabled;
        int fpsIndex = fpsLimitDropdown != null ? fpsLimitDropdown.value : SettingsManager.FpsLimitIndex;
        int qualityIndex = qualityDropdown != null ? qualityDropdown.value : SettingsManager.QualityLevelIndex;

        SettingsManager.ApplyDisplay(displayMode, resWidth, resHeight, vSync, fpsIndex, qualityIndex);
        ApplyLiveAudio();

        float sensitivity = mouseSensitivitySlider != null ? mouseSensitivitySlider.value : SettingsManager.MouseSensitivity;
        bool invertY = invertYToggle != null ? invertYToggle.isOn : SettingsManager.InvertY;
        int sprintMode = sprintModeDropdown != null ? sprintModeDropdown.value : SettingsManager.SprintModeIndex;
        bool headBob = headBobToggle != null ? headBobToggle.isOn : SettingsManager.HeadBobEnabled;
        SettingsManager.ApplyControls(sensitivity, invertY, sprintMode, headBob);

        ApplyLiveGameplayVisuals();
        ApplyLiveHud();

        SettingsManager.SaveAll();
    }

    private void ApplyLiveGameplayVisuals()
    {
        float baseFov = baseFovSlider != null ? baseFovSlider.value : SettingsManager.BaseFov;
        bool dynamicFov = dynamicFovToggle != null ? dynamicFovToggle.isOn : SettingsManager.DynamicFovEnabled;
        float brightness = brightnessSlider != null ? brightnessSlider.value : SettingsManager.Brightness;
        SettingsManager.ApplyGameplayVisuals(baseFov, dynamicFov, brightness);
    }

    private void ApplyLiveHud()
    {
        int shape = crosshairShapeDropdown != null ? crosshairShapeDropdown.value : SettingsManager.CrosshairShapeIndex;
        float size = crosshairSizeSlider != null ? crosshairSizeSlider.value : SettingsManager.CrosshairSize;
        int color = crosshairColorDropdown != null ? crosshairColorDropdown.value : SettingsManager.CrosshairColorIndex;
        bool hudVisible = hudVisibleToggle != null ? hudVisibleToggle.isOn : SettingsManager.HudVisible;
        float hudScale = hudScaleSlider != null ? hudScaleSlider.value : SettingsManager.HudScale;
        SettingsManager.ApplyHud(shape, size, color, hudVisible, hudScale);
    }

    public void ResetToDefaults()
    {
        SettingsManager.ResetToDefaults();
        SyncUIFromSettings();
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshLocalizedTexts();
    }

    public void RefreshLocalizedTexts()
    {
        if (titleText != null) titleText.text = LocalizationManager.Get("settings_title");

        if (graphicsTabLabel != null) graphicsTabLabel.text = LocalizationManager.Get("settings_tab_graphics");
        if (audioTabLabel != null) audioTabLabel.text = LocalizationManager.Get("settings_tab_audio");
        if (controlsTabLabel != null) controlsTabLabel.text = LocalizationManager.Get("settings_tab_controls");
        if (generalTabLabel != null) generalTabLabel.text = LocalizationManager.Get("settings_tab_general");

        if (displayModeLabel != null) displayModeLabel.text = LocalizationManager.Get("settings_display_mode");
        if (resolutionLabel != null) resolutionLabel.text = LocalizationManager.Get("settings_resolution");
        if (vSyncLabel != null) vSyncLabel.text = LocalizationManager.Get("settings_vsync");
        if (fpsLimitLabel != null) fpsLimitLabel.text = LocalizationManager.Get("settings_fps_limit");
        if (qualityLabel != null) qualityLabel.text = LocalizationManager.Get("settings_quality");

        if (masterVolumeLabel != null) masterVolumeLabel.text = LocalizationManager.Get("settings_master_vol");
        if (sfxVolumeLabel != null) sfxVolumeLabel.text = LocalizationManager.Get("settings_sfx_vol");
        if (musicVolumeLabel != null) musicVolumeLabel.text = LocalizationManager.Get("settings_music_vol");

        if (mouseSensitivityLabel != null) mouseSensitivityLabel.text = LocalizationManager.Get("settings_mouse_sens");
        if (invertYLabel != null) invertYLabel.text = LocalizationManager.Get("settings_invert_y");
        if (languageLabel != null) languageLabel.text = LocalizationManager.Get("settings_language");

        if (applyButtonLabel != null) applyButtonLabel.text = LocalizationManager.Get("settings_apply");
        if (resetDefaultsButtonLabel != null) resetDefaultsButtonLabel.text = LocalizationManager.Get("settings_reset");
        if (closeButtonLabel != null) closeButtonLabel.text = LocalizationManager.Get("settings_close");

        if (baseFovLabel != null) baseFovLabel.text = LocalizationManager.Get("settings_base_fov");
        if (dynamicFovLabel != null) dynamicFovLabel.text = LocalizationManager.Get("settings_dynamic_fov");
        if (brightnessLabel != null) brightnessLabel.text = LocalizationManager.Get("settings_brightness");
        if (sprintModeLabel != null) sprintModeLabel.text = LocalizationManager.Get("settings_sprint_mode");
        if (headBobLabel != null) headBobLabel.text = LocalizationManager.Get("settings_head_bob");
        if (crosshairShapeLabel != null) crosshairShapeLabel.text = LocalizationManager.Get("settings_crosshair_shape");
        if (crosshairSizeLabel != null) crosshairSizeLabel.text = LocalizationManager.Get("settings_crosshair_size");
        if (crosshairColorLabel != null) crosshairColorLabel.text = LocalizationManager.Get("settings_crosshair_color");
        if (hudVisibleLabel != null) hudVisibleLabel.text = LocalizationManager.Get("settings_hud_visible");
        if (hudScaleLabel != null) hudScaleLabel.text = LocalizationManager.Get("settings_hud_scale");

        isPopulating = true;

        if (displayModeDropdown != null)
        {
            int current = displayModeDropdown.value;
            displayModeDropdown.ClearOptions();
            displayModeDropdown.AddOptions(new List<string>
            {
                LocalizationManager.Get("settings_mode_borderless"),
                LocalizationManager.Get("settings_mode_fullscreen"),
                LocalizationManager.Get("settings_mode_windowed")
            });
            displayModeDropdown.SetValueWithoutNotify(current);
        }

        if (fpsLimitDropdown != null)
        {
            int current = fpsLimitDropdown.value;
            fpsLimitDropdown.ClearOptions();
            fpsLimitDropdown.AddOptions(new List<string>
            {
                "30 FPS",
                "60 FPS",
                "120 FPS",
                LocalizationManager.Get("settings_fps_unlimited")
            });
            fpsLimitDropdown.SetValueWithoutNotify(current);
        }

        if (languageDropdown != null)
        {
            int current = LocalizationManager.CurrentLanguage == Language.English ? 1 : 0;
            languageDropdown.ClearOptions();
            languageDropdown.AddOptions(new List<string>
            {
                LocalizationManager.Get("lang_name_tr"),
                LocalizationManager.Get("lang_name_en")
            });
            languageDropdown.SetValueWithoutNotify(current);
        }

        if (sprintModeDropdown != null)
        {
            int current = sprintModeDropdown.value;
            sprintModeDropdown.ClearOptions();
            sprintModeDropdown.AddOptions(new List<string>
            {
                LocalizationManager.Get("settings_sprint_hold"),
                LocalizationManager.Get("settings_sprint_toggle")
            });
            sprintModeDropdown.SetValueWithoutNotify(current);
        }

        if (crosshairShapeDropdown != null)
        {
            int current = crosshairShapeDropdown.value;
            crosshairShapeDropdown.ClearOptions();
            crosshairShapeDropdown.AddOptions(new List<string>
            {
                LocalizationManager.Get("settings_crosshair_dot"),
                LocalizationManager.Get("settings_crosshair_cross"),
                LocalizationManager.Get("settings_crosshair_circle")
            });
            crosshairShapeDropdown.SetValueWithoutNotify(current);
        }

        if (crosshairColorDropdown != null)
        {
            int current = crosshairColorDropdown.value;
            crosshairColorDropdown.ClearOptions();
            crosshairColorDropdown.AddOptions(new List<string>
            {
                LocalizationManager.Get("settings_color_white"),
                LocalizationManager.Get("settings_color_cyan"),
                LocalizationManager.Get("settings_color_green"),
                LocalizationManager.Get("settings_color_red"),
                LocalizationManager.Get("settings_color_yellow")
            });
            crosshairColorDropdown.SetValueWithoutNotify(current);
        }

        isPopulating = false;
    }
}
