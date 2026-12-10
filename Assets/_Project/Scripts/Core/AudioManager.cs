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
    Respawn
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
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateMusicForScene(scene.name);
    }

    private void UpdateMusicForScene(string sceneName)
    {
        if (musicSource == null)
        {
            return;
        }

        AudioClip targetClip = sceneName == SceneFlowManager.MainMenuScene ? menuMusic : gameplayMusic;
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

    public static void Play(SfxId id)
    {
        if (Instance == null || id == SfxId.None)
        {
            return;
        }

        Instance.PlayInternal(id, Vector3.zero, is3D: false);
    }

    public static void PlayAt(SfxId id, Vector3 position)
    {
        if (Instance == null || id == SfxId.None)
        {
            return;
        }

        Instance.PlayInternal(id, position, is3D: true);
    }

    private void PlayInternal(SfxId id, Vector3 position, bool is3D)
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
        src.volume = Mathf.Clamp01(entry.volume) * SettingsManager.SfxVolume;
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
