using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;

public sealed class CampaignIntegrityValidator
{
    private static readonly string[] Paths = {
        GameSceneNavigation.MainMenuPath, "Assets/Scenes/Introduction.unity",
        "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity", "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity", "Assets/Scenes/Level5.unity"
    };
    private static readonly string[][] Routes = {
        new[] { "bridge", "a3", "a2", "a1" }, new[] { "b1", "a5" }, new[] { "ly3" },
        new[] { "guardhouse", "ly5" }, new[] { "bridge", "a3" }
    };

    private int errors, warnings, inspected;
    private string path;

    [MenuItem("Tools/XMUM GameLogic/Validate All Campaign Scenes")]
    public static void Validate() => new CampaignIntegrityValidator().Run(EditorBuildSettings.scenes);

    internal void Run(EditorBuildSettingsScene[] build)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError($"Exit Play Mode before validating. Scenes checked: 0/{Paths.Length}, errors: 1, warnings: 0.");
            return;
        }
        var enabled = build.Where(s => s.enabled).Select(s => s.path).ToArray();
        path = "Build Settings";
        if (enabled.Length != Paths.Length) Error($"Expected {Paths.Length} enabled scenes.");
        for (int i = 0; i < Paths.Length; i++)
        {
            path = Paths[i];
            if (enabled.Count(p => p == path) != 1 || enabled.ElementAtOrDefault(i) != path)
                Error($"Expected one enabled Build Settings entry at index {i}.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            {
                Error("Missing scene asset.");
                continue;
            }
            Scene open = SceneManager.GetSceneByPath(path);
            if (open.IsValid() && open.isDirty)
            {
                Error("Unsaved changes. Save this scene and validate again.");
                continue;
            }

            try
            {
                bool alreadyOpen = open.IsValid();
                bool loaded = alreadyOpen && open.isLoaded;
                Scene scene = loaded ? open : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    Inspect(scene, i);
                    inspected++;
                }
                finally
                {
                    if (!loaded && !EditorSceneManager.CloseScene(scene, !alreadyOpen))
                        Error("Could not restore original scene setup.");
                }
            }
            catch (Exception e) { Error($"Inspection failed: {e}"); }
        }
        string status = inspected == Paths.Length && errors == 0 && warnings == 0 ? "Campaign ready" : "Campaign not ready";
        Debug.Log($"{status}.\nScenes checked: {inspected}/{Paths.Length}, errors: {errors}, warnings: {warnings}.");
    }

    private void Error(string message, Component source = null)
    {
        errors++;
        string location = source ? $" / {source.name} ({source.GetType().Name})" : "";
        Debug.LogError($"{path}{location}: {message}");
    }

    private static SerializedProperty Field(Component c, string field) => new SerializedObject(c).FindProperty(field);

    private void Require(Component c, params string[] fields)
    {
        foreach (string field in fields)
            if (!Field(c, field).objectReferenceValue) Error($"Missing {field}.", c);
    }

    private static bool ValidAction(Button button, int index, UnityEngine.Object target, string method)
    {
        if (!target || string.IsNullOrEmpty(method)) return false;
        var call = Field(button, "m_OnClick.m_PersistentCalls.m_Calls").GetArrayElementAtIndex(index);
        Type[] args = Type.EmptyTypes;
        switch ((PersistentListenerMode)call.FindPropertyRelative("m_Mode").intValue)
        {
            case PersistentListenerMode.Int: args = new[] { typeof(int) }; break;
            case PersistentListenerMode.Bool: args = new[] { typeof(bool) }; break;
            case PersistentListenerMode.Float: args = new[] { typeof(float) }; break;
            case PersistentListenerMode.String: args = new[] { typeof(string) }; break;
            case PersistentListenerMode.Object:
                var argument = call.FindPropertyRelative("m_Arguments.m_ObjectArgument").objectReferenceValue;
                if (!argument) return false;
                args = new[] { argument.GetType() };
                break;
        }
        return UnityEventBase.GetValidMethodInfo(target, method, args) != null;
    }

    private void Inspect(Scene scene, int index)
    {
        var objects = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        T[] All<T>() where T : Component => objects.SelectMany(t => t.GetComponents<T>()).ToArray();
        foreach (Transform t in objects)
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                Error("Missing MonoBehaviour script.", t);
            if (PrefabUtility.IsPrefabAssetMissing(t.gameObject)) Error("Missing prefab.", t);
        }

        var managers = All<GameManager>();
        if (managers.Length > 1)
            foreach (var m in managers) Error("Duplicate GameManager.", m);

        var links = new HashSet<string>();
        foreach (Button button in All<Button>())
        {
            var click = button.onClick;
            for (int n = 0; n < click.GetPersistentEventCount(); n++)
            {
                string method = click.GetPersistentMethodName(n);
                var target = click.GetPersistentTarget(n);
                if (!ValidAction(button, n, target, method))
                    Error($"Broken button action {method}.", button);
                else if (click.GetPersistentListenerState(n) != UnityEventCallState.Off &&
                    (index < 2 ? target is GameSceneNavigation : target is GameManager))
                    links.Add(method);
            }
        }
        if (index < 2)
        {
            string action = index == 0 ? nameof(GameSceneNavigation.StartGame) : nameof(GameSceneNavigation.ContinueToLevelOne);
            if (!All<GameSceneNavigation>().Any(n => n.isActiveAndEnabled) || !links.Contains(action))
                Error($"Missing GameSceneNavigation.{action} button link.");
            foreach (var intro in All<RetroIntro>()) Require(intro, "navigation");
            return;
        }

        foreach (string action in new[] { nameof(GameManager.RestartLevel), nameof(GameManager.ReturnToMainMenu),
                     nameof(GameManager.ResumeGame), nameof(GameManager.PauseGame) })
            if (!links.Contains(action)) Error($"Missing GameManager.{action} button link.");
        if (index < Paths.Length - 1 && !links.Contains(nameof(GameManager.NextLevel)))
            Error("Missing GameManager.NextLevel button link.");

        if (managers.Length == 0) { Error("Missing GameManager."); return; }
        GameManager manager = managers[0];
        if (!manager.isActiveAndEnabled) Error("Inactive manager.", manager);
        var timers = All<CountdownTimer>();
        if (timers.Length != 1 || !manager.Timer || !timers.Contains(manager.Timer))
            Error("Expected one CountdownTimer assigned to countdownTimer.", manager);
        foreach (var timer in timers)
            if (!timer.isActiveAndEnabled || !Positive(Field(timer, "levelDuration").floatValue))
                Error("Inactive timer or invalid levelDuration.", timer);

        foreach (var energy in All<PlayerEnergy>()) Require(energy, "gameManager");
        foreach (var movement in All<TestPlayerMovement>()) Require(movement, "manager", "road");
        foreach (var prompt in All<JunctionDetourPrompt>()) Require(prompt, "manager", "player");
        foreach (var zone in All<UphillStaminaZone>()) Require(zone, "player");
        foreach (var display in All<TimerDisplay>()) Require(display, "countdownTimer", "timerText");
        foreach (var display in All<GameStatusDisplay>()) Require(display, "gameManager", "statusText");
        foreach (var hud in All<GameLogicTestHud>())
            Require(hud, "manager", "energy", "progress", "progressLabel", "objective", "scooter", "feedback",
                "feedbackToast", "energyLabel", "energyFill", "pauseButton", "pausePanel", "victoryPanel", "lossPanel", "nextButton");
        foreach (var scooter in All<PrototypeScooter>()) Require(scooter, "manager", "player", "energy");
        if (!All<ObjectivePlayer>().Any(p => p.isActiveAndEnabled && p.GetComponent<PlayerEnergy>() &&
            p.GetComponentInChildren<Collider2D>() && p.GetComponent<Rigidbody2D>()))
            Error("Missing active ObjectivePlayer with PlayerEnergy, Rigidbody2D and collider.");

        LevelSettings settings = manager.Settings;
        if (!settings) { Error("Missing LevelSettings.", manager); return; }
        if (index >= 5 && AssetDatabase.GetAssetPath(settings) != $"Assets/GameLogic/Configurations/Level{index - 1}.asset")
            Error("Incorrect shell configuration asset.", manager);
        if (!Positive(settings.duration)) Error("Invalid LevelSettings duration.", manager);
        bool final = index == Paths.Length - 1;
        if (settings.isFinalLevel != final || (!final && settings.nextScenePath != Paths[index + 1]) ||
            (final && !string.IsNullOrEmpty(settings.nextScenePath)))
            Error("Incorrect final level flag or nextScenePath.", manager);
        if (!settings.ValidateObjectives() || !settings.objectives.Select(o => o.id).SequenceEqual(Routes[index - 2]))
            Error("Expected objective IDs in order: " + string.Join(", ", Routes[index - 2]), manager);

        var ids = new HashSet<string>();
        foreach (var checkpoint in All<DestinationCheckpoint>())
        {
            string id = Field(checkpoint, "objectiveId").stringValue;
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                Error($"Empty or duplicate checkpoint ID '{id}'.", checkpoint);
            // The original LY5 departure marker sits at the Level 3 road start.
            else if (!Routes[index - 2].Contains(id) &&
                !(index == 4 && id == "ly5" && checkpoint.name == "LY5" &&
                  Mathf.Approximately(checkpoint.transform.position.x, 9.2f)))
            {
                warnings++;
                Debug.LogWarning($"{path} / {checkpoint.name} (DestinationCheckpoint): unused ID '{id}'.");
            }
            if (!checkpoint.isActiveAndEnabled || !checkpoint.GetComponents<Collider2D>().Any(c => c.enabled && c.isTrigger))
                Error("Inactive checkpoint or missing enabled trigger.", checkpoint);
            if (Field(checkpoint, "gameManager").objectReferenceValue != manager)
                Error("Checkpoint must reference this scene's GameManager.", checkpoint);
        }
        var items = All<LevelCollectible>();
        foreach (var item in items)
        {
            Require(item, "gameManager");
            if (string.IsNullOrWhiteSpace(Field(item, "collectibleId").stringValue)) Error("Missing collectible ID.", item);
        }
        foreach (var objective in settings.objectives ?? Array.Empty<LevelSettings.Objective>())
        {
            if (objective == null) continue;
            if (!ids.Contains(objective.id)) Error($"Missing checkpoint '{objective.id}'.", manager);
            string required = objective.requiredCollectible;
            if (required == GameManager.ScooterId || (!string.IsNullOrEmpty(required) &&
                !items.Any(item => item.isActiveAndEnabled && Field(item, "collectibleId").stringValue == required)))
                Error($"Unavailable or disallowed required collectible '{required}'.", manager);
        }
    }

    private static bool Positive(float value) => value > 0 && !float.IsInfinity(value);
}
