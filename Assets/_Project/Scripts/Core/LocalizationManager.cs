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
    private const string LanguagePrefKey = "Puzzy_Language";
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
        { "settings_hud_scale", ("HUD Boyutu", "HUD Scale") },

        { "relay_host_btn", ("ONLINE ODA KUR", "HOST ONLINE") },
        { "relay_start_btn", ("BAŞLAT (BÖLÜM 1)", "START (LEVEL 1)") },
        { "relay_join_btn", ("KATIL", "JOIN") },
        { "relay_copy_btn", ("KOPYALA", "COPY") },
        { "relay_copied_btn", ("KOPYALANDI!", "COPIED!") },
        { "relay_leave_btn", ("AYRIL", "LEAVE") },
        { "relay_code_placeholder", ("ODA KODU", "ROOM CODE") },
        { "relay_code_empty", ("KOD: ------", "CODE: ------") },
        { "relay_code_fmt", ("KOD: <color=#39FF14>{0}</color>", "CODE: <color=#39FF14>{0}</color>") },
        { "relay_hud_code_fmt", ("ODA KODU: <color=#39FF14>{0}</color>", "ROOM CODE: <color=#39FF14>{0}</color>") },
        { "relay_status_idle", ("Çevrimiçi 2 Kişilik Eşli Oyun (Unity Relay)", "Online 2-Player Co-op (Unity Relay)") },
        { "relay_status_creating", ("Relay odası oluşturuluyor...", "Creating Relay room...") },
        { "relay_status_host_waiting_fmt", ("Oda hazır ({0}/2) — Kodu paylaş veya oyunu başlat", "Room ready ({0}/2) — Share code or start game") },
        { "relay_status_host_ready_fmt", ("Oyuncu bağlandı ({0}/2) — Başlatmaya hazır!", "Player connected ({0}/2) — Ready to start!") },
        { "relay_status_joining", ("Odaya bağlanılıyor...", "Joining room...") },
        { "relay_status_client_connected", ("Bağlandı! Kurucunun oyunu başlatması bekleniyor...", "Connected! Waiting for host to start...") },
        { "relay_status_invalid_code", ("Lütfen 6 haneli geçerli bir oda kodu girin.", "Please enter a valid 6-digit room code.") },
        { "relay_status_error_fmt", ("Bağlantı hatası: {0}", "Connection error: {0}") },
        { "relay_wait_host_btn", ("KURUCU BEKLENİYOR...", "WAITING FOR HOST...") }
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