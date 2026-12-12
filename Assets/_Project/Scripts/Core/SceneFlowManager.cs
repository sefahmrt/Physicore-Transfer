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
