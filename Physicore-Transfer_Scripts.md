# Physicore-Transfer — Tüm Proje Scriptleri (`Physicore-Transfer_Scripts.md`)

- **Son Güncelleme Tarihi:** 15 Aralık 2026 (`2026-12-15`)
- **Kaynak Dizin:** `Assets/_Project/Scripts/`
- **Toplam Script Sayısı:** 40

## İçindekiler

- **Core** (7 dosya)
  - `Assets/_Project/Scripts/Core/AudioManager.cs`
  - `Assets/_Project/Scripts/Core/IActivatable.cs`
  - `Assets/_Project/Scripts/Core/IInteractable.cs`
  - `Assets/_Project/Scripts/Core/LocalizationManager.cs`
  - `Assets/_Project/Scripts/Core/SceneFlowManager.cs`
  - `Assets/_Project/Scripts/Core/SettingsManager.cs`
  - `Assets/_Project/Scripts/Core/TutorialZoneTrigger.cs`
- **Mechanics** (15 dosya)
  - `Assets/_Project/Scripts/Mechanics/CheckpointZone.cs`
  - `Assets/_Project/Scripts/Mechanics/GoalBeaconAnimator.cs`
  - `Assets/_Project/Scripts/Mechanics/GrabbableObject.cs`
  - `Assets/_Project/Scripts/Mechanics/InteractableOutline.cs`
  - `Assets/_Project/Scripts/Mechanics/LevelGoalZone.cs`
  - `Assets/_Project/Scripts/Mechanics/PitRespawnZone.cs`
  - `Assets/_Project/Scripts/Mechanics/PressurePlate.cs`
  - `Assets/_Project/Scripts/Mechanics/PropertyDefinition.cs`
  - `Assets/_Project/Scripts/Mechanics/PropertyGun.cs`
  - `Assets/_Project/Scripts/Mechanics/PropertyReceiver.cs`
  - `Assets/_Project/Scripts/Mechanics/RespawnableObject.cs`
  - `Assets/_Project/Scripts/Mechanics/ShatterConfig.cs`
  - `Assets/_Project/Scripts/Mechanics/ShatterEffect.cs`
  - `Assets/_Project/Scripts/Mechanics/SlidingDoor.cs`
  - `Assets/_Project/Scripts/Mechanics/WaterVolumeEffect.cs`
- **Player** (6 dosya)
  - `Assets/_Project/Scripts/Player/CameraHeadFollow.cs`
  - `Assets/_Project/Scripts/Player/CharacterWeaponAndHeadIK.cs`
  - `Assets/_Project/Scripts/Player/FirstPersonArmOnlyView.cs`
  - `Assets/_Project/Scripts/Player/FirstPersonController.cs`
  - `Assets/_Project/Scripts/Player/PlayerInteraction.cs`
  - `Assets/_Project/Scripts/Player/WeaponShoulderPivot.cs`
- **UI** (10 dosya)
  - `Assets/_Project/Scripts/UI/InteractionUI.cs`
  - `Assets/_Project/Scripts/UI/LevelCardView.cs`
  - `Assets/_Project/Scripts/UI/LevelFlowController.cs`
  - `Assets/_Project/Scripts/UI/MainMenuCameraOrbit.cs`
  - `Assets/_Project/Scripts/UI/MainMenuController.cs`
  - `Assets/_Project/Scripts/UI/RuntimeUIBuilder.cs`
  - `Assets/_Project/Scripts/UI/ScreenFader.cs`
  - `Assets/_Project/Scripts/UI/SettingsMenuUI.cs`
  - `Assets/_Project/Scripts/UI/TutorialPanelController.cs`
  - `Assets/_Project/Scripts/UI/UiButtonHoverSfx.cs`
- **Editor** (2 dosya)
  - `Assets/_Project/Scripts/Editor/SfxEntryDrawer.cs`
  - `Assets/_Project/Scripts/Editor/TutorialStepDataDrawer.cs`

---

## Core

### `AudioManager.cs`

**Yol:** `Assets/_Project/Scripts/Core/AudioManager.cs`

```csharp
/*
 * AudioManager kullanimi:
 * 1. Sahnede yoksa oyun basinda otomatik olusur (veya MainMenu'ye bos bir GameObject'e ekleyebilirsiniz).
 * 2. Inspector'da Sfx Entries listesine SfxId secip bir veya birden fazla AudioClip atayin (coklu klipten rastgele secilir).
 * 3. Menu Music ve Gameplay Music alanlarina muzik kliplerini atayin; atanmayan sesler sessiz kalir.
 */
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum SfxId
{
    None,
    GunAbsorb,
    GunRelease,
    GunInvalid,
    PropertySwap,
    DoorOpen,
    DoorClose,
    PlateDown,
    PlateUp,
    ObjectBreak,
    ObjectGrab,
    ObjectThrow,
    PlayerJump,
    PlayerLand,
    Checkpoint,
    LevelComplete,
    UiClick,
    UiHover,
    Respawn,
    PlayerFootstep,
    JumpPadBounce,
    SpeedBoostTrigger,
    WaterSplashIn,
    WaterSplashOut,
    ObjectDrop,
    ObjectImpact,
    WaterSwimStroke,
    WaterUnderwaterLoop,
    WaterSolidify,
    SlipperySlideLoop,
    FragileCrack,
    ObjectCarryLoop,
    ObjectTetherBreak,
    GoalBeaconLoop,
    PauseOpen,
    PauseClose,
    TutorialPopup,
    NewRecord,
    ObjectRotateTick,
    RoomAmbienceLoop,
    UiSliderTick,
    UiLockedClick
}

public class AudioManager : MonoBehaviour
{
    [System.Serializable]
    public class SfxEntry
    {
        public SfxId id;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.5f, 2f)] public float pitchMin = 1f;
        [Range(0.5f, 2f)] public float pitchMax = 1f;
    }

    private const int PoolSize = 12;

    public static AudioManager Instance { get; private set; }

    [Header("SFX")]
    [SerializeField] private SfxEntry[] sfxEntries;

    [Header("Music")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip gameplayMusic;

    private readonly Dictionary<SfxId, SfxEntry> entryMap = new Dictionary<SfxId, SfxEntry>();
    private readonly Dictionary<SfxId, AudioSource> loopSources = new Dictionary<SfxId, AudioSource>();
    private readonly Dictionary<SfxId, float> loopVolumeScales = new Dictionary<SfxId, float>();
    private readonly AudioSource[] sfxPool = new AudioSource[PoolSize];
    private int poolIndex;
    private AudioSource musicSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Instance != null)
        {
            return;
        }

        AudioManager existing = FindAnyObjectByType<AudioManager>();
        if (existing != null)
        {
            return;
        }

        GameObject go = new GameObject("AudioManager");
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildEntryMap();
        InitializeAudioSources();
    }

    private void OnEnable()
    {
        SettingsManager.OnAudioSettingsChanged += HandleAudioSettingsChanged;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SettingsManager.OnAudioSettingsChanged -= HandleAudioSettingsChanged;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        HandleAudioSettingsChanged();
        UpdateMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void BuildEntryMap()
    {
        entryMap.Clear();
        if (sfxEntries == null)
        {
            return;
        }

        for (int i = 0; i < sfxEntries.Length; i++)
        {
            SfxEntry entry = sfxEntries[i];
            if (entry != null && entry.id != SfxId.None && !entryMap.ContainsKey(entry.id))
            {
                entryMap.Add(entry.id, entry);
            }
        }
    }

    private void InitializeAudioSources()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            GameObject child = new GameObject($"SfxSource_{i}");
            child.transform.SetParent(transform, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            sfxPool[i] = src;
        }

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
    }

    private void HandleAudioSettingsChanged()
    {
        if (musicSource != null)
        {
            musicSource.volume = SettingsManager.MusicVolume;
        }

        foreach (KeyValuePair<SfxId, AudioSource> kvp in loopSources)
        {
            AudioSource src = kvp.Value;
            if (src == null || !src.isPlaying)
            {
                continue;
            }

            float entryVol = entryMap.TryGetValue(kvp.Key, out SfxEntry entry) ? Mathf.Clamp01(entry.volume) : 1f;
            float scale = loopVolumeScales.TryGetValue(kvp.Key, out float s) ? s : 1f;
            src.volume = entryVol * scale * SettingsManager.SfxVolume;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopGameplayLoops();
        UpdateMusicForScene(scene.name);
    }

    private void StopGameplayLoops()
    {
        SetLoopInternal(SfxId.WaterUnderwaterLoop, false, 0f, 1f);
        SetLoopInternal(SfxId.SlipperySlideLoop, false, 0f, 1f);
        SetLoopInternal(SfxId.ObjectCarryLoop, false, 0f, 1f);
    }

    private void UpdateMusicForScene(string sceneName)
    {
        bool isMainMenu = sceneName == SceneFlowManager.MainMenuScene;
        SetLoopInternal(SfxId.RoomAmbienceLoop, !isMainMenu, 1f, 1f);

        if (musicSource == null)
        {
            return;
        }

        AudioClip targetClip = isMainMenu ? menuMusic : gameplayMusic;
        if (targetClip == null)
        {
            if (musicSource.isPlaying)
            {
                musicSource.Stop();
            }
            musicSource.clip = null;
            return;
        }

        if (musicSource.clip == targetClip && musicSource.isPlaying)
        {
            return;
        }

        musicSource.clip = targetClip;
        musicSource.volume = SettingsManager.MusicVolume;
        musicSource.Play();
    }

    public static void Play(SfxId id, float volumeScale = 1f)
    {
        if (Instance == null || id == SfxId.None)
        {
            return;
        }

        Instance.PlayInternal(id, Vector3.zero, is3D: false, volumeScale);
    }

    public static void PlayAt(SfxId id, Vector3 position, float volumeScale = 1f)
    {
        if (Instance == null || id == SfxId.None)
        {
            return;
        }

        Instance.PlayInternal(id, position, is3D: true, volumeScale);
    }

    public static void SetLoop(SfxId id, bool active, float volumeScale = 1f, float pitch = 1f)
    {
        if (Instance == null || id == SfxId.None)
        {
            return;
        }

        Instance.SetLoopInternal(id, active, volumeScale, pitch);
    }

    public static bool TryGetClip(SfxId id, out AudioClip clip, out float baseVolume)
    {
        clip = null;
        baseVolume = 1f;

        if (Instance == null || id == SfxId.None)
        {
            return false;
        }

        if (!Instance.entryMap.TryGetValue(id, out SfxEntry entry) || entry.clips == null || entry.clips.Length == 0)
        {
            return false;
        }

        clip = entry.clips[0];
        baseVolume = Mathf.Clamp01(entry.volume);
        return clip != null;
    }

    private void SetLoopInternal(SfxId id, bool active, float volumeScale, float pitch)
    {
        float clampedScale = Mathf.Clamp01(volumeScale);
        if (!active || clampedScale <= 0.001f)
        {
            if (loopSources.TryGetValue(id, out AudioSource existing) && existing != null && existing.isPlaying)
            {
                existing.Stop();
            }
            loopVolumeScales[id] = 0f;
            return;
        }

        if (!entryMap.TryGetValue(id, out SfxEntry entry) || entry.clips == null || entry.clips.Length == 0 || entry.clips[0] == null)
        {
            return;
        }

        if (!loopSources.TryGetValue(id, out AudioSource src) || src == null)
        {
            GameObject child = new GameObject($"LoopSource_{id}");
            child.transform.SetParent(transform, false);
            src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            loopSources[id] = src;
        }

        loopVolumeScales[id] = clampedScale;
        if (src.clip != entry.clips[0])
        {
            src.clip = entry.clips[0];
        }

        src.volume = Mathf.Clamp01(entry.volume) * clampedScale * SettingsManager.SfxVolume;
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        if (!src.isPlaying)
        {
            src.Play();
        }
    }

    private void PlayInternal(SfxId id, Vector3 position, bool is3D, float volumeScale)
    {
        if (!entryMap.TryGetValue(id, out SfxEntry entry) || entry.clips == null || entry.clips.Length == 0)
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        if (clip == null)
        {
            return;
        }

        AudioSource src = sfxPool[poolIndex];
        poolIndex = (poolIndex + 1) % PoolSize;

        src.Stop();
        src.clip = clip;
        src.volume = Mathf.Clamp01(entry.volume) * Mathf.Clamp01(volumeScale) * SettingsManager.SfxVolume;
        float minP = Mathf.Min(entry.pitchMin, entry.pitchMax);
        float maxP = Mathf.Max(entry.pitchMin, entry.pitchMax);
        src.pitch = Random.Range(minP, maxP);
        src.spatialBlend = is3D ? 1f : 0f;
        if (is3D)
        {
            src.minDistance = 3f;
            src.maxDistance = 30f;
            src.transform.position = position;
        }
        src.Play();
    }
}
```

### `IActivatable.cs`

**Yol:** `Assets/_Project/Scripts/Core/IActivatable.cs`

```csharp
public interface IActivatable
{
    void Activate();
    void Deactivate();
}
```

### `IInteractable.cs`

**Yol:** `Assets/_Project/Scripts/Core/IInteractable.cs`

```csharp
public interface IInteractable
{
    string InteractionPrompt { get; }
    bool IsLockedInteraction { get; }
    void Interact(PlayerInteraction interactor);
    void SecondaryInteract(PlayerInteraction interactor);
}
```

### `LocalizationManager.cs`

**Yol:** `Assets/_Project/Scripts/Core/LocalizationManager.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum Language
{
    Turkish = 0,
    English = 1
}

public class LocalizationManager : MonoBehaviour
{
    private const string LanguagePrefKey = "Physicore-Transfer_Language";
    private static readonly CultureInfo TurkishCulture = new CultureInfo("tr-TR");

    private static LocalizationManager instance;
    public static LocalizationManager Instance
    {
        get
        {
            if (instance == null)
            {
                EnsureInitialized();
            }
            return instance;
        }
    }

    public static Language CurrentLanguage { get; private set; } = Language.Turkish;
    public static event Action<Language> OnLanguageChanged;

    private static readonly Dictionary<string, (string tr, string en)> Table = new Dictionary<string, (string tr, string en)>
    {
        { "menu_subtitle", ("ÖZELLİK AKTARIM TEST SAHNELERİ", "PROPERTY TRANSFER TEST CHAMBERS") },
        { "menu_play_btn", ("OYUNA BAŞLA (BÖLÜM 1)", "START GAME (LEVEL 1)") },
        { "menu_select_label", ("TEST BÖLÜMÜ SEÇ", "SELECT TEST LEVEL") },
        { "menu_test_btn", ("TEST SAHNESİ", "TEST SCENE") },
        { "menu_quit_btn", ("ÇIKIŞ", "QUIT") },
        { "menu_controls", ("[WASD] Hareket  |  [Shift] Koş  |  [Space] Zıpla  |  [E] Tut/Bırak  |  [Sağ Tık] Çek/Değiş  |  [Sol Tık] Aktar/Fırlat  |  [R] Sıfırla  |  [ESC] Duraklat", "[WASD] Move  |  [Shift] Sprint  |  [Space] Jump  |  [E] Grab/Drop  |  [Right Click] Absorb/Swap  |  [Left Click] Release/Throw  |  [R] Restart  |  [ESC] Pause") },
        { "lang_button_fmt", ("DİL: {0}", "LANGUAGE: {0}") },
        { "lang_name_tr", ("TÜRKÇE", "TURKISH") },
        { "lang_name_en", ("İNGİLİZCE", "ENGLISH") },

        { "lvl1_label", ("BÖLÜM 1", "LEVEL 1") },
        { "lvl1_title", ("Zıplama ve Tutma", "Jump & Grab") },

        { "lvl2_label", ("BÖLÜM 2", "LEVEL 2") },
        { "lvl2_title", ("Buz ve Kayma", "Ice & Slide") },

        { "lvl3_label", ("BÖLÜM 3", "LEVEL 3") },
        { "lvl3_title", ("Dört Özellik", "Four Properties") },

        { "lvl4_label", ("BÖLÜM 4", "LEVEL 4") },
        { "lvl4_title", ("Su Hacmi ve Dalış", "Water Volume & Dive") },

        { "lvl5_label", ("BÖLÜM 5", "LEVEL 5") },
        { "lvl5_title", ("Geri Çekme ve Kaydırak", "Reclaim & Chute") },

        { "lvl6_label", ("BÖLÜM 6", "LEVEL 6") },
        { "lvl6_title", ("Dikey Test Kulesi", "Vertical Test Tower") },

        { "lvl7_label", ("BÖLÜM 7", "LEVEL 7") },
        { "lvl7_title", ("Merkezi Avlu", "Central Hub") },

        { "lvl8_label", ("BÖLÜM 8", "LEVEL 8") },
        { "lvl8_title", ("Sarmal Kompleks", "Spiral Complex") },

        { "hud_gun_empty", ("BOŞ", "EMPTY") },
        { "hud_gun_fmt", ("{0}", "{0}") },
        { "hud_controls_hint", ("[R] Yeniden Başlat   |   [ESC] Duraklat", "[R] Restart   |   [ESC] Pause") },
        { "pause_title", ("DURAKLATILDI", "PAUSED") },
        { "pause_resume", ("DEVAM ET", "RESUME") },
        { "pause_restart", ("BÖLÜMÜ YENİDEN BAŞLAT", "RESTART LEVEL") },
        { "pause_menu", ("ANA MENÜ", "MAIN MENU") },
        { "complete_header_fmt", ("BÖLÜM {0} TAMAMLANDI!", "LEVEL {0} COMPLETED!") },
        { "complete_all_header", ("TÜM TEST BÖLÜMLERİ TAMAMLANDI!", "ALL TEST LEVELS COMPLETED!") },
        { "complete_time_fmt", ("Süre: {0:00}:{1:00}", "Time: {0:00}:{1:00}") },
        { "complete_next", ("SONRAKİ BÖLÜM", "NEXT LEVEL") },
        { "complete_from_start", ("1. BÖLÜMDEN BAŞLA", "PLAY FROM LEVEL 1") },
        { "complete_replay", ("BÖLÜMÜ TEKRAR OYNA", "REPLAY LEVEL") },
        { "complete_best_fmt", ("En iyi: {0:00}:{1:00}", "Best: {0:00}:{1:00}") },
        { "complete_new_record", ("Yeni rekor!", "New record!") },

        { "level_title_1", ("BÖLÜM 1 - ZIPLAMA VE KIRMA", "LEVEL 1 - JUMP & BREAK") },
        { "level_obj_1", ("Zıplama ve Kırılgan özelliklerini kullanarak çıkış kapısına ulaş.", "Use Jump Pad and Fragile properties to reach the exit door.") },
        { "level_title_2", ("BÖLÜM 2 - HIZ VE BUZ", "LEVEL 2 - SPEED & ICE") },
        { "level_obj_2", ("Kaygan ve Hızlanma özellikleriyle engelleri aş ve çıkışa ulaş.", "Use Slippery and Speed Boost properties to overcome obstacles and reach the exit.") },
        { "level_title_3", ("BÖLÜM 3 - TAM USTALIK", "LEVEL 3 - FULL MASTERY") },
        { "level_obj_3", ("Tüm özellikleri birleştirerek çift plakayı aktif et ve çıkışa ulaş.", "Combine all properties to activate both plates and reach the exit.") },
        { "level_title_4", ("BÖLÜM 4 - SU HACMİ", "LEVEL 4 - WATER VOLUME") },
        { "level_obj_4", ("Su özelliğini kullanarak yüksel, dalış yap ve çıkış kapısını aç.", "Use the Water property to ascend, dive underwater, and unlock the exit.") },
        { "level_title_5", ("BÖLÜM 5 - SINIRLI KAYNAKLAR", "LEVEL 5 - LIMITED RESOURCES") },
        { "level_obj_5", ("Özellikleri geri çekip yeniden kullanarak tüm odaları aş.", "Reclaim and reuse properties to clear all chambers.") },
        { "level_title_6", ("BÖLÜM 6 - DİKEY TEST KULESİ", "LEVEL 6 - VERTICAL TEST TOWER") },
        { "level_obj_6", ("Tüm mekanikleri birleştirerek kuleye tırman ve üç plakalı kapıyı aç.", "Combine all mechanics to climb the tower and open the triple-plate exit.") },
        { "level_title_7", ("BÖLÜM 7 - MERKEZİ AVLU", "LEVEL 7 - CENTRAL HUB") },
        { "level_obj_7", ("Merkezi avludan üç kanadı çözerek üç plakalı ana çıkış kapısını aç.", "Clear all three wings from the central hub to unlock the triple-plate exit.") },
        { "level_title_8", ("BÖLÜM 8 - SARMAL KOMPLEKS", "LEVEL 8 - SPIRAL COMPLEX") },
        { "level_obj_8", ("Sarmal kulenin tüm katlarını aşarak zirvedeki üç plakalı çıkışı aç.", "Ascend every switchback floor of the spiral complex and unlock the summit exit.") },
        { "level_title_test", ("TEST SAHNESİ", "TEST SCENE") },
        { "level_obj_test", ("Tüm mekanikleri serbestçe test et.", "Freely test all mechanics.") },

        { "prompt_held_fmt", ("[E] Bırak\n[Sol Tık] Fırlat\n[Sağ Tık Basılı] Döndür\n{0} {1}", "[E] Drop\n[Left Click] Throw\n[Hold Right Click] Rotate\n{0} {1}") },
        { "prompt_grab_fmt", ("[E] Tut\n{0} {1}", "[E] Grab\n{0} {1}") },
        { "prompt_empty", ("Boş", "Empty") },
        { "gun_swap", ("[Sağ Tık] <color=#C084FC>Değiştir</color>", "[Right Click] <color=#C084FC>Swap</color>") },
        { "gun_absorb", ("[Sağ Tık] <color=#38BDF8>Çek</color>", "[Right Click] <color=#38BDF8>Absorb</color>") },
        { "gun_release", ("[Sol Tık] <color=#FB7185>Aktar</color>", "[Left Click] <color=#FB7185>Release</color>") },

        { "prop_jump", ("Zıplama", "Jump Pad") },
        { "prop_speed", ("Hızlanma", "Speed Boost") },
        { "prop_slippery", ("Buz", "Ice") },
        { "prop_fragile", ("Kırılgan", "Fragile") },
        { "prop_water", ("Su", "Water") },
        { "prop_active", ("Aktif", "Active") },

        { "settings_btn", ("AYARLAR", "SETTINGS") },
        { "settings_title", ("AYARLAR", "SETTINGS") },
        { "settings_tab_graphics", ("GÖRÜNTÜ", "GRAPHICS") },
        { "settings_tab_audio", ("SES", "AUDIO") },
        { "settings_tab_controls", ("KONTROLLER", "CONTROLS") },
        { "settings_tab_general", ("GENEL", "GENERAL") },
        { "settings_display_mode", ("Ekran Modu", "Display Mode") },
        { "settings_mode_borderless", ("Kenarlıksız Tam Ekran", "Fullscreen Windowed") },
        { "settings_mode_fullscreen", ("Tam Ekran", "Exclusive Fullscreen") },
        { "settings_mode_windowed", ("Pencere Modu", "Windowed") },
        { "settings_resolution", ("Çözünürlük", "Resolution") },
        { "settings_vsync", ("V-Sync", "V-Sync") },
        { "settings_fps_limit", ("FPS Limiti", "FPS Limit") },
        { "settings_fps_unlimited", ("Sınırsız", "Unlimited") },
        { "settings_quality", ("Kalite Seviyesi", "Quality Level") },
        { "settings_master_vol", ("Ana Ses", "Master Volume") },
        { "settings_sfx_vol", ("Efekt Sesi", "SFX Volume") },
        { "settings_music_vol", ("Müzik Sesi", "Music Volume") },
        { "settings_mouse_sens", ("Fare Hassasiyeti", "Mouse Sensitivity") },
        { "settings_invert_y", ("Dikey Ekseni Ters Çevir", "Invert Y-Axis") },
        { "settings_language", ("Dil", "Language") },
        { "settings_apply", ("UYGULA", "APPLY") },
        { "settings_reset", ("VARSAYILAN", "RESET DEFAULTS") },
        { "settings_close", ("KAPAT", "CLOSE") },
        { "settings_base_fov", ("Görüş Açısı (FOV)", "Field of View (FOV)") },
        { "settings_dynamic_fov", ("Dinamik FOV", "Dynamic FOV") },
        { "settings_brightness", ("Parlaklık", "Brightness") },
        { "settings_sprint_mode", ("Koşma Modu", "Sprint Mode") },
        { "settings_sprint_hold", ("Basılı Tut", "Hold") },
        { "settings_sprint_toggle", ("Aç / Kapa", "Toggle") },
        { "settings_head_bob", ("Kafa Sallanması", "Head Bob") },
        { "settings_crosshair_shape", ("Nişangah Şekli", "Crosshair Shape") },
        { "settings_crosshair_dot", ("Nokta", "Dot") },
        { "settings_crosshair_cross", ("Artı", "Cross") },
        { "settings_crosshair_circle", ("Halka", "Circle") },
        { "settings_crosshair_size", ("Nişangah Boyutu", "Crosshair Size") },
        { "settings_crosshair_color", ("Nişangah Rengi", "Crosshair Color") },
        { "settings_color_white", ("Beyaz", "White") },
        { "settings_color_cyan", ("Camgöbeği", "Cyan") },
        { "settings_color_green", ("Yeşil", "Green") },
        { "settings_color_red", ("Kırmızı", "Red") },
        { "settings_color_yellow", ("Sarı", "Yellow") },
        { "settings_hud_visible", ("HUD Görünür", "Show HUD") },
        { "settings_hud_scale", ("HUD Boyutu", "HUD Scale") }
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        EnsureInitialized();
    }

    private static void EnsureInitialized()
    {
        if (instance != null)
        {
            return;
        }

        instance = FindAnyObjectByType<LocalizationManager>();
        if (instance == null)
        {
            GameObject go = new GameObject("LocalizationManager");
            instance = go.AddComponent<LocalizationManager>();
            DontDestroyOnLoad(go);
        }

        LoadSavedLanguage();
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
        LoadSavedLanguage();
    }

    private static void LoadSavedLanguage()
    {
        int saved = PlayerPrefs.GetInt(LanguagePrefKey, (int)Language.Turkish);
        CurrentLanguage = Enum.IsDefined(typeof(Language), saved) ? (Language)saved : Language.Turkish;
    }

    public static void SetLanguage(Language language)
    {
        EnsureInitialized();
        if (CurrentLanguage == language)
        {
            return;
        }

        CurrentLanguage = language;
        PlayerPrefs.SetInt(LanguagePrefKey, (int)language);
        PlayerPrefs.Save();
        OnLanguageChanged?.Invoke(CurrentLanguage);
    }

    public static void ToggleLanguage()
    {
        SetLanguage(CurrentLanguage == Language.Turkish ? Language.English : Language.Turkish);
    }

    public static bool HasKey(string key)
    {
        EnsureInitialized();
        return !string.IsNullOrEmpty(key) && Table.ContainsKey(key);
    }

    public static string Get(string key)
    {
        EnsureInitialized();
        if (Table.TryGetValue(key, out var entry))
        {
            return CurrentLanguage == Language.Turkish ? entry.tr : entry.en;
        }

        return key;
    }

    public static string Format(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }

    public static string GetPropertyName(ObjectPropertyType propertyType, string fallback = "")
    {
        switch (propertyType)
        {
            case ObjectPropertyType.JumpPad:
                return Get("prop_jump");
            case ObjectPropertyType.SpeedBoost:
                return Get("prop_speed");
            case ObjectPropertyType.Slippery:
                return Get("prop_slippery");
            case ObjectPropertyType.Fragile:
                return Get("prop_fragile");
            case ObjectPropertyType.Water:
                return Get("prop_water");
            default:
                return string.IsNullOrEmpty(fallback) ? Get("prop_active") : fallback;
        }
    }

    public static string GetPropertyUpperName(ObjectPropertyType propertyType, string fallback = "")
    {
        string name = GetPropertyName(propertyType, fallback);
        return CurrentLanguage == Language.Turkish
            ? name.ToUpper(TurkishCulture)
            : name.ToUpperInvariant();
    }
}
```

### `SceneFlowManager.cs`

**Yol:** `Assets/_Project/Scripts/Core/SceneFlowManager.cs`

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneFlowManager
{
    public const string MainMenuScene = "MainMenu";
    public const string Level1Scene = "Level1";
    public const string Level2Scene = "Level2";
    public const string Level3Scene = "Level3";
    public const string Level4Scene = "Level4";
    public const string Level5Scene = "Level5";
    public const string Level6Scene = "Level6";
    public const string Level7Scene = "Level7";
    public const string Level8Scene = "Level8";
    public const string TestScene = "TestScene";

    public static string GetLevelSceneName(int levelNumber)
    {
        return $"Level{levelNumber}";
    }

    public static bool IsSceneInBuild(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && SceneUtility.GetBuildIndexByScenePath(sceneName) >= 0;
    }

    public static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        Time.timeScale = 1f;
        if (ScreenFader.Instance != null)
        {
            ScreenFader.Instance.FadeAndLoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    public static void LoadMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (ScreenFader.Instance != null)
        {
            ScreenFader.Instance.FadeAndLoadScene(MainMenuScene);
        }
        else
        {
            SceneManager.LoadScene(MainMenuScene);
        }
    }

    public static void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(activeScene.name))
        {
            if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.FadeAndLoadScene(activeScene.name);
            }
            else
            {
                SceneManager.LoadScene(activeScene.name);
            }
        }
        else
        {
            if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.FadeAndLoadScene(activeScene.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(activeScene.buildIndex);
            }
        }
    }

    public static void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
```

### `SettingsManager.cs`

**Yol:** `Assets/_Project/Scripts/Core/SettingsManager.cs`

```csharp
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SettingsManager
{
    private const string DisplayModeKey = "Physicore-Transfer_DisplayMode";
    private const string ResWidthKey = "Physicore-Transfer_ResWidth";
    private const string ResHeightKey = "Physicore-Transfer_ResHeight";
    private const string VSyncKey = "Physicore-Transfer_VSync";
    private const string FpsLimitKey = "Physicore-Transfer_FpsLimit";
    private const string QualityLevelKey = "Physicore-Transfer_QualityLevel";
    private const string MasterVolumeKey = "Physicore-Transfer_MasterVolume";
    private const string SfxVolumeKey = "Physicore-Transfer_SfxVolume";
    private const string MusicVolumeKey = "Physicore-Transfer_MusicVolume";
    private const string MouseSensitivityKey = "Physicore-Transfer_MouseSensitivity";
    private const string InvertYKey = "Physicore-Transfer_InvertY";
    private const string BaseFovKey = "Physicore-Transfer_BaseFov";
    private const string DynamicFovKey = "Physicore-Transfer_DynamicFov";
    private const string BrightnessKey = "Physicore-Transfer_Brightness";
    private const string SprintModeKey = "Physicore-Transfer_SprintMode";
    private const string HeadBobKey = "Physicore-Transfer_HeadBob";
    private const string CrosshairShapeKey = "Physicore-Transfer_CrosshairShape";
    private const string CrosshairSizeKey = "Physicore-Transfer_CrosshairSize";
    private const string CrosshairColorKey = "Physicore-Transfer_CrosshairColor";
    private const string HudVisibleKey = "Physicore-Transfer_HudVisible";
    private const string HudScaleKey = "Physicore-Transfer_HudScale";

    // PropertyTransition shader'indaki ortam isigi bu global degerle carpilir.
    private static readonly int BrightnessShaderId = Shader.PropertyToID("_Physicore-TransferBrightness");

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
```

### `TutorialZoneTrigger.cs`

**Yol:** `Assets/_Project/Scripts/Core/TutorialZoneTrigger.cs`

```csharp
using UnityEngine;

public class TutorialZoneTrigger : MonoBehaviour
{
    [Tooltip("Tetiklendikten sonra bu alan tekrar calismasin.")]
    [SerializeField] private bool oneShot = true;

    private bool hasTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && oneShot)
        {
            return;
        }

        if (!other.CompareTag("Player") && other.GetComponent<FirstPersonController>() == null)
        {
            return;
        }

        TutorialPanelController tutorial = FindAnyObjectByType<TutorialPanelController>();
        if (tutorial != null && tutorial.TryCompleteManualStep(this))
        {
            hasTriggered = true;
        }
    }
}
```

---

## Mechanics

### `CheckpointZone.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/CheckpointZone.cs`

```csharp
using UnityEngine;

public class CheckpointZone : MonoBehaviour
{
    [Tooltip("Oyuncu R tusuna bastiginda dogacagi hedef nokta. Bos ise bu objenin konumu kullanilir.")]
    [SerializeField] private Transform checkpointSpawnPoint;

    private bool activated;

    private void OnTriggerEnter(Collider other)
    {
        if (activated || other == null)
        {
            return;
        }

        if (other.GetComponentInParent<FirstPersonController>() == null)
        {
            return;
        }

        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            Transform target = checkpointSpawnPoint != null ? checkpointSpawnPoint : transform;
            flow.SetCheckpoint(target.position, target.rotation);
            activated = true;
            AudioManager.Play(SfxId.Checkpoint);
        }
    }
}
```

### `GoalBeaconAnimator.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/GoalBeaconAnimator.cs`

```csharp
using UnityEngine;

public class GoalBeaconAnimator : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 55f;
    [SerializeField] private float bobAmplitude = 0.16f;
    [SerializeField] private float bobFrequency = 2.2f;

    private Vector3 startLocalPosition;
    private AudioSource beaconAudioSource;
    private float beaconBaseVolume = 1f;

    private void Awake()
    {
        startLocalPosition = transform.localPosition;
    }

    private void Start()
    {
        if (AudioManager.TryGetClip(SfxId.GoalBeaconLoop, out AudioClip clip, out float baseVol))
        {
            beaconBaseVolume = baseVol;
            beaconAudioSource = gameObject.AddComponent<AudioSource>();
            beaconAudioSource.clip = clip;
            beaconAudioSource.loop = true;
            beaconAudioSource.playOnAwake = false;
            beaconAudioSource.spatialBlend = 1f;
            beaconAudioSource.minDistance = 2.5f;
            beaconAudioSource.maxDistance = 22f;
            beaconAudioSource.volume = beaconBaseVolume * SettingsManager.SfxVolume;
            beaconAudioSource.Play();
        }
    }

    private void OnEnable()
    {
        SettingsManager.OnAudioSettingsChanged += HandleAudioSettingsChanged;
        HandleAudioSettingsChanged();
    }

    private void OnDisable()
    {
        SettingsManager.OnAudioSettingsChanged -= HandleAudioSettingsChanged;
    }

    private void HandleAudioSettingsChanged()
    {
        if (beaconAudioSource != null)
        {
            beaconAudioSource.volume = beaconBaseVolume * SettingsManager.SfxVolume;
        }
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.localPosition = startLocalPosition + Vector3.up * offsetY;
    }
}
```

### `GrabbableObject.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/GrabbableObject.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GrabbableObject : MonoBehaviour, IInteractable
{
    [Header("Interaction Info")]
    [Tooltip("Etkilesim arayuzunde gorunecek nesne adi.")]
    [SerializeField] private string objectName = "Object";

    [Header("Hold Distance Settings")]
    [Tooltip("Tutulan noktanin kameradan hedef mesafesi.")]
    [SerializeField] private float holdDistance = 2.2f;
    [Tooltip("Tutulan noktanin kameraya yaklasabilecegi minimum mesafe.")]
    [SerializeField] private float minHoldDistance = 1.1f;
    [Tooltip("Engellere yaklasirken kullanilan kure taramasinin yaricapi.")]
    [SerializeField] private float wallCastRadius = 0.25f;
    [Tooltip("Duvar veya engele carptiginda aradaki guvenlik payi.")]
    [SerializeField] private float wallClearanceOffset = 0.25f;
    [Tooltip("Nesnenin alt kisminin zemine girmesini engelleyen yukseklik payi.")]
    [SerializeField] private float groundClearanceOffset = 0.06f;
    [Tooltip("Duvar ve zemin carpismalarinin kontrol edilecegi katmanlar.")]
    [SerializeField] private LayerMask wallCollisionMask = ~0;

    [Header("Physics Carry Settings")]
    [Tooltip("Tutulan nesnenin hedef noktayi takip etme hizi ve kuvveti.")]
    [SerializeField] private float followForce = 24f;
    [Tooltip("Tutma aninda nesnenin hedef mesafeye yaklasma hizi (m/sn).")]
    [SerializeField] private float holdDistanceAdjustSpeed = 12f;
    [Tooltip("Tasima sirasinda nesneye uygulanabilecek maksimum dogrusal hiz (m/sn).")]
    [SerializeField] private float maxFollowSpeed = 20f;
    [Tooltip("Sol tik ile firlatma sirasinda uygulanan itme kuvveti.")]
    [SerializeField] private float throwForce = 12f;
    [Tooltip("Kameraya gore bagil rotasyonun yumusak takip hizi.")]
    [SerializeField] private float rotationFollowSpeed = 20f;
    [Tooltip("Sag tik ile dondurme sirasindaki maksimum acisal hiz (rad/sn).")]
    [SerializeField] private float maxAngularSpeed = 16f;
    [Tooltip("Tutma noktasindan uzak uclarin dondurme sirasindaki maksimum tegetsel hizi (m/sn).")]
    [SerializeField] private float maxPivotTangentialSpeed = 18f;
    [Tooltip("Sag tik basiliyken fare hareketiyle manuel dondurme hassasiyeti.")]
    [SerializeField] private float manualRotateSpeed = 0.35f;
    [Tooltip("Tutulan nokta ile hedef nokta arasindaki mesafe bu siniri asarsa tutus birakilir.")]
    [SerializeField] private float maxBreakDistance = 5.5f;
    [Tooltip("Mesafe siniri asildiktan sonra tutusun birakilmasi icin gereken sure (sn).")]
    [SerializeField] private float breakGraceDuration = 0.15f;

    private Rigidbody objectRigidbody;
    private PropertyReceiver propertyReceiver;
    private Transform cameraTransform;
    private Collider[] ownColliders;
    private readonly List<IgnoredCollisionPair> ignoredPlayerCollisionPairs = new List<IgnoredCollisionPair>();
    private RaycastHit[] wallHitBuffer = new RaycastHit[16];
    private RaycastHit[] groundHitBuffer = new RaycastHit[16];
    private Quaternion relativeRotationToCamera;
    private Vector3 localGrabOffset;
    private Vector3 targetGrabWorldPoint;
    private float grabFollowDistance;
    private float breakTimer;
    private bool isHeld;
    private bool wasKinematic;
    private bool wasUsingGravity;
    private float previousLinearDamping;
    private float previousAngularDamping;
    private float previousMaxAngularVelocity;
    private CollisionDetectionMode previousCollisionMode;
    private RigidbodyInterpolation previousInterpolation;

    private struct IgnoredCollisionPair
    {
        public Collider objectCollider;
        public Collider playerCollider;
    }

    public static event Action OnAnyGrabbed;
    public static event Action OnAnyThrown;

    public bool IsHeld => isHeld;
    public bool IsLockedInteraction => isHeld;

    private string cachedPrompt;
    private bool cachedIsHeld;
    private PropertyDefinition cachedProperty;

    public string InteractionPrompt
    {
        get
        {
            PropertyDefinition currentProp = propertyReceiver != null ? propertyReceiver.CurrentProperty : null;
            if (cachedPrompt != null && cachedIsHeld == isHeld && cachedProperty == currentProp)
            {
                return cachedPrompt;
            }

            string propertyLine = GetColoredPropertyLine();
            cachedIsHeld = isHeld;
            cachedProperty = currentProp;
            cachedPrompt = isHeld
                ? LocalizationManager.Format("prompt_held_fmt", propertyLine, objectName)
                : LocalizationManager.Format("prompt_grab_fmt", propertyLine, objectName);
            return cachedPrompt;
        }
    }

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        propertyReceiver = GetComponentInParent<PropertyReceiver>();
        ownColliders = GetComponentsInChildren<Collider>();
        ignoredPlayerCollisionPairs.Capacity = ownColliders.Length;
        LocalizationManager.OnLanguageChanged += InvalidatePromptCache;
    }

    private void OnDestroy()
    {
        LocalizationManager.OnLanguageChanged -= InvalidatePromptCache;
    }

    private void InvalidatePromptCache(Language _)
    {
        cachedPrompt = null;
    }

    private string GetColoredPropertyLine()
    {
        if (propertyReceiver == null)
        {
            return string.Empty;
        }

        if (propertyReceiver.HasProperty && propertyReceiver.CurrentProperty != null)
        {
            PropertyDefinition prop = propertyReceiver.CurrentProperty;
            string hexColor = ColorUtility.ToHtmlStringRGB(prop.propertyColor);
            string propName = LocalizationManager.GetPropertyName(prop.propertyType, prop.displayName);
            return $"<color=#{hexColor}>{propName}</color>";
        }

        return $"<color=#888888>{LocalizationManager.Get("prompt_empty")}</color>";
    }

    public void Interact(PlayerInteraction interactor)
    {
        if (isHeld)
        {
            Drop();
        }
        else if (interactor != null)
        {
            PickUpAtPoint(interactor.PlayerCameraTransform, objectRigidbody.worldCenterOfMass, interactor.PlayerCollider);
        }
    }

    public void SecondaryInteract(PlayerInteraction interactor)
    {
        if (!isHeld)
        {
            return;
        }

        Vector3 throwDirection = cameraTransform != null
            ? cameraTransform.forward
            : (Camera.main != null ? Camera.main.transform.forward : transform.forward);

        Throw(throwDirection);
    }

    public void PickUpAtPoint(Transform targetCameraTransform, Vector3 worldGrabPoint)
    {
        PickUpAtPoint(targetCameraTransform, worldGrabPoint, null);
    }

    public void PickUpAtPoint(Transform targetCameraTransform, Vector3 worldGrabPoint, Collider playerCollider)
    {
        if (isHeld || targetCameraTransform == null)
        {
            return;
        }

        cameraTransform = targetCameraTransform;
        wasKinematic = objectRigidbody.isKinematic;
        wasUsingGravity = objectRigidbody.useGravity;
        previousLinearDamping = objectRigidbody.linearDamping;
        previousAngularDamping = objectRigidbody.angularDamping;
        previousMaxAngularVelocity = objectRigidbody.maxAngularVelocity;
        previousCollisionMode = objectRigidbody.collisionDetectionMode;
        previousInterpolation = objectRigidbody.interpolation;

        // Store the grab offset in rigidbody-local-rotation space using world meters so non-unit scales never invert or distort carry offsets.
        localGrabOffset = Quaternion.Inverse(objectRigidbody.rotation) * (worldGrabPoint - objectRigidbody.position);
        relativeRotationToCamera = Quaternion.Inverse(cameraTransform.rotation) * objectRigidbody.rotation;

        grabFollowDistance = Mathf.Max(0.1f, Vector3.Distance(cameraTransform.position, worldGrabPoint));
        targetGrabWorldPoint = worldGrabPoint;
        breakTimer = 0f;

        IgnorePlayerCollision(playerCollider);
        isHeld = true;
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = false;
        objectRigidbody.linearVelocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;
        objectRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        objectRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        objectRigidbody.linearDamping = 0f;
        objectRigidbody.angularDamping = 0f;
        objectRigidbody.maxAngularVelocity = Mathf.Max(previousMaxAngularVelocity, maxAngularSpeed);

        AudioManager.Play(SfxId.ObjectGrab);
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, true);
        OnAnyGrabbed?.Invoke();
    }

    private float rotateTickAccumulator;
    private float nextRotateTickTime;

    public void AddManualRotation(Vector2 mouseDelta)
    {
        if (!isHeld || cameraTransform == null)
        {
            return;
        }

        Quaternion yaw = Quaternion.AngleAxis(-mouseDelta.x * manualRotateSpeed, Vector3.up);
        Quaternion pitch = Quaternion.AngleAxis(mouseDelta.y * manualRotateSpeed, Vector3.right);
        relativeRotationToCamera = (yaw * pitch * relativeRotationToCamera).normalized;

        rotateTickAccumulator += mouseDelta.magnitude;
        if (rotateTickAccumulator >= 18f && Time.unscaledTime >= nextRotateTickTime)
        {
            rotateTickAccumulator = 0f;
            nextRotateTickTime = Time.unscaledTime + 0.06f;
            AudioManager.Play(SfxId.ObjectRotateTick);
        }
    }

    public void Drop(bool playSound = true)
    {
        if (!isHeld)
        {
            return;
        }

        ReleaseHold(clampResidualVelocity: true, resetVelocity: false);
        if (playSound)
        {
            AudioManager.Play(SfxId.ObjectDrop);
        }
    }

    public void Throw(Vector3 direction)
    {
        if (!isHeld)
        {
            return;
        }

        ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
        objectRigidbody.AddForce(direction * throwForce, ForceMode.Impulse);
        AudioManager.Play(SfxId.ObjectThrow);
        OnAnyThrown?.Invoke();
    }

    private void ReleaseHold(bool clampResidualVelocity, bool resetVelocity)
    {
        if (!isHeld)
        {
            return;
        }

        isHeld = false;
        cameraTransform = null;
        localGrabOffset = Vector3.zero;
        breakTimer = 0f;
        rotateTickAccumulator = 0f;
        AudioManager.SetLoop(SfxId.ObjectCarryLoop, false);

        RestorePlayerCollisions();
        objectRigidbody.useGravity = wasUsingGravity;
        objectRigidbody.isKinematic = wasKinematic;
        objectRigidbody.collisionDetectionMode = previousCollisionMode;
        objectRigidbody.interpolation = previousInterpolation;
        objectRigidbody.linearDamping = previousLinearDamping;
        objectRigidbody.angularDamping = previousAngularDamping;
        objectRigidbody.maxAngularVelocity = previousMaxAngularVelocity;

        if (objectRigidbody.isKinematic)
        {
            return;
        }

        if (resetVelocity)
        {
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }
        else if (clampResidualVelocity)
        {
            objectRigidbody.linearVelocity = Vector3.ClampMagnitude(objectRigidbody.linearVelocity, 2.5f);
            objectRigidbody.angularVelocity = Vector3.ClampMagnitude(objectRigidbody.angularVelocity, 1.5f);
        }
    }

    public Vector3 GetCurrentGrabWorldPoint()
    {
        return transform.position + transform.rotation * localGrabOffset;
    }

    private Vector3 GetPhysicsGrabWorldPoint()
    {
        return objectRigidbody.position + objectRigidbody.rotation * localGrabOffset;
    }

    private void UpdateTargetGrabPointFromAim(Quaternion targetRotation)
    {
        if (cameraTransform == null)
        {
            return;
        }

        Vector3 rayOrigin = cameraTransform.position;
        Vector3 forwardDir = cameraTransform.forward.normalized;
        float desiredDistance = grabFollowDistance;

        int hitCount = RaycastWithGrowingBuffer(
            rayOrigin,
            forwardDir,
            wallCastRadius,
            desiredDistance,
            wallCollisionMask,
            ref wallHitBuffer
        );
        float closestHit = desiredDistance;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = wallHitBuffer[i].collider;
            if (IsOwnCollider(hitCollider) || hitCollider.GetComponentInParent<FirstPersonController>() != null)
            {
                continue;
            }

            float safeDist = wallHitBuffer[i].distance - wallClearanceOffset;
            if (safeDist < closestHit)
            {
                closestHit = Mathf.Max(0f, safeDist);
            }
        }

        Vector3 desiredPoint = rayOrigin + forwardDir * closestHit;

        float grabToBottomOffset = GetBottomOffsetFromGrabPoint(targetRotation);
        float rayCheckLength = grabToBottomOffset + groundClearanceOffset + 0.35f;
        Vector3 downOrigin = desiredPoint + Vector3.up * 0.1f;

        int groundHitCount = RaycastWithGrowingBuffer(
            downOrigin,
            Vector3.down,
            0f,
            rayCheckLength + 0.1f,
            wallCollisionMask,
            ref groundHitBuffer
        );
        float highestGroundY = float.NegativeInfinity;

        for (int i = 0; i < groundHitCount; i++)
        {
            Collider hitCollider = groundHitBuffer[i].collider;
            if (IsOwnCollider(hitCollider) || hitCollider.GetComponentInParent<FirstPersonController>() != null)
            {
                continue;
            }

            if (groundHitBuffer[i].point.y > highestGroundY)
            {
                highestGroundY = groundHitBuffer[i].point.y;
            }
        }

        if (highestGroundY > float.NegativeInfinity)
        {
            float minAllowedGrabY = highestGroundY + grabToBottomOffset + groundClearanceOffset;
            if (desiredPoint.y < minAllowedGrabY)
            {
                desiredPoint.y = minAllowedGrabY;
            }
        }

        targetGrabWorldPoint = desiredPoint;
    }

    private static int RaycastWithGrowingBuffer(
        Vector3 origin,
        Vector3 direction,
        float radius,
        float distance,
        LayerMask layerMask,
        ref RaycastHit[] hitBuffer)
    {
        int hitCount = CastNonAlloc(origin, direction, radius, distance, layerMask, hitBuffer);

        while (hitCount == hitBuffer.Length)
        {
            Array.Resize(ref hitBuffer, hitBuffer.Length * 2);
            hitCount = CastNonAlloc(origin, direction, radius, distance, layerMask, hitBuffer);
        }

        return hitCount;
    }

    private static int CastNonAlloc(
        Vector3 origin,
        Vector3 direction,
        float radius,
        float distance,
        LayerMask layerMask,
        RaycastHit[] hitBuffer)
    {
        return radius > 0f
            ? Physics.SphereCastNonAlloc(
                origin,
                radius,
                direction,
                hitBuffer,
                distance,
                layerMask,
                QueryTriggerInteraction.Ignore
            )
            : Physics.RaycastNonAlloc(
                origin,
                direction,
                hitBuffer,
                distance,
                layerMask,
                QueryTriggerInteraction.Ignore
            );
    }

    private float GetBottomOffsetFromGrabPoint(Quaternion targetRotation)
    {
        Transform rbTransform = objectRigidbody.transform;
        Quaternion invRbRot = Quaternion.Inverse(rbTransform.rotation);
        float minY = float.PositiveInfinity;
        bool hasCollider = false;

        for (int i = 0; i < ownColliders.Length; i++)
        {
            Collider col = ownColliders[i];
            if (col == null || col.isTrigger)
            {
                continue;
            }

            hasCollider = true;

            if (col is BoxCollider box)
            {
                minY = Mathf.Min(minY, GetTransformedBoxMinY(box.transform, rbTransform, invRbRot, box.center, box.size, targetRotation));
            }
            else if (col is SphereCollider sphere)
            {
                Vector3 rbCenter = invRbRot * (sphere.transform.TransformPoint(sphere.center) - rbTransform.position);
                Vector3 s = sphere.transform.lossyScale;
                float worldRadius = sphere.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                minY = Mathf.Min(minY, (targetRotation * rbCenter).y - worldRadius);
            }
            else if (col is CapsuleCollider capsule)
            {
                minY = Mathf.Min(minY, GetTransformedCapsuleMinY(capsule, rbTransform, invRbRot, targetRotation));
            }
            else if (col is MeshCollider meshCol && meshCol.sharedMesh != null)
            {
                Bounds meshBounds = meshCol.sharedMesh.bounds;
                minY = Mathf.Min(minY, GetTransformedBoxMinY(meshCol.transform, rbTransform, invRbRot, meshBounds.center, meshBounds.size, targetRotation));
            }
            else
            {
                Bounds worldBounds = col.bounds;
                Vector3 rbCenter = invRbRot * (worldBounds.center - rbTransform.position);
                Vector3 half = worldBounds.extents;
                Vector3 axisX = invRbRot * new Vector3(half.x, 0f, 0f);
                Vector3 axisY = invRbRot * new Vector3(0f, half.y, 0f);
                Vector3 axisZ = invRbRot * new Vector3(0f, 0f, half.z);
                float centerY = (targetRotation * rbCenter).y;
                float extentY =
                    Mathf.Abs((targetRotation * axisX).y) +
                    Mathf.Abs((targetRotation * axisY).y) +
                    Mathf.Abs((targetRotation * axisZ).y);
                minY = Mathf.Min(minY, centerY - extentY);
            }
        }

        if (!hasCollider)
        {
            return 0.5f;
        }

        float grabY = (targetRotation * localGrabOffset).y;
        return Mathf.Max(0.05f, grabY - minY);
    }

    private static float GetTransformedBoxMinY(
        Transform colTransform,
        Transform rbTransform,
        Quaternion invRbRot,
        Vector3 localCenter,
        Vector3 localSize,
        Quaternion targetRotation)
    {
        Vector3 rbCenter = invRbRot * (colTransform.TransformPoint(localCenter) - rbTransform.position);
        Vector3 half = localSize * 0.5f;

        Vector3 axisX = invRbRot * colTransform.TransformVector(new Vector3(half.x, 0f, 0f));
        Vector3 axisY = invRbRot * colTransform.TransformVector(new Vector3(0f, half.y, 0f));
        Vector3 axisZ = invRbRot * colTransform.TransformVector(new Vector3(0f, 0f, half.z));

        float centerY = (targetRotation * rbCenter).y;
        float extentY =
            Mathf.Abs((targetRotation * axisX).y) +
            Mathf.Abs((targetRotation * axisY).y) +
            Mathf.Abs((targetRotation * axisZ).y);

        return centerY - extentY;
    }

    private static float GetTransformedCapsuleMinY(
        CapsuleCollider capsule,
        Transform rbTransform,
        Quaternion invRbRot,
        Quaternion targetRotation)
    {
        Transform colTransform = capsule.transform;
        Vector3 s = colTransform.lossyScale;
        Vector3 localAxis;
        float axisScale;
        float radiusScale;

        switch (capsule.direction)
        {
            case 0:
                localAxis = Vector3.right;
                axisScale = Mathf.Abs(s.x);
                radiusScale = Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z));
                break;
            case 2:
                localAxis = Vector3.forward;
                axisScale = Mathf.Abs(s.z);
                radiusScale = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
                break;
            default:
                localAxis = Vector3.up;
                axisScale = Mathf.Abs(s.y);
                radiusScale = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
                break;
        }

        float worldRadius = capsule.radius * radiusScale;
        float halfSegment = Mathf.Max(0f, capsule.height * 0.5f * axisScale - worldRadius);
        Vector3 rbCenter = invRbRot * (colTransform.TransformPoint(capsule.center) - rbTransform.position);
        Vector3 rbAxis = (invRbRot * colTransform.TransformDirection(localAxis)).normalized;

        Vector3 endA = rbCenter + rbAxis * halfSegment;
        Vector3 endB = rbCenter - rbAxis * halfSegment;
        return Mathf.Min((targetRotation * endA).y, (targetRotation * endB).y) - worldRadius;
    }

    private bool IsOwnCollider(Collider col)
    {
        for (int i = 0; i < ownColliders.Length; i++)
        {
            if (ownColliders[i] == col)
            {
                return true;
            }
        }
        return false;
    }

    private void IgnorePlayerCollision(Collider playerCollider)
    {
        if (playerCollider == null || !playerCollider.enabled || !playerCollider.gameObject.activeInHierarchy)
        {
            return;
        }

        for (int i = 0; i < ownColliders.Length; i++)
        {
            Collider objectCollider = ownColliders[i];
            if (objectCollider == null ||
                !objectCollider.enabled ||
                !objectCollider.gameObject.activeInHierarchy ||
                Physics.GetIgnoreCollision(objectCollider, playerCollider))
            {
                continue;
            }

            Physics.IgnoreCollision(objectCollider, playerCollider, true);
            ignoredPlayerCollisionPairs.Add(new IgnoredCollisionPair
            {
                objectCollider = objectCollider,
                playerCollider = playerCollider
            });
        }
    }

    private void RestorePlayerCollisions()
    {
        for (int i = 0; i < ignoredPlayerCollisionPairs.Count; i++)
        {
            IgnoredCollisionPair pair = ignoredPlayerCollisionPairs[i];
            if (pair.objectCollider != null &&
                pair.objectCollider.gameObject.activeInHierarchy &&
                pair.playerCollider != null &&
                pair.playerCollider.gameObject.activeInHierarchy)
            {
                Physics.IgnoreCollision(pair.objectCollider, pair.playerCollider, false);
            }
        }

        ignoredPlayerCollisionPairs.Clear();
    }

    private void FixedUpdate()
    {
        if (!isHeld || cameraTransform == null)
        {
            return;
        }

        float dt = Time.fixedDeltaTime;
        if (dt <= 0f)
        {
            return;
        }

        float targetHoldDistance = Mathf.Max(minHoldDistance, holdDistance);
        grabFollowDistance = Mathf.MoveTowards(grabFollowDistance, targetHoldDistance, holdDistanceAdjustSpeed * dt);

        Quaternion targetWorldRotation = (cameraTransform.rotation * relativeRotationToCamera).normalized;
        UpdateTargetGrabPointFromAim(targetWorldRotation);

        Vector3 currentGrabPoint = GetPhysicsGrabWorldPoint();
        Vector3 grabError = targetGrabWorldPoint - currentGrabPoint;

        if (grabError.magnitude > maxBreakDistance)
        {
            breakTimer += dt;
            if (breakTimer >= breakGraceDuration)
            {
                AudioManager.Play(SfxId.ObjectTetherBreak);
                ReleaseHold(clampResidualVelocity: false, resetVelocity: true);
                return;
            }
        }
        else
        {
            breakTimer = 0f;
        }

        Quaternion currentRotation = objectRigidbody.rotation;
        Quaternion deltaRotation = targetWorldRotation * Quaternion.Inverse(currentRotation);
        if (deltaRotation.w < 0f)
        {
            deltaRotation = new Quaternion(-deltaRotation.x, -deltaRotation.y, -deltaRotation.z, -deltaRotation.w);
        }

        deltaRotation.ToAngleAxis(out float angleDeg, out Vector3 rotationAxis);
        bool hasRotationDelta = !float.IsNaN(rotationAxis.x) && rotationAxis.sqrMagnitude >= 0.000001f && angleDeg >= 0.001f;

        Vector3 desiredAngularVelocity = Vector3.zero;
        Quaternion predictedNextRotation = currentRotation;

        if (hasRotationDelta)
        {
            rotationAxis.Normalize();
            float leverArm = (localGrabOffset - objectRigidbody.centerOfMass).magnitude;
            float effectiveMaxAngularSpeed = leverArm > 0.01f
                ? Mathf.Min(maxAngularSpeed, maxPivotTangentialSpeed / leverArm)
                : maxAngularSpeed;

            float desiredAngleStepRad = angleDeg * Mathf.Deg2Rad * Mathf.Clamp01(rotationFollowSpeed * dt);
            float stepAngleRad = Mathf.Min(desiredAngleStepRad, effectiveMaxAngularSpeed * dt);

            desiredAngularVelocity = rotationAxis * (stepAngleRad / dt);
            predictedNextRotation = (Quaternion.AngleAxis(stepAngleRad * Mathf.Rad2Deg, rotationAxis) * currentRotation).normalized;
        }

        Vector3 desiredFollowVelocity = Vector3.ClampMagnitude(grabError * followForce, maxFollowSpeed);
        float maxNoOvershootSpeed = grabError.magnitude / dt;
        if (desiredFollowVelocity.magnitude > maxNoOvershootSpeed)
        {
            desiredFollowVelocity = grabError / dt;
        }

        Vector3 desiredNextGrabPoint = currentGrabPoint + desiredFollowVelocity * dt;
        Vector3 nextRootPosition = desiredNextGrabPoint - predictedNextRotation * localGrabOffset;

        Vector3 currentCoM = objectRigidbody.position + currentRotation * objectRigidbody.centerOfMass;
        Vector3 nextCoM = nextRootPosition + predictedNextRotation * objectRigidbody.centerOfMass;
        Vector3 desiredLinearVelocity = (nextCoM - currentCoM) / dt;

        objectRigidbody.angularVelocity = desiredAngularVelocity;
        objectRigidbody.linearVelocity = desiredLinearVelocity;
    }

    private float nextImpactSfxTime;

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.timeSinceLevelLoad < 0.5f || Time.time < nextImpactSfxTime)
        {
            return;
        }

        if (collision.collider == null || collision.collider.GetComponentInParent<FirstPersonController>() != null)
        {
            return;
        }

        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < 1.8f)
        {
            return;
        }

        float t = Mathf.InverseLerp(1.8f, 12f, impactSpeed);
        float volumeScale = Mathf.Lerp(0.22f, 1f, t);
        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        AudioManager.PlayAt(SfxId.ObjectImpact, point, volumeScale);
        nextImpactSfxTime = Time.time + 0.12f;
    }

    private void OnDisable()
    {
        Drop(playSound: false);
    }
}
```

### `InteractableOutline.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/InteractableOutline.cs`

```csharp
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
```

### `LevelGoalZone.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/LevelGoalZone.cs`

```csharp
using UnityEngine;

public class LevelGoalZone : MonoBehaviour
{
    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || other == null)
        {
            return;
        }

        if (other.GetComponentInParent<FirstPersonController>() == null)
        {
            return;
        }

        triggered = true;
        LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
        if (flow != null)
        {
            flow.CompleteLevel();
        }
    }
}
```

### `PitRespawnZone.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/PitRespawnZone.cs`

```csharp
using UnityEngine;

public class PitRespawnZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
        {
            return;
        }

        if (other.TryGetComponent(out FirstPersonController _))
        {
            LevelFlowController flow = FindAnyObjectByType<LevelFlowController>();
            if (flow != null)
            {
                flow.RespawnPlayer();
                AudioManager.Play(SfxId.Respawn);
            }
            return;
        }

        RespawnableObject respawnable = other.GetComponentInParent<RespawnableObject>();
        if (respawnable != null)
        {
            respawnable.Respawn();
            AudioManager.Play(SfxId.Respawn);
        }
    }
}
```

### `PressurePlate.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/PressurePlate.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;

public class PressurePlate : MonoBehaviour
{
    [Header("Target Mechanism")]
    [Tooltip("Plakaya basildiginda tetiklenecek IActivatable mekanizmasi (orn. SlidingDoor).")]
    [SerializeField] private MonoBehaviour targetActivatable;

    [Header("Weight Settings")]
    [Tooltip("Plakayi aktif etmek icin gereken minimum kutle (kg).")]
    [SerializeField] private float minimumRequiredMass = 1.5f;
    [Tooltip("Oyuncu plakanin uzerine ciktiginda varsayilan kutlesi.")]
    [SerializeField] private float playerSimulatedMass = 70f;

    [Header("Visual Feedback")]
    [Tooltip("Basildiginda asagi dogru hareket edecek plaka gorseli.")]
    [SerializeField] private Transform plateVisual;
    [Tooltip("Plakanin basildiginda ne kadar asagi inecegi (metre).")]
    [SerializeField] private float pressDepth = 0.08f;
    [Tooltip("Plakanin inip kalkma animasyon hizi.")]
    [SerializeField] private float pressSpeed = 10f;
    [Tooltip("Duruma gore rengi degisecek plaka renderer bileseni.")]
    [SerializeField] private Renderer plateRenderer;
    [Tooltip("Plaka basili degilken gorunecek renk.")]
    [SerializeField] private Color inactiveColor = Color.red;
    [Tooltip("Plaka aktifken gorunecek renk.")]
    [SerializeField] private Color activeColor = Color.green;

    private IActivatable activatable;
    private readonly HashSet<Collider> validObjectsOnPlate = new HashSet<Collider>();
    private Vector3 initialVisualLocalPos;
    private bool isPressed;
    private Material plateMaterial;
    public bool IsPressed => isPressed;

    private void Awake()
    {
        if (targetActivatable != null)
        {
            activatable = targetActivatable as IActivatable;
        }

        if (plateVisual != null)
        {
            initialVisualLocalPos = plateVisual.localPosition;
        }

        if (plateRenderer != null)
        {
            plateMaterial = plateRenderer.material;
        }

        UpdateVisualColor(false);
    }

    private void OnDestroy()
    {
        if (plateMaterial != null)
        {
            Destroy(plateMaterial);
        }
    }

    private void Update()
    {
        PruneInvalidObjects();

        if (plateVisual != null)
        {
            Vector3 targetPos = isPressed
                ? initialVisualLocalPos + Vector3.down * pressDepth
                : initialVisualLocalPos;

            plateVisual.localPosition = Vector3.Lerp(plateVisual.localPosition, targetPos, Time.deltaTime * pressSpeed);
        }
    }

    private void PruneInvalidObjects()
    {
        if (validObjectsOnPlate.Count == 0)
        {
            return;
        }

        validObjectsOnPlate.RemoveWhere(col => col == null || !col.enabled || !col.gameObject.activeInHierarchy);
        if (isPressed && validObjectsOnPlate.Count == 0)
        {
            SetPressedState(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger || !HasEnoughWeight(other))
        {
            return;
        }

        bool wasEmpty = validObjectsOnPlate.Count == 0;
        if (validObjectsOnPlate.Add(other) && wasEmpty)
        {
            SetPressedState(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (validObjectsOnPlate.Remove(other) && validObjectsOnPlate.Count == 0)
        {
            SetPressedState(false);
        }
    }

    private bool HasEnoughWeight(Collider other)
    {
        if (other.attachedRigidbody != null)
        {
            return other.attachedRigidbody.mass >= minimumRequiredMass;
        }

        if (other.TryGetComponent(out CharacterController _))
        {
            return playerSimulatedMass >= minimumRequiredMass;
        }

        return false;
    }

    private void SetPressedState(bool pressed)
    {
        isPressed = pressed;
        UpdateVisualColor(pressed);
        AudioManager.PlayAt(pressed ? SfxId.PlateDown : SfxId.PlateUp, transform.position);

        if (activatable == null) return;

        if (pressed)
        {
            activatable.Activate();
        }
        else
        {
            activatable.Deactivate();
        }
    }

    private void UpdateVisualColor(bool active)
    {
        if (plateMaterial != null)
        {
            plateMaterial.color = active ? activeColor : inactiveColor;
        }
    }
}
```

### `PropertyDefinition.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/PropertyDefinition.cs`

```csharp
using UnityEngine;

public enum ObjectPropertyType
{
    None,
    SpeedBoost,
    JumpPad,
    Slippery,
    Fragile,
    Water
}

[CreateAssetMenu(fileName = "NewPropertyDefinition", menuName = "Physicore-Transfer/Property Definition")]
public class PropertyDefinition : ScriptableObject
{
    [Tooltip("Ozelligin oyun icindeki davranis turu.")]
    public ObjectPropertyType propertyType;
    [Tooltip("Arayuzde oyuncuya gosterilecek ozellik adi.")]
    public string displayName;
    [Tooltip("Nesne ve silah cekirdeginde kullanilacak temsil rengi.")]
    public Color propertyColor = Color.white;
    [Tooltip("Ozellik uygulandiginda collider uzerine atanacak fizik materyali.")]
    public PhysicsMaterial physicsMaterial;
    [Tooltip("Speed Boost veya Jump Pad gibi etkilerin guc katsayisi.")]
    public float effectStrength = 15f;
    [Tooltip("Fragile (kirilgan) nesnenin parcalanmasi icin gereken minimum carpma hizi.")]
    public float breakImpactVelocity = 6f;
    [Tooltip("Kirilma aninda olusturulacak efekt veya parcalanma prefab objesi.")]
    public GameObject breakEffectPrefab;

    [Header("Water Settings")]
    [Tooltip("Su icindeki nesnelere uygulanan yukari yonlu kaldirma ivmesi.")]
    public float waterBuoyancyForce = 18f;
    [Tooltip("Suyun icindeki nesnelerin dogrusal hareketini yavaslatan akiskan direnci.")]
    public float waterLinearDrag = 3.2f;
    [Tooltip("Suyun icindeki nesnelerin donme hareketini yavaslatan acisal direnc.")]
    public float waterAngularDrag = 3f;
    [Tooltip("Su yuzeyine yakin nesnelerin dikey sekmesini sonumleyen yuzey gerilimi katsayisi.")]
    [Range(0f, 2f)]
    public float waterSurfaceTension = 0.75f;
    [Tooltip("Oyuncu suyun icindeyken yurume/yuzme hizi carpani.")]
    public float swimSpeedMultiplier = 0.62f;
    [Tooltip("Oyuncu suyun icinde Space tusuna bastiginda yukari cikma hizi.")]
    public float swimUpSpeed = 5f;
    [Tooltip("Suya dusen oyuncunun dusus hizinin suyun icinde korunan orani.")]
    [Range(0f, 1f)]
    public float swimPlungeRetention = 0.55f;
    [Tooltip("Suya dalis sirasinda ulasilabilecek maksimum asagi yonlu hiz (m/sn).")]
    public float swimMaxPlungeSpeed = 9f;
    [Tooltip("Oyuncu bosta dururken vucudunun ne kadarinin suyun altinda kalacagi (0-1).")]
    [Range(0.3f, 1f)]
    public float swimFloatImmersion = 0.8f;
    [Tooltip("Yuzeyden cikis atlayisinin normal ziplama hizina carpani.")]
    public float swimVaultMultiplier = 1.05f;
    [Tooltip("Yuzeyi yararken yukari hizi yavaslatan direnc katsayisi.")]
    public float swimBreachResistance = 5f;
}
```

### `PropertyGun.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/PropertyGun.cs`

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum InvalidGunActionType
{
    EmptyAbsorbTarget,
    MissingInjectTarget
}

public class PropertyGun : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Nisan isinin cikacagi oyuncu kamerasi.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Etkilesim ve kilitli tutus durumunu takip eden bilesen.")]
    [SerializeField] private PlayerInteraction playerInteraction;
    [Tooltip("Atis sirasinda FOV darbe etkisi uygulanacak oyuncu kontrolcusu.")]
    [SerializeField] private FirstPersonController playerController;
    [Tooltip("Ozellik rengini ve gecis dalgasini gosteren silah cekirdegi renderer.")]
    [SerializeField] private Renderer weaponCoreRenderer;
    [Tooltip("Cekirdek gecis dalgasinin on baslangic noktasi.")]
    [SerializeField] private Transform coreFrontPoint;
    [Tooltip("Cekirdek gecis dalgasinin arka bitis noktasi.")]
    [SerializeField] private Transform coreBackPoint;
    [Tooltip("Absorb, Release ve Electric Tether enerji akislarinin baglandigi namlu ucu noktasi.")]
    [SerializeField] private Transform muzzlePoint;

    [Header("Gun Settings")]
    [Tooltip("Silahin ozellik cekme/birakma menzili.")]
    [SerializeField] private float range = 12f;
    [Tooltip("Silahin hedefleyebilecegi PropertyReceiver nesnelerinin katman maskesi.")]
    [SerializeField] private LayerMask targetMask;
    [Tooltip("Silahta hic ozellik tutulmadiginda cekirdegin alacagi renk.")]
    [SerializeField] private Color emptyCoreColor = new Color(0.2f, 0.2f, 0.25f, 1f);

    [Header("Core Transition")]
    [Tooltip("Cekirdek renk gecisinde kullanilacak shader.")]
    [SerializeField] private Shader transitionShader;
    [Tooltip("Cekirdek renk gecis animasyonunun suresi (saniye).")]
    [SerializeField] private float coreTransitionDuration = 0.35f;
    [Tooltip("Cekirdek gecis dalgasinin parlak kenar genisligi.")]
    [SerializeField] private float coreEdgeWidth = 0.06f;
    [Tooltip("Cekirdekte ozellik varken uygulanacak emisyon gucu.")]
    [SerializeField] private float coreEmissionStrength = 2.2f;

    [Header("Stream Animation")]
    [Tooltip("Absorb ve Release enerji cizgilerinde kullanilacak materyal.")]
    [SerializeField] private Material streamMaterial;
    [Tooltip("Enerji akis cizgisinin ekranda kalma suresi (saniye).")]
    [SerializeField] private float streamDuration = 0.28f;
    [Tooltip("Enerji akis cizgisinin baslangic kalinligi.")]
    [SerializeField] private float streamStartWidth = 0.09f;
    [Tooltip("Enerji akis cizgisinin bitis kalinligi.")]
    [SerializeField] private float streamEndWidth = 0.015f;
    [Tooltip("Enerji akis cizgisinin yukari dogru kavis yuksekligi.")]
    [SerializeField] private float streamArcHeight = 0.18f;
    [Tooltip("Enerji akis cizgisini olusturan segment sayisi.")]
    [SerializeField] private int streamSegments = 18;

    [Header("Electric Tether Effect")]
    [Tooltip("Tutulan nesneye ozel elektrik isininin cikis noktasi. Bos birakilirsa namlu/ortak nokta kullanilir.")]
    [SerializeField] private Transform tetherOriginPoint;
    [Tooltip("Elektrik isini cizgisinde kullanilacak materyal. Bos ise otomatik olusturulur.")]
    [SerializeField] private Material tetherMaterial;
    [Tooltip("Elektrik isininin ana rengi.")]
    [SerializeField] private Color tetherColor = new Color(0.35f, 0.85f, 1f, 1f);
    [Tooltip("Elektrik isininin parlaklik/emisyon carpani.")]
    [SerializeField] private float tetherEmissionIntensity = 2.4f;
    [Tooltip("Elektrik isinini olusturan kirilim/nokta sayisi.")]
    [SerializeField] private int tetherSegments = 24;
    [Tooltip("Elektrik isininin temel kalinligi.")]
    [SerializeField] private float tetherBaseWidth = 0.022f;
    [Tooltip("Elektrik isininin saga/sola ve asagi/yukari titresim genisligi.")]
    [SerializeField] private float jitterAmplitude = 0.045f;
    [Tooltip("Elektrik isininin titresim hizi.")]
    [SerializeField] private float jitterFrequency = 48f;

    [Header("Tether Curve & Spring")]
    [Tooltip("Bagin namlu yonunde ne kadar uzayarak ciktigi (mesafeye oranla).")]
    [SerializeField] private float tetherForwardStrength = 0.45f;
    [Tooltip("S kavisinin ikinci yarisinin ters yone bukulme miktari.")]
    [SerializeField] private float tetherSCurveStrength = 0.6f;
    [Tooltip("Esnek kablo yayinin sertligi. Dusuk deger daha fazla gecikme yaratir.")]
    [SerializeField] private float tetherSpringStiffness = 140f;
    [Tooltip("Esnek kablo yayinin sonumlemesi. Dusuk deger daha fazla salinim yaratir.")]
    [SerializeField] private float tetherSpringDamping = 14f;
    [Tooltip("Bag boyunca ayni anda gorunen enerji dalgasi sayisi.")]
    [SerializeField] private float tetherPulseCount = 2f;
    [Tooltip("Enerji dalgalarinin nesneye dogru akis hizi.")]
    [SerializeField] private float tetherPulseSpeed = 1.8f;

    [Header("Recoil & FOV Juice")]
    [Tooltip("Atis sirasinda namlunun yukari kalkma acisi.")]
    [SerializeField] private float recoilUpAngle = 7f;
    [Tooltip("Atis sirasinda namlunun geri tepme mesafesi.")]
    [SerializeField] private float recoilKickBack = 0.04f;
    [Tooltip("Geri tepmenin normal pozisyona donme hizi.")]
    [SerializeField] private float recoilRecoverySpeed = 14f;
    [Tooltip("Absorb yapildiginda kameraya uygulanan FOV darbesi.")]
    [SerializeField] private float absorbFovImpulse = -4f;
    [Tooltip("Release yapildiginda kameraya uygulanan FOV darbesi.")]
    [SerializeField] private float injectFovImpulse = 6f;

    [Header("Invalid Action Feedback")]
    [Tooltip("Gecersiz aksiyon geri bildiriminin tekrar tetiklenebilmesi icin gereken bekleme suresi (saniye).")]
    [SerializeField] private float invalidFeedbackCooldown = 0.2f;
    [Tooltip("Gecersiz aksiyonda namlu ucunun sag/sola sallanma acisi (derece). Silahin ortasi sabit kalir.")]
    [SerializeField] private float invalidFeedbackPitch = 6f;
    [Tooltip("Gecersiz aksiyonda namlu ucunun sallanma hizi (Hz).")]
    [SerializeField] private float invalidFeedbackFrequency = 9f;
    [Tooltip("Gecersiz aksiyon sallanmasinin sonumlenip bitme suresi (saniye).")]
    [SerializeField] private float invalidFeedbackDuration = 0.28f;
    [Tooltip("Sallanmanin eksen noktasi (silahin ortasi). Bos birakilirsa muzzlePoint ile arka nokta (coreBackPoint, yoksa silah pivotu) arasindaki orta nokta kullanilir.")]
    [SerializeField] private Transform invalidFeedbackPivot;

    public event Action<PropertyDefinition> OnStoredPropertyChanged;
    public event Action<string> OnGunPromptChanged;
    public event Action<InvalidGunActionType> OnInvalidGunAction;

    private PropertyDefinition storedProperty;
    private string currentGunPrompt = string.Empty;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private Vector3 currentRecoilOffset;
    private float currentRecoilPitch;
    private float nextInvalidFeedbackTime;
    private float invalidWobbleStartTime;
    private bool isInvalidWobbleActive;
    private Vector3 wobblePivotLocal;

    private const int MaxRayHits = 32;
    private readonly RaycastHit[] hitBuffer = new RaycastHit[MaxRayHits];

    private Material coreMaterial;
    private Color currentCoreColor;
    private Color startCoreColor;
    private Color targetCoreColor;
    private float currentCoreEmission;
    private float startCoreEmission;
    private float targetCoreEmission;
    private float coreTransitionTimer;
    private bool isCoreTransitioning;
    private bool isCoreTransitionFromBack;

    private GameObject tetherObject;
    private LineRenderer tetherLine;
    private Material runtimeTetherMaterial;
    private LineRenderer tetherCoreLine;
    private Material runtimeTetherCoreMaterial;
    private Vector3 tetherControlA;
    private Vector3 tetherControlB;
    private Vector3 tetherVelocityA;
    private Vector3 tetherVelocityB;
    private bool isTetherSimulated;

    private const int WidthKeyCount = 32;
    private const int GradientKeyCount = 8;
    private readonly Keyframe[] tetherWidthKeys = new Keyframe[WidthKeyCount];
    private readonly GradientColorKey[] tetherColorKeys = new GradientColorKey[GradientKeyCount];
    private readonly GradientAlphaKey[] tetherAlphaKeys = new GradientAlphaKey[GradientKeyCount];
    private readonly AnimationCurve tetherWidthCurve = new AnimationCurve();
    private Gradient tetherGradient;

    private readonly List<GameObject> activeStreamObjects = new List<GameObject>();
    private readonly List<Material> activeStreamMaterials = new List<Material>();

    public PropertyDefinition StoredProperty => storedProperty;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;

        Vector3 pivotWorld = ResolveWobblePivotWorld();
        wobblePivotLocal = Vector3.Scale(transform.InverseTransformPoint(pivotWorld), transform.localScale);

        if (playerController == null && playerInteraction != null)
        {
            playerController = playerInteraction.GetComponent<FirstPersonController>();
        }

        if (transitionShader == null)
        {
            transitionShader = Shader.Find("Physicore-Transfer/PropertyTransition");
        }

        InitializeCoreMaterial();
    }

    private void Start()
    {
        StartCoreTransition(emptyCoreColor, 0f, emptyCoreColor, false, true);
        UpdateGunActionPrompt();
    }

    private void Update()
    {
        UpdateWeaponRecoil();
        UpdateCoreTransition();
        UpdateGunActionPrompt();

        if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked || Mouse.current == null)
        {
            return;
        }

        if (playerInteraction != null && playerInteraction.HasLockedTarget)
        {
            return;
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            TryAbsorbOrSwap();
        }
        else if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryInject();
        }
    }

    private void LateUpdate()
    {
        UpdateElectricTether();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        CleanupAllStreams();
        SetTetherActive(false);
    }

    private void OnDestroy()
    {
        if (runtimeTetherMaterial != null)
        {
            Destroy(runtimeTetherMaterial);
        }

        if (runtimeTetherCoreMaterial != null)
        {
            Destroy(runtimeTetherCoreMaterial);
        }

        if (tetherObject != null)
        {
            Destroy(tetherObject);
        }

        if (coreMaterial != null)
        {
            Destroy(coreMaterial);
        }
    }

    private void EnsureTetherInitialized()
    {
        if (tetherObject != null && tetherLine != null && tetherCoreLine != null)
        {
            return;
        }

        tetherGradient = new Gradient();
        tetherObject = new GameObject($"{gameObject.name}_ElectricTether");
        tetherLine = tetherObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(tetherLine);

        GameObject coreObject = new GameObject("Core");
        coreObject.transform.SetParent(tetherObject.transform, false);
        tetherCoreLine = coreObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(tetherCoreLine);

        runtimeTetherMaterial = CreateEnergyMaterial(tetherMaterial, tetherColor * tetherEmissionIntensity);
        runtimeTetherCoreMaterial = CreateEnergyMaterial(tetherMaterial, Color.Lerp(tetherColor, Color.white, 0.65f) * tetherEmissionIntensity);

        tetherLine.sharedMaterial = runtimeTetherMaterial;
        tetherCoreLine.sharedMaterial = runtimeTetherCoreMaterial;
        tetherObject.SetActive(false);
    }

    private void ConfigureEnergyLine(LineRenderer line)
    {
        line.useWorldSpace = true;
        line.numCapVertices = 6;
        line.numCornerVertices = 4;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    private Material CreateEnergyMaterial(Material template, Color color)
    {
        Material material;
        if (template != null)
        {
            material = new Material(template);
        }
        else
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            material = new Material(shader);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        return material;
    }

    private void SetTetherActive(bool active)
    {
        if (!active)
        {
            isTetherSimulated = false;
        }

        if (tetherObject != null && tetherObject.activeSelf != active)
        {
            tetherObject.SetActive(active);
        }
    }

    private static Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return u * u * u * p0
            + 3f * u * u * t * p1
            + 3f * u * t * t * p2
            + t * t * t * p3;
    }

    private Vector3 ResolveTetherForward()
    {
        if (tetherOriginPoint != null)
        {
            return tetherOriginPoint.forward;
        }

        if (muzzlePoint != null)
        {
            return muzzlePoint.forward;
        }

        return playerCamera != null ? playerCamera.transform.forward : transform.forward;
    }

    private void SimulateSpring(ref Vector3 position, ref Vector3 velocity, Vector3 target, float stiffness, float deltaTime)
    {
        float remaining = Mathf.Min(deltaTime, 0.05f);
        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, 1f / 120f);
            velocity += (target - position) * (stiffness * step);
            velocity *= Mathf.Exp(-tetherSpringDamping * step);
            position += velocity * step;
            remaining -= step;
        }
    }

    private Vector3 ResolveTetherStartPoint()
    {
        if (tetherOriginPoint != null)
        {
            return tetherOriginPoint.position;
        }

        if (muzzlePoint != null)
        {
            return muzzlePoint.position;
        }

        if (playerInteraction != null && playerInteraction.TetherOriginPoint != null)
        {
            return playerInteraction.TetherOriginPoint.position;
        }

        Transform refCam = playerCamera != null ? playerCamera.transform : transform;
        return refCam.position
            + refCam.right * 0.22f
            + refCam.up * -0.18f
            + refCam.forward * 0.45f;
    }

    private void UpdateElectricTether()
    {
        if (playerInteraction == null || !playerInteraction.TryGetHeldGrabWorldPoint(out Vector3 endPoint))
        {
            SetTetherActive(false);
            return;
        }

        EnsureTetherInitialized();
        SetTetherActive(true);

        Transform refCam = playerCamera != null ? playerCamera.transform : transform;
        Vector3 startPoint = ResolveTetherStartPoint();
        float distance = Vector3.Distance(startPoint, endPoint);
        Vector3 forward = ResolveTetherForward();

        Vector3 targetA = startPoint + forward * (distance * tetherForwardStrength);
        Vector3 bend = targetA - Vector3.Lerp(startPoint, endPoint, 1f / 3f);
        bend = Vector3.ProjectOnPlane(bend, (endPoint - startPoint).normalized);
        Vector3 targetB = Vector3.Lerp(startPoint, endPoint, 2f / 3f) - bend * tetherSCurveStrength;

        if (!isTetherSimulated)
        {
            tetherControlA = targetA;
            tetherControlB = targetB;
            tetherVelocityA = Vector3.zero;
            tetherVelocityB = Vector3.zero;
            isTetherSimulated = true;
        }

        SimulateSpring(ref tetherControlA, ref tetherVelocityA, targetA, tetherSpringStiffness * 1.8f, Time.deltaTime);
        SimulateSpring(ref tetherControlB, ref tetherVelocityB, targetB, tetherSpringStiffness, Time.deltaTime);

        float maxLag = Mathf.Max(0.25f, distance * 0.5f);
        tetherControlA = targetA + Vector3.ClampMagnitude(tetherControlA - targetA, maxLag);
        tetherControlB = targetB + Vector3.ClampMagnitude(tetherControlB - targetB, maxLag);

        int count = Mathf.Max(32, tetherSegments * 2);
        tetherLine.positionCount = count;
        tetherCoreLine.positionCount = count;

        float noiseTime = Time.time * jitterFrequency * 0.05f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);
            float envelope = Mathf.Sin(t * Mathf.PI);

            Vector3 point = EvaluateCubicBezier(startPoint, tetherControlA, tetherControlB, endPoint, t);

            float noiseSide = Mathf.PerlinNoise(t * 3f - noiseTime, 0.37f) * 2f - 1f;
            float noiseUp = Mathf.PerlinNoise(0.71f, t * 3f - noiseTime) * 2f - 1f;
            Vector3 offset = (refCam.right * noiseSide + refCam.up * noiseUp) * (jitterAmplitude * envelope);

            tetherLine.SetPosition(i, point + offset);
            tetherCoreLine.SetPosition(i, point + offset * 0.6f);
        }

        UpdateTetherAppearance();
    }

    private float EvaluateTetherNode(float t)
    {
        float startNode = t / 0.09f;
        float endNode = (1f - t) / 0.09f;
        return Mathf.Clamp01(Mathf.Exp(-startNode * startNode) + Mathf.Exp(-endNode * endNode));
    }

    private float EvaluateTetherPulse(float t)
    {
        float wave = 0.5f + 0.5f * Mathf.Sin((t * tetherPulseCount - Time.time * tetherPulseSpeed) * Mathf.PI * 2f);
        return wave * wave * wave;
    }

    private void UpdateTetherAppearance()
    {
        float breathing = 1f + 0.08f * Mathf.Sin(Time.time * 6f);

        for (int i = 0; i < WidthKeyCount; i++)
        {
            float t = (float)i / (WidthKeyCount - 1);
            float node = EvaluateTetherNode(t);
            float width = 0.7f + node * 1.6f + EvaluateTetherPulse(t) * 0.9f * (1f - node);
            tetherWidthKeys[i] = new Keyframe(t, width);
        }

        for (int i = 0; i < WidthKeyCount; i++)
        {
            int previous = Mathf.Max(0, i - 1);
            int next = Mathf.Min(WidthKeyCount - 1, i + 1);
            float slope = (tetherWidthKeys[next].value - tetherWidthKeys[previous].value)
                / (tetherWidthKeys[next].time - tetherWidthKeys[previous].time);
            tetherWidthKeys[i].inTangent = slope;
            tetherWidthKeys[i].outTangent = slope;
        }

        for (int i = 0; i < GradientKeyCount; i++)
        {
            float t = (float)i / (GradientKeyCount - 1);
            float energy = Mathf.Max(EvaluateTetherNode(t), EvaluateTetherPulse(t));
            float brightness = Mathf.Lerp(0.55f, 1f, energy);
            tetherColorKeys[i] = new GradientColorKey(new Color(brightness, brightness, brightness), t);
            tetherAlphaKeys[i] = new GradientAlphaKey(Mathf.Lerp(0.4f, 1f, energy), t);
        }

        tetherWidthCurve.keys = tetherWidthKeys;
        tetherGradient.SetKeys(tetherColorKeys, tetherAlphaKeys);

        tetherLine.widthCurve = tetherWidthCurve;
        tetherLine.widthMultiplier = tetherBaseWidth * 1.6f * breathing;
        tetherLine.colorGradient = tetherGradient;

        tetherCoreLine.widthCurve = tetherWidthCurve;
        tetherCoreLine.widthMultiplier = tetherBaseWidth * 0.45f * breathing;
        tetherCoreLine.colorGradient = tetherGradient;
    }

    private void UpdateGunActionPrompt()
    {
        string nextPrompt = EvaluateGunActionPrompt();
        if (nextPrompt == currentGunPrompt)
        {
            return;
        }

        currentGunPrompt = nextPrompt;
        OnGunPromptChanged?.Invoke(currentGunPrompt);
    }

    private string EvaluateGunActionPrompt()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return string.Empty;
        }

        if (playerInteraction != null && playerInteraction.HasLockedTarget)
        {
            return string.Empty;
        }

        if (!TryGetTargetReceiver(out PropertyReceiver receiver, out _))
        {
            return string.Empty;
        }

        bool gunHasProperty = storedProperty != null && storedProperty.propertyType != ObjectPropertyType.None;
        bool targetHasProperty = receiver.HasProperty;

        if (gunHasProperty && targetHasProperty)
        {
            return LocalizationManager.Get("gun_swap");
        }

        if (!gunHasProperty && targetHasProperty)
        {
            return LocalizationManager.Get("gun_absorb");
        }

        if (gunHasProperty && !targetHasProperty)
        {
            return LocalizationManager.Get("gun_release");
        }

        return string.Empty;
    }

    private void InitializeCoreMaterial()
    {
        if (weaponCoreRenderer == null)
        {
            return;
        }

        coreMaterial = weaponCoreRenderer.material;
        currentCoreColor = emptyCoreColor;
        currentCoreEmission = 0f;

        if (transitionShader != null)
        {
            coreMaterial.shader = transitionShader;
            coreMaterial.SetColor("_BaseColor", emptyCoreColor);
            coreMaterial.SetColor("_TargetColor", emptyCoreColor);
            coreMaterial.SetFloat("_EdgeWidth", coreEdgeWidth);
            coreMaterial.SetFloat("_BaseEmission", 0f);
            coreMaterial.SetFloat("_TargetEmission", 0f);
        }
    }

    private void StartCoreTransition(Color newTargetColor, float newTargetEmission, Color glowColor, bool fromBack = false, bool instant = false)
    {
        if (coreMaterial == null)
        {
            return;
        }

        if (instant || transitionShader == null)
        {
            currentCoreColor = newTargetColor;
            startCoreColor = newTargetColor;
            targetCoreColor = newTargetColor;
            currentCoreEmission = newTargetEmission;
            startCoreEmission = newTargetEmission;
            targetCoreEmission = newTargetEmission;

            coreMaterial.SetColor("_BaseColor", newTargetColor);
            coreMaterial.SetColor("_TargetColor", newTargetColor);
            coreMaterial.SetFloat("_BaseEmission", newTargetEmission);
            coreMaterial.SetFloat("_TargetEmission", newTargetEmission);
            coreMaterial.SetFloat("_TransitionRadius", 0f);
            coreMaterial.SetFloat("_InvertDirection", 0f);
            isCoreTransitioning = false;
            return;
        }

        startCoreColor = currentCoreColor;
        targetCoreColor = newTargetColor;
        startCoreEmission = currentCoreEmission;
        targetCoreEmission = newTargetEmission;
        isCoreTransitionFromBack = fromBack;
        coreTransitionTimer = 0f;
        isCoreTransitioning = true;

        coreMaterial.SetColor("_BaseColor", startCoreColor);
        coreMaterial.SetColor("_TargetColor", targetCoreColor);
        coreMaterial.SetFloat("_BaseEmission", startCoreEmission);
        coreMaterial.SetFloat("_TargetEmission", targetCoreEmission);
        coreMaterial.SetFloat("_InvertDirection", 0f);
        coreMaterial.SetFloat("_TransitionRadius", 0f);
        coreMaterial.SetFloat("_EdgeWidth", coreEdgeWidth);
        coreMaterial.SetColor("_EdgeGlowColor", glowColor);
    }

    private void UpdateCoreTransition()
    {
        if (!isCoreTransitioning || coreMaterial == null || weaponCoreRenderer == null)
        {
            return;
        }

        coreTransitionTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(coreTransitionTimer / Mathf.Max(0.01f, coreTransitionDuration));

        GetCoreEndpoints(out Vector3 frontPos, out Vector3 backPos);
        Vector3 waveOrigin = isCoreTransitionFromBack ? backPos : frontPos;
        Vector3 waveDestination = isCoreTransitionFromBack ? frontPos : backPos;

        float totalDistance = Vector3.Distance(waveOrigin, waveDestination);
        float currentRadius = Mathf.Lerp(0f, totalDistance + coreEdgeWidth, progress);

        coreMaterial.SetVector("_HitPoint", new Vector4(waveOrigin.x, waveOrigin.y, waveOrigin.z, 1f));
        coreMaterial.SetFloat("_TransitionRadius", currentRadius);

        if (progress >= 1f)
        {
            currentCoreColor = targetCoreColor;
            currentCoreEmission = targetCoreEmission;
            coreMaterial.SetColor("_BaseColor", currentCoreColor);
            coreMaterial.SetColor("_TargetColor", currentCoreColor);
            coreMaterial.SetFloat("_BaseEmission", currentCoreEmission);
            coreMaterial.SetFloat("_TargetEmission", currentCoreEmission);
            coreMaterial.SetFloat("_TransitionRadius", 0f);
            isCoreTransitioning = false;
        }
    }

    private void GetCoreEndpoints(out Vector3 frontPos, out Vector3 backPos)
    {
        if (coreFrontPoint != null && coreBackPoint != null)
        {
            frontPos = coreFrontPoint.position;
            backPos = coreBackPoint.position;
            return;
        }

        Transform coreTransform = weaponCoreRenderer.transform;
        Bounds localBounds = weaponCoreRenderer.localBounds;
        Vector3 localAimDir = playerCamera != null
            ? coreTransform.InverseTransformDirection(playerCamera.transform.forward).normalized
            : Vector3.forward;

        Vector3 absDir = new Vector3(Mathf.Abs(localAimDir.x), Mathf.Abs(localAimDir.y), Mathf.Abs(localAimDir.z));
        float halfSpan = Vector3.Dot(localBounds.extents, absDir);

        Vector3 localCenter = localBounds.center;
        frontPos = coreFrontPoint != null
            ? coreFrontPoint.position
            : coreTransform.TransformPoint(localCenter + localAimDir * halfSpan);

        backPos = coreBackPoint != null
            ? coreBackPoint.position
            : coreTransform.TransformPoint(localCenter - localAimDir * halfSpan);
    }

    private Vector3 GetMuzzleWorldPosition()
    {
        if (muzzlePoint != null)
        {
            return muzzlePoint.position;
        }

        if (coreFrontPoint != null)
        {
            return coreFrontPoint.position;
        }

        return transform.position + transform.forward * 0.5f;
    }

    private void SpawnAbsorbStream(Vector3 sourcePoint, Color color)
    {
        StartCoroutine(AnimatePropertyStreamRoutine(sourcePoint, null, color, true));
    }

    private void SpawnReleaseStream(Vector3 targetPoint, Color color)
    {
        StartCoroutine(AnimatePropertyStreamRoutine(GetMuzzleWorldPosition(), targetPoint, color, false));
    }

    private IEnumerator AnimatePropertyStreamRoutine(Vector3 fixedStartPoint, Vector3? fixedEndPoint, Color color, bool pullToMuzzle)
    {
        GameObject streamObject = new GameObject(pullToMuzzle ? "AbsorbStreamEffect" : "ReleaseStreamEffect");
        LineRenderer line = streamObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(line);

        GameObject coreObject = new GameObject("Core");
        coreObject.transform.SetParent(streamObject.transform, false);
        LineRenderer coreLine = coreObject.AddComponent<LineRenderer>();
        ConfigureEnergyLine(coreLine);

        Material runtimeMaterial = CreateEnergyMaterial(streamMaterial, color * coreEmissionStrength);
        Material runtimeCoreMaterial = CreateEnergyMaterial(streamMaterial, Color.Lerp(color, Color.white, 0.65f) * coreEmissionStrength);
        line.sharedMaterial = runtimeMaterial;
        coreLine.sharedMaterial = runtimeCoreMaterial;

        int count = Mathf.Max(24, streamSegments * 2);
        line.positionCount = count;
        coreLine.positionCount = count;

        AnimationCurve widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.05f),
            new Keyframe(0.55f, 0.5f),
            new Keyframe(0.88f, 1.35f),
            new Keyframe(1f, 0.6f));
        line.widthCurve = widthCurve;
        coreLine.widthCurve = widthCurve;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 0f),
                new GradientColorKey(Color.white, 0.85f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.5f, 0.5f),
                new GradientAlphaKey(1f, 0.85f),
                new GradientAlphaKey(0.8f, 1f)
            });
        line.colorGradient = gradient;
        coreLine.colorGradient = gradient;

        activeStreamObjects.Add(streamObject);
        activeStreamMaterials.Add(runtimeMaterial);
        activeStreamMaterials.Add(runtimeCoreMaterial);

        try
        {
            const float tailLength = 0.6f;
            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, streamDuration);
            Vector3 remotePoint = pullToMuzzle ? fixedStartPoint : (fixedEndPoint ?? GetMuzzleWorldPosition());
            Transform refCam = playerCamera != null ? playerCamera.transform : transform;
            Vector3 sideOffset = refCam.right * (UnityEngine.Random.Range(-1f, 1f) * streamArcHeight);

            while (elapsed < duration)
            {
                if (streamObject == null || line == null || coreLine == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float travel = Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.7f) * (1f + tailLength);
                float head = Mathf.Clamp01(travel);
                float tail = Mathf.Clamp01(travel - tailLength);

                Vector3 muzzle = GetMuzzleWorldPosition();
                float distance = Vector3.Distance(muzzle, remotePoint);
                Vector3 controlA = muzzle + ResolveTetherForward() * (distance * tetherForwardStrength);
                Vector3 controlB = Vector3.Lerp(muzzle, remotePoint, 2f / 3f) + Vector3.up * (streamArcHeight * 2f) + sideOffset;

                float widthScale = Mathf.Lerp(streamStartWidth, streamEndWidth, t * t);
                line.widthMultiplier = widthScale;
                coreLine.widthMultiplier = widthScale * 0.35f;

                for (int i = 0; i < count; i++)
                {
                    float flow = Mathf.Lerp(tail, head, (float)i / (count - 1));
                    float curveT = pullToMuzzle ? 1f - flow : flow;
                    Vector3 point = EvaluateCubicBezier(muzzle, controlA, controlB, remotePoint, curveT);
                    line.SetPosition(i, point);
                    coreLine.SetPosition(i, point);
                }

                yield return null;
            }
        }
        finally
        {
            activeStreamObjects.Remove(streamObject);
            activeStreamMaterials.Remove(runtimeMaterial);
            activeStreamMaterials.Remove(runtimeCoreMaterial);

            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
            }

            if (runtimeCoreMaterial != null)
            {
                Destroy(runtimeCoreMaterial);
            }

            if (streamObject != null)
            {
                Destroy(streamObject);
            }
        }
    }

    private void CleanupAllStreams()
    {
        for (int i = activeStreamObjects.Count - 1; i >= 0; i--)
        {
            if (activeStreamObjects[i] != null)
            {
                Destroy(activeStreamObjects[i]);
            }
        }
        activeStreamObjects.Clear();

        for (int i = activeStreamMaterials.Count - 1; i >= 0; i--)
        {
            if (activeStreamMaterials[i] != null)
            {
                Destroy(activeStreamMaterials[i]);
            }
        }
        activeStreamMaterials.Clear();
    }

    private void UpdateWeaponRecoil()
    {
        currentRecoilOffset = Vector3.Lerp(currentRecoilOffset, Vector3.zero, recoilRecoverySpeed * Time.deltaTime);
        currentRecoilPitch = Mathf.Lerp(currentRecoilPitch, 0f, recoilRecoverySpeed * Time.deltaTime);

        // Sallanma, modelin eksenlerinden bagimsiz olarak kamera ekseninde (kamera up) yapilir.
        Quaternion wobble = EvaluateInvalidWobble();
        Vector3 basePosition = initialLocalPosition + currentRecoilOffset;
        Vector3 pivotInParent = initialLocalPosition + initialLocalRotation * wobblePivotLocal;

        transform.localPosition = pivotInParent + wobble * (basePosition - pivotInParent);
        transform.localRotation = wobble * initialLocalRotation * Quaternion.Euler(-currentRecoilPitch, 0f, 0f);
    }

    private void TriggerFireFeedback(float fovPunch)
    {
        currentRecoilPitch = recoilUpAngle;
        currentRecoilOffset = new Vector3(0f, 0.015f, -recoilKickBack);

        if (playerController != null)
        {
            playerController.AddFovImpulse(fovPunch);
        }
    }

    private void TryAbsorbOrSwap()
    {
        bool gunHasProperty = storedProperty != null && storedProperty.propertyType != ObjectPropertyType.None;

        if (!TryGetTargetReceiver(out PropertyReceiver receiver, out Vector3 hitPoint))
        {
            if (!gunHasProperty)
            {
                TriggerInvalidActionFeedback(InvalidGunActionType.EmptyAbsorbTarget);
            }
            return;
        }

        if (!receiver.HasProperty)
        {
            if (!gunHasProperty)
            {
                TriggerInvalidActionFeedback(InvalidGunActionType.EmptyAbsorbTarget);
            }
            return;
        }

        PropertyDefinition extracted = receiver.ExtractProperty(hitPoint);

        if (storedProperty != null)
        {
            receiver.ApplyProperty(storedProperty, hitPoint);
            AudioManager.Play(SfxId.PropertySwap);
        }
        else
        {
            AudioManager.Play(SfxId.GunAbsorb);
        }

        storedProperty = extracted;
        SpawnAbsorbStream(hitPoint, storedProperty.propertyColor);
        StartCoreTransition(storedProperty.propertyColor, coreEmissionStrength, storedProperty.propertyColor, false);
        TriggerFireFeedback(absorbFovImpulse);
        OnStoredPropertyChanged?.Invoke(storedProperty);
        UpdateGunActionPrompt();
        playerInteraction?.RefreshCurrentTargetPrompt();
    }

    private void TryInject()
    {
        if (storedProperty == null || storedProperty.propertyType == ObjectPropertyType.None)
        {
            return;
        }

        if (!TryGetTargetReceiver(out PropertyReceiver receiver, out Vector3 hitPoint))
        {
            TriggerInvalidActionFeedback(InvalidGunActionType.MissingInjectTarget);
            return;
        }

        if (receiver.HasProperty)
        {
            return;
        }

        Color injectedColor = storedProperty.propertyColor;
        receiver.ApplyProperty(storedProperty, hitPoint);
        storedProperty = null;
        AudioManager.Play(SfxId.GunRelease);
        SpawnReleaseStream(hitPoint, injectedColor);
        StartCoreTransition(emptyCoreColor, 0f, injectedColor, true);
        TriggerFireFeedback(injectFovImpulse);
        OnStoredPropertyChanged?.Invoke(null);
        UpdateGunActionPrompt();
        playerInteraction?.RefreshCurrentTargetPrompt();
    }

    private Vector3 ResolveWobblePivotWorld()
    {
        if (invalidFeedbackPivot != null)
        {
            return invalidFeedbackPivot.position;
        }

        // Namlu ucu (muzzlePoint) ile silahin arka noktasinin tam ortasi sabit eksen olur.
        if (muzzlePoint != null)
        {
            Vector3 backPoint = coreBackPoint != null ? coreBackPoint.position : transform.position;
            return Vector3.Lerp(backPoint, muzzlePoint.position, 0.5f);
        }

        return weaponCoreRenderer != null ? weaponCoreRenderer.bounds.center : transform.position;
    }

    private Quaternion EvaluateInvalidWobble()
    {
        if (!isInvalidWobbleActive)
        {
            return Quaternion.identity;
        }

        float duration = Mathf.Max(0.05f, invalidFeedbackDuration);
        float t = Time.unscaledTime - invalidWobbleStartTime;
        if (t >= duration)
        {
            isInvalidWobbleActive = false;
            return Quaternion.identity;
        }

        float envelope = 1f - t / duration;
        envelope *= envelope;
        float phase = t * invalidFeedbackFrequency * Mathf.PI * 2f;
        float yaw = Mathf.Sin(phase) * invalidFeedbackPitch * envelope;

        Vector3 worldUp = playerCamera != null ? playerCamera.transform.up : Vector3.up;
        Vector3 axis = transform.parent != null ? transform.parent.InverseTransformDirection(worldUp) : worldUp;
        return Quaternion.AngleAxis(yaw, axis.normalized);
    }

    private void TriggerInvalidActionFeedback(InvalidGunActionType actionType)
    {
        if (Time.unscaledTime < nextInvalidFeedbackTime)
        {
            return;
        }

        nextInvalidFeedbackTime = Time.unscaledTime + Mathf.Max(0.05f, invalidFeedbackCooldown);
        invalidWobbleStartTime = Time.unscaledTime;
        isInvalidWobbleActive = true;
        AudioManager.Play(SfxId.GunInvalid);
        OnInvalidGunAction?.Invoke(actionType);
    }

    private bool TryGetTargetReceiver(out PropertyReceiver receiver, out Vector3 hitPoint)
    {
        receiver = null;
        hitPoint = Vector3.zero;

        if (playerCamera == null)
        {
            return false;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        int hitCount = Physics.RaycastNonAlloc(ray, hitBuffer, range, targetMask, QueryTriggerInteraction.Collide);
        if (hitCount <= 0)
        {
            return false;
        }

        for (int i = 1; i < hitCount; i++)
        {
            RaycastHit key = hitBuffer[i];
            int j = i - 1;
            while (j >= 0 && hitBuffer[j].distance > key.distance)
            {
                hitBuffer[j + 1] = hitBuffer[j];
                j--;
            }
            hitBuffer[j + 1] = key;
        }

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hitBuffer[i];
            PropertyReceiver candidate = hit.collider.GetComponentInParent<PropertyReceiver>();

            // Manuel trigger'da PropertyReceiver yoksa isin arkasindaki nesnelere gecmeye devam eder
            if (hit.collider.isTrigger && candidate == null)
            {
                continue;
            }

            if (candidate != null)
            {
                receiver = candidate;
                hitPoint = hit.point;
                return true;
            }

            // Kati (non-trigger) ve PropertyReceiver olmayan bir engel varsa arkasini kapatir
            return false;
        }

        return false;
    }
}
```

### `PropertyReceiver.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/PropertyReceiver.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public class PropertyReceiver : MonoBehaviour
{
    private struct MaterialSlot
    {
        public Material material;
        public Color defaultColor;
        public Color currentDisplayedColor;
        public Color startTransitionColor;
        public Color targetTransitionColor;
    }

    [Header("Initial State")]
    [Tooltip("Oyun basladiginda nesnenin sahip olacagi baslangic ozelligi.")]
    [SerializeField] private PropertyDefinition initialProperty;
    [Tooltip("Isaretliyse bu nesne sadece ozellik cekmek (Absorb) icin kullanilir; uzerindeki ozellik fiziksel olarak bu nesnede calismaz.")]
    [SerializeField] private bool isSourceOnly;
    [Tooltip("Is Source Only aktifken isaretliyse ozellik cekildiginde tukenmez (sinirsiz kaynak); isaretsizse tek kullanimliktir.")]
    [SerializeField] private bool infiniteSource;

    [Header("Visual Feedback")]
    [Tooltip("Ozellik renginin uygulanacagi mesh renderer listesi. Bos ise otomatik bulunur.")]
    [SerializeField] private Renderer[] targetRenderers;
    [Tooltip("Ozellik aktifken materyal renginin ozellik rengine boyanip boyanmayacagi.")]
    [SerializeField] private bool tintMaterialOnProperty = true;
    [Range(0f, 1f)]
    [Tooltip("Ozellik renginin nesnenin ana dokusuyla karisma yogunlugu.")]
    [SerializeField] private float propertyTintOpacity = 0.65f;

    [Header("Transition Wave")]
    [Tooltip("Ozellik gecis dalgasi efektinde kullanilacak shader.")]
    [SerializeField] private Shader transitionShader;
    [Tooltip("Renk gecis dalgasinin nesneyi kaplama suresi (saniye).")]
    [SerializeField] private float transitionDuration = 0.3f;
    [Tooltip("Gecis dalgasinin parlayan kenar genisligi.")]
    [SerializeField] private float waveEdgeWidth = 0.5f;

    public event Action OnPropertyChanged;
    public static event Action OnAnyShattered;

    private PropertyDefinition currentProperty;
    private Collider[] objectColliders;
    private PhysicsMaterial[] defaultPhysicsMaterials;
    private readonly List<MaterialSlot> materialSlots = new List<MaterialSlot>();
    private bool isShattered;

    private bool isTransitioning;
    private float transitionTimer;
    private float maxObjectRadius;
    private Vector3 transitionOrigin;
    private bool isExtractingWave;

    public PropertyDefinition CurrentProperty => currentProperty;
    public bool HasProperty => currentProperty != null && currentProperty.propertyType != ObjectPropertyType.None;
    public bool IsSourceOnly => isSourceOnly;
    public bool IsInfiniteSource => isSourceOnly && infiniteSource;
    public bool IsEffectActive => HasProperty && !isSourceOnly;
    public Vector3 TransitionOrigin => transitionOrigin;
    public float TransitionDuration => transitionDuration;
    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        objectColliders = GetComponentsInChildren<Collider>();
        defaultPhysicsMaterials = new PhysicsMaterial[objectColliders.Length];

        for (int i = 0; i < objectColliders.Length; i++)
        {
            defaultPhysicsMaterials[i] = objectColliders[i].sharedMaterial;
        }

        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            targetRenderers = GetComponentsInChildren<Renderer>();
        }

        if (transitionShader == null)
        {
            transitionShader = Shader.Find("Physicore-Transfer/PropertyTransition");
        }

        CacheMaterialSlots();
        ApplyProperty(initialProperty);
    }

    private void Update()
    {
        if (!isTransitioning || materialSlots.Count == 0)
        {
            return;
        }

        transitionTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(transitionTimer / Mathf.Max(0.01f, transitionDuration));
        float eased = 1f - Mathf.Pow(1f - progress, 3f);

        float currentRadius = isExtractingWave
            ? Mathf.Lerp(maxObjectRadius + waveEdgeWidth, 0f, eased)
            : Mathf.Lerp(0f, maxObjectRadius + waveEdgeWidth, eased);

        for (int i = 0; i < materialSlots.Count; i++)
        {
            MaterialSlot slot = materialSlots[i];
            slot.material.SetFloat("_TransitionRadius", currentRadius);

            if (progress >= 1f)
            {
                slot.currentDisplayedColor = slot.targetTransitionColor;
                slot.material.SetColor("_BaseColor", slot.currentDisplayedColor);
                slot.material.SetColor("_TargetColor", slot.currentDisplayedColor);
                slot.material.SetFloat("_TransitionRadius", 0f);
                slot.material.SetFloat("_InvertDirection", 0f);
                materialSlots[i] = slot;
            }
        }

        if (progress >= 1f)
        {
            isTransitioning = false;
        }
    }

    private void CacheMaterialSlots()
    {
        materialSlots.Clear();

        if (targetRenderers == null)
        {
            return;
        }

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer rend = targetRenderers[i];
            if (rend == null || rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer)
            {
                continue;
            }

            Material[] mats = rend.materials;
            for (int j = 0; j < mats.Length; j++)
            {
                Material mat = mats[j];
                if (mat == null)
                {
                    continue;
                }

                Color baseCol = Color.white;
                if (mat.HasProperty("_BaseColor"))
                {
                    baseCol = mat.GetColor("_BaseColor");
                }
                else if (mat.HasProperty("_Color"))
                {
                    baseCol = mat.color;
                }

                Texture baseTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;

                if (transitionShader != null && tintMaterialOnProperty)
                {
                    mat.shader = transitionShader;
                    if (baseTex != null)
                    {
                        mat.SetTexture("_BaseMap", baseTex);
                    }
                    mat.SetColor("_BaseColor", baseCol);
                    mat.SetColor("_TargetColor", baseCol);
                    mat.SetFloat("_EdgeWidth", waveEdgeWidth);
                }

                materialSlots.Add(new MaterialSlot
                {
                    material = mat,
                    defaultColor = baseCol,
                    currentDisplayedColor = baseCol,
                    startTransitionColor = baseCol,
                    targetTransitionColor = baseCol
                });
            }
        }
    }

    public PropertyDefinition ExtractProperty()
    {
        return ExtractProperty(transform.position);
    }

    public PropertyDefinition ExtractProperty(Vector3 hitPoint)
    {
        if (!HasProperty)
        {
            return null;
        }

        PropertyDefinition extracted = currentProperty;

        if (isSourceOnly && infiniteSource)
        {
            StartColorTransition(hitPoint, true, false, extracted.propertyColor);
            return extracted;
        }

        ApplyProperty(null, hitPoint, true);
        return extracted;
    }

    public void ApplyProperty(PropertyDefinition newProperty)
    {
        ApplyProperty(newProperty, transform.position, false, true);
    }

    public void ApplyProperty(PropertyDefinition newProperty, Vector3 hitPoint, bool isExtract = false, bool instant = false)
    {
        Color previousPropertyColor = HasProperty ? currentProperty.propertyColor : Color.white;
        currentProperty = newProperty;

        PhysicsMaterial matToApply = (!isSourceOnly && currentProperty != null) ? currentProperty.physicsMaterial : null;
        for (int i = 0; i < objectColliders.Length; i++)
        {
            if (objectColliders[i] != null)
            {
                objectColliders[i].sharedMaterial = matToApply != null ? matToApply : defaultPhysicsMaterials[i];
            }
        }

        if (!isSourceOnly && currentProperty != null && currentProperty.propertyType == ObjectPropertyType.Slippery)
        {
            WakeNearbyBodiesForSlippery();
        }

        Color glowColor = HasProperty ? currentProperty.propertyColor : previousPropertyColor;
        StartColorTransition(hitPoint, isExtract, instant, glowColor);
        OnPropertyChanged?.Invoke();
    }

    private void WakeNearbyBodiesForSlippery()
    {
        if (objectColliders == null || objectColliders.Length == 0)
        {
            return;
        }

        HashSet<Rigidbody> wokenBodies = new HashSet<Rigidbody>();

        for (int i = 0; i < objectColliders.Length; i++)
        {
            Collider col = objectColliders[i];
            if (col == null)
            {
                continue;
            }

            Bounds bounds = col.bounds;
            bounds.Expand(new Vector3(0.2f, 0.5f, 0.2f));

            Collider[] overlaps = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int j = 0; j < overlaps.Length; j++)
            {
                Rigidbody rb = overlaps[j].attachedRigidbody;
                if (rb == null || rb.isKinematic || !wokenBodies.Add(rb))
                {
                    continue;
                }

                rb.WakeUp();
                rb.AddForce(Physics.gravity * 0.08f, ForceMode.Acceleration);
            }
        }
    }

    private void StartColorTransition(Vector3 hitPoint, bool isExtract, bool instant, Color glowColor)
    {
        if (!tintMaterialOnProperty || materialSlots.Count == 0)
        {
            return;
        }

        if (instant)
        {
            for (int i = 0; i < materialSlots.Count; i++)
            {
                MaterialSlot slot = materialSlots[i];
                Color finalCol = GetBlendedTargetColor(slot.defaultColor);
                slot.currentDisplayedColor = finalCol;
                slot.startTransitionColor = finalCol;
                slot.targetTransitionColor = finalCol;
                slot.material.SetColor("_BaseColor", finalCol);
                slot.material.SetColor("_TargetColor", finalCol);
                slot.material.SetFloat("_TransitionRadius", 0f);
                slot.material.SetFloat("_InvertDirection", 0f);
                materialSlots[i] = slot;
            }
            isTransitioning = false;
            return;
        }

        transitionOrigin = hitPoint;
        isExtractingWave = isExtract;
        maxObjectRadius = CalculateMaxDistanceFromPoint(hitPoint);
        transitionTimer = 0f;
        isTransitioning = true;

        for (int i = 0; i < materialSlots.Count; i++)
        {
            MaterialSlot slot = materialSlots[i];
            Color newTarget = GetBlendedTargetColor(slot.defaultColor);

            slot.startTransitionColor = (isSourceOnly && infiniteSource) ? newTarget : slot.currentDisplayedColor;
            slot.targetTransitionColor = newTarget;

            slot.material.SetColor("_BaseColor", slot.startTransitionColor);
            slot.material.SetColor("_TargetColor", slot.targetTransitionColor);

            if (isExtract)
            {
                slot.material.SetFloat("_InvertDirection", 1f);
                slot.material.SetFloat("_TransitionRadius", maxObjectRadius + waveEdgeWidth);
            }
            else
            {
                slot.material.SetFloat("_InvertDirection", 0f);
                slot.material.SetFloat("_TransitionRadius", 0f);
            }

            slot.material.SetVector("_HitPoint", new Vector4(hitPoint.x, hitPoint.y, hitPoint.z, 1f));
            slot.material.SetFloat("_EdgeWidth", waveEdgeWidth);
            slot.material.SetColor("_EdgeGlowColor", glowColor);
            materialSlots[i] = slot;
        }
    }

    private Color GetBlendedTargetColor(Color defaultCol)
    {
        if (!HasProperty)
        {
            return defaultCol;
        }

        float blendAmount = propertyTintOpacity * currentProperty.propertyColor.a;
        Color blended = Color.Lerp(defaultCol, currentProperty.propertyColor, blendAmount);
        blended.a = defaultCol.a;
        return blended;
    }

    private float CalculateMaxDistanceFromPoint(Vector3 origin)
    {
        Bounds combinedBounds = new Bounds(transform.position, Vector3.one * 0.5f);
        bool hasBounds = false;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
            {
                if (!hasBounds)
                {
                    combinedBounds = targetRenderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(targetRenderers[i].bounds);
                }
            }
        }

        Vector3 min = combinedBounds.min;
        Vector3 max = combinedBounds.max;
        float maxDist = 0f;

        for (int x = 0; x <= 1; x++)
        {
            for (int y = 0; y <= 1; y++)
            {
                for (int z = 0; z <= 1; z++)
                {
                    Vector3 corner = new Vector3(
                        x == 0 ? min.x : max.x,
                        y == 0 ? min.y : max.y,
                        z == 0 ? min.z : max.z
                    );
                    maxDist = Mathf.Max(maxDist, Vector3.Distance(origin, corner));
                }
            }
        }

        return Mathf.Max(0.25f, maxDist);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isSourceOnly)
        {
            return;
        }

        Vector3 impactPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        ApplyImpactForce(collision.relativeVelocity.magnitude, impactPoint);
    }

    public void ApplyImpactForce(float impactSpeed)
    {
        ApplyImpactForce(impactSpeed, transform.position);
    }

    private float nextCrackSfxTime;

    public void ApplyImpactForce(float impactSpeed, Vector3 impactPoint)
    {
        if (isSourceOnly || isShattered || currentProperty == null || currentProperty.propertyType != ObjectPropertyType.Fragile)
        {
            return;
        }

        if (impactSpeed >= currentProperty.breakImpactVelocity)
        {
            Shatter(impactPoint);
        }
        else if (impactSpeed >= currentProperty.breakImpactVelocity * 0.45f && Time.time >= nextCrackSfxTime)
        {
            AudioManager.PlayAt(SfxId.FragileCrack, impactPoint);
            nextCrackSfxTime = Time.time + 0.2f;
        }
    }

    private void Shatter(Vector3 impactPoint)
    {
        isShattered = true;

        if (TryGetComponent(out GrabbableObject grabbable))
        {
            grabbable.Drop(playSound: false);
        }

        if (TryGetComponent(out ShatterEffect shatter))
        {
            shatter.Shatter(impactPoint);
        }

        if (currentProperty.breakEffectPrefab != null)
        {
            Instantiate(currentProperty.breakEffectPrefab, transform.position, Quaternion.identity);
        }

        AudioManager.PlayAt(SfxId.ObjectBreak, impactPoint);
        OnAnyShattered?.Invoke();
        Destroy(gameObject);
    }
}
```

### `RespawnableObject.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/RespawnableObject.cs`

```csharp
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RespawnableObject : MonoBehaviour
{
    private Rigidbody rb;
    private GrabbableObject grabbable;
    private PropertyReceiver propertyReceiver;
    private PropertyDefinition initialProperty;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grabbable = GetComponent<GrabbableObject>();
        propertyReceiver = GetComponent<PropertyReceiver>();
        if (propertyReceiver != null)
        {
            initialProperty = propertyReceiver.CurrentProperty;
        }
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    public void Respawn()
    {
        if (grabbable != null && grabbable.IsHeld)
        {
            grabbable.Drop();
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = initialPosition;
            rb.rotation = initialRotation;
        }

        transform.SetPositionAndRotation(initialPosition, initialRotation);

        if (propertyReceiver != null && propertyReceiver.gameObject.activeInHierarchy && propertyReceiver.CurrentProperty != initialProperty)
        {
            propertyReceiver.ApplyProperty(initialProperty);
        }
    }
}
```

### `ShatterConfig.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/ShatterConfig.cs`

```csharp
using UnityEngine;

[CreateAssetMenu(fileName = "DefaultShatterConfig", menuName = "Physicore-Transfer/Shatter Config")]
public class ShatterConfig : ScriptableObject
{
    [Header("Pieces")]
    [Tooltip("Kirilma aninda etrafa sacilacak maksimum parca sayisi.")]
    public int maxPieces = 12;
    [Tooltip("Olusan kirik parcalarin boyut carpani (1 = normal, 0.5 = yari boyut, 2 = iki kat buyuk).")]
    [Range(0.01f, 3f)] public float pieceScaleMultiplier = 1f;
    [Tooltip("Ortalama bir kirik parcanin fiziksel kutlesi (kg). Hacim bazli kutle aciksa buyuk parcalar bundan agir, kucukler hafif olur.")]
    [Min(0.01f)] public float pieceMass = 0.25f;
    [Tooltip("Aktifken her parcanin kutlesi hacmiyle orantili olur (buyuk parca agir, kucuk parca hafif).")]
    public bool useVolumeBasedMass = true;
    [Tooltip("Aktifken kirik parcalar oyuncunun karakter kontrolcusuyle carpisip takilma yapmaz.")]
    public bool disableCollisionWithPlayer = true;
    [Tooltip("Aktifken kirik parcalar sahnedeki diger kutulara veya birbirine carpip onlari itmez; sadece zemin ve duvarlarla carpisir.")]
    public bool ignoreDynamicRigidbodies = true;

    [Header("Explosion")]
    [Tooltip("Carpma noktasindan parcalara uygulanan disari firlatma hizi (m/sn). Uzaktaki parcalar daha yavas, kucuk parcalar biraz daha hizli firlar.")]
    public float explosionForce = 1.6f;
    [Tooltip("Patlama kuvvetinin etkili olacagi yaricap (metre). Bu mesafede hiz minimuma duser.")]
    public float explosionRadius = 1.8f;
    [Tooltip("Parcalarin yukari dogru sicrama egilimi.")]
    public float upwardModifier = 0.25f;
    [Tooltip("Parcalarin havada donme (tork) hizi carpani.")]
    public float torqueMultiplier = 0.6f;
    [Tooltip("Parcalar arasindaki rastgele hiz farki (0 = hepsi ayni, 0.3 = +-%30).")]
    [Range(0f, 0.8f)] public float speedVariation = 0.25f;
    [Tooltip("Kirilan nesne hareket halindeyse (Rigidbody) parcalar bu hizin ne kadarini devralir (0 = hic, 1 = tamami).")]
    [Range(0f, 1f)] public float inheritVelocity = 0.8f;

    [Header("Surface")]
    [Tooltip("Parcalarin yere carpinca ziplama miktari (0 = hic, 1 = tam sekme).")]
    [Range(0f, 1f)] public float bounciness = 0.2f;
    [Tooltip("Parcalarin surtunmesi. Dusukse kayar, yuksekse hemen durur.")]
    [Range(0f, 1f)] public float friction = 0.6f;

    [Header("Lifetime")]
    [Tooltip("Kirik parcalarin tamamen silinmeden once sahnede kalma suresi (saniye).")]
    public float pieceLifetime = 1.4f;
    [Tooltip("Omrunun sonunda parcalarin kuculerek kaybolma animasyonu suresi (saniye).")]
    public float shrinkDuration = 0.4f;
}
```

### `ShatterEffect.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/ShatterEffect.cs`

```csharp
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShatterEffect : MonoBehaviour
{
    public static event System.Action<ShatterEffect> OnAnyShattered;
    private sealed class ShatterCleanupRunner : MonoBehaviour
    {
        public void Begin(List<GameObject> pieces, float lifetime, float shrinkDuration)
        {
            StartCoroutine(Run(pieces, lifetime, shrinkDuration));
        }

        private IEnumerator Run(List<GameObject> pieces, float lifetime, float shrinkDuration)
        {
            float waitTime = Mathf.Max(0f, lifetime - shrinkDuration);
            if (waitTime > 0f)
            {
                yield return new WaitForSeconds(waitTime);
            }

            Vector3[] initialScales = new Vector3[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                initialScales[i] = pieces[i] != null ? pieces[i].transform.localScale : Vector3.one;
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, shrinkDuration);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = 1f - Mathf.Clamp01(elapsed / duration);

                for (int i = 0; i < pieces.Count; i++)
                {
                    if (pieces[i] != null)
                    {
                        pieces[i].transform.localScale = initialScales[i] * t;
                    }
                }

                yield return null;
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] != null)
                {
                    MeshFilter mf = pieces[i].GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Destroy(mf.sharedMesh);
                    }
                    Destroy(pieces[i]);
                }
            }

            pieces.Clear();
            Destroy(gameObject);
        }
    }

    private struct PolyFace
    {
        public List<Vector3> vertices;
        public Vector3 normal;
    }

    private struct ShardData
    {
        public Mesh mesh;
        public Vector3 localCentroid;
        public float volume;
    }

    private struct DebrisSettings
    {
        public float force;
        public float radius;
        public float upward;
        public float torque;
        public float mass;
        public bool useVolumeMass;
        public float speedVariation;
        public Vector3 inheritedVelocity;
        public float bounciness;
        public float friction;
    }

    [Header("Override Mode")]
    [Tooltip("Isaretliyse DefaultShatterConfig yerine asagidaki bu nesneye ozel ayarlar kullanilir.")]
    [SerializeField] private bool overrideGlobalConfig;

    [Header("Custom Settings (When Override Enabled)")]
    [Tooltip("Kirilma aninda etrafa sacilacak maksimum parca sayisi.")]
    [Range(0, 1000)][SerializeField] private int maxPieces = 12;
    [Tooltip("Olusan kirik parcalarin boyut carpani (1 = normal, 0.5 = yari boyut, 2 = iki kat buyuk).")]
    [Range(0.2f, 3f)][SerializeField] private float pieceScaleMultiplier = 1f;
    [Tooltip("Ortalama bir kirik parcanin fiziksel kutlesi (kg). Hacim bazli kutle aciksa buyuk parcalar bundan agir, kucukler hafif olur.")]
    [Min(0.01f)][SerializeField] private float pieceMass = 0.25f;
    [Tooltip("Aktifken her parcanin kutlesi hacmiyle orantili olur.")]
    [SerializeField] private bool useVolumeBasedMass = true;
    [Tooltip("Aktifken kirik parcalar oyuncunun karakter kontrolcusuyle carpisip takilma yapmaz.")]
    [SerializeField] private bool disablePieceCollisionWithPlayer = true;
    [Tooltip("Aktifken kirik parcalar sahnedeki diger kutulara veya birbirine carpip onlari itmez; sadece zemin ve duvarlarla carpisir.")]
    [SerializeField] private bool ignoreDynamicRigidbodies = true;
    [Tooltip("Carpma noktasindan parcalara uygulanan disari firlatma hizi (m/sn).")]
    [SerializeField] private float explosionForce = 1.6f;
    [Tooltip("Patlama kuvvetinin etkili olacagi yaricap (metre).")]
    [SerializeField] private float explosionRadius = 1.8f;
    [Tooltip("Parcalarin yukari dogru sicrama egilimi.")]
    [SerializeField] private float upwardModifier = 0.25f;
    [Tooltip("Parcalarin havada donme (tork) hizi carpani.")]
    [SerializeField] private float torqueMultiplier = 0.6f;
    [Tooltip("Parcalar arasindaki rastgele hiz farki.")]
    [Range(0f, 0.8f)][SerializeField] private float speedVariation = 0.25f;
    [Tooltip("Kirilan nesne hareket halindeyse parcalar bu hizin ne kadarini devralir.")]
    [Range(0f, 1f)][SerializeField] private float inheritVelocity = 0.8f;
    [Tooltip("Parcalarin yere carpinca ziplama miktari.")]
    [Range(0f, 1f)][SerializeField] private float bounciness = 0.2f;
    [Tooltip("Parcalarin surtunmesi.")]
    [Range(0f, 1f)][SerializeField] private float friction = 0.6f;
    [Tooltip("Kirik parcalarin tamamen silinmeden once sahnede kalma suresi (saniye).")]
    [Min(0.2f)][SerializeField] private float pieceLifetime = 1.4f;
    [Tooltip("Omrunun sonunda parcalarin kuculerek kaybolma animasyonu suresi (saniye).")]
    [Min(0.05f)][SerializeField] private float shrinkDuration = 0.4f;

    private const float MinMassRatio = 0.2f;
    private const float MaxMassRatio = 3f;

    private static ShatterConfig cachedDefaultConfig;
    private static bool searchedDefaultConfig;
    private static PhysicsMaterial shardPhysicsMaterial;

    private ShatterConfig GlobalConfig
    {
        get
        {
            if (!searchedDefaultConfig)
            {
                searchedDefaultConfig = true;
                cachedDefaultConfig = Resources.Load<ShatterConfig>("DefaultShatterConfig");
            }

            return cachedDefaultConfig;
        }
    }

    private static PhysicsMaterial GetShardPhysicsMaterial(float bounce, float fric)
    {
        if (shardPhysicsMaterial == null)
        {
            shardPhysicsMaterial = new PhysicsMaterial("ShatterShard");
            shardPhysicsMaterial.hideFlags = HideFlags.HideAndDontSave;
            shardPhysicsMaterial.frictionCombine = PhysicsMaterialCombine.Average;
            shardPhysicsMaterial.bounceCombine = PhysicsMaterialCombine.Average;
        }

        shardPhysicsMaterial.bounciness = bounce;
        shardPhysicsMaterial.dynamicFriction = fric;
        shardPhysicsMaterial.staticFriction = Mathf.Clamp01(fric + 0.1f);
        return shardPhysicsMaterial;
    }

    public void Shatter(Vector3 impactPoint)
    {
        MeshFilter sourceFilter = GetComponentInChildren<MeshFilter>();
        MeshRenderer sourceRenderer = GetComponentInChildren<MeshRenderer>();

        if (sourceFilter == null || sourceFilter.sharedMesh == null || sourceRenderer == null)
        {
            return;
        }

        ShatterConfig global = overrideGlobalConfig ? null : GlobalConfig;

        int targetMaxPieces = global != null ? global.maxPieces : maxPieces;
        float targetScaleMult = global != null ? global.pieceScaleMultiplier : pieceScaleMultiplier;
        float targetLifetime = global != null ? global.pieceLifetime : pieceLifetime;
        float targetShrink = global != null ? global.shrinkDuration : shrinkDuration;
        bool ignorePlayer = global != null ? global.disableCollisionWithPlayer : disablePieceCollisionWithPlayer;
        bool ignoreDynamics = global != null ? global.ignoreDynamicRigidbodies : ignoreDynamicRigidbodies;
        float inherit = global != null ? global.inheritVelocity : inheritVelocity;

        Vector3 sourceVelocity = Vector3.zero;
        Rigidbody sourceBody = GetComponent<Rigidbody>();
        if (sourceBody == null)
        {
            sourceBody = GetComponentInParent<Rigidbody>();
        }
        if (sourceBody != null && !sourceBody.isKinematic)
        {
            sourceVelocity = sourceBody.linearVelocity;
        }

        DebrisSettings settings = new DebrisSettings
        {
            force = global != null ? global.explosionForce : explosionForce,
            radius = global != null ? global.explosionRadius : explosionRadius,
            upward = global != null ? global.upwardModifier : upwardModifier,
            torque = global != null ? global.torqueMultiplier : torqueMultiplier,
            mass = global != null ? global.pieceMass : pieceMass,
            useVolumeMass = global != null ? global.useVolumeBasedMass : useVolumeBasedMass,
            speedVariation = global != null ? global.speedVariation : speedVariation,
            inheritedVelocity = sourceVelocity * inherit,
            bounciness = global != null ? global.bounciness : bounciness,
            friction = global != null ? global.friction : friction
        };

        // sharedMaterial: .material her kirilmada gereksiz bir materyal kopyasi uretiyordu (bellek sizintisi).
        Material pieceMaterial = sourceRenderer.sharedMaterial;
        int debrisLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (debrisLayer < 0)
        {
            debrisLayer = gameObject.layer;
        }

        CharacterController player = ignorePlayer ? FindAnyObjectByType<CharacterController>() : null;
        Collider[] dynamicColliders = ignoreDynamics ? CollectDynamicColliders() : null;
        Vector3 blastOrigin = impactPoint == Vector3.zero ? transform.position : impactPoint;

        List<GameObject> spawnedPieces = SpawnVoronoiBoxShards(
            sourceFilter,
            targetMaxPieces,
            targetScaleMult,
            pieceMaterial,
            debrisLayer,
            player,
            dynamicColliders,
            blastOrigin,
            settings
        );

        if (spawnedPieces.Count > 1)
        {
            IgnoreSelfPieceCollisions(spawnedPieces);
        }

        if (spawnedPieces.Count > 0)
        {
            GameObject runnerObj = new GameObject("ShatterCleanupRunner");
            ShatterCleanupRunner runner = runnerObj.AddComponent<ShatterCleanupRunner>();
            runner.Begin(spawnedPieces, targetLifetime, targetShrink);
            OnAnyShattered?.Invoke(this);
        }
    }

    private List<GameObject> SpawnVoronoiBoxShards(
        MeshFilter sourceFilter,
        int targetMaxPieces,
        float scaleMultiplier,
        Material pieceMaterial,
        int debrisLayer,
        CharacterController player,
        Collider[] dynamicColliders,
        Vector3 blastOrigin,
        DebrisSettings settings)
    {
        List<GameObject> spawnedPieces = new List<GameObject>();
        Transform meshTransform = sourceFilter.transform;
        Bounds localBounds = sourceFilter.sharedMesh.bounds;
        Vector3 localMin = localBounds.min;
        Vector3 localMax = localBounds.max;
        Vector3 localSize = localBounds.size;

        if (localSize.x < 0.001f || localSize.y < 0.001f || localSize.z < 0.001f)
        {
            return spawnedPieces;
        }

        Vector3 localImpact = meshTransform.InverseTransformPoint(blastOrigin);
        localImpact = new Vector3(
            Mathf.Clamp(localImpact.x, localMin.x, localMax.x),
            Mathf.Clamp(localImpact.y, localMin.y, localMax.y),
            Mathf.Clamp(localImpact.z, localMin.z, localMax.z)
        );

        int seedCount = Mathf.Clamp(targetMaxPieces, 0, 1000);
        List<Vector3> seeds = GenerateFractureSeeds(localBounds, localImpact, seedCount);

        // 1. gecis: butun parcalarin mesh'ini ve hacmini uret.
        List<ShardData> shards = new List<ShardData>(seeds.Count);
        float totalVolume = 0f;

        for (int i = 0; i < seeds.Count; i++)
        {
            List<PolyFace> cellFaces = CreateBoxFaces(localMin, localMax);
            Vector3 seedA = seeds[i];

            for (int j = 0; j < seeds.Count; j++)
            {
                if (i == j)
                {
                    continue;
                }

                Vector3 seedB = seeds[j];
                Vector3 toOther = seedB - seedA;
                float distSq = toOther.sqrMagnitude;
                if (distSq < 0.000001f)
                {
                    continue;
                }

                Vector3 planeNormal = toOther.normalized;
                Vector3 planePoint = (seedA + seedB) * 0.5f;
                cellFaces = ClipConvexPolyhedron(cellFaces, planePoint, planeNormal);

                if (cellFaces.Count < 4)
                {
                    break;
                }
            }

            if (cellFaces.Count < 4)
            {
                continue;
            }

            Mesh shardMesh = BuildShardMeshFromFaces(cellFaces, localBounds, scaleMultiplier, out Vector3 localCentroid, out float volume);
            if (shardMesh == null || shardMesh.vertexCount < 4)
            {
                continue;
            }

            shards.Add(new ShardData { mesh = shardMesh, localCentroid = localCentroid, volume = volume });
            totalVolume += volume;
        }

        if (shards.Count == 0)
        {
            return spawnedPieces;
        }

        float averageVolume = Mathf.Max(0.0000001f, totalVolume / shards.Count);

        // 2. gecis: parcalari sahneye koy, hacme gore kutle ver.
        Quaternion worldRot = meshTransform.rotation;
        Vector3 worldScale = meshTransform.lossyScale;

        for (int i = 0; i < shards.Count; i++)
        {
            ShardData shard = shards[i];
            Vector3 worldPos = meshTransform.TransformPoint(shard.localCentroid);
            float massRatio = settings.useVolumeMass
                ? Mathf.Clamp(shard.volume / averageVolume, MinMassRatio, MaxMassRatio)
                : 1f;

            GameObject piece = CreateDebrisPiece(
                shard.mesh,
                worldPos,
                worldRot,
                worldScale,
                pieceMaterial,
                debrisLayer,
                player,
                dynamicColliders,
                blastOrigin,
                massRatio,
                settings
            );

            spawnedPieces.Add(piece);
        }

        return spawnedPieces;
    }

    private static List<Vector3> GenerateFractureSeeds(Bounds bounds, Vector3 localImpact, int count)
    {
        List<Vector3> seeds = new List<Vector3>(count);
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3 size = bounds.size;

        int thinAxis = 0;
        float minDim = size.x;
        if (size.y < minDim)
        {
            minDim = size.y;
            thinAxis = 1;
        }
        if (size.z < minDim)
        {
            minDim = size.z;
            thinAxis = 2;
        }

        float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        bool isSlab = minDim < maxDim * 0.35f;

        // Gercek kirilmada carpma noktasi cevresinde cok sayida kucuk, uzakta az sayida buyuk parca olusur.
        int clusterCount = Mathf.Max(2, Mathf.RoundToInt(count * 0.5f));
        for (int i = 0; i < count; i++)
        {
            Vector3 p;
            if (i < clusterCount)
            {
                float falloff = Mathf.Pow(Random.value, 1.6f);
                Vector3 jitter = new Vector3(
                    Random.Range(-1f, 1f) * size.x,
                    Random.Range(-1f, 1f) * size.y,
                    Random.Range(-1f, 1f) * size.z
                ) * (0.4f * falloff);
                p = localImpact + jitter;
            }
            else
            {
                p = new Vector3(
                    Random.Range(min.x + size.x * 0.06f, max.x - size.x * 0.06f),
                    Random.Range(min.y + size.y * 0.06f, max.y - size.y * 0.06f),
                    Random.Range(min.z + size.z * 0.06f, max.z - size.z * 0.06f)
                );
            }

            if (isSlab)
            {
                float centerVal = bounds.center[thinAxis] + Random.Range(-0.08f, 0.08f) * size[thinAxis];
                p[thinAxis] = centerVal;
            }

            p.x = Mathf.Clamp(p.x, min.x + size.x * 0.03f, max.x - size.x * 0.03f);
            p.y = Mathf.Clamp(p.y, min.y + size.y * 0.03f, max.y - size.y * 0.03f);
            p.z = Mathf.Clamp(p.z, min.z + size.z * 0.03f, max.z - size.z * 0.03f);
            seeds.Add(p);
        }

        return seeds;
    }

    private static List<PolyFace> CreateBoxFaces(Vector3 min, Vector3 max)
    {
        Vector3 v000 = new Vector3(min.x, min.y, min.z);
        Vector3 v100 = new Vector3(max.x, min.y, min.z);
        Vector3 v110 = new Vector3(max.x, max.y, min.z);
        Vector3 v010 = new Vector3(min.x, max.y, min.z);
        Vector3 v001 = new Vector3(min.x, min.y, max.z);
        Vector3 v101 = new Vector3(max.x, min.y, max.z);
        Vector3 v111 = new Vector3(max.x, max.y, max.z);
        Vector3 v011 = new Vector3(min.x, max.y, max.z);

        return new List<PolyFace>(6)
        {
            new PolyFace { normal = Vector3.right, vertices = new List<Vector3> { v100, v110, v111, v101 } },
            new PolyFace { normal = Vector3.left, vertices = new List<Vector3> { v001, v011, v010, v000 } },
            new PolyFace { normal = Vector3.up, vertices = new List<Vector3> { v010, v011, v111, v110 } },
            new PolyFace { normal = Vector3.down, vertices = new List<Vector3> { v001, v000, v100, v101 } },
            new PolyFace { normal = Vector3.forward, vertices = new List<Vector3> { v101, v111, v011, v001 } },
            new PolyFace { normal = Vector3.back, vertices = new List<Vector3> { v000, v010, v110, v100 } }
        };
    }

    private static List<PolyFace> ClipConvexPolyhedron(List<PolyFace> faces, Vector3 planePoint, Vector3 planeNormal)
    {
        const float eps = 0.0001f;
        List<PolyFace> clippedFaces = new List<PolyFace>(faces.Count + 1);
        List<Vector3> capPoints = new List<Vector3>();

        for (int f = 0; f < faces.Count; f++)
        {
            PolyFace face = faces[f];
            List<Vector3> verts = face.vertices;
            if (verts == null || verts.Count < 3)
            {
                continue;
            }

            List<Vector3> newVerts = new List<Vector3>(verts.Count + 1);
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 current = verts[i];
                Vector3 next = verts[(i + 1) % verts.Count];

                float dCurrent = Vector3.Dot(current - planePoint, planeNormal);
                float dNext = Vector3.Dot(next - planePoint, planeNormal);

                bool currentInside = dCurrent <= eps;
                bool nextInside = dNext <= eps;

                if (currentInside)
                {
                    newVerts.Add(current);
                    if (Mathf.Abs(dCurrent) <= eps)
                    {
                        AddUniquePoint(capPoints, current, 0.0005f);
                    }
                }

                if (currentInside != nextInside)
                {
                    float t = dCurrent / (dCurrent - dNext);
                    Vector3 intersect = Vector3.Lerp(current, next, Mathf.Clamp01(t));
                    newVerts.Add(intersect);
                    AddUniquePoint(capPoints, intersect, 0.0005f);
                }
            }

            if (newVerts.Count >= 3)
            {
                clippedFaces.Add(new PolyFace
                {
                    vertices = newVerts,
                    normal = face.normal
                });
            }
        }

        if (capPoints.Count >= 3)
        {
            SortCapVerticesCCW(capPoints, planeNormal);
            clippedFaces.Add(new PolyFace
            {
                vertices = capPoints,
                normal = planeNormal
            });
        }

        return clippedFaces;
    }

    private static void AddUniquePoint(List<Vector3> points, Vector3 candidate, float tolerance)
    {
        float tolSq = tolerance * tolerance;
        for (int i = 0; i < points.Count; i++)
        {
            if ((points[i] - candidate).sqrMagnitude <= tolSq)
            {
                return;
            }
        }
        points.Add(candidate);
    }

    private static void SortCapVerticesCCW(List<Vector3> points, Vector3 normal)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < points.Count; i++)
        {
            center += points[i];
        }
        center /= points.Count;

        Vector3 refAxis = (points[0] - center).normalized;
        if (refAxis.sqrMagnitude < 0.0001f)
        {
            refAxis = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        }
        Vector3 bitangent = Vector3.Cross(normal, refAxis).normalized;

        points.Sort((a, b) =>
        {
            Vector3 da = a - center;
            Vector3 db = b - center;
            float angleA = Mathf.Atan2(Vector3.Dot(da, bitangent), Vector3.Dot(da, refAxis));
            float angleB = Mathf.Atan2(Vector3.Dot(db, bitangent), Vector3.Dot(db, refAxis));
            return angleA.CompareTo(angleB);
        });
    }

    private static Mesh BuildShardMeshFromFaces(
        List<PolyFace> faces,
        Bounds sourceBounds,
        float scaleMultiplier,
        out Vector3 centroid,
        out float volume)
    {
        centroid = Vector3.zero;
        volume = 0f;
        int totalVerts = 0;
        Vector3 vertexAverage = Vector3.zero;

        for (int f = 0; f < faces.Count; f++)
        {
            List<Vector3> verts = faces[f].vertices;
            for (int v = 0; v < verts.Count; v++)
            {
                vertexAverage += verts[v];
                totalVerts++;
            }
        }

        if (totalVerts < 4)
        {
            return null;
        }

        vertexAverage /= totalVerts;

        // Gercek hacim ve agirlik merkezi: konveks govdenin icindeki bir noktadan tetrahedron toplami.
        // (Eski kod kose ortalamasi kullaniyordu; ortak koseler birden fazla sayildigi icin merkez kayiyordu.)
        float sumVolume = 0f;
        Vector3 weightedCentroid = Vector3.zero;
        for (int f = 0; f < faces.Count; f++)
        {
            List<Vector3> verts = faces[f].vertices;
            if (verts.Count < 3)
            {
                continue;
            }

            Vector3 a = verts[0];
            for (int t = 1; t < verts.Count - 1; t++)
            {
                Vector3 b = verts[t];
                Vector3 c = verts[t + 1];
                float tetraVolume = Mathf.Abs(Vector3.Dot(a - vertexAverage, Vector3.Cross(b - vertexAverage, c - vertexAverage))) / 6f;
                sumVolume += tetraVolume;
                weightedCentroid += tetraVolume * (vertexAverage + a + b + c) * 0.25f;
            }
        }

        if (sumVolume < 1e-9f)
        {
            return null;
        }

        centroid = weightedCentroid / sumVolume;
        volume = sumVolume;

        List<Vector3> meshVertices = new List<Vector3>();
        List<Vector2> meshUVs = new List<Vector2>();
        List<int> meshTriangles = new List<int>();

        Vector3 bMin = sourceBounds.min;
        Vector3 bSize = sourceBounds.size;

        for (int f = 0; f < faces.Count; f++)
        {
            PolyFace face = faces[f];
            List<Vector3> verts = face.vertices;
            if (verts.Count < 3)
            {
                continue;
            }

            int baseIndex = meshVertices.Count;
            for (int v = 0; v < verts.Count; v++)
            {
                Vector3 localPos = verts[v];
                meshVertices.Add((localPos - centroid) * scaleMultiplier);
                meshUVs.Add(ComputeBoxUV(localPos, face.normal, bMin, bSize));
            }

            Vector3 v0 = meshVertices[baseIndex];
            Vector3 v1 = meshVertices[baseIndex + 1];
            Vector3 v2 = meshVertices[baseIndex + 2];
            bool flipWinding = Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), face.normal) < 0f;

            for (int t = 1; t < verts.Count - 1; t++)
            {
                if (flipWinding)
                {
                    meshTriangles.Add(baseIndex);
                    meshTriangles.Add(baseIndex + t + 1);
                    meshTriangles.Add(baseIndex + t);
                }
                else
                {
                    meshTriangles.Add(baseIndex);
                    meshTriangles.Add(baseIndex + t);
                    meshTriangles.Add(baseIndex + t + 1);
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(meshVertices);
        mesh.SetUVs(0, meshUVs);
        mesh.SetTriangles(meshTriangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Vector2 ComputeBoxUV(Vector3 localPos, Vector3 normal, Vector3 bMin, Vector3 bSize)
    {
        Vector3 normPos = new Vector3(
            bSize.x > 0.0001f ? (localPos.x - bMin.x) / bSize.x : 0.5f,
            bSize.y > 0.0001f ? (localPos.y - bMin.y) / bSize.y : 0.5f,
            bSize.z > 0.0001f ? (localPos.z - bMin.z) / bSize.z : 0.5f
        );

        Vector3 absN = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
        if (absN.x >= absN.y && absN.x >= absN.z)
        {
            return new Vector2(normPos.z, normPos.y);
        }
        if (absN.y >= absN.x && absN.y >= absN.z)
        {
            return new Vector2(normPos.x, normPos.z);
        }
        return new Vector2(normPos.x, normPos.y);
    }

    private Collider[] CollectDynamicColliders()
    {
        Rigidbody[] bodies = FindObjectsByType<Rigidbody>();
        List<Collider> result = new List<Collider>();

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody rb = bodies[i];
            if (rb == null || rb.isKinematic || rb.gameObject == gameObject)
            {
                continue;
            }

            Collider[] cols = rb.GetComponentsInChildren<Collider>();
            for (int j = 0; j < cols.Length; j++)
            {
                if (cols[j] != null && cols[j].enabled)
                {
                    result.Add(cols[j]);
                }
            }
        }

        return result.ToArray();
    }

    private static void IgnoreSelfPieceCollisions(List<GameObject> pieces)
    {
        Collider[] pieceColliders = new Collider[pieces.Count];
        for (int i = 0; i < pieces.Count; i++)
        {
            pieceColliders[i] = pieces[i] != null ? pieces[i].GetComponent<Collider>() : null;
        }

        for (int i = 0; i < pieceColliders.Length; i++)
        {
            if (pieceColliders[i] == null)
            {
                continue;
            }

            for (int j = i + 1; j < pieceColliders.Length; j++)
            {
                if (pieceColliders[j] != null)
                {
                    Physics.IgnoreCollision(pieceColliders[i], pieceColliders[j], true);
                }
            }
        }
    }

    private GameObject CreateDebrisPiece(
        Mesh pieceMesh,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Material pieceMaterial,
        int debrisLayer,
        CharacterController player,
        Collider[] dynamicColliders,
        Vector3 blastOrigin,
        float massRatio,
        DebrisSettings settings)
    {
        GameObject piece = new GameObject("ShatterPiece");
        piece.layer = debrisLayer;
        piece.transform.SetPositionAndRotation(position, rotation);
        piece.transform.localScale = scale;

        MeshFilter mf = piece.AddComponent<MeshFilter>();
        mf.sharedMesh = pieceMesh;

        MeshRenderer mr = piece.AddComponent<MeshRenderer>();
        mr.sharedMaterial = pieceMaterial;

        MeshCollider mc = piece.AddComponent<MeshCollider>();
        mc.sharedMesh = pieceMesh;
        mc.convex = true;
        mc.sharedMaterial = GetShardPhysicsMaterial(settings.bounciness, settings.friction);

        Rigidbody rb = piece.AddComponent<Rigidbody>();
        rb.mass = Mathf.Max(0.002f, settings.mass * massRatio);
        rb.maxDepenetrationVelocity = 1.5f;
        // Hafif parcalar havada daha cok yavaslar, agir parcalar daha az.
        rb.linearDamping = Mathf.Lerp(0.6f, 0.25f, Mathf.InverseLerp(MinMassRatio, MaxMassRatio, massRatio));
        rb.angularDamping = 0.6f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        if (player != null)
        {
            Physics.IgnoreCollision(mc, player, true);
        }

        if (dynamicColliders != null)
        {
            for (int i = 0; i < dynamicColliders.Length; i++)
            {
                if (dynamicColliders[i] != null)
                {
                    Physics.IgnoreCollision(mc, dynamicColliders[i], true);
                }
            }
        }

        // Patlama: carpma noktasindan uzaklastikca hiz azalir, kucuk parcalar biraz daha hizli firlar.
        Vector3 offset = position - blastOrigin;
        float dist = offset.magnitude;
        Vector3 dir = dist > 0.0001f ? offset / dist : Random.onUnitSphere;

        float falloff = Mathf.Lerp(1f, 0.2f, Mathf.Clamp01(dist / Mathf.Max(0.01f, settings.radius)));
        float sizeBoost = Mathf.Clamp(Mathf.Pow(massRatio, -0.25f), 0.8f, 1.4f);
        float variation = Random.Range(1f - settings.speedVariation, 1f + settings.speedVariation);
        float speed = settings.force * falloff * sizeBoost * variation;

        Vector3 launch = (dir + Vector3.up * settings.upward) * speed;
        rb.linearVelocity = launch + settings.inheritedVelocity;

        // Kucuk parcalar daha hizli doner.
        float spin = settings.force * settings.torque * Random.Range(0.6f, 1.4f) * Mathf.Clamp(Mathf.Pow(massRatio, -0.33f), 0.7f, 1.6f);
        rb.angularVelocity = Random.onUnitSphere * spin;

        return piece;

        
    }

    
}
```

### `SlidingDoor.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/SlidingDoor.cs`

```csharp
using UnityEngine;

public class SlidingDoor : MonoBehaviour, IActivatable
{
    [Header("Movement Settings")]
    [Tooltip("Kapi acildiginda baslangic konumuna gore gidecegi yon ve mesafe.")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);
    [Tooltip("Kapinin acilma ve kapanma hizi (saniyede birim).")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Trigger Logic")]
    [Tooltip("Kapinin acilmasi icin ayni anda aktif olmasi gereken tetikleyici sayisi.")]
    [SerializeField] private int requiredActivations = 1;

    [Header("Status Light")]
    [Tooltip("Kapinin kilitli veya acik oldugunu gosteren isik/ekran renderer bileseni.")]
    [SerializeField] private Renderer statusLightRenderer;
    [Tooltip("Kapi kilitliyken yanacak renk.")]
    [SerializeField] private Color lockedColor = Color.red;
    [Tooltip("Kapi acildiginda yanacak renk.")]
    [SerializeField] private Color unlockedColor = Color.green;

    private Vector3 closedPosition;
    private Vector3 targetPosition;
    private int currentActivations;
    private Material statusLightMaterial;

    private void Awake()
    {
        closedPosition = transform.position;
        targetPosition = closedPosition;
        if (statusLightRenderer != null)
        {
            statusLightMaterial = statusLightRenderer.material;
        }
        UpdateStatusLight(false);
    }

    private void OnDestroy()
    {
        if (statusLightMaterial != null)
        {
            Destroy(statusLightMaterial);
        }
    }

    private void Update()
    {
        if (transform.position == targetPosition) return;
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
    }

    public void Activate()
    {
        currentActivations++;
        UpdateDoorState();
    }

    public void Deactivate()
    {
        currentActivations = Mathf.Max(0, currentActivations - 1);
        UpdateDoorState();
    }

    private void UpdateDoorState()
    {
        bool isOpen = currentActivations >= requiredActivations;
        Vector3 newTarget = isOpen ? closedPosition + openOffset : closedPosition;
        if (newTarget != targetPosition)
        {
            targetPosition = newTarget;
            AudioManager.PlayAt(isOpen ? SfxId.DoorOpen : SfxId.DoorClose, transform.position);
        }
        UpdateStatusLight(isOpen);
    }

    private void UpdateStatusLight(bool isOpen)
    {
        if (statusLightMaterial == null) return;

        Color targetColor = isOpen ? unlockedColor : lockedColor;
        statusLightMaterial.color = targetColor;

        if (statusLightMaterial.HasProperty("_EmissionColor"))
        {
            statusLightMaterial.SetColor("_EmissionColor", targetColor * 2f);
        }
    }
}
```

### `WaterVolumeEffect.cs`

**Yol:** `Assets/_Project/Scripts/Mechanics/WaterVolumeEffect.cs`

```csharp
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(PropertyReceiver))]
public class WaterVolumeEffect : MonoBehaviour
{
    private const int SplashSlotCount = 4;
    private const int MaxBodyColliders = 16;
    private const int PlayerSampleCount = 7;
    private const float PlayerExitMargin = 0.1f;
    public bool IsWaterActive => isWaterActive;

    private struct SplashSlot
    {
        public Vector3 localPosition;
        public float startTime;
        public float amplitude;
    }

    private static readonly int SloshId = Shader.PropertyToID("_Slosh");
    private static readonly int AgitationId = Shader.PropertyToID("_Agitation");
    private static readonly int ImpactTimesId = Shader.PropertyToID("_ImpactTimes");
    private static readonly int[] ImpactIds =
    {
        Shader.PropertyToID("_Impact0"),
        Shader.PropertyToID("_Impact1"),
        Shader.PropertyToID("_Impact2"),
        Shader.PropertyToID("_Impact3")
    };

    private static readonly int DeformAxisId = Shader.PropertyToID("_DeformAxis");
    private static readonly int DeformAmountId = Shader.PropertyToID("_DeformAmount");
    private static readonly int TransitionProgressId = Shader.PropertyToID("_TransitionProgress");
    private static readonly int TransitionOriginId = Shader.PropertyToID("_TransitionOrigin");
    private static readonly int TransitionRadiusId = Shader.PropertyToID("_TransitionRadius");
    private static readonly int TransitionDirectionId = Shader.PropertyToID("_TransitionDirection");
    private static readonly int BaseBlockColorId = Shader.PropertyToID("_BaseBlockColor");

    [Header("Gecis Efekti")]
    [Tooltip("Kapaliyken dairesel gecis atlanir ve nesne dogrudan su gorunumunde baslar.")]
    [SerializeField] private bool enableWaterTransition = false;
    [Tooltip("Su ozelligi aktarilirken dairesel yayilma gecisinin tamamlanma suresi (sn).")]
    [SerializeField] private float waterTransitionDuration = 0.45f;

    private float transitionTimer;
    private float transitionRadius = 2f;
    private Vector3 transitionOrigin;

    [Header("Carpisma Sekil Degisimi")]
    [Tooltip("Carpma hizina bagli olarak nesnenin ne kadar ezilecegini belirleyen kazanc katsayisi.")]
    [SerializeField] private float collisionSquashGain = 0.055f;
    [Tooltip("Carpisma aninda ulasilabilecek maksimum ezilme ve yanlara yayilma orani.")]
    [SerializeField] private float maxCollisionSquash = 0.38f;
    [Tooltip("Ezilen su kutlesinin eski sekline donme yay sertligi.")]
    [SerializeField] private float deformSpringStiffness = 95f;
    [Tooltip("Sekil degisimi salinimini durduran yay sonumleme katsayisi.")]
    [SerializeField] private float deformSpringDamping = 7.5f;
    [Tooltip("Nesne bir yuzeye temas halinde dururken tabaninin yayilma orani.")]
    [SerializeField] private float restingSpreadSquash = 0.08f;

    private Vector3 deformLocalAxis = Vector3.up;
    private float deformAmount;
    private float deformVelocity;
    private float contactTargetSquash;

    [Header("Visuals")]
    [Tooltip("Su ozelligi aktif oldugunda uygulanacak ozel su shader'i.")]
    [SerializeField] private Shader waterShader;
    [Tooltip("Suyun sig ve aydinlik bolgelerindeki ana rengi.")]
    [SerializeField] private Color shallowColor = new Color(0.15f, 0.78f, 0.95f, 0.42f);
    [Tooltip("Suyun derin ve egik acili kenarlarindaki koyu rengi.")]
    [SerializeField] private Color deepColor = new Color(0.04f, 0.35f, 0.68f, 0.68f);
    [Tooltip("Kenar kopugu ve dalga tepelerindeki parlama rengi.")]
    [SerializeField] private Color foamColor = new Color(0.85f, 0.97f, 1f, 0.85f);
    [Tooltip("Oyuncu kamerasi suyun altindayken ekrana uygulanan renk filtresi.")]
    [SerializeField] private Color underwaterTint = new Color(0.08f, 0.52f, 0.78f, 0.28f);

    [Header("Fizik")]
    [Tooltip("Hizin karesiyle artan direnc. Suya hizli carpan nesneyi daha sert frenler.")]
    [SerializeField] private float quadraticDrag = 0.6f;
    [Tooltip("Dikey sonumleme carpani. Yuksek deger yuzeyde ziplamayi daha cabuk durdurur.")]
    [SerializeField] private float verticalDamping = 1.4f;
    [Tooltip("Aciksa agir nesneler batar (Arsimet). Kutlelerin buna gore ayarlanmasi gerekir.")]
    [SerializeField] private bool massAffectsBuoyancy = false;
    [Tooltip("Kutle / hacim bu degeri gecerse nesne batar.")]
    [SerializeField] private float waterDensity = 10f;
    [Tooltip("Bu hizin altindaki ve denge noktasina yakin nesneler ek olarak sonumlenir (m/sn).")]
    [SerializeField] private float settleSpeed = 0.15f;
    [Tooltip("Denge noktasindaki nesnelerin mikro titresimini bitiren sonumleme hizi.")]
    [SerializeField] private float settleDamping = 6f;

    [Header("Sicrama ve Dalga")]
    [Tooltip("Sicrama genliginin doygunluga ulastigi referans kinetik enerji (Joule).")]
    [SerializeField] private float splashEnergyReference = 60f;
    [Tooltip("Oyuncunun sicrama hesabinda kullanilan etkin kutlesi.")]
    [SerializeField] private float playerSplashMass = 8f;
    [Tooltip("Sicrama olusturmak icin gereken minimum giris hizi (m/sn).")]
    [SerializeField] private float minSplashSpeed = 1f;
    [Tooltip("En guclu sicramanin yuzeyde olusturdugu maksimum dalga yuksekligi (metre).")]
    [SerializeField] private float maxSplashHeight = 0.12f;
    [Tooltip("Sicramanin _Agitation degerine ekledigi katki.")]
    [SerializeField] private float splashAgitationGain = 0.9f;
    [Tooltip("Sicrama kaynakli agitasyonun saniyedeki sonumlenme hizi.")]
    [SerializeField] private float agitationDecay = 1.8f;
    [Tooltip("Oyuncu hizla sudan ciktiginda olusan sicramanin giris sicramasina orani.")]
    [SerializeField, Range(0f, 1f)] private float exitSplashScale = 0.5f;
    [Tooltip("Carpma halkalarinin su yuzeyinde disari dogru yayilma hizi (m/sn).")]
    [SerializeField] private float rippleSpeed = 2.4f;
    [Tooltip("Carpma halkalarinin dalga sikligi (frekansi).")]
    [SerializeField] private float rippleFrequency = 8f;
    [Tooltip("Carpma halkalarinin zamana bagli sonumlenme hizi.")]
    [SerializeField] private float rippleDecay = 1.2f;
    [Tooltip("Carpma halkalarinin merkezden uzaklastikca zayiflama orani.")]
    [SerializeField] private float rippleSpread = 0.9f;
    [Tooltip("Carpma dalga paketinin keskinlik ve genislik katsayisi.")]
    [SerializeField] private float rippleSharpness = 2.4f;
    [Tooltip("Bir sicrama halkasinin sahnede aktif kalma suresi (sn).")]
    [SerializeField] private float rippleLifetime = 3.5f;

    [Header("Calkalanma")]
    [Tooltip("Calkalanan suyun merkez konumuna geri donme yay sertligi.")]
    [SerializeField] private float sloshStiffness = 60f;
    [Tooltip("Calkalanma salinimini yavaslatan sonumleme katsayisi.")]
    [SerializeField] private float sloshDamping = 4f;
    [Tooltip("Kasanin ani ivmelenmelerine suyun verdigi calkalanma tepkisi.")]
    [SerializeField] private float sloshResponse = 0.6f;
    [Tooltip("Suyun kasa icinde maksimum kayabilecegi mesafe siniri (metre).")]
    [SerializeField] private float maxSlosh = 0.18f;
    [Tooltip("Tasinirken kasanin egilmesiyle suyun egim yonune kayma miktari.")]
    [SerializeField] private float tiltSlosh = 0.3f;
    [Tooltip("Donme hizinin calkalanmaya katkisini belirleyen kaldirac kolu (metre).")]
    [SerializeField] private float rotationSloshCoupling = 0.5f;
    [Tooltip("Tasinan kasanin dogrusal hizinin agitasyona katkisi.")]
    [SerializeField] private float carryLinearAgitation = 0.04f;
    [Tooltip("Tasinan kasanin acisal hizinin agitasyona katkisi.")]
    [SerializeField] private float carryAngularAgitation = 0.05f;
    [Tooltip("Kasa kavranirken suyun asagi dogru geride kalma miktari.")]
    [SerializeField] private float pickupSloshKick = 0.5f;
    [Tooltip("Kasa kavranirken olusan anlik agitasyon.")]
    [SerializeField] private float pickupAgitation = 0.35f;
    [Tooltip("Birakilan kasanin tekrar su haline donmeden once durgun kalmasi gereken sure (sn).")]
    [SerializeField] private float restDelay = 0.4f;
    [Tooltip("Modelin her ucgeni 4'e kac kez bolunecek. Mesh'te Read/Write acik olmali.")]
    [SerializeField, Range(0, 4)] private int meshSubdivisions = 3;

    private bool isSolid;
    private float restTimer;
    private Vector3 lastPosition, smoothVelocity, slosh, sloshVelocity, lastEffectiveVelocity, smoothAngularVelocity;
    private Quaternion lastRotation = Quaternion.identity;
    private float impactAgitation, carryAgitation, currentAgitation;
    private readonly List<MeshFilter> swappedFilters = new List<MeshFilter>();
    private readonly List<Mesh> originalMeshes = new List<Mesh>();

    private readonly SplashSlot[] splashSlots = new SplashSlot[SplashSlotCount];
    private readonly Vector4[] splashWorld = new Vector4[SplashSlotCount];
    private Vector4 splashTimes = new Vector4(-1000f, -1000f, -1000f, -1000f);
    private int splashCursor;

    private float waveSpeed = 1.6f;
    private float waveScale = 4.5f;
    private float waveStrength = 0.035f;

    private PropertyReceiver receiver;
    private GrabbableObject grabbable;
    private Rigidbody rb;
    private Collider[] volumeColliders;
    private Renderer[] renderers;
    private bool[] originalTriggerStates;
    private Material[][] originalSharedMaterials;
    private readonly List<Material> runtimeWaterMaterials = new List<Material>();

    private bool wasKinematic;
    private bool isWaterActive;
    private bool isPlayerInside;
    private bool ignoringPlayer;
    private float nextBodySplashSfxTime;

    private HashSet<Rigidbody> processedBodies = new HashSet<Rigidbody>();
    private HashSet<Rigidbody> previousBodies = new HashSet<Rigidbody>();
    private readonly Collider[] overlapBuffer = new Collider[64];
    private readonly List<Collider> bodyColliders = new List<Collider>(8);
    private readonly Collider[] usableColliders = new Collider[MaxBodyColliders];
    private readonly float[] colliderVolumes = new float[MaxBodyColliders];
    private FirstPersonController cachedPlayer;
    private CharacterController cachedPlayerController;
    private Camera cachedPlayerCamera;

    private static Image underwaterOverlayImage;
    private static WaterVolumeEffect activeCameraWater;

    private void Awake()
    {
        receiver = GetComponent<PropertyReceiver>();
        grabbable = GetComponent<GrabbableObject>();
        rb = GetComponent<Rigidbody>();
        volumeColliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();

        if (waterShader == null)
        {
            waterShader = Shader.Find("Physicore-Transfer/StylizedWater");
        }

        originalTriggerStates = new bool[volumeColliders.Length];
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            originalTriggerStates[i] = volumeColliders[i].isTrigger;
        }

        originalSharedMaterials = new Material[renderers.Length][];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                originalSharedMaterials[i] = renderers[i].sharedMaterials;
            }
        }
    }

    private void OnEnable()
    {
        if (receiver != null)
        {
            receiver.OnPropertyChanged += SyncWaterState;
        }
        SyncWaterState();
    }

    private void OnDisable()
    {
        if (receiver != null)
        {
            receiver.OnPropertyChanged -= SyncWaterState;
        }
        SetPlayerCollisionIgnored(false);
        DisableWaterState();
    }

    private void OnDestroy()
    {
        CleanupRuntimeMaterials();
    }

    private void SyncWaterState()
    {
        bool shouldBeActive = receiver != null
            && receiver.IsEffectActive
            && receiver.CurrentProperty.propertyType == ObjectPropertyType.Water;

        if (shouldBeActive && !isWaterActive)
        {
            EnableWaterState();
        }
        else if (!shouldBeActive && isWaterActive)
        {
            DisableWaterState();
        }
    }

    private void EnableWaterState()
    {
        isWaterActive = true;
        isSolid = false;
        lastPosition = transform.position;
        lastRotation = transform.rotation;
        smoothVelocity = slosh = sloshVelocity = lastEffectiveVelocity = smoothAngularVelocity = Vector3.zero;
        impactAgitation = carryAgitation = currentAgitation = 0f;
        System.Array.Clear(splashSlots, 0, splashSlots.Length);
        System.Array.Clear(splashWorld, 0, splashWorld.Length);
        splashTimes = new Vector4(-1000f, -1000f, -1000f, -1000f);
        splashCursor = 0;
        deformLocalAxis = Vector3.up;
        deformAmount = 0f;
        deformVelocity = 0f;
        contactTargetSquash = 0f;
        SubdivideMeshes();

        InteractableOutline outline = GetComponentInParent<InteractableOutline>();
        if (outline == null)
        {
            outline = GetComponentInChildren<InteractableOutline>();
        }
        if (outline != null)
        {
            outline.SetOutline(false);
        }

        if (rb != null)
        {
            wasKinematic = rb.isKinematic;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] != null)
            {
                volumeColliders[i].isTrigger = true;
            }
        }

        Color baseBlockColor = new Color(0.75f, 0.75f, 0.78f, 1f);
        if (originalSharedMaterials.Length > 0 && originalSharedMaterials[0] != null && originalSharedMaterials[0].Length > 0 && originalSharedMaterials[0][0] != null)
        {
            Material origMat = originalSharedMaterials[0][0];
            if (origMat.HasProperty("_BaseColor"))
            {
                baseBlockColor = origMat.GetColor("_BaseColor");
            }
            else if (origMat.HasProperty("_Color"))
            {
                baseBlockColor = origMat.color;
            }
        }

        ApplyWaterMaterials();

        float duration = receiver != null ? receiver.TransitionDuration : waterTransitionDuration;
        waterTransitionDuration = Mathf.Max(0.05f, duration);
        transitionTimer = enableWaterTransition ? 0f : waterTransitionDuration;
        transitionOrigin = receiver != null && receiver.IsTransitioning
            ? receiver.TransitionOrigin
            : transform.position;
        transitionRadius = CalculateMaxRadiusFromOrigin(transitionOrigin);

        for (int i = 0; i < runtimeWaterMaterials.Count; i++)
        {
            Material mat = runtimeWaterMaterials[i];
            if (mat == null)
            {
                continue;
            }

            mat.SetColor(BaseBlockColorId, baseBlockColor);
            mat.SetFloat(TransitionProgressId, enableWaterTransition ? 0f : 1f);
            mat.SetVector(TransitionOriginId, transitionOrigin);
            mat.SetFloat(TransitionRadiusId, transitionRadius);
            mat.SetFloat(TransitionDirectionId, 1f);
        }
    }

    private void DisableWaterState()
    {
        if (!isWaterActive)
        {
            return;
        }

        isWaterActive = false;

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] != null)
            {
                volumeColliders[i].isTrigger = originalTriggerStates[i];
            }
        }

        RestoreOriginalMaterials();
        RestoreMeshes();

        if (rb != null && !isSolid && (grabbable == null || !grabbable.IsHeld))
        {
            rb.isKinematic = wasKinematic;
        }

        processedBodies.Clear();
        previousBodies.Clear();
        isSolid = false;
        LeaveWater();
    }

    private void LeaveWater()
    {
        if (isPlayerInside && cachedPlayer != null)
        {
            cachedPlayer.SetWaterState(false, null);
        }
        isPlayerInside = false;

        if (activeCameraWater == this)
        {
            activeCameraWater = null;
            SetUnderwaterOverlay(false, Color.clear);
        }
    }

    public void PrepareForPickup()
    {
        if (!isWaterActive)
        {
            return;
        }

        if (!isSolid)
        {
            AudioManager.PlayAt(SfxId.WaterSolidify, transform.position);
        }

        SetSolid(true);
        sloshVelocity += Vector3.down * pickupSloshKick;
        impactAgitation = Mathf.Max(impactAgitation, pickupAgitation);
    }

    private void SetSolid(bool solid)
    {
        isSolid = solid;
        restTimer = 0f;

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            if (volumeColliders[i] != null)
            {
                volumeColliders[i].isTrigger = solid ? originalTriggerStates[i] : true;
            }
        }

        if (rb != null)
        {
            if (!solid && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = !solid;
            if (solid)
            {
                rb.WakeUp();
            }
        }

        if (solid)
        {
            LeaveWater();
        }
        else
        {
            SetPlayerCollisionIgnored(false);
            previousBodies.Clear();
        }
    }

    private void ApplyWaterMaterials()
    {
        if (waterShader == null)
        {
            return;
        }

        CleanupRuntimeMaterials();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rend = renderers[i];
            if (rend == null || rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer)
            {
                continue;
            }

            int count = rend.sharedMaterials.Length;
            MeshFilter filter = rend.GetComponent<MeshFilter>();
            Bounds local = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds
                : new Bounds(Vector3.zero, Vector3.one);
            Material[] waterMats = new Material[count];
            for (int j = 0; j < count; j++)
            {
                Material mat = new Material(waterShader);
                mat.SetColor("_ShallowColor", shallowColor);
                mat.SetColor("_DeepColor", deepColor);
                mat.SetColor("_FoamColor", foamColor);
                mat.SetVector("_BoundsCenter", local.center);
                mat.SetVector("_BoundsExtents", local.extents);
                mat.SetFloat("_ImpactSpeed", rippleSpeed);
                mat.SetFloat("_ImpactFrequency", rippleFrequency);
                mat.SetFloat("_ImpactDecay", rippleDecay);
                mat.SetFloat("_ImpactSpread", rippleSpread);
                mat.SetFloat("_ImpactSharpness", rippleSharpness);
                mat.SetVector(ImpactTimesId, splashTimes);
                waterMats[j] = mat;
                runtimeWaterMaterials.Add(mat);
            }

            rend.sharedMaterials = waterMats;
        }

        if (runtimeWaterMaterials.Count > 0)
        {
            Material first = runtimeWaterMaterials[0];
            waveSpeed = first.GetFloat("_WaveSpeed");
            waveScale = first.GetFloat("_WaveScale");
            waveStrength = first.GetFloat("_WaveStrength");
        }
    }

    private void RestoreOriginalMaterials()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && originalSharedMaterials[i] != null)
            {
                renderers[i].sharedMaterials = originalSharedMaterials[i];
            }
        }

        CleanupRuntimeMaterials();
    }

    private void CleanupRuntimeMaterials()
    {
        for (int i = 0; i < runtimeWaterMaterials.Count; i++)
        {
            if (runtimeWaterMaterials[i] != null)
            {
                Destroy(runtimeWaterMaterials[i]);
            }
        }
        runtimeWaterMaterials.Clear();
    }

    private void Update()
    {
        if (!isWaterActive)
        {
            return;
        }

        bool held = grabbable != null && grabbable.IsHeld;

        if (held && !isSolid)
        {
            SetSolid(true);
        }
        else if (!held && isSolid)
        {
            if (rb != null && rb.isKinematic)
            {
                rb.isKinematic = false;
            }

            bool resting = rb == null
                || (rb.linearVelocity.sqrMagnitude < 0.01f && rb.angularVelocity.sqrMagnitude < 0.04f);
            restTimer = resting ? restTimer + Time.deltaTime : 0f;
            if (restTimer > restDelay)
            {
                SetSolid(false);
            }
        }

        if (!isSolid)
        {
            CheckPlayerSubmersion();
        }
    }

    private void LateUpdate()
    {
        if (!isWaterActive)
        {
            return;
        }

        float frameDelta = Time.deltaTime;
        if (frameDelta <= 0.0001f)
        {
            return;
        }

        float dt = Mathf.Min(frameDelta, 0.033f);

        Vector3 rawVelocity = Vector3.ClampMagnitude((transform.position - lastPosition) / frameDelta, 40f);
        lastPosition = transform.position;

        Vector3 rawAngular = Vector3.ClampMagnitude(
            ExtractAngularVelocity(transform.rotation * Quaternion.Inverse(lastRotation), frameDelta), 30f);
        lastRotation = transform.rotation;

        float follow = 1f - Mathf.Exp(-20f * dt);
        smoothVelocity = Vector3.Lerp(smoothVelocity, rawVelocity, follow);
        smoothAngularVelocity = Vector3.Lerp(smoothAngularVelocity, rawAngular, follow);

        Vector3 effectiveVelocity = smoothVelocity
            + Vector3.Cross(smoothAngularVelocity, transform.up) * rotationSloshCoupling;
        Vector3 velocityChange = Vector3.ClampMagnitude(effectiveVelocity - lastEffectiveVelocity, 3f);
        lastEffectiveVelocity = effectiveVelocity;

        Vector3 restOffset = isSolid
            ? Vector3.ClampMagnitude(Vector3.ProjectOnPlane(transform.up, Vector3.up) * tiltSlosh, maxSlosh)
            : Vector3.zero;

        sloshVelocity -= velocityChange * sloshResponse;
        sloshVelocity += (-(slosh - restOffset) * sloshStiffness - sloshVelocity * sloshDamping) * dt;
        slosh += sloshVelocity * dt;

        if (slosh.sqrMagnitude > maxSlosh * maxSlosh)
        {
            slosh = Vector3.ClampMagnitude(slosh, maxSlosh);
            Vector3 outward = slosh.normalized;
            float outwardSpeed = Vector3.Dot(sloshVelocity, outward);
            if (outwardSpeed > 0f)
            {
                sloshVelocity -= outward * outwardSpeed;
            }
        }

        float carryTarget = isSolid
            ? Mathf.Clamp01(smoothVelocity.magnitude * carryLinearAgitation
                + smoothAngularVelocity.magnitude * carryAngularAgitation)
            : 0f;
        carryAgitation = Mathf.Lerp(carryAgitation, carryTarget, 1f - Mathf.Exp(-(carryTarget > carryAgitation ? 10f : 3f) * dt));
        impactAgitation *= Mathf.Exp(-agitationDecay * dt);

        float sloshAgitation = Mathf.Clamp01(sloshVelocity.magnitude + slosh.magnitude * 4f);
        float targetAgitation = Mathf.Clamp01(sloshAgitation + carryAgitation + impactAgitation);
        currentAgitation = Mathf.Lerp(currentAgitation, targetAgitation,
            1f - Mathf.Exp(-(targetAgitation > currentAgitation ? 14f : 4f) * dt));

        float now = Time.timeSinceLevelLoad;
        for (int i = 0; i < SplashSlotCount; i++)
        {
            SplashSlot slot = splashSlots[i];
            bool live = slot.amplitude > 0f && now - slot.startTime < rippleLifetime;
            if (live)
            {
                Vector3 world = transform.TransformPoint(slot.localPosition);
                splashWorld[i] = new Vector4(world.x, world.y, world.z, slot.amplitude);
            }
            else
            {
                splashWorld[i] = Vector4.zero;
            }
            splashTimes[i] = slot.startTime;
        }

        float deformForce = (contactTargetSquash - deformAmount) * deformSpringStiffness - deformVelocity * deformSpringDamping;
        deformVelocity += deformForce * dt;
        deformAmount = Mathf.Clamp(deformAmount + deformVelocity * dt, -maxCollisionSquash, maxCollisionSquash);
        contactTargetSquash = 0f;

        if (transitionTimer < waterTransitionDuration)
        {
            transitionTimer += dt;
        }
        float transitionProgress = enableWaterTransition && waterTransitionDuration > 0.001f
            ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionTimer / waterTransitionDuration))
            : 1f;

        for (int i = 0; i < runtimeWaterMaterials.Count; i++)
        {
            Material mat = runtimeWaterMaterials[i];
            if (mat == null)
            {
                continue;
            }

            mat.SetVector(SloshId, slosh);
            mat.SetFloat(AgitationId, currentAgitation);
            mat.SetVector(ImpactTimesId, splashTimes);
            mat.SetVector(DeformAxisId, deformLocalAxis);
            mat.SetFloat(DeformAmountId, deformAmount);
            mat.SetFloat(TransitionProgressId, transitionProgress);
            for (int s = 0; s < SplashSlotCount; s++)
            {
                mat.SetVector(ImpactIds[s], splashWorld[s]);
            }
        }
    }
    private static Vector3 ExtractAngularVelocity(Quaternion delta, float dt)
    {
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
        {
            angle -= 360f;
        }

        if (Mathf.Abs(angle) < 0.01f || float.IsNaN(axis.x) || float.IsInfinity(axis.x))
        {
            return Vector3.zero;
        }

        return axis.normalized * (angle * Mathf.Deg2Rad / dt);
    }

    private void SubdivideMeshes()
    {
        foreach (Renderer rend in renderers)
        {
            MeshFilter filter = rend != null ? rend.GetComponent<MeshFilter>() : null;
            if (filter == null || filter.sharedMesh == null)
            {
                continue;
            }

            Mesh source = filter.sharedMesh;
            if (!source.isReadable)
            {
                Debug.LogWarning(source.name + ": Import Settings'te Read/Write ac, yoksa dalga gorunmez.", this);
                continue;
            }

            swappedFilters.Add(filter);
            originalMeshes.Add(source);
            filter.sharedMesh = Subdivide(source, meshSubdivisions);
        }
    }

    private void RestoreMeshes()
    {
        for (int i = 0; i < swappedFilters.Count; i++)
        {
            if (swappedFilters[i] != null)
            {
                Destroy(swappedFilters[i].sharedMesh);
                swappedFilters[i].sharedMesh = originalMeshes[i];
            }
        }
        swappedFilters.Clear();
        originalMeshes.Clear();
    }

    private static Mesh Subdivide(Mesh source, int levels)
    {
        var vertices = new List<Vector3>(source.vertices);
        var normals = new List<Vector3>(source.normals);
        var submeshes = new List<int>[source.subMeshCount];
        for (int s = 0; s < submeshes.Length; s++)
        {
            submeshes[s] = new List<int>(source.GetTriangles(s));
        }

        int Mid(int a, int b)
        {
            vertices.Add((vertices[a] + vertices[b]) * 0.5f);
            normals.Add((normals[a] + normals[b]).normalized);
            return vertices.Count - 1;
        }

        for (int level = 0; level < levels; level++)
        {
            for (int s = 0; s < submeshes.Length; s++)
            {
                List<int> old = submeshes[s];
                var next = new List<int>(old.Count * 4);
                for (int i = 0; i < old.Count; i += 3)
                {
                    int a = old[i], b = old[i + 1], c = old[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                submeshes[s] = next;
            }
        }

        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.subMeshCount = submeshes.Length;
        for (int s = 0; s < submeshes.Length; s++)
        {
            mesh.SetTriangles(submeshes[s], s);
        }
        mesh.RecalculateBounds();
        return mesh;
    }

    private bool EnsurePlayer()
    {
        if (cachedPlayer == null)
        {
            cachedPlayer = FindAnyObjectByType<FirstPersonController>();
            if (cachedPlayer != null)
            {
                cachedPlayerController = cachedPlayer.GetComponent<CharacterController>();
                cachedPlayerCamera = cachedPlayer.GetComponentInChildren<Camera>();
            }
        }

        return cachedPlayer != null && cachedPlayerController != null;
    }

    private static Vector3 GetPlayerSample(Bounds bounds, int index, float radius)
    {
        Vector3 c = bounds.center;
        float feet = bounds.min.y + 0.05f;
        switch (index)
        {
            case 0:
                return c;
            case 1:
                return new Vector3(c.x, feet, c.z);
            case 2:
                return new Vector3(c.x, bounds.max.y - 0.05f, c.z);
            case 3:
                return new Vector3(c.x + radius, feet, c.z);
            case 4:
                return new Vector3(c.x - radius, feet, c.z);
            case 5:
                return new Vector3(c.x, feet, c.z + radius);
            default:
                return new Vector3(c.x, feet, c.z - radius);
        }
    }

    private void CheckPlayerSubmersion()
    {
        if (!EnsurePlayer())
        {
            return;
        }

        Bounds playerBounds = cachedPlayerController.bounds;
        float sampleRadius = Mathf.Min(playerBounds.extents.x, playerBounds.extents.z) * 0.7f;
        float margin = isPlayerInside ? PlayerExitMargin : 0f;

        bool overlaps = false;
        bool hasSurface = false;
        float playerBaseY = 0f;
        float playerSurfaceY = 0f;
        Vector3 playerNormal = Vector3.up;

        for (int i = 0; i < PlayerSampleCount; i++)
        {
            Vector3 sample = GetPlayerSample(playerBounds, i, sampleRadius);
            if (!TryGetSurface(sample, out float baseY, out Vector3 normal))
            {
                continue;
            }

            float surfaceY = GetSurfaceHeight(sample, baseY, normal);
            if (!hasSurface)
            {
                hasSurface = true;
                playerBaseY = baseY;
                playerSurfaceY = surfaceY;
                playerNormal = normal;
            }

            if (sample.y <= surfaceY + margin)
            {
                overlaps = true;
            }
        }

        if (overlaps != isPlayerInside)
        {
            Vector3 velocity = cachedPlayer.CurrentVelocity;
            if (hasSurface)
            {
                Vector3 splashPoint = new Vector3(playerBounds.center.x, playerBaseY, playerBounds.center.z);
                if (overlaps)
                {
                    RegisterSplash(splashPoint, playerSplashMass, velocity, playerNormal);
                }
                else if (velocity.y > 2.5f)
                {
                    RegisterSplash(splashPoint, playerSplashMass * exitSplashScale,
                        new Vector3(velocity.x, -velocity.y, velocity.z), playerNormal);
                }
            }

            if (overlaps)
            {
                AudioManager.Play(SfxId.WaterSplashIn);
            }
            else if (velocity.y > 1.8f)
            {
                AudioManager.Play(SfxId.WaterSplashOut);
            }

            isPlayerInside = overlaps;
            cachedPlayer.SetWaterState(isPlayerInside, isPlayerInside ? receiver.CurrentProperty : null,
                hasSurface ? playerSurfaceY : float.NaN);
        }

        if (isPlayerInside && hasSurface)
        {
            cachedPlayer.SetWaterSurfaceHeight(playerSurfaceY);
        }

        Vector3 camPos = cachedPlayerCamera != null ? cachedPlayerCamera.transform.position : playerBounds.center;
        bool cameraSubmerged = TryGetSurface(camPos, out float camBaseY, out Vector3 camNormal)
            && camPos.y <= GetSurfaceHeight(camPos, camBaseY, camNormal);

        if (cameraSubmerged)
        {
            activeCameraWater = this;
            SetUnderwaterOverlay(true, underwaterTint);
        }
        else if (activeCameraWater == this)
        {
            activeCameraWater = null;
            SetUnderwaterOverlay(false, Color.clear);
        }
    }

    private bool IsInsideAnyVolume(Vector3 point)
    {
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider col = volumeColliders[i];
            if (col != null && col.enabled && ContainsPoint(col, point))
            {
                return true;
            }
        }
        return false;
    }

    private void ResolvePlayerOverlap()
    {
        if (grabbable != null && grabbable.IsHeld)
        {
            return;
        }

        if (!EnsurePlayer())
        {
            return;
        }

        Bounds playerBounds = cachedPlayerController.bounds;
        float radius = Mathf.Min(playerBounds.extents.x, playerBounds.extents.z) * 0.7f;
        bool deep = false;
        bool any = false;

        for (int i = 0; i < PlayerSampleCount; i++)
        {
            if (!IsInsideAnyVolume(GetPlayerSample(playerBounds, i, radius)))
            {
                continue;
            }

            any = true;
            if (i <= 2)
            {
                deep = true;
            }
        }

        if (!ignoringPlayer && deep)
        {
            SetPlayerCollisionIgnored(true);
        }
        else if (ignoringPlayer && !any)
        {
            SetPlayerCollisionIgnored(false);
        }
    }

    private void SetPlayerCollisionIgnored(bool ignored)
    {
        if (ignoringPlayer == ignored)
        {
            return;
        }

        if (cachedPlayerController == null)
        {
            ignoringPlayer = false;
            return;
        }

        ignoringPlayer = ignored;
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider col = volumeColliders[i];
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            {
                continue;
            }

            Physics.IgnoreCollision(col, cachedPlayerController, ignored);
        }
    }

    private static void SetUnderwaterOverlay(bool active, Color tint)
    {
        if (underwaterOverlayImage == null)
        {
            if (!active)
            {
                return;
            }

            Canvas canvas = RuntimeUIBuilder.CreateOverlayCanvas("UnderwaterOverlayCanvas", 5);
            underwaterOverlayImage = RuntimeUIBuilder.CreatePanel("UnderwaterTint", canvas.transform, tint);
            underwaterOverlayImage.raycastTarget = false;
            RuntimeUIBuilder.StretchFull(underwaterOverlayImage.rectTransform);
        }

        underwaterOverlayImage.color = tint;
        underwaterOverlayImage.gameObject.SetActive(active);
    }

    private void FixedUpdate()
    {
        if (!isWaterActive)
        {
            return;
        }

        if (isSolid)
        {
            ResolvePlayerOverlap();
            return;
        }

        HashSet<Rigidbody> swap = previousBodies;
        previousBodies = processedBodies;
        processedBodies = swap;
        processedBodies.Clear();

        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider water = volumeColliders[i];
            if (water == null || !water.enabled)
            {
                continue;
            }

            int count = OverlapVolume(water);

            for (int j = 0; j < count; j++)
            {
                Collider other = overlapBuffer[j];
                Rigidbody body = other.attachedRigidbody;
                if (body == null || body == rb || body.isKinematic
                    || Physics.GetIgnoreLayerCollision(water.gameObject.layer, other.gameObject.layer)
                    || !processedBodies.Add(body))
                {
                    continue;
                }

                GrabbableObject heldObject = body.GetComponent<GrabbableObject>();
                if (heldObject != null && heldObject.IsHeld)
                {
                    processedBodies.Remove(body);
                    continue;
                }

                if (!previousBodies.Contains(body))
                {
                    HandleBodyEntry(body);
                }

                ApplyWaterForces(body);
            }
        }
    }

    private int OverlapVolume(Collider water)
    {
        if (water is BoxCollider box)
        {
            Transform t = box.transform;
            Vector3 scale = t.lossyScale;
            Vector3 half = Vector3.Scale(box.size * 0.5f,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            return Physics.OverlapBoxNonAlloc(t.TransformPoint(box.center), half, overlapBuffer, t.rotation, ~0,
                QueryTriggerInteraction.Ignore);
        }

        Bounds area = water.bounds;
        return Physics.OverlapBoxNonAlloc(area.center, area.extents, overlapBuffer, Quaternion.identity, ~0,
            QueryTriggerInteraction.Ignore);
    }

    private void HandleBodyEntry(Rigidbody body)
    {
        Vector3 com = body.worldCenterOfMass;
        if (!TryGetSurface(com, out float baseY, out Vector3 normal))
        {
            return;
        }

        Vector3 splashPoint = new Vector3(com.x, baseY, com.z);
        float strength = RegisterSplash(splashPoint, body.mass, body.linearVelocity, normal);
        if (strength > 0f && Time.time >= nextBodySplashSfxTime)
        {
            AudioManager.PlayAt(SfxId.WaterSplashIn, splashPoint, Mathf.Clamp(strength, 0.35f, 1f));
            nextBodySplashSfxTime = Time.time + 0.12f;
        }
    }

    private float RegisterSplash(Vector3 surfacePoint, float mass, Vector3 velocity, Vector3 normal)
    {
        float inward = Mathf.Max(0f, Vector3.Dot(velocity, -normal));
        Vector3 tangential = Vector3.ProjectOnPlane(velocity, normal);
        float speed = Mathf.Sqrt(inward * inward + tangential.sqrMagnitude * 0.09f);
        if (speed < minSplashSpeed)
        {
            return 0f;
        }

        float energy = 0.5f * mass * speed * speed;
        float strength = 1f - Mathf.Exp(-energy / Mathf.Max(splashEnergyReference, 0.01f));
        if (strength < 0.03f)
        {
            return 0f;
        }

        AddSplash(surfacePoint, Mathf.Lerp(0.015f, maxSplashHeight, strength));
        impactAgitation = Mathf.Min(1f, impactAgitation + strength * splashAgitationGain);
        return strength;
    }

    private void AddSplash(Vector3 worldPoint, float amplitude)
    {
        splashSlots[splashCursor] = new SplashSlot
        {
            localPosition = transform.InverseTransformPoint(worldPoint),
            startTime = Time.timeSinceLevelLoad,
            amplitude = amplitude
        };
        splashCursor = (splashCursor + 1) % SplashSlotCount;
    }

    private void ApplyWaterForces(Rigidbody body)
    {
        PropertyDefinition prop = receiver.CurrentProperty;

        bodyColliders.Clear();
        body.GetComponentsInChildren(false, bodyColliders);

        int usable = 0;
        float totalVolume = 0f;
        Bounds combined = default;

        for (int i = 0; i < bodyColliders.Count && usable < MaxBodyColliders; i++)
        {
            Collider c = bodyColliders[i];
            if (c == null || c.isTrigger || !c.enabled || c.attachedRigidbody != body)
            {
                continue;
            }

            float volume = EstimateVolume(c);
            usableColliders[usable] = c;
            colliderVolumes[usable] = volume;
            totalVolume += volume;
            if (usable == 0)
            {
                combined = c.bounds;
            }
            else
            {
                combined.Encapsulate(c.bounds);
            }
            usable++;
        }

        if (usable == 0 || totalVolume <= 0.0001f)
        {
            return;
        }

        float mass = Mathf.Max(body.mass, 0.0001f);
        float buoyancy = prop.waterBuoyancyForce;
        if (massAffectsBuoyancy)
        {
            buoyancy = waterDensity * totalVolume * Physics.gravity.magnitude / mass;
        }

        float dt = Time.fixedDeltaTime;
        float maxDamping = 0.5f / dt;
        float totalSubmersion = 0f;

        for (int ci = 0; ci < usable; ci++)
        {
            Collider shape = usableColliders[ci];
            float share = colliderVolumes[ci] / totalVolume;
            Bounds bounds = shape.bounds;
            BoxCollider box = shape as BoxCollider;

            float cellHeight;
            if (box != null)
            {
                Transform bt = box.transform;
                Vector3 sc = bt.lossyScale;
                cellHeight = 0.5f * (Mathf.Abs(bt.right.y) * Mathf.Abs(box.size.x * sc.x)
                    + Mathf.Abs(bt.up.y) * Mathf.Abs(box.size.y * sc.y)
                    + Mathf.Abs(bt.forward.y) * Mathf.Abs(box.size.z * sc.z));
            }
            else
            {
                cellHeight = bounds.size.y * 0.5f;
            }
            cellHeight = Mathf.Max(cellHeight, 0.05f);

            for (int i = 0; i < 8; i++)
            {
                Vector3 offset = new Vector3(
                    (i & 1) == 0 ? -0.25f : 0.25f,
                    (i & 2) == 0 ? -0.25f : 0.25f,
                    (i & 4) == 0 ? -0.25f : 0.25f);

                Vector3 point = box != null
                    ? box.transform.TransformPoint(box.center + Vector3.Scale(box.size, offset))
                    : bounds.center + Vector3.Scale(bounds.size, offset);

                if (!TryGetSurface(point, out float baseY, out Vector3 normal))
                {
                    continue;
                }

                float surfaceY = GetSurfaceHeight(point, baseY, normal);
                float submersion = Mathf.Clamp01((surfaceY - (point.y - cellHeight * 0.5f)) / cellHeight);
                if (submersion <= 0f)
                {
                    continue;
                }

                float weight = share * submersion * 0.125f;
                totalSubmersion += weight;

                Vector3 velocity = body.GetPointVelocity(point);
                float damping = Mathf.Min(prop.waterLinearDrag + quadraticDrag * velocity.magnitude, maxDamping);
                Vector3 drag = -velocity * damping;
                drag.y = -velocity.y * Mathf.Min(damping * verticalDamping, maxDamping);

                Vector3 acceleration = (Vector3.up * buoyancy + drag) * weight;
                body.AddForceAtPosition(acceleration * mass, point, ForceMode.Force);
            }
        }

        float fraction = Mathf.Clamp01(totalSubmersion);
        float partial = 4f * fraction * (1f - fraction);

        float bodyHeight = Mathf.Max(combined.size.y, 0.1f);
        float critical = 2f * Mathf.Sqrt(Mathf.Max(buoyancy, 0f) / bodyHeight);
        float waterlineDamping = Mathf.Min(critical * prop.waterSurfaceTension * partial, 0.6f / dt);
        if (waterlineDamping > 0f)
        {
            body.AddForce(Vector3.down * (body.linearVelocity.y * waterlineDamping), ForceMode.Acceleration);
        }

        Vector3 angular = body.angularVelocity;
        float angularDamping = prop.waterAngularDrag
            * (1f + 0.25f * angular.magnitude)
            * (1f + prop.waterSurfaceTension * partial);
        body.angularVelocity = angular * Mathf.Clamp01(1f - angularDamping * fraction * dt);

        if (fraction > 0.05f
            && body.linearVelocity.magnitude < settleSpeed
            && body.angularVelocity.magnitude < settleSpeed)
        {
            float k = Mathf.Clamp01(settleDamping * dt);
            body.linearVelocity *= 1f - k;
            body.angularVelocity *= 1f - k;
        }
    }

    private static float EstimateVolume(Collider c)
    {
        Vector3 s = c.transform.lossyScale;
        float ax = Mathf.Abs(s.x);
        float ay = Mathf.Abs(s.y);
        float az = Mathf.Abs(s.z);

        if (c is BoxCollider box)
        {
            return Mathf.Abs(box.size.x * ax * box.size.y * ay * box.size.z * az);
        }

        if (c is SphereCollider sphere)
        {
            float r = sphere.radius * Mathf.Max(ax, Mathf.Max(ay, az));
            return 4f / 3f * Mathf.PI * r * r * r;
        }

        if (c is CapsuleCollider capsule)
        {
            float axisScale;
            float radiusScale;
            switch (capsule.direction)
            {
                case 0:
                    axisScale = ax;
                    radiusScale = Mathf.Max(ay, az);
                    break;
                case 2:
                    axisScale = az;
                    radiusScale = Mathf.Max(ax, ay);
                    break;
                default:
                    axisScale = ay;
                    radiusScale = Mathf.Max(ax, az);
                    break;
            }

            float r = capsule.radius * radiusScale;
            float cylinder = Mathf.Max(capsule.height * axisScale - 2f * r, 0f);
            return Mathf.PI * r * r * cylinder + 4f / 3f * Mathf.PI * r * r * r;
        }

        Vector3 size = c.bounds.size;
        return Mathf.Max(size.x * size.y * size.z * 0.6f, 0.0001f);
    }

    private static bool ContainsPoint(Collider col, Vector3 point)
    {
        if (col is BoxCollider box)
        {
            Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
            Vector3 half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        if (col is MeshCollider mesh && !mesh.convex)
        {
            return col.bounds.Contains(point);
        }

        return (col.ClosestPoint(point) - point).sqrMagnitude < 0.000001f;
    }

    private bool TryGetSurface(Vector3 point, out float baseY, out Vector3 normal)
    {
        for (int i = 0; i < volumeColliders.Length; i++)
        {
            Collider water = volumeColliders[i];
            if (water == null || !water.enabled)
            {
                continue;
            }

            Bounds area = water.bounds;
            Ray ray = new Ray(new Vector3(point.x, area.max.y + 0.25f, point.z), Vector3.down);
            if (!water.Raycast(ray, out RaycastHit hit, area.size.y + 0.5f))
            {
                continue;
            }

            Vector3 probe = new Vector3(point.x, Mathf.Min(point.y, hit.point.y - 0.005f), point.z);
            if (!ContainsPoint(water, probe))
            {
                continue;
            }

            baseY = hit.point.y;
            normal = hit.normal;
            return true;
        }

        baseY = 0f;
        normal = Vector3.up;
        return false;
    }

    private float GetSurfaceHeight(Vector3 point, float baseY, Vector3 normal)
    {
        return baseY + GetSurfaceOffset(new Vector3(point.x, baseY, point.z), normal);
    }

    private float GetSurfaceOffset(Vector3 surfacePoint, Vector3 normal)
    {
        if (runtimeWaterMaterials.Count == 0)
        {
            return 0f;
        }

        float t = Time.timeSinceLevelLoad;
        Vector3 n = normal.normalized;

        Vector3 w = new Vector3(
            Mathf.Pow(Mathf.Abs(n.x), 4f),
            Mathf.Pow(Mathf.Abs(n.y), 4f),
            Mathf.Pow(Mathf.Abs(n.z), 4f));
        w /= Mathf.Max(w.x + w.y + w.z, 0.0001f);

        float pattern = w.y * WavePattern(surfacePoint.x, surfacePoint.z, t)
            + w.x * WavePattern(surfacePoint.z, surfacePoint.y, t)
            + w.z * WavePattern(surfacePoint.x, surfacePoint.y, t);

        float topWeight = 0.6f + 0.4f * Mathf.Clamp01(n.y);
        float displacement = pattern * waveStrength * (1f + currentAgitation * 1.5f)
            + EvaluateSplashes(surfacePoint, t) * topWeight;

        Vector3 sloshDir = slosh / Mathf.Max(slosh.magnitude, 0.0001f);
        float side = Vector3.Dot(n, sloshDir);
        Vector3 sloshShift = slosh * (0.4f + 0.6f * Mathf.Clamp01(side));
        displacement += Vector3.Dot(sloshShift, n);

        return displacement / Mathf.Max(n.y, 0.35f);
    }

    private float WavePattern(float x, float z, float t)
    {
        float w1 = Mathf.Sin(x * waveScale + t * waveSpeed) * Mathf.Cos(z * waveScale - t * waveSpeed * 0.8f);
        float w2 = Mathf.Sin((x + z) * (waveScale * 1.7f) - t * (waveSpeed * 1.3f)) * 0.5f;
        float w3 = Mathf.Cos((x - z) * (waveScale * 2.3f) + t * (waveSpeed * 0.9f)) * 0.25f;
        return (w1 + w2 + w3) / 1.75f;
    }

    private float EvaluateSplashes(Vector3 p, float now)
    {
        float sum = 0f;
        for (int i = 0; i < SplashSlotCount; i++)
        {
            Vector4 s = splashWorld[i];
            if (s.w <= 0.00001f)
            {
                continue;
            }

            float age = now - splashTimes[i];
            if (age < 0f)
            {
                continue;
            }

            float d = Vector3.Distance(p, new Vector3(s.x, s.y, s.z));
            float x = d - age * rippleSpeed;
            float packet = Mathf.Exp(-x * x * rippleSharpness);
            float wave = -Mathf.Cos(x * rippleFrequency);
            float amplitude = s.w * Mathf.Exp(-age * rippleDecay) / (1f + d * rippleSpread);
            sum += wave * packet * amplitude;
        }
        return sum;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isWaterActive || collision == null || collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal));
        if (impactSpeed < 0.4f)
        {
            return;
        }

        Vector3 localNormal = transform.InverseTransformDirection(contact.normal).normalized;
        if (localNormal.sqrMagnitude > 0.001f)
        {
            deformLocalAxis = Vector3.Slerp(deformLocalAxis, localNormal, 0.85f).normalized;
        }

        float impulseSquash = Mathf.Clamp(impactSpeed * collisionSquashGain, 0f, maxCollisionSquash);
        deformVelocity += impulseSquash * 18f;
        sloshVelocity -= contact.normal * Mathf.Clamp(impactSpeed * 0.35f, 0f, 3f);
        impactAgitation = Mathf.Min(1f, impactAgitation + Mathf.Clamp01(impactSpeed / 10f) * 0.7f);

        AddSplash(contact.point, Mathf.Clamp(impactSpeed * 0.012f, 0.02f, maxSplashHeight));
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!isWaterActive || collision == null || collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        Vector3 localNormal = transform.InverseTransformDirection(contact.normal).normalized;
        if (localNormal.sqrMagnitude > 0.001f)
        {
            deformLocalAxis = Vector3.Slerp(deformLocalAxis, localNormal, 6f * Time.fixedDeltaTime).normalized;
        }

        contactTargetSquash = Mathf.Max(contactTargetSquash, restingSpreadSquash);
    }

    private float CalculateMaxRadiusFromOrigin(Vector3 origin)
    {
        float maxDist = 0.5f;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }

            Bounds b = renderers[i].bounds;
            Vector3 min = b.min;
            Vector3 max = b.max;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = new Vector3(
                    (c & 1) == 0 ? min.x : max.x,
                    (c & 2) == 0 ? min.y : max.y,
                    (c & 4) == 0 ? min.z : max.z);
                maxDist = Mathf.Max(maxDist, Vector3.Distance(origin, corner));
            }
        }
        return maxDist;
    }
}
```

---

## Player

### `FirstPersonController.cs`

**Yol:** `Assets/_Project/Scripts/Player/FirstPersonController.cs`

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Oyuncunun normal yurume hizi.")]
    [SerializeField] private float walkSpeed = 5f;
    [Tooltip("Shift tusuna basiliyken kosma hizi.")]
    [SerializeField] private float sprintSpeed = 8f;
    [Tooltip("Hedef hiza ulasma ve durma ivmesi.")]
    [SerializeField] private float acceleration = 14f;
    [Tooltip("Ziplama yuksekligi (metre).")]
    [SerializeField] private float jumpHeight = 1.2f;
    [Tooltip("Oyuncuya uygulanan yercekimi ivmesi.")]
    [SerializeField] private float gravity = -20f;
    [Tooltip("Zemin kontrolunun yapilacagi katman maskesi.")]
    [SerializeField] private LayerMask groundLayer;

    [Header("Look Settings")]
    [Tooltip("Dikey bakis acisinin uygulanacagi kamera tasiyici objesi.")]
    [SerializeField] private Transform cameraHolder;
    [Tooltip("Fare ile kamera dondurme hassasiyeti.")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [Tooltip("Dikey fare eksenini ters cevir.")]
    [SerializeField] private bool invertY;
    [Tooltip("Yukari ve asagi bakilabilecek maksimum aci siniri.")]
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Speed & FOV Feel")]
    [Tooltip("Gorus acisi (FOV) efektlerinin uygulanacagi oyuncu kamerasi.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Normal yurume sirasindaki kamera gorus acisi (FOV).")]
    [SerializeField] private float normalFov = 60f;
    [Tooltip("Kosma (Sprint) sirasindaki kamera gorus acisi.")]
    [SerializeField] private float sprintFov = 68f;
    [Tooltip("Speed Boost etkisindeyken ulasilan maksimum gorus acisi.")]
    [SerializeField] private float boostFov = 76f;
    [Tooltip("FOV degisimlerinin yumusak gecis hizi.")]
    [SerializeField] private float fovTransitionSpeed = 10f;
    [Tooltip("Silah atisi gibi anlik FOV darbelerinin normale donme hizi.")]
    [SerializeField] private float fovImpulseRecoverySpeed = 14f;
    [Tooltip("Havadayken kazanilan hiz artisinin azalma orani.")]
    [SerializeField] private float airBoostDecayRate = 0.45f;
    [Tooltip("Yerdeyken kazanilan hiz artisinin normale donme hizi.")]
    [SerializeField] private float groundBoostDecayRate = 3.5f;

    [Header("Speed Boost Launch & Glide")]
    [Tooltip("Speed Boost rampa firlatmasinin tetiklenmesi icin gereken minimum yerden yukseklik.")]
    [SerializeField] private float minBoostLaunchHeight = 0.65f;
    [Tooltip("Hizli suzulme sirasinda yercekiminin ne oranda azaltilacagi.")]
    [SerializeField] private float boostAirGravityMultiplier = 0.45f;
    [Tooltip("Rampadan ayrilirken uygulanacak ekstra yukari firlatma katsayisi.")]
    [SerializeField] private float rampLaunchUpwardBoost = 0.35f;

    [Header("Jump Pad Settings")]
    [Tooltip("Jump Pad uzerinde ard arda ziplamalarda sekme gucunun korunma orani.")]
    [SerializeField] private float bounceDamping = 0.65f;
    [Tooltip("Sekmenin devam etmesi icin gereken minimum dikey hiz.")]
    [SerializeField] private float minBounceVelocity = 2.5f;

    [Header("Water Feel")]
    [Tooltip("Suya daldiktan hemen sonra dikey hizin hedef hiza yaklasma hizi. Dusuk deger daha uzun dalis demektir.")]
    [SerializeField] private float plungeResponse = 2.4f;
    [Tooltip("Dalis bittikten sonra dikey hizin hedef hiza yaklasma hizi.")]
    [SerializeField] private float swimVerticalResponse = 5f;
    [Tooltip("Dalis yanitindan normal yuzme yanitina gecis suresi (sn).")]
    [SerializeField] private float plungeBlendTime = 0.6f;
    [Tooltip("Yuzme hattinin altindaki derinlik basina yukari suzulme hizi katsayisi (1/sn).")]
    [SerializeField] private float idleRiseGain = 2.2f;
    [Tooltip("Bosta dururken kaldirmayla yukari suzulme hizi siniri (m/sn).")]
    [SerializeField] private float idleRiseSpeed = 2.2f;
    [Tooltip("Yuzme hattinin ustundeyken batma hizi siniri (m/sn).")]
    [SerializeField] private float idleSinkSpeed = 1.6f;
    [Tooltip("Yuzeyde bosta beklerken hafif inip kalkma hizi genligi (m/sn).")]
    [SerializeField] private float idleBobSpeed = 0.07f;
    [Tooltip("Suda yatay hiz yuzme hizini astiginda yavaslama ivmesi (m/sn^2).")]
    [SerializeField] private float horizontalWaterBrake = 24f;
    [Tooltip("Sudan cikis atlayisi icin kafanin yuzeyin en fazla ne kadar altinda olabilecegi (metre).")]
    [SerializeField] private float vaultHeadDepth = 0.4f;
    [Tooltip("Suya girdikten sonra cikis atlayisinin acilmasi icin gereken minimum yuzme suresi (sn).")]
    [SerializeField] private float vaultMinSwimTime = 0.2f;
    [Tooltip("Cikis atlayisinda hareket yonunde saglanan minimum yatay hizin yurume hizina orani.")]
    [SerializeField] private float vaultForwardFactor = 0.9f;
    [Tooltip("Cikis atlayisindan sonra tekrar yuzme moduna girilmesini engelleyen sure (sn).")]
    [SerializeField] private float waterExitGraceDuration = 0.4f;
    [Tooltip("Kamera suyun altindayken FOV carpani.")]
    [SerializeField] private float underwaterFovScale = 0.94f;
    [Tooltip("Su alti kamera efektlerinin acilip kapanma hizi.")]
    [SerializeField] private float underwaterBlendSpeed = 4f;
    [Tooltip("Su altinda kameranin yavas salinim acisi (derece).")]
    [SerializeField] private float underwaterSwayAngle = 0.6f;
    [Tooltip("Su altinda yana hareket ederken kameranin yatma acisi (derece).")]
    [SerializeField] private float underwaterStrafeRoll = 1.4f;
    [Tooltip("Yuzeyde bosta dururken suyun karakteri kaldirip indirme salinim genligi (m/sn).")]
    [SerializeField] private float idleFloatWaveAmplitude = 0.09f;
    [Tooltip("Yuzeyde bosta dururken suyun kaldirma dalgasi hizi (rad/sn).")]
    [SerializeField] private float idleFloatWaveFrequency = 1.3f;

    [Header("Audio")]
    [SerializeField] private float walkStepInterval = 0.48f;
    [SerializeField] private float sprintStepInterval = 0.34f;
    [SerializeField] private float minFootstepSpeed = 0.8f;

    private CharacterController characterController;
    private Vector3 currentHorizontalVelocity;
    private Vector3 verticalVelocity;
    private float airTime;
    private float verticalRotation;
    private bool isCursorLocked = true;
    private bool isLookLocked;
    private bool isSprinting;
    private bool sprintToggleActive;
    private Vector3 defaultCameraLocalPos;
    private float headBobTimer;
    private bool dynamicFovEnabled = true;
    private bool headBobEnabled = true;
    private int sprintModeIndex;

    private float surfaceSpeedMultiplier = 1f;
    private float maxRecordedBoostMultiplier = 2.5f;
    private float surfaceAccelerationMultiplier = 1f;
    private float surfaceEffectTimer;
    private float peakFallSpeed;
    private float fovImpulseOffset;

    private bool wasOnSpeedBoost;
    private Vector3 lastBoostSurfaceNormal = Vector3.up;
    private bool isBoostGliding;
    private float lastBoostSlopeFactor;

    private PropertyReceiver activeJumpPad;
    private float jumpPadBounceMultiplier = 1f;
    private float jumpPadCooldownTimer;

    private bool waterContact;
    private bool wasSwimming;
    private bool hasWaterSurface;
    private float waterSurfaceY;
    private float waterExitGraceTimer;
    private float waterEntryTimer;
    private float waterCameraBlend;
    private float smoothedStrafeRoll;
    private bool waterSwayApplied;
    private PropertyDefinition activeWaterProperty;
    private float footstepTimer;
    private float speedBoostSfxCooldown;
    private float swimStrokeTimer;
    private bool isOnSlippery;

    public bool IsLookLocked
    {
        get => isLookLocked;
        set => isLookLocked = value;
    }

    public bool AllowEscapeCursorToggle { get; set; } = true;

    public Vector3 CurrentVelocity => currentHorizontalVelocity + verticalVelocity;

    public bool IsGrounded => characterController != null && characterController.isGrounded;
    public bool IsSwimming => IsSwimmingNow();

    private bool IsSwimmingNow()
    {
        return waterContact && activeWaterProperty != null && waterExitGraceTimer <= 0f;
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (playerCamera == null && cameraHolder != null)
        {
            playerCamera = cameraHolder.GetComponentInChildren<Camera>();
        }
        if (cameraHolder != null)
        {
            defaultCameraLocalPos = cameraHolder.localPosition;
        }
        SetCursorLock(true);
        ApplyControlsSettings();
    }

    private void OnEnable()
    {
        SettingsManager.OnControlsSettingsChanged += ApplyControlsSettings;
        ApplyControlsSettings();
    }

    private void OnDisable()
    {
        SettingsManager.OnControlsSettingsChanged -= ApplyControlsSettings;
    }

    private void ApplyControlsSettings()
    {
        SettingsManager.EnsureInitialized();
        mouseSensitivity = SettingsManager.MouseSensitivity;
        invertY = SettingsManager.InvertY;
        normalFov = SettingsManager.BaseFov;
        dynamicFovEnabled = SettingsManager.DynamicFovEnabled;
        sprintModeIndex = SettingsManager.SprintModeIndex;
        headBobEnabled = SettingsManager.HeadBobEnabled;
    }

    private void Update()
    {
        if (AllowEscapeCursorToggle)
        {
            HandleCursorToggle();
        }

        if (Time.timeScale <= 0f || !isCursorLocked)
        {
            return;
        }

        if (!isLookLocked)
        {
            HandleLook();
        }

        HandleMovement();
        UpdateWaterCameraBlend();
        HandleFovFeedback();
        HandleWaterCameraSway();
    }

    public void TeleportTo(Vector3 worldPosition, Quaternion worldRotation)
    {
        bool wasEnabled = characterController != null && characterController.enabled;
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        transform.SetPositionAndRotation(worldPosition, worldRotation);
        currentHorizontalVelocity = Vector3.zero;
        verticalVelocity = Vector3.zero;
        peakFallSpeed = 0f;
        surfaceSpeedMultiplier = 1f;
        surfaceAccelerationMultiplier = 1f;
        surfaceEffectTimer = 0f;
        wasOnSpeedBoost = false;
        isBoostGliding = false;
        activeJumpPad = null;
        jumpPadBounceMultiplier = 1f;
        jumpPadCooldownTimer = 0f;
        verticalRotation = 0f;
        waterExitGraceTimer = 0f;
        waterCameraBlend = 0f;
        smoothedStrafeRoll = 0f;
        waterSwayApplied = false;

        if (cameraHolder != null)
        {
            cameraHolder.localRotation = Quaternion.identity;
        }

        if (characterController != null)
        {
            characterController.enabled = wasEnabled;
        }
    }

    public void AddFovImpulse(float amount)
    {
        fovImpulseOffset = amount;
    }

    private void HandleLook()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        float horizontalLook = mouseDelta.x * mouseSensitivity;
        transform.Rotate(Vector3.up * horizontalLook);

        float verticalInput = invertY ? -mouseDelta.y : mouseDelta.y;
        verticalRotation -= verticalInput * mouseSensitivity;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxLookAngle, maxLookAngle);
        cameraHolder.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        float dt = Time.deltaTime;

        if (jumpPadCooldownTimer > 0f)
        {
            jumpPadCooldownTimer -= dt;
        }

        if (speedBoostSfxCooldown > 0f)
        {
            speedBoostSfxCooldown -= dt;
        }

        if (waterExitGraceTimer > 0f)
        {
            waterExitGraceTimer -= dt;
        }

        if (!characterController.isGrounded && verticalVelocity.y < 0f)
        {
            peakFallSpeed = Mathf.Max(peakFallSpeed, -verticalVelocity.y);
        }

        if (surfaceEffectTimer > 0f)
        {
            surfaceEffectTimer -= dt;
        }
        else
        {
            wasOnSpeedBoost = false;
            isOnSlippery = false;
            surfaceAccelerationMultiplier = Mathf.Lerp(surfaceAccelerationMultiplier, 1f, 8f * dt);

            if (surfaceSpeedMultiplier > 1f)
            {
                float decayRate = characterController.isGrounded ? groundBoostDecayRate : airBoostDecayRate;
                surfaceSpeedMultiplier = Mathf.MoveTowards(surfaceSpeedMultiplier, 1f, decayRate * dt);
            }
        }

        Vector2 inputVector = Vector2.zero;
        if (Keyboard.current.wKey.isPressed)
            inputVector.y += 1f;
        if (Keyboard.current.sKey.isPressed)
            inputVector.y -= 1f;
        if (Keyboard.current.dKey.isPressed)
            inputVector.x += 1f;
        if (Keyboard.current.aKey.isPressed)
            inputVector.x -= 1f;

        if (inputVector.sqrMagnitude > 1f)
        {
            inputVector.Normalize();
        }

        bool swimming = IsSwimmingNow();

        if (swimming && !wasSwimming)
        {
            BeginSwim();
        }
        wasSwimming = swimming;

        bool vaulted = false;
        if (swimming && Keyboard.current.spaceKey.isPressed && CanVaultOut())
        {
            PerformWaterVault(inputVector);
            swimming = false;
            wasSwimming = false;
            vaulted = true;
        }

        if (sprintModeIndex == 1)
        {
            if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
            {
                sprintToggleActive = !sprintToggleActive;
            }
            if (inputVector.sqrMagnitude <= 0.01f)
            {
                sprintToggleActive = false;
            }
            isSprinting = sprintToggleActive && inputVector.sqrMagnitude > 0.01f;
        }
        else
        {
            isSprinting = Keyboard.current.leftShiftKey.isPressed && inputVector.sqrMagnitude > 0.01f;
        }
        float baseSpeed = isSprinting ? sprintSpeed : walkSpeed;

        if (swimming)
        {
            surfaceSpeedMultiplier = 1f;
            surfaceAccelerationMultiplier = 1f;
            surfaceEffectTimer = 0f;
            wasOnSpeedBoost = false;
            isOnSlippery = false;
            activeJumpPad = null;
            jumpPadBounceMultiplier = 1f;
        }

        float waterSpeedFactor = swimming ? activeWaterProperty.swimSpeedMultiplier : 1f;
        float targetSpeed = baseSpeed * surfaceSpeedMultiplier * waterSpeedFactor;

        Vector3 targetDirection = (transform.right * inputVector.x + transform.forward * inputVector.y) * targetSpeed;
        float activeAcceleration = acceleration * surfaceAccelerationMultiplier;
        currentHorizontalVelocity = Vector3.Lerp(currentHorizontalVelocity, targetDirection, activeAcceleration * dt);

        if (swimming)
        {
            isBoostGliding = false;
            peakFallSpeed = 0f;
            waterEntryTimer += dt;

            float horizontalLimit = walkSpeed * waterSpeedFactor;
            float horizontalSpeed = currentHorizontalVelocity.magnitude;
            if (horizontalSpeed > horizontalLimit && horizontalSpeed > 0.0001f)
            {
                float braked = Mathf.MoveTowards(horizontalSpeed, horizontalLimit, horizontalWaterBrake * dt);
                currentHorizontalVelocity *= braked / horizontalSpeed;
            }

            Bounds bodyBounds = characterController.bounds;
            float bodyHeight = Mathf.Max(bodyBounds.size.y, 0.1f);
            float immersion = hasWaterSurface
                ? Mathf.Clamp01((waterSurfaceY - bodyBounds.min.y) / bodyHeight)
                : 1f;

            float targetVertical;
            if (Keyboard.current.spaceKey.isPressed)
            {
                targetVertical = activeWaterProperty.swimUpSpeed;
            }
            else if (Keyboard.current.leftCtrlKey.isPressed)
            {
                targetVertical = -activeWaterProperty.swimUpSpeed * 0.8f;
            }
            else if (hasWaterSurface)
            {
                float depthBelowFloatLine = (immersion - activeWaterProperty.swimFloatImmersion) * bodyHeight;
                float floatLiftWave = Mathf.Sin(Time.time * idleFloatWaveFrequency) * idleFloatWaveAmplitude
                    + Mathf.Sin(Time.time * (idleFloatWaveFrequency * 0.52f) + 1.1f) * (idleFloatWaveAmplitude * 0.35f);
                targetVertical = Mathf.Clamp(depthBelowFloatLine * idleRiseGain, -idleSinkSpeed, idleRiseSpeed)
                    + floatLiftWave
                    + Mathf.Sin(Time.time * 1.7f) * idleBobSpeed;
            }
            else
            {
                targetVertical = -0.8f;
            }

            float response = Mathf.Lerp(plungeResponse, swimVerticalResponse,
                Mathf.Clamp01(waterEntryTimer / Mathf.Max(0.01f, plungeBlendTime)));
            verticalVelocity.y = Mathf.Lerp(verticalVelocity.y, targetVertical, 1f - Mathf.Exp(-response * dt));

            if (verticalVelocity.y > 0f && hasWaterSurface)
            {
                float targetImmersion = activeWaterProperty.swimFloatImmersion;
                float breach = Mathf.InverseLerp(targetImmersion + 0.15f, targetImmersion - 0.25f, immersion);
                verticalVelocity.y *= Mathf.Exp(-activeWaterProperty.swimBreachResistance * breach * 0.45f * dt);
            }

            AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);

            bool swimmingInputActive = inputVector.sqrMagnitude > 0.01f
                || Keyboard.current.spaceKey.isPressed
                || Keyboard.current.leftCtrlKey.isPressed;
            if (swimmingInputActive)
            {
                swimStrokeTimer -= dt;
                if (swimStrokeTimer <= 0f)
                {
                    AudioManager.Play(SfxId.WaterSwimStroke);
                    swimStrokeTimer = 0.65f;
                }
            }
            else
            {
                swimStrokeTimer = Mathf.Min(swimStrokeTimer, 0.2f);
            }

            Vector3 waterMove = currentHorizontalVelocity + verticalVelocity;
            CollisionFlags flags = characterController.Move(waterMove * dt);

            if ((flags & CollisionFlags.Below) != 0 && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = 0f;
            }
            else if ((flags & CollisionFlags.Above) != 0 && verticalVelocity.y > 0f)
            {
                verticalVelocity.y = 0f;
            }

            return;
        }

        if (characterController.isGrounded)
        {
            if (airTime >= 0.15f)
            {
                AudioManager.Play(SfxId.PlayerLand);
                footstepTimer = walkStepInterval * 0.7f;
            }
            airTime = 0f;
            isBoostGliding = false;

            if (verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
                peakFallSpeed = 0f;
            }

            float horizSpeed = new Vector3(currentHorizontalVelocity.x, 0f, currentHorizontalVelocity.z).magnitude;
            if (isOnSlippery)
            {
                float slideFactor = Mathf.InverseLerp(0.6f, walkSpeed * 1.4f, horizSpeed);
                AudioManager.SetLoop(SfxId.SlipperySlideLoop, slideFactor > 0.02f, slideFactor, Mathf.Lerp(0.92f, 1.12f, slideFactor));
            }
            else
            {
                AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
            }

            if (!isOnSlippery && horizSpeed >= minFootstepSpeed && inputVector.sqrMagnitude > 0.01f)
            {
                float speedRatio = Mathf.Clamp(horizSpeed / Mathf.Max(0.1f, walkSpeed), 0.7f, 2.2f);
                float stepInterval = (isSprinting ? sprintStepInterval : walkStepInterval) / Mathf.Lerp(1f, speedRatio, 0.5f);
                footstepTimer -= dt;
                if (footstepTimer <= 0f)
                {
                    AudioManager.Play(SfxId.PlayerFootstep);
                    footstepTimer = stepInterval;
                }
            }
            else
            {
                footstepTimer = Mathf.Min(footstepTimer, 0.12f);
            }
        }
        else
        {
            AudioManager.SetLoop(SfxId.SlipperySlideLoop, false);
            airTime += dt;
            if (wasOnSpeedBoost && !isBoostGliding)
            {
                TryTriggerBoostRampLaunch();
            }
        }

        if (!vaulted && Keyboard.current.spaceKey.wasPressedThisFrame && characterController.isGrounded)
        {
            if (activeJumpPad != null &&
                activeJumpPad.IsEffectActive &&
                activeJumpPad.CurrentProperty.propertyType == ObjectPropertyType.JumpPad)
            {
                AudioManager.Play(SfxId.JumpPadBounce);
                verticalVelocity.y = activeJumpPad.CurrentProperty.effectStrength;
                jumpPadBounceMultiplier = bounceDamping;
                jumpPadCooldownTimer = 0.15f;
            }
            else
            {
                AudioManager.Play(SfxId.PlayerJump);
                verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            if (wasOnSpeedBoost && currentHorizontalVelocity.sqrMagnitude > 1f)
            {
                isBoostGliding = true;
        if (speedBoostSfxCooldown <= 0f)
        {
            AudioManager.Play(SfxId.SpeedBoostTrigger);
            speedBoostSfxCooldown = 0.45f;
        }
            }

            wasOnSpeedBoost = false;
            peakFallSpeed = 0f;
        }

        float activeGravity = gravity;
        if (!characterController.isGrounded && (isBoostGliding || surfaceSpeedMultiplier > 1.05f))
        {
            float effectiveGravityMult = Mathf.Lerp(1f, boostAirGravityMultiplier, lastBoostSlopeFactor);
            activeGravity *= effectiveGravityMult;
        }

        verticalVelocity.y += activeGravity * dt;

        Vector3 finalVelocity = currentHorizontalVelocity + verticalVelocity;
        characterController.Move(finalVelocity * dt);
    }

    private void BeginSwim()
    {
        waterEntryTimer = 0f;
        float retention = activeWaterProperty.swimPlungeRetention;

        if (verticalVelocity.y < 0f)
        {
            verticalVelocity.y = Mathf.Max(verticalVelocity.y * retention, -activeWaterProperty.swimMaxPlungeSpeed);
        }
        else
        {
            verticalVelocity.y *= 0.5f;
        }
    }

    private bool CanVaultOut()
    {
        if (!hasWaterSurface || waterEntryTimer < vaultMinSwimTime)
        {
            return false;
        }

        return characterController.bounds.max.y >= waterSurfaceY - vaultHeadDepth;
    }

    private void PerformWaterVault(Vector2 inputVector)
    {
        float vaultSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity) * activeWaterProperty.swimVaultMultiplier;
        verticalVelocity.y = vaultSpeed;

        if (inputVector.sqrMagnitude > 0.01f)
        {
            Vector3 direction = (transform.right * inputVector.x + transform.forward * inputVector.y).normalized;
            float current = Vector3.Dot(currentHorizontalVelocity, direction);
            float desired = walkSpeed * vaultForwardFactor;
            if (current < desired)
            {
                currentHorizontalVelocity += direction * (desired - current);
            }
        }

        waterExitGraceTimer = waterExitGraceDuration;
        peakFallSpeed = 0f;
        isBoostGliding = false;
    }

    private void TryTriggerBoostRampLaunch()
    {
        wasOnSpeedBoost = false;

        float horizontalSpeed = currentHorizontalVelocity.magnitude;
        if (horizontalSpeed < walkSpeed * 0.8f)
        {
            return;
        }

        Vector3 feetOrigin = transform.position + characterController.center + Vector3.down * (characterController.height * 0.5f);
        bool isHighAboveGround = !Physics.Raycast(feetOrigin, Vector3.down, minBoostLaunchHeight, groundLayer, QueryTriggerInteraction.Ignore);

        if (!isHighAboveGround)
        {
            return;
        }

        isBoostGliding = true;
        if (speedBoostSfxCooldown <= 0f)
        {
            AudioManager.Play(SfxId.SpeedBoostTrigger);
            speedBoostSfxCooldown = 0.45f;
        }

        Vector3 slopeDirection = Vector3.ProjectOnPlane(currentHorizontalVelocity.normalized, lastBoostSurfaceNormal).normalized;
        float slopeAngleFactor = Mathf.Clamp01(Vector3.Angle(lastBoostSurfaceNormal, Vector3.up) / 45f);
        float directionalUp = Mathf.Clamp01(slopeDirection.y / 0.7f);
        lastBoostSlopeFactor = Mathf.Max(slopeAngleFactor * 0.5f, directionalUp);

        float upwardLaunch = Mathf.Max(0f, slopeDirection.y) * horizontalSpeed;
        float extraRampLift = horizontalSpeed * rampLaunchUpwardBoost * lastBoostSlopeFactor;

        verticalVelocity.y = Mathf.Max(verticalVelocity.y, upwardLaunch + extraRampLift);
    }

    private float GetCameraHeight()
    {
        if (playerCamera != null)
        {
            return playerCamera.transform.position.y;
        }

        return cameraHolder != null ? cameraHolder.position.y : transform.position.y;
    }

    private void UpdateWaterCameraBlend()
    {
        bool submerged = IsSwimmingNow() && hasWaterSurface && GetCameraHeight() < waterSurfaceY;
        waterCameraBlend = Mathf.MoveTowards(waterCameraBlend, submerged ? 1f : 0f, underwaterBlendSpeed * Time.deltaTime);
        AudioManager.SetLoop(SfxId.WaterUnderwaterLoop, waterCameraBlend > 0.02f, waterCameraBlend);
    }

    private void HandleFovFeedback()
    {
        if (playerCamera == null)
        {
            return;
        }

        if (!dynamicFovEnabled)
        {
            playerCamera.fieldOfView = normalFov;
            return;
        }

        fovImpulseOffset = Mathf.Lerp(fovImpulseOffset, 0f, fovImpulseRecoverySpeed * Time.deltaTime);

        float currentHorizontalSpeed = new Vector3(currentHorizontalVelocity.x, 0f, currentHorizontalVelocity.z).magnitude;
        float movementFactor = Mathf.Clamp01(currentHorizontalSpeed / Mathf.Max(0.1f, walkSpeed));

        float proportionalSprintFov = normalFov * (sprintFov / 60f);
        float proportionalBoostFov = normalFov * (boostFov / 60f);

        float sprintRatio = isSprinting ? Mathf.InverseLerp(walkSpeed, sprintSpeed, currentHorizontalSpeed) : 0f;
        float baseMoveFov = Mathf.Lerp(normalFov, proportionalSprintFov, sprintRatio);

        float boostRatio = Mathf.InverseLerp(1f, maxRecordedBoostMultiplier, surfaceSpeedMultiplier);
        float activeBoostVisual = boostRatio * movementFactor;
        float targetFov = Mathf.Lerp(baseMoveFov, proportionalBoostFov, activeBoostVisual) + fovImpulseOffset;

        float underwater = Mathf.SmoothStep(0f, 1f, waterCameraBlend);
        float underwaterFov = normalFov * underwaterFovScale + fovImpulseOffset * 0.5f;
        targetFov = Mathf.Lerp(targetFov, underwaterFov, underwater);

        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, fovTransitionSpeed * Time.deltaTime);
        HandleHeadBob(currentHorizontalSpeed);
    }

    private void HandleHeadBob(float horizontalSpeed)
    {
        if (cameraHolder == null)
        {
            return;
        }

        if (!headBobEnabled || !characterController.isGrounded || horizontalSpeed < 0.2f || IsSwimming)
        {
            headBobTimer = 0f;
            cameraHolder.localPosition = Vector3.Lerp(cameraHolder.localPosition, defaultCameraLocalPos, Time.deltaTime * 10f);
            return;
        }

        float freq = isSprinting ? 14f : 10f;
        float ampY = isSprinting ? 0.055f : 0.03f;
        float ampX = isSprinting ? 0.028f : 0.014f;

        headBobTimer += Time.deltaTime * freq;
        Vector3 targetPos = defaultCameraLocalPos + new Vector3(
            Mathf.Cos(headBobTimer * 0.5f) * ampX,
            Mathf.Sin(headBobTimer) * ampY,
            0f);
        cameraHolder.localPosition = Vector3.Lerp(cameraHolder.localPosition, targetPos, Time.deltaTime * 12f);
    }

    private void HandleWaterCameraSway()
    {
        if (cameraHolder == null)
        {
            return;
        }

        float blend = Mathf.SmoothStep(0f, 1f, waterCameraBlend);
        if (blend <= 0.001f)
        {
            if (waterSwayApplied)
            {
                cameraHolder.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
                waterSwayApplied = false;
                smoothedStrafeRoll = 0f;
            }
            return;
        }

        float strafe = 0f;
        if (Keyboard.current != null)
        {
            strafe = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
        }
        smoothedStrafeRoll = Mathf.Lerp(smoothedStrafeRoll, -strafe * underwaterStrafeRoll, 1f - Mathf.Exp(-6f * Time.deltaTime));

        float t = Time.time;
        float pitch = Mathf.Sin(t * 0.85f) * underwaterSwayAngle * 0.6f;
        float roll = Mathf.Sin(t * 1.15f + 1.3f) * underwaterSwayAngle + smoothedStrafeRoll;

        cameraHolder.localRotation = Quaternion.Euler(verticalRotation + pitch * blend, 0f, roll * blend);
        waterSwayApplied = true;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y < 0.35f)
        {
            return;
        }

        PropertyReceiver receiver = hit.collider.GetComponentInParent<PropertyReceiver>();
        if (receiver != null && receiver.IsEffectActive)
        {
            PropertyDefinition prop = receiver.CurrentProperty;

            if (prop.propertyType != ObjectPropertyType.JumpPad)
            {
                activeJumpPad = null;
                jumpPadBounceMultiplier = 1f;
            }

            switch (prop.propertyType)
            {
                case ObjectPropertyType.SpeedBoost:
                    if (!wasOnSpeedBoost && speedBoostSfxCooldown <= 0f)
                    {
                        AudioManager.Play(SfxId.SpeedBoostTrigger);
                        speedBoostSfxCooldown = 0.45f;
                    }
                    float boostStrength = Mathf.Max(1.5f, prop.effectStrength);
                    maxRecordedBoostMultiplier = boostStrength;
                    surfaceSpeedMultiplier = boostStrength;
                    surfaceAccelerationMultiplier = 2.2f;
                    surfaceEffectTimer = 0.25f;
                    wasOnSpeedBoost = true;
                    lastBoostSurfaceNormal = hit.normal;
                    lastBoostSlopeFactor = Mathf.Clamp01(Vector3.Angle(hit.normal, Vector3.up) / 45f);
                    isBoostGliding = false;
                    break;

                case ObjectPropertyType.JumpPad:
                    HandleJumpPadContact(receiver, prop.effectStrength);
                    break;

                case ObjectPropertyType.Slippery:
                    isOnSlippery = true;
                    surfaceSpeedMultiplier = 1.15f;
                    surfaceAccelerationMultiplier = 0.08f;
                    surfaceEffectTimer = 0.15f;
                    break;

                case ObjectPropertyType.Fragile:
                    if (peakFallSpeed > 0f)
                    {
                        receiver.ApplyImpactForce(peakFallSpeed);
                    }
                    break;
            }
        }
        else
        {
            activeJumpPad = null;
            jumpPadBounceMultiplier = 1f;
        }
    }

    private void HandleJumpPadContact(PropertyReceiver pad, float baseStrength)
    {
        if (jumpPadCooldownTimer > 0f)
        {
            return;
        }

        if (activeJumpPad != pad)
        {
            activeJumpPad = pad;
            jumpPadBounceMultiplier = 1f;
        }

        float bounceVelocity = baseStrength * jumpPadBounceMultiplier;

        if (bounceVelocity >= minBounceVelocity)
        {
            AudioManager.Play(SfxId.JumpPadBounce);
            verticalVelocity.y = bounceVelocity;
            peakFallSpeed = 0f;
            jumpPadBounceMultiplier *= bounceDamping;
            jumpPadCooldownTimer = 0.15f;
        }
    }

    private void HandleCursorToggle()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SetCursorLock(!isCursorLocked);
        }
    }

    public void SetCursorLock(bool locked)
    {
        isCursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void SetWaterState(bool inWater, PropertyDefinition waterProp)
    {
        SetWaterState(inWater, waterProp, float.NaN);
    }

    public void SetWaterState(bool inWater, PropertyDefinition waterProp, float surfaceY)
    {
        if (inWater && !waterContact)
        {
            waterEntryTimer = 0f;
            wasSwimming = false;
        }

        waterContact = inWater;
        activeWaterProperty = inWater ? waterProp : null;
        hasWaterSurface = inWater && !float.IsNaN(surfaceY);
        if (hasWaterSurface)
        {
            waterSurfaceY = surfaceY;
        }

        if (inWater)
        {
            isBoostGliding = false;
            peakFallSpeed = 0f;
        }
    }

    public void SetWaterSurfaceHeight(float surfaceY)
    {
        if (!waterContact || float.IsNaN(surfaceY))
        {
            return;
        }

        hasWaterSurface = true;
        waterSurfaceY = surfaceY;
    }
}
```

### `PlayerInteraction.cs`

**Yol:** `Assets/_Project/Scripts/Player/PlayerInteraction.cs`

```csharp
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Raycast Settings")]
    [Tooltip("Bakis isinin cikacagi oyuncu kamerasi.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Nesnelerle etkilesime girebilecegin maksimum mesafe.")]
    [SerializeField] private float interactionRange = 3.5f;
    [Tooltip("Etkilesime girilebilir nesnelerin katman maskesi.")]
    [SerializeField] private LayerMask interactableMask;
    [Tooltip("Uzerine gelindiginde outline cizilecek nesnelerin katman maskesi.")]
    [SerializeField] private LayerMask outlineMask;

    [Header("Carry Settings")]
    [Tooltip("Sag tik dondurme sirasinda kamera bakisini kilitleyen kontrolcu.")]
    [SerializeField] private FirstPersonController playerController;
    [Tooltip("Tutulan nesnelere giden elektrik isininin ortak cikis noktasi.")]
    [SerializeField] private Transform tetherOriginPoint;

    public event Action<IInteractable> OnTargetChanged;

    private IInteractable currentTarget;
    private Vector3 currentTargetHitPoint;
    private bool hasTargetHitPoint;
    private string lastPublishedPrompt;
    private GrabbableObject heldObject;
    private InteractableOutline currentOutline;
    private CharacterController playerCharacterController;

    public Transform PlayerCameraTransform => playerCamera != null ? playerCamera.transform : transform;
    public Transform TetherOriginPoint => tetherOriginPoint;
    public Vector3 AimDirection => PlayerCameraTransform.forward;
    public bool HasLockedTarget => heldObject != null;
    public Collider PlayerCollider => playerCharacterController;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<FirstPersonController>();
        }

        playerCharacterController = GetComponent<CharacterController>();
        if (playerCharacterController == null && playerController != null)
        {
            playerCharacterController = playerController.GetComponent<CharacterController>();
        }
    }

    private void Update()
    {
        if (playerCamera == null)
        {
            ClearOutline();
            SetLookLock(false);
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked)
        {
            SetLookLock(false);
            return;
        }

        if (heldObject != null)
        {
            ClearOutline();

            if (!heldObject.IsHeld)
            {
                heldObject = null;
                SetLookLock(false);
                UpdateTarget(null, Vector3.zero, false);
            }
            else
            {
                HandleHeldInput();
                RefreshCurrentTargetPrompt();
                return;
            }
        }

        SetLookLock(false);
        DetectTargetAndOutline();
        HandleWorldInput();
        RefreshCurrentTargetPrompt();
    }

    public void RefreshCurrentTargetPrompt()
    {
        IInteractable activeTarget = heldObject != null ? heldObject : currentTarget;

        if (activeTarget == null)
        {
            if (lastPublishedPrompt != null)
            {
                lastPublishedPrompt = null;
                OnTargetChanged?.Invoke(null);
            }
            return;
        }

        string nextPrompt = activeTarget.InteractionPrompt;
        if (currentTarget == activeTarget && nextPrompt == lastPublishedPrompt)
        {
            return;
        }

        lastPublishedPrompt = nextPrompt;
        OnTargetChanged?.Invoke(activeTarget);
    }

    private void DetectTargetAndOutline()
    {
        if (playerCamera == null)
        {
            ClearOutline();
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        LayerMask combinedMask = interactableMask | outlineMask;

        if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, combinedMask, QueryTriggerInteraction.Collide))
        {
            if (IsOccludedBeforeHit(ray, hit))
            {
                ClearOutline();
                UpdateTarget(null, Vector3.zero, false);
                return;
            }

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            UpdateTarget(interactable, hit.point, true);

            InteractableOutline outline = hit.collider.GetComponentInParent<InteractableOutline>();
            if (outline == null)
            {
                outline = hit.collider.GetComponentInChildren<InteractableOutline>();
            }

            WaterVolumeEffect waterEffect = hit.collider.GetComponentInParent<WaterVolumeEffect>();
            if (waterEffect != null && waterEffect.IsWaterActive)
            {
                outline = null;
            }

            SetOutline(outline);
            return;
        }

        ClearOutline();
        UpdateTarget(null, Vector3.zero, false);
    }
    private bool IsOccludedBeforeHit(Ray ray, RaycastHit targetHit)
    {
        float checkDistance = targetHit.distance - 0.02f;
        if (checkDistance <= 0.01f)
        {
            return false;
        }

        int blockerMask = ~(interactableMask | outlineMask);
        if (Physics.Raycast(ray, out RaycastHit blockerHit, checkDistance, blockerMask, QueryTriggerInteraction.Ignore))
        {
            if (blockerHit.collider != playerCharacterController &&
                blockerHit.collider.GetComponentInParent<FirstPersonController>() == null)
            {
                return true;
            }
        }

        return false;
    }

    private void SetOutline(InteractableOutline newOutline)
    {
        if (currentOutline == newOutline)
        {
            return;
        }

        ClearOutline();

        currentOutline = newOutline;
        if (currentOutline != null)
        {
            currentOutline.SetOutline(true);
        }
    }

    private void ClearOutline()
    {
        if (currentOutline != null)
        {
            currentOutline.SetOutline(false);
            currentOutline = null;
        }
    }

    private void UpdateTarget(IInteractable newTarget, Vector3 hitPoint, bool hasHit)
    {
        currentTargetHitPoint = hitPoint;
        hasTargetHitPoint = hasHit;

        if (currentTarget == newTarget)
        {
            return;
        }

        currentTarget = newTarget;
        lastPublishedPrompt = currentTarget != null ? currentTarget.InteractionPrompt : null;
        OnTargetChanged?.Invoke(currentTarget);
    }

    private void HandleWorldInput()
    {
        if (Keyboard.current == null || currentTarget == null)
        {
            return;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (currentTarget is GrabbableObject grabbable)
            {
                Ray ray = new Ray(PlayerCameraTransform.position, PlayerCameraTransform.forward);
                Vector3 grabPoint = hasTargetHitPoint ? currentTargetHitPoint : grabbable.transform.position;

                if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactableMask | outlineMask, QueryTriggerInteraction.Collide))
                {
                    if (hit.collider.GetComponentInParent<GrabbableObject>() == grabbable)
                    {
                        grabPoint = hit.point;
                    }
                }

                // Su kasasi tutulmadan once tekrar katilasir
                if (grabbable.TryGetComponent(out WaterVolumeEffect water))
                {
                    water.PrepareForPickup();
                }

                grabbable.PickUpAtPoint(PlayerCameraTransform, grabPoint, PlayerCollider);

                if (grabbable.IsHeld)
                {
                    heldObject = grabbable;
                    ClearOutline();
                    lastPublishedPrompt = heldObject.InteractionPrompt;
                    OnTargetChanged?.Invoke(heldObject);
                }
            }
            else
            {
                currentTarget.Interact(this);
            }
        }
    }

    private void HandleHeldInput()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            heldObject.Drop();
            heldObject = null;
            SetLookLock(false);
            UpdateTarget(null, Vector3.zero, false);
            return;
        }

        if (Mouse.current != null)
        {
            if (Mouse.current.rightButton.isPressed)
            {
                bool wasLookLocked = playerController != null && playerController.IsLookLocked;
                SetLookLock(true);

                if (wasLookLocked || playerController == null)
                {
                    Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                    if (mouseDelta.sqrMagnitude > 0.001f)
                    {
                        heldObject.AddManualRotation(mouseDelta);
                    }
                }
            }
            else
            {
                SetLookLock(false);

                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    heldObject.Throw(AimDirection);
                    heldObject = null;
                    UpdateTarget(null, Vector3.zero, false);
                }
            }
        }
    }

    private void SetLookLock(bool locked)
    {
        if (playerController != null)
        {
            playerController.IsLookLocked = locked;
        }
    }

    private void OnDisable()
    {
        if (heldObject != null)
        {
            heldObject.Drop(playSound: false);
            heldObject = null;
        }

        ClearOutline();
        SetLookLock(false);
        UpdateTarget(null, Vector3.zero, false);
    }

    public bool TryGetHeldGrabWorldPoint(out Vector3 grabWorldPoint)
    {
        if (heldObject != null && heldObject.IsHeld)
        {
            grabWorldPoint = heldObject.GetCurrentGrabWorldPoint();
            return true;
        }

        grabWorldPoint = Vector3.zero;
        return false;
    }
}
```

### `CameraHeadFollow.cs`

**Yol:** `Assets/_Project/Scripts/Player/CameraHeadFollow.cs`

```csharp
using UnityEngine;

public class CameraHeadFollow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator characterAnimator;

    [Header("Head Follow Settings")]
    [SerializeField] private bool alwaysFollowHead = false;
    [SerializeField] private float startFollowPitch = 5f;
    [SerializeField] private float fullFollowPitch = 35f;
    [SerializeField] private Vector3 eyeOffsetFromHead = new Vector3(0f, 0.1f, 0.16f);
    [SerializeField] private float positionSmoothSpeed = 20f;

    private Transform headBone;
    private Vector3 initialLocalPosition;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;

        if (characterAnimator != null)
        {
            headBone = characterAnimator.GetBoneTransform(HumanBodyBones.Head);
        }
    }

    private void LateUpdate()
    {
        if (headBone == null)
        {
            return;
        }

        Transform parentTransform = transform.parent;
        if (parentTransform == null)
        {
            return;
        }

        float followWeight = CalculateFollowWeight();
        Vector3 headLocalPosition = parentTransform.InverseTransformPoint(headBone.position);
        Vector3 headTargetLocalPosition = headLocalPosition + eyeOffsetFromHead;
        Vector3 desiredLocalPosition = Vector3.Lerp(initialLocalPosition, headTargetLocalPosition, followWeight);

        float blend = 1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, desiredLocalPosition, blend);
    }

    private float CalculateFollowWeight()
    {
        if (alwaysFollowHead)
        {
            return 1f;
        }

        float pitch = NormalizeAngle(transform.localEulerAngles.x);
        if (pitch <= startFollowPitch)
        {
            return 0f;
        }

        if (fullFollowPitch <= startFollowPitch)
        {
            return 1f;
        }

        return Mathf.Clamp01((pitch - startFollowPitch) / (fullFollowPitch - startFollowPitch));
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
        {
            angle -= 360f;
        }

        return angle;
    }
}
```

### `CharacterWeaponAndHeadIK.cs`

**Yol:** `Assets/_Project/Scripts/Player/CharacterWeaponAndHeadIK.cs`

```csharp
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class CharacterWeaponAndHeadIK : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform rightHandGrip;
    [SerializeField] private Transform leftHandGrip;
    [SerializeField] private Transform rightElbowHint;

    [Header("Head Look Settings")]
    [SerializeField] [Range(0f, 1f)] private float lookWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float bodyLookWeight = 0.25f;
    [SerializeField] [Range(0f, 1f)] private float headLookWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float clampWeight = 0.3f;
    [SerializeField] private float lookAheadDistance = 15f;

    [Header("Hand IK Settings")]
    [SerializeField] [Range(0f, 1f)] private float rightHandWeight = 1f;
    [SerializeField] [Range(0f, 1f)] private float leftHandWeight = 0f;
    [SerializeField] [Range(0f, 1f)] private float elbowHintWeight = 0.5f;
    [SerializeField] private float ikBlendSpeed = 12f;

    private Animator characterAnimator;
    private float currentRightHandWeight;
    private float currentLeftHandWeight;
    private bool isHoldingWeapon = true;

    private void Awake()
    {
        characterAnimator = GetComponent<Animator>();
    }

    public void SetWeaponHoldingState(bool holding)
    {
        isHoldingWeapon = holding;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (characterAnimator == null)
        {
            return;
        }

        ApplyHeadLookIK();
        ApplyHandIK();
    }

    private void ApplyHeadLookIK()
    {
        if (cameraTransform == null)
        {
            characterAnimator.SetLookAtWeight(0f);
            return;
        }

        Vector3 lookTarget = cameraTransform.position + cameraTransform.forward * lookAheadDistance;
        characterAnimator.SetLookAtWeight(lookWeight, bodyLookWeight, headLookWeight, 0f, clampWeight);
        characterAnimator.SetLookAtPosition(lookTarget);
    }

    private void ApplyHandIK()
    {
        float targetRightWeight = isHoldingWeapon && rightHandGrip != null ? rightHandWeight : 0f;
        float targetLeftWeight = isHoldingWeapon && leftHandGrip != null ? leftHandWeight : 0f;

        currentRightHandWeight = Mathf.MoveTowards(currentRightHandWeight, targetRightWeight, ikBlendSpeed * Time.deltaTime);
        currentLeftHandWeight = Mathf.MoveTowards(currentLeftHandWeight, targetLeftWeight, ikBlendSpeed * Time.deltaTime);

        characterAnimator.SetIKPositionWeight(AvatarIKGoal.RightHand, currentRightHandWeight);
        characterAnimator.SetIKRotationWeight(AvatarIKGoal.RightHand, currentRightHandWeight);

        if (rightHandGrip != null)
        {
            characterAnimator.SetIKPosition(AvatarIKGoal.RightHand, rightHandGrip.position);
            characterAnimator.SetIKRotation(AvatarIKGoal.RightHand, rightHandGrip.rotation);
        }

        if (rightElbowHint != null && currentRightHandWeight > 0.01f)
        {
            characterAnimator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, currentRightHandWeight * elbowHintWeight);
            characterAnimator.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbowHint.position);
        }
        else
        {
            characterAnimator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
        }

        characterAnimator.SetIKPositionWeight(AvatarIKGoal.LeftHand, currentLeftHandWeight);
        characterAnimator.SetIKRotationWeight(AvatarIKGoal.LeftHand, currentLeftHandWeight);

        if (leftHandGrip != null)
        {
            characterAnimator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandGrip.position);
            characterAnimator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandGrip.rotation);
        }
    }
}
```

### `FirstPersonArmOnlyView.cs`

**Yol:** `Assets/_Project/Scripts/Player/FirstPersonArmOnlyView.cs`

```csharp
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

public class FirstPersonArmOnlyView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private SkinnedMeshRenderer bodyRenderer;

    [Header("Visible Arms")]
    [SerializeField] private bool showRightArm = true;
    [SerializeField] private bool showLeftArm = false;
    [SerializeField] private bool includeShoulder = false;
    [SerializeField][Range(0.1f, 0.9f)] private float armWeightThreshold = 0.5f;

    [Header("Rendering")]
    [SerializeField] private bool renderOnWeaponLayer = true;
    [SerializeField] private string weaponLayerName = "WeaponViewmodel";
    [SerializeField] private bool keepBodyShadow = true;

    private Mesh runtimeArmMesh;

    private void Start()
    {
        if (!IsLocalPlayer())
        {
            return;
        }

        ApplyArmOnlyView();
    }

    private void OnDestroy()
    {
        if (runtimeArmMesh != null)
        {
            Destroy(runtimeArmMesh);
        }
    }

    private bool IsLocalPlayer()
    {
        NetworkObject parentNetworkObject = GetComponentInParent<NetworkObject>();
        return parentNetworkObject == null || !parentNetworkObject.IsSpawned || parentNetworkObject.IsOwner;
    }

    private void ApplyArmOnlyView()
    {
        if (characterAnimator == null || bodyRenderer == null)
        {
            return;
        }

        Mesh sourceMesh = bodyRenderer.sharedMesh;
        if (sourceMesh == null)
        {
            return;
        }

        if (!sourceMesh.isReadable)
        {
            Debug.LogError("FirstPersonArmOnlyView: Enable Read/Write on the character FBX Model import settings.", this);
            return;
        }

        HashSet<Transform> armBones = CollectArmBones();
        if (armBones.Count == 0)
        {
            return;
        }

        runtimeArmMesh = BuildFilteredArmMesh(sourceMesh, armBones);
        CreateArmRenderer(runtimeArmMesh);
        HideOriginalBodyForLocalView();
    }

    private HashSet<Transform> CollectArmBones()
    {
        HashSet<Transform> result = new HashSet<Transform>();

        if (showRightArm)
        {
            HumanBodyBones rightRoot = includeShoulder ? HumanBodyBones.RightShoulder : HumanBodyBones.RightUpperArm;
            CollectHierarchy(characterAnimator.GetBoneTransform(rightRoot), result);
        }

        if (showLeftArm)
        {
            HumanBodyBones leftRoot = includeShoulder ? HumanBodyBones.LeftShoulder : HumanBodyBones.LeftUpperArm;
            CollectHierarchy(characterAnimator.GetBoneTransform(leftRoot), result);
        }

        return result;
    }

    private void CollectHierarchy(Transform root, HashSet<Transform> targetSet)
    {
        if (root == null)
        {
            return;
        }

        targetSet.Add(root);
        int childCount = root.childCount;
        for (int i = 0; i < childCount; i++)
        {
            CollectHierarchy(root.GetChild(i), targetSet);
        }
    }

    private Mesh BuildFilteredArmMesh(Mesh sourceMesh, HashSet<Transform> armBones)
    {
        Transform[] bones = bodyRenderer.bones;
        bool[] isArmBone = new bool[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            isArmBone[i] = armBones.Contains(bones[i]);
        }

        BoneWeight[] weights = sourceMesh.boneWeights;
        bool[] isArmVertex = new bool[sourceMesh.vertexCount];
        for (int i = 0; i < weights.Length; i++)
        {
            BoneWeight weight = weights[i];
            float armWeight = 0f;

            if (IsBoneMarked(weight.boneIndex0, isArmBone))
            {
                armWeight += weight.weight0;
            }
            if (IsBoneMarked(weight.boneIndex1, isArmBone))
            {
                armWeight += weight.weight1;
            }
            if (IsBoneMarked(weight.boneIndex2, isArmBone))
            {
                armWeight += weight.weight2;
            }
            if (IsBoneMarked(weight.boneIndex3, isArmBone))
            {
                armWeight += weight.weight3;
            }

            isArmVertex[i] = armWeight >= armWeightThreshold;
        }

        Mesh filteredMesh = Instantiate(sourceMesh);
        filteredMesh.name = sourceMesh.name + "_FirstPersonArms";

        List<int> filteredTriangles = new List<int>();
        for (int subMeshIndex = 0; subMeshIndex < sourceMesh.subMeshCount; subMeshIndex++)
        {
            int[] sourceTriangles = sourceMesh.GetTriangles(subMeshIndex);
            filteredTriangles.Clear();

            for (int i = 0; i < sourceTriangles.Length; i += 3)
            {
                int v0 = sourceTriangles[i];
                int v1 = sourceTriangles[i + 1];
                int v2 = sourceTriangles[i + 2];

                if (isArmVertex[v0] && isArmVertex[v1] && isArmVertex[v2])
                {
                    filteredTriangles.Add(v0);
                    filteredTriangles.Add(v1);
                    filteredTriangles.Add(v2);
                }
            }

            filteredMesh.SetTriangles(filteredTriangles, subMeshIndex);
        }

        return filteredMesh;
    }

    private bool IsBoneMarked(int boneIndex, bool[] mask)
    {
        return boneIndex >= 0 && boneIndex < mask.Length && mask[boneIndex];
    }

    private void CreateArmRenderer(Mesh armMesh)
    {
        GameObject armObject = new GameObject("FirstPersonArmMesh");
        armObject.transform.SetParent(bodyRenderer.transform.parent, false);
        armObject.transform.localPosition = bodyRenderer.transform.localPosition;
        armObject.transform.localRotation = bodyRenderer.transform.localRotation;
        armObject.transform.localScale = bodyRenderer.transform.localScale;

        if (renderOnWeaponLayer)
        {
            int targetLayer = LayerMask.NameToLayer(weaponLayerName);
            if (targetLayer != -1)
            {
                armObject.layer = targetLayer;
            }
        }

        SkinnedMeshRenderer armRenderer = armObject.AddComponent<SkinnedMeshRenderer>();
        armRenderer.sharedMesh = armMesh;
        armRenderer.sharedMaterials = bodyRenderer.sharedMaterials;
        armRenderer.bones = bodyRenderer.bones;
        armRenderer.rootBone = bodyRenderer.rootBone;
        armRenderer.localBounds = bodyRenderer.localBounds;
        armRenderer.updateWhenOffscreen = true;
        armRenderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void HideOriginalBodyForLocalView()
    {
        if (keepBodyShadow)
        {
            bodyRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        else
        {
            bodyRenderer.enabled = false;
        }
    }
}
```

### `WeaponShoulderPivot.cs`

**Yol:** `Assets/_Project/Scripts/Player/WeaponShoulderPivot.cs`

```csharp
using UnityEngine;

[DefaultExecutionOrder(50)]
public class WeaponShoulderPivot : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private Transform rightHandGrip;

    [Header("Pitch Follow")]
    [SerializeField] private float minPitch = -60f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private float followSpeed = 35f;
    [SerializeField] private float upwardBackwardOffset = 0.08f;
    [SerializeField] private float downwardForwardOffset = 0.06f;

    [Header("Hand Reach Clamp")]
    [SerializeField] private float allowedHandGap = 0.005f;
    [SerializeField] private float maxHandPullDistance = 0.22f;

    private Transform rightHandBone;
    private Vector3 initialLocalPosition;
    private Vector3 baseLocalPosition;

    private void Awake()
    {
        initialLocalPosition = transform.localPosition;
        baseLocalPosition = initialLocalPosition;

        if (characterAnimator != null)
        {
            rightHandBone = characterAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        }
    }

    private void Update()
    {
        if (cameraHolder == null)
        {
            return;
        }

        float rawPitch = NormalizeAngle(cameraHolder.localEulerAngles.x);
        float clampedPitch = Mathf.Clamp(rawPitch, minPitch, maxPitch);
        Quaternion targetRotation = Quaternion.Euler(clampedPitch, 0f, 0f);

        float blend = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, blend);

        float zOffset = 0f;
        if (clampedPitch < 0f && minPitch < 0f)
        {
            float upRatio = clampedPitch / minPitch;
            zOffset = -upRatio * upwardBackwardOffset;
        }
        else if (clampedPitch > 0f && maxPitch > 0f)
        {
            float downRatio = clampedPitch / maxPitch;
            zOffset = downRatio * downwardForwardOffset;
        }

        Vector3 targetPosition = initialLocalPosition + new Vector3(0f, 0f, zOffset);
        baseLocalPosition = Vector3.Lerp(baseLocalPosition, targetPosition, blend);
        transform.localPosition = baseLocalPosition;
    }

    private void LateUpdate()
    {
        if (rightHandBone == null || rightHandGrip == null)
        {
            return;
        }

        Vector3 gripToHand = rightHandBone.position - rightHandGrip.position;
        float distance = gripToHand.magnitude;

        if (distance <= allowedHandGap)
        {
            return;
        }

        float pullAmount = Mathf.Min(distance - allowedHandGap, maxHandPullDistance);
        transform.position += gripToHand.normalized * pullAmount;
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
        {
            angle -= 360f;
        }

        return angle;
    }
}
```

---

## UI

### `InteractionUI.cs`

**Yol:** `Assets/_Project/Scripts/UI/InteractionUI.cs`

```csharp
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
```

### `LevelCardView.cs`

**Yol:** `Assets/_Project/Scripts/UI/LevelCardView.cs`

```csharp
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
```

### `LevelFlowController.cs`

**Yol:** `Assets/_Project/Scripts/UI/LevelFlowController.cs`

```csharp
using TMPro;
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
    private float elapsedSeconds;
    private int lastDisplayedSecond = -1;
    private TextMeshProUGUI hudTimerText;
    private RectTransform hudTimerFallbackRoot;
    private bool isPaused;
    private bool isCompleted;

    private static string savedCheckpointScene;
    private static Vector3 savedCheckpointPosition;
    private static Quaternion savedCheckpointRotation;
    private static bool hasSavedCheckpoint;
    private static bool restartFromCheckpoint;

    private void Awake()
    {
        Time.timeScale = 1f;
        RuntimeUIBuilder.EnsureEventSystem();

        if (playerController == null)
        {
            playerController = FindAnyObjectByType<FirstPersonController>();
        }

        if (propertyGun == null)
        {
            propertyGun = FindAnyObjectByType<PropertyGun>();
        }

        if (initialSpawnPoint != null)
        {
            activeSpawnPosition = initialSpawnPoint.position;
            activeSpawnRotation = initialSpawnPoint.rotation;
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

        if (playerController != null)
        {
            playerController.AllowEscapeCursorToggle = false;
            playerController.SetCursorLock(true);
        }

        HandleStoredPropertyChanged(propertyGun != null ? propertyGun.StoredProperty : null);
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
            AudioManager.Play(SfxId.Respawn);
            restartFromCheckpoint = hasCheckpoint;
            SceneFlowManager.RestartCurrentScene();
        }
    }

    private void OnDestroy()
    {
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
            pauseRestartButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.RestartCurrentScene(); });
            UiButtonHoverSfx.Attach(pauseRestartButton);
        }

        if (pauseMenuButton != null)
        {
            pauseMenuButton.onClick.RemoveAllListeners();
            pauseMenuButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.LoadMainMenu(); });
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
                if (!string.IsNullOrEmpty(nextSceneName))
                {
                    SceneFlowManager.LoadScene(nextSceneName);
                }
                else
                {
                    SceneFlowManager.LoadScene(SceneFlowManager.Level1Scene);
                }
            });
            UiButtonHoverSfx.Attach(nextLevelButton);
        }

        if (completeReplayButton != null)
        {
            completeReplayButton.onClick.RemoveAllListeners();
            completeReplayButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.RestartCurrentScene(); });
            UiButtonHoverSfx.Attach(completeReplayButton);
        }

        if (completeMenuButton != null)
        {
            completeMenuButton.onClick.RemoveAllListeners();
            completeMenuButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.LoadMainMenu(); });
            UiButtonHoverSfx.Attach(completeMenuButton);
        }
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

        if (pauseRestartButtonLabel != null)
        {
            pauseRestartButtonLabel.text = LocalizationManager.Get("pause_restart");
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

        if (nextLevelButtonLabel != null)
        {
            nextLevelButtonLabel.text = hasNext
                ? LocalizationManager.Get("complete_next")
                : LocalizationManager.Get("complete_from_start");
        }

        if (completeReplayButtonLabel != null)
        {
            completeReplayButtonLabel.text = LocalizationManager.Get("complete_replay");
        }

        if (completeMenuButtonLabel != null)
        {
            completeMenuButtonLabel.text = LocalizationManager.Get("pause_menu");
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
    }

    public static void ClearSavedCheckpoint()
    {
        hasSavedCheckpoint = false;
        savedCheckpointScene = null;
    }

    public void RespawnPlayer()
    {
        if (playerController != null)
        {
            playerController.TeleportTo(activeSpawnPosition, activeSpawnRotation);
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
        Time.timeScale = paused ? 0f : 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(paused);
        }

        if (playerController != null)
        {
            playerController.SetCursorLock(!paused);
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
        Time.timeScale = 0f;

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
                string bestKey = "Physicore-Transfer_BestTime_" + levelNumber;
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

        if (playerController != null)
        {
            playerController.SetCursorLock(false);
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
```

### `MainMenuCameraOrbit.cs`

**Yol:** `Assets/_Project/Scripts/UI/MainMenuCameraOrbit.cs`

```csharp
using UnityEngine;

public class MainMenuCameraOrbit : MonoBehaviour
{
    [SerializeField] private Vector3 lookTarget = new Vector3(0f, 1.1f, 0f);
    [SerializeField] private float radius = 9.5f;
    [SerializeField] private float height = 4.2f;
    [SerializeField] private float orbitSpeed = 10f;

    private float currentAngle = 25f;

    private void LateUpdate()
    {
        currentAngle += orbitSpeed * Time.deltaTime;
        float rad = currentAngle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(Mathf.Sin(rad) * radius, height, -Mathf.Cos(rad) * radius);
        transform.position = lookTarget + offset;
        transform.LookAt(lookTarget);
    }
}
```

### `MainMenuController.cs`

**Yol:** `Assets/_Project/Scripts/UI/MainMenuController.cs`

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public const string UnlockedLevelPrefKey = "Physicore-Transfer_UnlockedLevel";
    private const int CardsPerPage = 3;

    [Serializable]
    public struct LevelCardData
    {
        [Tooltip("1, 2, 3... seklinde bolum sirasi. 0 birakilirsa kart sirasi kullanilir.")]
        public int levelIndex;
        [Tooltip("Kart tiklandiginda yuklenecek sahne adi.")]
        public string targetSceneName;
        [Tooltip("Isaretliyse asagidaki Inspector metinleri kullanilir; isaretsizse LocalizationManager anahtarlari kullanilir.")]
        public bool useCustomInspectorText;

        [Header("Localization Keys")]
        [Tooltip("LocalizationManager icindeki bolum etiketi anahtari.")]
        public string levelNumberKey;
        [Tooltip("LocalizationManager icindeki bolum basligi anahtari.")]
        public string titleKey;

        [Header("Inspector Custom Texts (TR / EN)")]
        [Tooltip("Ozel bolum etiketi (Turkce).")]
        public string customLabelTR;
        [Tooltip("Ozel bolum etiketi (Ingilizce).")]
        public string customLabelEN;
        [Tooltip("Ozel bolum basligi (Turkce).")]
        public string customTitleTR;
        [Tooltip("Ozel bolum basligi (Ingilizce).")]
        public string customTitleEN;
    }

    [Header("Menu Texts")]
    [Tooltip("Ana baslik altindaki alt baslik metin bileseni.")]
    [SerializeField] private TextMeshProUGUI subtitleText;
    [Tooltip("Bolum secim bolumunun ustundeki etiket metni.")]
    [SerializeField] private TextMeshProUGUI levelSelectLabelText;
    [Tooltip("Ekranin altinda kontrolleri gosteren metin bileseni.")]
    [SerializeField] private TextMeshProUGUI controlsText;
    [Tooltip("Test sahnesi butonunun icindeki yazi bileseni (bos birakilirsa butondan otomatik bulunur).")]
    [SerializeField] private TextMeshProUGUI testButtonLabel;
    [Tooltip("Level sifirlama butonunun icindeki yazi bileseni (bos birakilirsa butondan otomatik bulunur).")]
    [SerializeField] private TextMeshProUGUI resetProgressButtonLabel;

    [Header("Action Buttons")]
    [Tooltip("Test sahnesini acan buton.")]
    [SerializeField] private Button testButton;
    [Tooltip("Acik bolum ilerlemesini sifirlayip yalnizca 1. bolumu acik birakan buton.")]
    [SerializeField] private Button resetProgressButton;
    [Tooltip("Oyundan cikis yapan buton.")]
    [SerializeField] private Button quitButton;
    [Tooltip("Ayarlar panelini acan buton.")]
    [SerializeField] private Button settingsButton;
    [Tooltip("Ayarlar butonunun yazi bileseni.")]
    [SerializeField] private TextMeshProUGUI settingsButtonLabel;
    [Tooltip("Ayarlar menusu UI bileseni.")]
    [SerializeField] private SettingsMenuUI settingsMenuUI;

    [Header("Progression & Cards")]
    [Tooltip("Test sirasinda tum bolumleri acmak icin isaretle.")]
    [SerializeField] private bool unlockAllLevels;
    [Tooltip("Bolum kartlarinin dizilecegi ust konteyner (LevelCardsRow).")]
    [SerializeField] private Transform levelCardsContainer;
    [Tooltip("Cogaltilacak ornek bolum karti sablonu.")]
    [SerializeField] private LevelCardView levelCardTemplate;
    [Tooltip("Menude gosterilecek bolumlerin listesi. Bos birakilirsa varsayilan 3 bolum yuklenir.")]
    [SerializeField] private LevelCardData[] levels;

    [Header("Page Navigation (3+ Levels)")]
    [Tooltip("Onceki sayfa (sol ok) butonu.")]
    [SerializeField] private Button prevPageButton;
    [Tooltip("Sonraki sayfa (sag ok) butonu.")]
    [SerializeField] private Button nextPageButton;
    [Tooltip("Istege bagli sayfa gostergesi metni (orn. 1/2).")]
    [SerializeField] private TextMeshProUGUI pageIndicatorLabel;

    private readonly List<LevelCardView> spawnedCards = new List<LevelCardView>();
    private int currentPageIndex;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        RuntimeUIBuilder.EnsureEventSystem();
        EnsureDefaultLevels();
        ResolveFallbackReferences();
        BindMainButtons();
        BuildLevelCards();
        RefreshLocalizedTexts();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshLocalizedTexts();
    }

    public static int GetHighestUnlockedLevel()
    {
        return Mathf.Max(1, PlayerPrefs.GetInt(UnlockedLevelPrefKey, 1));
    }

    public static void UnlockLevel(int levelNumber)
    {
        int current = GetHighestUnlockedLevel();
        if (levelNumber > current)
        {
            PlayerPrefs.SetInt(UnlockedLevelPrefKey, levelNumber);
            PlayerPrefs.Save();
        }
    }

    public void ResetLevelProgress()
    {
        PlayerPrefs.DeleteKey(UnlockedLevelPrefKey);
        int maxLevels = Mathf.Max(10, levels != null ? levels.Length : 0);
        for (int i = 1; i <= maxLevels; i++)
        {
            PlayerPrefs.DeleteKey("Physicore-Transfer_BestTime_" + i);
        }
        PlayerPrefs.Save();
        currentPageIndex = 0;
        RefreshLocalizedTexts();
    }

    public void PreviousLevelPage()
    {
        if (currentPageIndex <= 0)
        {
            return;
        }

        currentPageIndex--;
        RefreshLocalizedTexts();
    }

    public void NextLevelPage()
    {
        int totalPages = GetTotalPages();
        if (currentPageIndex >= totalPages - 1)
        {
            return;
        }

        currentPageIndex++;
        RefreshLocalizedTexts();
    }

    private int GetTotalPages()
    {
        int totalLevels = levels != null ? levels.Length : 0;
        if (totalLevels <= CardsPerPage)
        {
            return 1;
        }

        return Mathf.CeilToInt(totalLevels / (float)CardsPerPage);
    }

    private void EnsureDefaultLevels()
    {
        LevelCardData[] defaults = new LevelCardData[]
        {
            new LevelCardData
            {
                levelIndex = 1,
                levelNumberKey = "lvl1_label",
                titleKey = "lvl1_title",
                targetSceneName = SceneFlowManager.Level1Scene
            },
            new LevelCardData
            {
                levelIndex = 2,
                levelNumberKey = "lvl2_label",
                titleKey = "lvl2_title",
                targetSceneName = SceneFlowManager.Level2Scene
            },
            new LevelCardData
            {
                levelIndex = 3,
                levelNumberKey = "lvl3_label",
                titleKey = "lvl3_title",
                targetSceneName = SceneFlowManager.Level3Scene
            },
            new LevelCardData
            {
                levelIndex = 4,
                levelNumberKey = "lvl4_label",
                titleKey = "lvl4_title",
                targetSceneName = SceneFlowManager.Level4Scene
            },
            new LevelCardData
            {
                levelIndex = 5,
                levelNumberKey = "lvl5_label",
                titleKey = "lvl5_title",
                targetSceneName = SceneFlowManager.Level5Scene
            },
            new LevelCardData
            {
                levelIndex = 6,
                levelNumberKey = "lvl6_label",
                titleKey = "lvl6_title",
                targetSceneName = SceneFlowManager.Level6Scene
            },
            new LevelCardData
            {
                levelIndex = 7,
                levelNumberKey = "lvl7_label",
                titleKey = "lvl7_title",
                targetSceneName = SceneFlowManager.Level7Scene
            },
            new LevelCardData
            {
                levelIndex = 8,
                levelNumberKey = "lvl8_label",
                titleKey = "lvl8_title",
                targetSceneName = SceneFlowManager.Level8Scene
            }
        };

        if (levels == null || levels.Length == 0)
        {
            levels = defaults;
            return;
        }

        List<LevelCardData> merged = new List<LevelCardData>(levels);
        for (int i = 0; i < defaults.Length; i++)
        {
            LevelCardData candidate = defaults[i];
            if (!SceneFlowManager.IsSceneInBuild(candidate.targetSceneName))
            {
                continue;
            }

            bool exists = false;
            for (int j = 0; j < merged.Count; j++)
            {
                if (string.Equals(merged[j].targetSceneName, candidate.targetSceneName, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                merged.Add(candidate);
            }
        }

        levels = merged.ToArray();
    }

    private void ResolveFallbackReferences()
    {
        if (levelCardTemplate == null)
        {
            levelCardTemplate = GetComponentInChildren<LevelCardView>(true);
        }

        if (levelCardsContainer == null && levelCardTemplate != null)
        {
            levelCardsContainer = levelCardTemplate.transform.parent;
        }

        if (testButtonLabel == null && testButton != null)
        {
            testButtonLabel = testButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        if (resetProgressButtonLabel == null && resetProgressButton != null)
        {
            resetProgressButtonLabel = resetProgressButton.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    private void BindMainButtons()
    {
        if (testButton != null)
        {
            testButton.onClick.RemoveAllListeners();
            testButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.LoadScene(SceneFlowManager.TestScene); });
            UiButtonHoverSfx.Attach(testButton);
        }

        if (resetProgressButton != null)
        {
            resetProgressButton.onClick.RemoveAllListeners();
            resetProgressButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ResetLevelProgress(); });
            UiButtonHoverSfx.Attach(resetProgressButton);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.QuitGame(); });
            UiButtonHoverSfx.Attach(quitButton);
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.RemoveAllListeners();
            settingsButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SfxId.UiClick);
                if (settingsMenuUI != null)
                {
                    settingsMenuUI.Open();
                }
            });
            UiButtonHoverSfx.Attach(settingsButton);
        }

        if (prevPageButton != null)
        {
            prevPageButton.onClick.RemoveAllListeners();
            prevPageButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); PreviousLevelPage(); });
            UiButtonHoverSfx.Attach(prevPageButton);
        }

        if (nextPageButton != null)
        {
            nextPageButton.onClick.RemoveAllListeners();
            nextPageButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); NextLevelPage(); });
            UiButtonHoverSfx.Attach(nextPageButton);
        }
    }

    private void BuildLevelCards()
    {
        spawnedCards.Clear();

        if (levelCardTemplate == null || levels == null || levels.Length == 0)
        {
            return;
        }

        Transform parent = levelCardsContainer != null ? levelCardsContainer : levelCardTemplate.transform.parent;

        levelCardTemplate.gameObject.SetActive(true);
        spawnedCards.Add(levelCardTemplate);

        for (int i = 1; i < levels.Length; i++)
        {
            LevelCardView instance = Instantiate(levelCardTemplate, parent);
            instance.name = "LevelCard_" + (i + 1);
            spawnedCards.Add(instance);
        }
    }

    private static string PickLang(bool isTurkish, string trValue, string enValue, string fallbackKey)
    {
        if (isTurkish && !string.IsNullOrWhiteSpace(trValue))
        {
            return trValue;
        }

        if (!isTurkish && !string.IsNullOrWhiteSpace(enValue))
        {
            return enValue;
        }

        if (!string.IsNullOrWhiteSpace(trValue))
        {
            return trValue;
        }

        if (!string.IsNullOrWhiteSpace(enValue))
        {
            return enValue;
        }

        return LocalizationManager.Get(fallbackKey);
    }

    private void RefreshPageNavigationUI(int totalLevels, int totalPages)
    {
        bool hasMultiplePages = totalLevels > CardsPerPage && totalPages > 1;
        if (!hasMultiplePages)
        {
            currentPageIndex = 0;
            if (prevPageButton != null)
            {
                prevPageButton.gameObject.SetActive(false);
            }

            if (nextPageButton != null)
            {
                nextPageButton.gameObject.SetActive(false);
            }

            if (pageIndicatorLabel != null)
            {
                pageIndicatorLabel.gameObject.SetActive(false);
            }
            return;
        }

        currentPageIndex = Mathf.Clamp(currentPageIndex, 0, totalPages - 1);

        bool showPrev = currentPageIndex > 0;
        bool showNext = currentPageIndex < totalPages - 1;

        if (prevPageButton != null)
        {
            prevPageButton.gameObject.SetActive(showPrev);
            if (showPrev)
            {
                prevPageButton.transform.SetAsFirstSibling();
            }
        }

        if (nextPageButton != null)
        {
            nextPageButton.gameObject.SetActive(showNext);
            if (showNext)
            {
                nextPageButton.transform.SetAsLastSibling();
            }
        }

        if (pageIndicatorLabel != null)
        {
            pageIndicatorLabel.gameObject.SetActive(true);
            pageIndicatorLabel.text = $"{currentPageIndex + 1}/{totalPages}";
        }
    }

    public void RefreshLocalizedTexts()
    {
        bool isTurkish = LocalizationManager.CurrentLanguage == Language.Turkish;

        if (subtitleText != null)
        {
            subtitleText.text = LocalizationManager.Get("menu_subtitle");
        }

        if (levelSelectLabelText != null)
        {
            levelSelectLabelText.text = LocalizationManager.Get("menu_select_label");
        }

        if (controlsText != null)
        {
            controlsText.text = LocalizationManager.Get("menu_controls");
        }

        if (testButtonLabel != null)
        {
            testButtonLabel.text = LocalizationManager.Get("menu_test_btn");
        }

        if (resetProgressButtonLabel != null)
        {
            resetProgressButtonLabel.text = isTurkish ? "İLERLEMEYİ SIFIRLA" : "RESET PROGRESS";
        }

        if (settingsButtonLabel != null)
        {
            settingsButtonLabel.text = LocalizationManager.Get("settings_btn");
        }

        int totalLevels = levels != null ? levels.Length : 0;
        int totalPages = GetTotalPages();
        currentPageIndex = Mathf.Clamp(currentPageIndex, 0, totalPages - 1);

        int pageStart = currentPageIndex * CardsPerPage;
        int pageEnd = Mathf.Min(pageStart + CardsPerPage, totalLevels);

        int highestUnlocked = GetHighestUnlockedLevel();
        int count = Mathf.Min(spawnedCards.Count, totalLevels);

        for (int i = 0; i < count; i++)
        {
            bool visibleOnPage = i >= pageStart && i < pageEnd;
            spawnedCards[i].gameObject.SetActive(visibleOnPage);

            if (!visibleOnPage)
            {
                continue;
            }

            LevelCardData data = levels[i];
            int cardLevelNum = data.levelIndex > 0 ? data.levelIndex : (i + 1);
            bool isUnlocked = unlockAllLevels || cardLevelNum <= highestUnlocked;

            string levelLabel = data.useCustomInspectorText
                ? PickLang(isTurkish, data.customLabelTR, data.customLabelEN, data.levelNumberKey)
                : LocalizationManager.Get(data.levelNumberKey);

            string title = data.useCustomInspectorText
                ? PickLang(isTurkish, data.customTitleTR, data.customTitleEN, data.titleKey)
                : LocalizationManager.Get(data.titleKey);

            string sceneToLoad = data.targetSceneName;

            spawnedCards[i].Bind(
                levelLabel,
                title,
                isUnlocked,
                () => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.LoadScene(sceneToLoad); }
            );
        }

        RefreshPageNavigationUI(totalLevels, totalPages);
    }
}
```

### `RuntimeUIBuilder.cs`

**Yol:** `Assets/_Project/Scripts/UI/RuntimeUIBuilder.cs`

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class RuntimeUIBuilder
{
    public static EventSystem EnsureEventSystem()
    {
        EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
        if (existing != null)
        {
            return existing;
        }

        GameObject go = new GameObject("EventSystem");
        EventSystem es = go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
        return es;
    }

    public static Canvas CreateOverlayCanvas(string name, int sortingOrder = 20)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    public static Image CreatePanel(string name, Transform parent, Color color)
    {
        RectTransform rect = CreateRect(name, parent);
        Image img = rect.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static void StretchFull(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    public static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        RectTransform rect = CreateRect(name, parent);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Color normalColor,
        Color textColor,
        float fontSize,
        float preferredHeight,
        UnityEngine.Events.UnityAction onClick)
    {
        Image bg = CreatePanel(name, parent, normalColor);
        LayoutElement layout = bg.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = preferredHeight;
        layout.minHeight = preferredHeight;

        Button btn = bg.gameObject.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        btn.targetGraphic = bg;

        if (onClick != null)
        {
            btn.onClick.AddListener(onClick);
        }

        UiButtonHoverSfx.Attach(btn);

        TextMeshProUGUI tmp = CreateText("Label", bg.transform, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(tmp.rectTransform, 12f);
        return btn;
    }

    public static VerticalLayoutGroup AddVerticalLayout(GameObject target, float spacing, RectOffset padding, bool childControlWidth = true, bool childControlHeight = true)
    {
        VerticalLayoutGroup group = target.AddComponent<VerticalLayoutGroup>();
        group.spacing = spacing;
        group.padding = padding;
        group.childAlignment = TextAnchor.UpperLeft;
        group.childControlWidth = childControlWidth;
        group.childControlHeight = childControlHeight;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;
        return group;
    }
}
```

### `ScreenFader.cs`

**Yol:** `Assets/_Project/Scripts/UI/ScreenFader.cs`

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ScreenFader : MonoBehaviour
{
    private const float FadeDuration = 0.35f;

    public static ScreenFader Instance { get; private set; }

    private Image fadeImage;
    private bool isTransitioning;
    private Coroutine activeCoroutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreate()
    {
        if (Instance != null)
        {
            return;
        }

        ScreenFader existing = FindAnyObjectByType<ScreenFader>();
        if (existing != null)
        {
            return;
        }

        GameObject go = new GameObject("ScreenFader");
        go.AddComponent<ScreenFader>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void BuildOverlay()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        gameObject.AddComponent<GraphicRaycaster>();

        GameObject imageGo = new GameObject("FadeOverlay");
        imageGo.transform.SetParent(transform, false);

        RectTransform rt = imageGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        fadeImage = imageGo.AddComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
        fadeImage.raycastTarget = false;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (fadeImage == null)
        {
            return;
        }

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }

        activeCoroutine = StartCoroutine(FadeInRoutine());
    }

    public void FadeAndLoadScene(string sceneName)
    {
        if (isTransitioning || string.IsNullOrEmpty(sceneName))
        {
            return;
        }

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }

        activeCoroutine = StartCoroutine(FadeOutAndLoadRoutine(sceneName, -1));
    }

    public void FadeAndLoadScene(int buildIndex)
    {
        if (isTransitioning || buildIndex < 0)
        {
            return;
        }

        if (activeCoroutine != null)
        {
            StopCoroutine(activeCoroutine);
        }

        activeCoroutine = StartCoroutine(FadeOutAndLoadRoutine(null, buildIndex));
    }

    private IEnumerator FadeOutAndLoadRoutine(string sceneName, int buildIndex)
    {
        isTransitioning = true;
        if (fadeImage != null)
        {
            fadeImage.raycastTarget = true;
            yield return FadeAlpha(fadeImage.color.a, 1f, FadeDuration);
        }

        if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(buildIndex);
        }

        isTransitioning = false;
    }

    private IEnumerator FadeInRoutine()
    {
        if (fadeImage == null)
        {
            yield break;
        }

        fadeImage.raycastTarget = true;
        yield return FadeAlpha(fadeImage.color.a, 0f, FadeDuration);
        fadeImage.raycastTarget = false;
        activeCoroutine = null;
    }

    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        float elapsed = 0f;
        Color c = fadeImage.color;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            c.a = Mathf.Lerp(from, to, t);
            fadeImage.color = c;
            yield return null;
        }

        c.a = to;
        fadeImage.color = c;
    }
}
```

### `SettingsMenuUI.cs`

**Yol:** `Assets/_Project/Scripts/UI/SettingsMenuUI.cs`

```csharp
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
```

### `TutorialPanelController.cs`

**Yol:** `Assets/_Project/Scripts/UI/TutorialPanelController.cs`

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TutorialPanelController : MonoBehaviour
{
    public enum TutorialTriggerType
    {
        MoveWithWASD,
        JumpWithSpace,
        AbsorbAnyProperty,
        ReleaseAnyProperty,
        SwapAnyProperty,
        GrabOrThrowObject,
        BreakAnyObject,
        ActivatePressurePlate,
        ManualTrigger
    }

    [Serializable]
    public struct TutorialStepData
    {
        [Tooltip("Adimin baslik metni (Turkce).")]
        public string titleTr;
        [Tooltip("Adimin baslik metni (Ingilizce).")]
        public string titleEn;
        [Tooltip("Oyuncuya yapmasi gerekeni anlatan aciklama (Turkce).")]
        [TextArea(2, 4)] public string instructionTr;
        [Tooltip("Oyuncuya yapmasi gerekeni anlatan aciklama (Ingilizce).")]
        [TextArea(2, 4)] public string instructionEn;
        [Tooltip("Bu adimin otomatik tamamlanmasi icin oyuncunun yapmasi gereken eylem.")]
        public TutorialTriggerType triggerType;
        [Tooltip("ActivatePressurePlate secildiginde izlenecek hedef PressurePlate.")]
        public PressurePlate targetPressurePlate;
        [Tooltip("ManualTrigger secildiginde izlenecek hedef TutorialZoneTrigger.")]
        public TutorialZoneTrigger targetManualTrigger;
    }

    [Header("UI References")]
    [Tooltip("Tutorial panelinin ana kok objesi (tum adimlar bitince gizlenebilir).")]
    [SerializeField] private GameObject panelRoot;
    [Tooltip("Panelin ustundeki adim sayaci metni (ornek: ADIM 1 / 3).")]
    [SerializeField] private TextMeshProUGUI stepCounterText;
    [Tooltip("Mevcut tutorial adiminin baslik metni.")]
    [SerializeField] private TextMeshProUGUI stepTitleText;
    [Tooltip("Mevcut tutorial adiminin detayli aciklama metni.")]
    [SerializeField] private TextMeshProUGUI stepInstructionText;

    [Header("Transition & Flow")]
    [Tooltip("Ara adimlar tamamlandiginda bir sonrakine gecmeden once beklenecek gecikme (saniye).")]
    [SerializeField] private float nextStepDelay = 0.45f;
    [Tooltip("Son adim tamamlandiginda panel kapanmadan once beklenecek gecikme (saniye).")]
    [SerializeField] private float finishDelay = 1.2f;
    [Tooltip("Isaretliyse son adim da tamamlandiginda tutorial paneli otomatik kapanir.")]
    [SerializeField] private bool hidePanelWhenFinished = true;
    [Tooltip("Bu sahnede gosterilecek tutorial adimlari. Tetikleyiciler: MoveWithWASD (WASD), JumpWithSpace (yerden ayrilma), GrabOrThrowObject (tutma/firlatma), BreakAnyObject (nesne kirilma), ActivatePressurePlate (plaka), ManualTrigger (bolge), Absorb/Release (ozellik cek/aktar).")]
    [SerializeField] private List<TutorialStepData> steps = new List<TutorialStepData>();

    private PropertyGun propertyGun;
    private FirstPersonController firstPersonController;
    private PropertyDefinition lastKnownStoredProperty;
    private int currentStepIndex;
    private bool isTransitioningStep;
    private bool isCompleted;

    public int CurrentStepIndex => currentStepIndex;

    private void Awake()
    {
        propertyGun = FindAnyObjectByType<PropertyGun>();
        firstPersonController = FindAnyObjectByType<FirstPersonController>();
    }

    private void OnEnable()
    {
        if (propertyGun != null)
        {
            lastKnownStoredProperty = propertyGun.StoredProperty;
            propertyGun.OnStoredPropertyChanged += HandleStoredPropertyChanged;
        }

        PropertyReceiver.OnAnyShattered += HandleAnyShattered;
        GrabbableObject.OnAnyGrabbed += HandleAnyGrabOrThrow;
        GrabbableObject.OnAnyThrown += HandleAnyGrabOrThrow;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        if (propertyGun != null)
        {
            propertyGun.OnStoredPropertyChanged -= HandleStoredPropertyChanged;
        }

        PropertyReceiver.OnAnyShattered -= HandleAnyShattered;
        GrabbableObject.OnAnyGrabbed -= HandleAnyGrabOrThrow;
        GrabbableObject.OnAnyThrown -= HandleAnyGrabOrThrow;
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void Start()
    {
        if (steps == null || steps.Count == 0)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
            return;
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }

        RefreshUI();
    }

    private void Update()
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        TutorialTriggerType currentTrigger = steps[currentStepIndex].triggerType;
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        switch (currentTrigger)
        {
            case TutorialTriggerType.MoveWithWASD:
                if (keyboard != null && (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed))
                {
                    CompleteCurrentStep();
                }
                break;

            case TutorialTriggerType.JumpWithSpace:
                if (firstPersonController != null && !firstPersonController.IsGrounded)
                {
                    CompleteCurrentStep();
                }
                break;

            // GrabOrThrowObject: GrabbableObject.OnAnyGrabbed / OnAnyThrown olaylari ile tamamlanir.
            // BreakAnyObject: PropertyReceiver.OnAnyShattered olayi ile tamamlanir.

            case TutorialTriggerType.ActivatePressurePlate:
                PressurePlate targetPlate = steps[currentStepIndex].targetPressurePlate;
                if (targetPlate != null && targetPlate.IsPressed)
                {
                    CompleteCurrentStep();
                }
                break;
        }
    }

    private void HandleAnyShattered()
    {
        CompleteTrigger(TutorialTriggerType.BreakAnyObject);
    }

    private void HandleAnyGrabOrThrow()
    {
        CompleteTrigger(TutorialTriggerType.GrabOrThrowObject);
    }

    private void HandleStoredPropertyChanged(PropertyDefinition newProp)
    {
        PropertyDefinition previous = lastKnownStoredProperty;
        lastKnownStoredProperty = newProp;

        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        TutorialTriggerType currentTrigger = steps[currentStepIndex].triggerType;

        if (currentTrigger == TutorialTriggerType.AbsorbAnyProperty && previous == null && newProp != null)
        {
            CompleteCurrentStep();
        }
        else if (currentTrigger == TutorialTriggerType.ReleaseAnyProperty && previous != null && newProp == null)
        {
            CompleteCurrentStep();
        }
        else if (currentTrigger == TutorialTriggerType.SwapAnyProperty && previous != null && newProp != null && previous != newProp)
        {
            CompleteCurrentStep();
        }
    }

    private void HandleLanguageChanged(Language _)
    {
        RefreshUI();
    }

    public void CompleteCurrentStep()
    {
        if (isCompleted || isTransitioningStep)
        {
            return;
        }

        StartCoroutine(AdvanceStepRoutine());
    }

    public void CompleteTrigger(TutorialTriggerType triggerToComplete)
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        if (steps[currentStepIndex].triggerType == triggerToComplete)
        {
            CompleteCurrentStep();
        }
    }

    public bool TryCompleteManualStep(TutorialZoneTrigger trigger)
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return false;
        }

        if (steps[currentStepIndex].triggerType != TutorialTriggerType.ManualTrigger)
        {
            return false;
        }

        TutorialZoneTrigger expected = steps[currentStepIndex].targetManualTrigger;
        if (expected != null && expected != trigger)
        {
            return false;
        }

        CompleteCurrentStep();
        return true;
    }

    public bool TryCompleteManualStep(int requiredStepIndex)
    {
        if (isCompleted || isTransitioningStep || steps == null || currentStepIndex >= steps.Count)
        {
            return false;
        }

        if (requiredStepIndex >= 0 && currentStepIndex != requiredStepIndex)
        {
            return false;
        }

        if (steps[currentStepIndex].triggerType != TutorialTriggerType.ManualTrigger)
        {
            return false;
        }

        CompleteCurrentStep();
        return true;
    }

    private IEnumerator AdvanceStepRoutine()
    {
        isTransitioningStep = true;
        bool isLastStep = currentStepIndex + 1 >= steps.Count;

        if (stepTitleText != null)
        {
            bool isTr = LocalizationManager.CurrentLanguage == Language.Turkish;
            stepTitleText.text = isTr ? "TAMAMLANDI!" : "COMPLETED!";
        }

        float delay = isLastStep ? finishDelay : nextStepDelay;
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        currentStepIndex++;
        isTransitioningStep = false;

        if (currentStepIndex >= steps.Count)
        {
            isCompleted = true;
            if (hidePanelWhenFinished && panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
            yield break;
        }

        RefreshUI();
        AudioManager.Play(SfxId.TutorialPopup);
    }

    public void RefreshUI()
    {
        if (steps == null || currentStepIndex >= steps.Count)
        {
            return;
        }

        TutorialStepData step = steps[currentStepIndex];
        bool isTr = LocalizationManager.CurrentLanguage == Language.Turkish;

        if (stepCounterText != null)
        {
            stepCounterText.text = isTr
                ? $"ADIM {currentStepIndex + 1} / {steps.Count}"
                : $"STEP {currentStepIndex + 1} / {steps.Count}";
        }

        if (stepTitleText != null)
        {
            stepTitleText.text = isTr ? step.titleTr : step.titleEn;
        }

        if (stepInstructionText != null)
        {
            stepInstructionText.text = isTr ? step.instructionTr : step.instructionEn;
        }
    }
}
```

### `UiButtonHoverSfx.cs`

**Yol:** `Assets/_Project/Scripts/UI/UiButtonHoverSfx.cs`

```csharp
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
```

---

## Editor

### `SfxEntryDrawer.cs`

**Yol:** `Assets/_Project/Scripts/Editor/SfxEntryDrawer.cs`

```csharp
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(AudioManager.SfxEntry))]
public class SfxEntryDrawer : PropertyDrawer
{
    private const float Spacing = 2f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        float height = EditorGUIUtility.singleLineHeight + Spacing;
        height += GetChildHeight(property, "id");
        height += GetChildHeight(property, "clips");
        height += GetChildHeight(property, "volume");
        height += GetChildHeight(property, "pitchMin");
        height += GetChildHeight(property, "pitchMax");
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        GUIContent customLabel = new GUIContent(BuildEntryTitle(property, label.text));
        Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, customLabel, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = position.y + EditorGUIUtility.singleLineHeight + Spacing;
            y = DrawChild(position.x, y, position.width, property, "id");
            y = DrawChild(position.x, y, position.width, property, "clips");
            y = DrawChild(position.x, y, position.width, property, "volume");
            y = DrawChild(position.x, y, position.width, property, "pitchMin");
            DrawChild(position.x, y, position.width, property, "pitchMax");
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static string BuildEntryTitle(SerializedProperty property, string fallback)
    {
        SerializedProperty idProp = property.FindPropertyRelative("id");
        if (idProp != null && idProp.propertyType == SerializedPropertyType.Enum)
        {
            int idx = idProp.enumValueIndex;
            if (idx >= 0 && idx < idProp.enumDisplayNames.Length)
            {
                return idProp.enumDisplayNames[idx];
            }
        }

        return fallback;
    }

    private static float GetChildHeight(SerializedProperty parent, string childName)
    {
        SerializedProperty child = parent.FindPropertyRelative(childName);
        if (child == null)
        {
            return 0f;
        }

        return EditorGUI.GetPropertyHeight(child, true) + Spacing;
    }

    private static float DrawChild(float x, float y, float width, SerializedProperty parent, string childName)
    {
        SerializedProperty child = parent.FindPropertyRelative(childName);
        if (child == null)
        {
            return y;
        }

        float h = EditorGUI.GetPropertyHeight(child, true);
        EditorGUI.PropertyField(new Rect(x, y, width, h), child, true);
        return y + h + Spacing;
    }
}
#endif
```

### `TutorialStepDataDrawer.cs`

**Yol:** `Assets/_Project/Scripts/Editor/TutorialStepDataDrawer.cs`

```csharp
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(TutorialPanelController.TutorialStepData))]
public class TutorialStepDataDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        float height = EditorGUIUtility.singleLineHeight + 4f;
        height += GetFieldHeight(property, "titleTr");
        height += GetFieldHeight(property, "titleEn");
        height += GetFieldHeight(property, "instructionTr");
        height += GetFieldHeight(property, "instructionEn");
        height += GetFieldHeight(property, "triggerType");

        SerializedProperty triggerProp = property.FindPropertyRelative("triggerType");
        if (triggerProp != null)
        {
            var triggerType = (TutorialPanelController.TutorialTriggerType)triggerProp.enumValueIndex;
            if (triggerType == TutorialPanelController.TutorialTriggerType.ActivatePressurePlate)
            {
                height += GetFieldHeight(property, "targetPressurePlate");
            }
            else if (triggerType == TutorialPanelController.TutorialTriggerType.ManualTrigger)
            {
                height += GetFieldHeight(property, "targetManualTrigger");
            }
        }

        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = position.y + EditorGUIUtility.singleLineHeight + 2f;

            y = DrawField(position.x, y, position.width, property, "titleTr");
            y = DrawField(position.x, y, position.width, property, "titleEn");
            y = DrawField(position.x, y, position.width, property, "instructionTr");
            y = DrawField(position.x, y, position.width, property, "instructionEn");
            y = DrawField(position.x, y, position.width, property, "triggerType");

            SerializedProperty triggerProp = property.FindPropertyRelative("triggerType");
            if (triggerProp != null)
            {
                var triggerType = (TutorialPanelController.TutorialTriggerType)triggerProp.enumValueIndex;
                if (triggerType == TutorialPanelController.TutorialTriggerType.ActivatePressurePlate)
                {
                    DrawField(position.x, y, position.width, property, "targetPressurePlate");
                }
                else if (triggerType == TutorialPanelController.TutorialTriggerType.ManualTrigger)
                {
                    DrawField(position.x, y, position.width, property, "targetManualTrigger");
                }
            }

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static float GetFieldHeight(SerializedProperty parent, string name)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        return prop != null ? EditorGUI.GetPropertyHeight(prop, true) + 2f : 0f;
    }

    private static float DrawField(float x, float y, float width, SerializedProperty parent, string name)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        if (prop == null)
        {
            return y;
        }

        float h = EditorGUI.GetPropertyHeight(prop, true);
        EditorGUI.PropertyField(new Rect(x, y, width, h), prop, true);
        return y + h + 2f;
    }
}
#endif
```
