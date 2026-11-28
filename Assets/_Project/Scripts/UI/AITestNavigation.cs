using UnityEngine;
using UnityEngine.SceneManagement;

public class AITestNavigation : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private string menuScene = "AI_Menu";

    public void LoadRoom(string sceneName)
    {
        LoadScene(sceneName);
    }

    public void RestartRoom()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMenu()
    {
        LoadScene(menuScene);
    }

    private void LoadScene(string sceneName)
    {
        // Check that the scene is included in the build.
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"Scene '{sceneName}' is not included in the build."
            );

            return;
        }

        // Ensure gameplay is not paused after changing scenes.
        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}