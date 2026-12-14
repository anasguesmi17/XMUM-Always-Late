using UnityEditor;
using UnityEditor.SceneManagement;

// Tools > XMUM UI > Play Always Starts From Main Menu
// When ticked, pressing Play in the editor always starts the game from the MainMenu scene
// (like the real game does), whatever scene is open. Saved per computer, so teammates who want
// to test their own scene directly are not affected unless they tick it too.
[InitializeOnLoad]
public static class RetroPlayFromMenu
{
    private const string MenuPath = "Tools/XMUM UI/Play Always Starts From Main Menu";
    private const string PrefKey = "XMUM.PlayFromMainMenu";
    private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";

    static RetroPlayFromMenu() => EditorApplication.delayCall += Apply;

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, false);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    [MenuItem(MenuPath, priority = 30)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    private static void Apply() =>
        EditorSceneManager.playModeStartScene = Enabled
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScene)
            : null;
}
