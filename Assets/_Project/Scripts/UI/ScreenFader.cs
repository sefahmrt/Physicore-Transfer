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
