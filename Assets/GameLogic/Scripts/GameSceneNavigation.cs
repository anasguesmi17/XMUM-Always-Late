using UnityEngine;
using UnityEngine.SceneManagement;

// Entry points for menu and introduction buttons. The presentation can be replaced independently.
public sealed class GameSceneNavigation : MonoBehaviour
{
    public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string IntroductionPath = "Assets/Scenes/Introduction.unity";
    private const string FirstLevelPath = "Assets/Scenes/Level1.unity";

    private bool loading;

    public void StartGame() => Load(IntroductionPath);
    public void ContinueToLevelOne() => Load(FirstLevelPath);
    public void Quit() => Application.Quit();

    private void Load(string scenePath)
    {
        if (loading)
            return;

        if (!Application.CanStreamedLevelBeLoaded(scenePath))
        {
            Debug.LogError($"Scene is missing from Build Settings: {scenePath}", this);
            return;
        }

        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(scenePath, LoadSceneMode.Single);
    }
}

