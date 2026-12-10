using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public const string UnlockedLevelPrefKey = "Puzzy_UnlockedLevel";
    private const int CardsPerPage = 3;

    [Serializable]
    private struct LevelCardData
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
        [Tooltip("LocalizationManager icindeki ozellik etiketleri anahtari.")]
        public string tagsKey;
        [Tooltip("LocalizationManager icindeki bolum aciklamasi anahtari.")]
        public string descKey;

        [Header("Inspector Custom Texts (TR / EN)")]
        [Tooltip("Ozel bolum etiketi (Turkce).")]
        public string customLabelTR;
        [Tooltip("Ozel bolum etiketi (Ingilizce).")]
        public string customLabelEN;
        [Tooltip("Ozel bolum basligi (Turkce).")]
        public string customTitleTR;
        [Tooltip("Ozel bolum basligi (Ingilizce).")]
        public string customTitleEN;
        [Tooltip("Ozel ozellik / alt satir metni (Turkce).")]
        public string customTagsTR;
        [Tooltip("Ozel ozellik / alt satir metni (Ingilizce).")]
        public string customTagsEN;
        [Tooltip("Ozel bolum aciklamasi (Turkce).")]
        [TextArea(2, 4)] public string customDescTR;
        [Tooltip("Ozel bolum aciklamasi (Ingilizce).")]
        [TextArea(2, 4)] public string customDescEN;
        [Tooltip("Ozel buton metni (Turkce). Bos birakilirsa varsayilan format kullanilir.")]
        public string customButtonTR;
        [Tooltip("Ozel buton metni (Ingilizce). Bos birakilirsa varsayilan format kullanilir.")]
        public string customButtonEN;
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
            PlayerPrefs.DeleteKey("Puzzy_BestTime_" + i);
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
        if (levels != null && levels.Length > 0)
        {
            return;
        }

        levels = new LevelCardData[]
        {
            new LevelCardData
            {
                levelIndex = 1,
                levelNumberKey = "lvl1_label",
                titleKey = "lvl1_title",
                tagsKey = "lvl1_tags",
                descKey = "lvl1_desc",
                targetSceneName = SceneFlowManager.Level1Scene
            },
            new LevelCardData
            {
                levelIndex = 2,
                levelNumberKey = "lvl2_label",
                titleKey = "lvl2_title",
                tagsKey = "lvl2_tags",
                descKey = "lvl2_desc",
                targetSceneName = SceneFlowManager.Level2Scene
            },
            new LevelCardData
            {
                levelIndex = 3,
                levelNumberKey = "lvl3_label",
                titleKey = "lvl3_title",
                tagsKey = "lvl3_tags",
                descKey = "lvl3_desc",
                targetSceneName = SceneFlowManager.Level3Scene
            }
        };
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
        }

        if (resetProgressButton != null)
        {
            resetProgressButton.onClick.RemoveAllListeners();
            resetProgressButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); ResetLevelProgress(); });
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); SceneFlowManager.QuitGame(); });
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
        }

        if (prevPageButton != null)
        {
            prevPageButton.onClick.RemoveAllListeners();
            prevPageButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); PreviousLevelPage(); });
        }

        if (nextPageButton != null)
        {
            nextPageButton.onClick.RemoveAllListeners();
            nextPageButton.onClick.AddListener(() => { AudioManager.Play(SfxId.UiClick); NextLevelPage(); });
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

            string tags = data.useCustomInspectorText
                ? PickLang(isTurkish, data.customTagsTR, data.customTagsEN, data.tagsKey)
                : LocalizationManager.Get(data.tagsKey);

            string desc = data.useCustomInspectorText
                ? PickLang(isTurkish, data.customDescTR, data.customDescEN, data.descKey)
                : LocalizationManager.Get(data.descKey);

            string buttonText;
            if (!isUnlocked)
            {
                buttonText = isTurkish ? "KİLİTLİ" : "LOCKED";
            }
            else if (data.useCustomInspectorText &&
                     ((isTurkish && !string.IsNullOrWhiteSpace(data.customButtonTR)) ||
                      (!isTurkish && !string.IsNullOrWhiteSpace(data.customButtonEN))))
            {
                buttonText = isTurkish ? data.customButtonTR : data.customButtonEN;
            }
            else
            {
                buttonText = LocalizationManager.Format("menu_play_level_fmt", levelLabel);
            }

            string sceneToLoad = data.targetSceneName;

            spawnedCards[i].Bind(
                levelLabel,
                title,
                tags,
                desc,
                buttonText,
                isUnlocked,
                () => SceneFlowManager.LoadScene(sceneToLoad)
            );
        }

        RefreshPageNavigationUI(totalLevels, totalPages);
    }
}