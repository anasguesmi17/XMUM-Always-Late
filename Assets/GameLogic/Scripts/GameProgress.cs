using UnityEngine;

public static class GameProgress
{
    private const int LastLevel = 5;
    private static string Key(int level) => "XMUM.GameProgress.Best." + level;
    private static bool Valid(int level) => level >= 1 && level <= LastLevel;

    // A saved zero is still a win. Key presence records completion independently of score.
    public static bool IsUnlocked(int level) =>
        Valid(level) && (level == 1 || PlayerPrefs.HasKey(Key(level - 1)));

    public static void RecordWin(int level, float timeLeftFraction)
    {
        if (!Valid(level)) return;
        float score = float.IsNaN(timeLeftFraction) ? 0f : Mathf.Clamp01(timeLeftFraction);
        PlayerPrefs.SetFloat(Key(level), Mathf.Max(BestTimeLeft(level), score));
        PlayerPrefs.Save();
    }

    public static float BestTimeLeft(int level) =>
        Valid(level) ? PlayerPrefs.GetFloat(Key(level), 0f) : 0f;

    public static void ResetAll()
    {
        for (int level = 1; level <= LastLevel; level++)
            PlayerPrefs.DeleteKey(Key(level));
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/XMUM GameLogic/Reset Saved Progress")]
    private static void ConfirmReset()
    {
        if (UnityEditor.EditorUtility.DisplayDialog("Reset Saved Progress",
            "Clear campaign unlocks and best times for this editor?", "Reset", "Cancel"))
            ResetAll();
    }
#endif
}
