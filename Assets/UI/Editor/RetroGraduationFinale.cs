using UnityEditor;
using UnityEngine;

// Tools > XMUM UI > 6f: saves the Level 5 Monkey King finale as a prefab in Resources.
// RetroFinalRush loads it when Level 5 starts, so Level5.unity is never edited.
public static class RetroGraduationFinale
{
    private const string PrefabPath = RetroUIKit.UiRoot + "Resources/Level 5 Finale.prefab";
    private const string Art = RetroUIKit.UiRoot + "Sprites/Level/";

    [MenuItem("Tools/XMUM UI/6f. Install Level 5 Monkey King Finale", priority = 17)]
    public static void Install()
    {
        var root = new GameObject("Level 5 Finale");
        try
        {
            var rush = root.AddComponent<RetroFinalRush>();
            rush.Configure(Load<Sprite>(Art + "Exam Note.png"), Load<Sprite>(Art + "Giant Durian.png"),
                Load<Sprite>("Assets/Obstacles/Sprites/Durian_Fruit.png"),
                new[] { Load<Sprite>(Art + "Monkey King 1.png"), Load<Sprite>(Art + "Monkey King 2.png") },
                Load<Sprite>(Art + "Monkey King Throw.png"));
            rush.ConfigureGraduation(Load<ObstacleDirector>("Assets/Obstacles/Prefabs/ObstacleLevelDirector.prefab"),
                Load<ObstacleLevelProfile>("Assets/Obstacles/Settings/Level5_Graduation.asset"));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Saved " + PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            Debug.LogError("Level 5 finale: missing " + path);
        return asset;
    }
}
