using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FinalCampaignLevelCreator
{
    private static string ScenePath(int n) => $"Assets/Scenes/Level{n}.unity";
    private static string Config(int n) => $"Assets/GameLogic/Configurations/Level{n}.asset";

    [MenuItem("Tools/XMUM GameLogic/Create Or Refresh Level 4 & 5 Shells")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode first.");

        CreateShell(4, 2, 80, 1.9f, "guardhouse", "Guardhouse", 90, "ly5", "LY5 Dorm", 188.2f);
        CreateShell(5, 1, 65, 2.1f, "bridge", "Furong Bridge", 50, "a3", "A3 Great Hall", 166.2f);

        var third = AssetDatabase.LoadAssetAtPath<LevelSettings>(Config(3));
        if (third.isFinalLevel || third.nextScenePath != ScenePath(4))
        {
            third.isFinalLevel = false;
            third.nextScenePath = ScenePath(4);
            EditorUtility.SetDirty(third);
            AssetDatabase.SaveAssetIfDirty(third);
        }

        var paths = new[] { GameSceneNavigation.MainMenuPath, "Assets/Scenes/Introduction.unity" }
            .Concat(Enumerable.Range(1, 5).Select(ScenePath)).ToArray();
        var existing = EditorBuildSettings.scenes;
        EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true))
            .Concat(existing.Where(s => !paths.Contains(s.path))
                .Select(s => new EditorBuildSettingsScene(s.path, false))).ToArray();
    }

    private static void CreateShell(int level, int source, float duration, float drain,
        string first, string firstName, float firstX, string last, string lastName, float lastX)
    {
        string path = ScenePath(level);
        // Never regenerate an existing scene or replace an integrated configuration.
        if (System.IO.File.Exists(path)) return;
        var settings = AssetDatabase.LoadAssetAtPath<LevelSettings>(Config(level));
        if (!settings)
        {
            if (System.IO.File.Exists(Config(level))) throw new InvalidOperationException(Config(level));
            settings = ScriptableObject.CreateInstance<LevelSettings>();
            settings.duration = duration;
            settings.movementDrain = drain;
            settings.rainDrain = 0;
            settings.isFinalLevel = level == 5;
            settings.nextScenePath = level == 5 ? "" : ScenePath(5);
            settings.objectives = new[] {
                new LevelSettings.Objective { id = first, description = "Reach " + firstName },
                new LevelSettings.Objective { id = last, description = "Reach " + lastName }
            };
            AssetDatabase.CreateAsset(settings, Config(level));
        }

        // Edit a temporary copy so a failed conversion never publishes a partial scene.
        string temp = AssetDatabase.GenerateUniqueAssetPath("Assets/GameLogic/Shell.unity");
        if (!AssetDatabase.CopyAsset(ScenePath(source), temp)) throw new InvalidOperationException(temp);
        try
        {
            var scene = EditorSceneManager.OpenScene(temp, OpenSceneMode.Additive);
            try
            {
                T[] All<T>() where T : Component => scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == "XMUM Obstacles & Weather") Object.DestroyImmediate(root);
                foreach (var c in All<MonoBehaviour>())
                    if (c && (c is RetroRain || c is PrototypeRain || c is RetroHazard ||
                        c is PrototypeRoadHazard || c is PrototypeShelter || c is LevelCollectible ||
                        c is RetroWeatherController || c is RetroLevelDirector || c is ObstacleDirector))
                        Object.DestroyImmediate(c.gameObject);

                var manager = new SerializedObject(All<GameManager>().Single());
                manager.FindProperty("settings").objectReferenceValue = settings;
                manager.ApplyModifiedPropertiesWithoutUndo();
                foreach (var hud in All<GameLogicTestHud>())
                {
                    var data = new SerializedObject(hud);
                    data.FindProperty("levelNumber").intValue = level;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                var road = new SerializedObject(All<PrototypeRoad>().Single());
                road.FindProperty("start").floatValue = 9;
                road.ApplyModifiedPropertiesWithoutUndo();
                var player = All<ObjectivePlayer>().Single().transform;
                player.position = new Vector3(9, player.position.y, player.position.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(player);

                foreach (var point in All<DestinationCheckpoint>())
                {
                    var data = new SerializedObject(point);
                    var id = data.FindProperty("objectiveId");
                    if (id.stringValue == "a1" || id.stringValue == "a2")
                    {
                        Object.DestroyImmediate(point.gameObject);
                        continue;
                    }
                    bool initial = id.stringValue == "b1" || id.stringValue == "bridge";
                    id.stringValue = initial ? first : last;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    point.gameObject.name = initial ? firstName : lastName;
                    var p = point.transform.position;
                    p.x = initial ? firstX : lastX;
                    point.transform.position = p;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(point.gameObject);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(point.transform);
                }
                if (!EditorSceneManager.SaveScene(scene, path, true)) throw new InvalidOperationException(path);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
        finally { AssetDatabase.DeleteAsset(temp); }
    }
}
