using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Tools > XMUM UI > 7: builds UITest.unity, one screen with a button for every state of the game UI.
public static class RetroShowcaseBuilder
{
    private const string ScenePath = "Assets/Scenes/Testing/UITest.unity";
    private const string SettingsPath = "Assets/UI/Gameplay/UI Showcase Settings.asset";
    private const string GameUI = "Assets/UI/Prefabs/Retro Game UI.prefab";
    private const string LevelName = "Showcase Level", CanvasName = "Showcase Controls", UIName = "XMUM Retro Game UI";

    [MenuItem("Tools/XMUM UI/7. Build UITest Showcase", priority = 21)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string[] mine = { LevelName, CanvasName, UIName, "EventSystem" };
        foreach (GameObject old in scene.GetRootGameObjects().Where(g => mine.Contains(g.name)).ToArray())
            Object.DestroyImmediate(old);

        LevelSettings settings = Settings();
        RetroUIKit kit = RetroUIKit.Load();

        // A tiny level without a road: the real manager, energy and checkpoints, nothing to draw.
        var level = new GameObject(LevelName);
        var manager = level.AddComponent<GameManager>();
        Bind(manager, "settings", settings);
        Bind(manager, "countdownTimer", level.GetComponent<CountdownTimer>());
        var student = new GameObject("Student").AddComponent<PlayerEnergy>();
        student.transform.SetParent(level.transform, false);
        Bind(student, "gameManager", manager);
        foreach (var (stop, x) in new[] { ("BRIDGE", 35f), ("A3", 65f), ("A1", 100f) })
        {
            var checkpoint = new GameObject(stop, typeof(BoxCollider2D), typeof(DestinationCheckpoint));
            checkpoint.transform.SetParent(level.transform, false);
            checkpoint.transform.position = new Vector3(x, 0f, 0f);
            checkpoint.GetComponent<BoxCollider2D>().isTrigger = true;
        }

        var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameUI), scene);
        ui.name = UIName;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var show = level.AddComponent<RetroUIShowcase>();
        Bind(show, "manager", manager);
        Bind(show, "settings", settings);
        Bind(show, "energy", student);
        Bind(show, "toast", ui.GetComponentInChildren<RetroToast>(true));
        Bind(show, "panel", BuildControls(kit, show));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("UITest showcase built.");
    }

    private static LevelSettings Settings()
    {
        var settings = AssetDatabase.LoadAssetAtPath<LevelSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<LevelSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        settings.duration = 90f;
        settings.isFinalLevel = false;
        settings.nextScenePath = "Assets/Scenes/Level1.unity";
        settings.objectives = new[] { new LevelSettings.Objective { id = "class", description = "Test every button" } };
        settings.movementDrain = settings.restRecovery = settings.shelterRecovery = settings.rainDrain = 0f;   // only buttons change energy
        settings.collapseDuration = 0.4f;
        settings.breathingRecovery = 60f;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        return settings;
    }

    private static CanvasGroup BuildControls(RetroUIKit kit, RetroUIShowcase show)
    {
        var root = new GameObject(CanvasName, typeof(RectTransform)) { layer = 5 };
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;                                 // under the game UI, so its screens cover the buttons
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        Image back = RetroUIKit.Stretch(RetroUIKit.Node("Background", root.transform)).gameObject.AddComponent<Image>();
        back.color = RetroPalette.Hex(0x3A5A8C);
        back.raycastTarget = false;

        // Right of the status badges, between the pop-up messages and the route strip.
        Image panel = kit.Panel(root.transform, "Panel", new Vector2(125, -30), new Vector2(1600, 750), RetroPalette.Slate);
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        Transform p = panel.transform;
        kit.Title(p, "Title", "UI SHOWCASE", 30, RetroPalette.Yellow, new Vector2(-300, 325), new Vector2(900, 44), true);
        kit.Title(p, "Sound Title", "MUSIC AND SOUND", 22, RetroPalette.Yellow, new Vector2(505, 325), new Vector2(560, 44), true);

        int row = 0;
        void Row(string title, params (string text, UnityAction<Button> wire)[] buttons)
        {
            float y = 252 - row++ * 82;
            kit.Title(p, title + " Label", title, 18, RetroPalette.Cream, new Vector2(-670, y), new Vector2(200, 40),
                false, TextAlignmentOptions.Left);
            for (int i = 0; i < buttons.Length; i++)
                Make(title + " " + buttons[i].text, buttons[i].text, new Vector2(-470 + i * 184, y), buttons[i].wire);
        }

        void Make(string name, string text, Vector2 at, UnityAction<Button> wire) =>
            wire(kit.MakeButton(p, name + " Button", text, at, new Vector2(172, 64), 14).GetComponent<Button>());

        UnityAction<Button> Do(UnityAction action) => b => UnityEventTools.AddPersistentListener(b.onClick, action);
        UnityAction<Button> Num(UnityAction<float> action, float v) => b => UnityEventTools.AddFloatPersistentListener(b.onClick, action, v);
        UnityAction<Button> Str(UnityAction<string> action, string v) => b => UnityEventTools.AddStringPersistentListener(b.onClick, action, v);

        Row("TIMER", ("90 SEC", Num(show.SetTime, 90f)), ("30 SEC", Num(show.SetTime, 30f)), ("10 SEC", Num(show.SetTime, 10f)),
            ("RUN / STOP", Do(show.ToggleTimer)));
        Row("ENERGY", ("100%", Num(show.SetEnergy, 1f)), ("50%", Num(show.SetEnergy, 0.5f)), ("DIZZY", Num(show.SetEnergy, 0.2f)),
            ("COLLAPSE", Num(show.SetEnergy, 0f)));
        Row("STATUS", ("RAIN", Do(show.ToggleRain)), ("SHELTER", Do(show.ToggleShelter)), ("SCOOTER", Do(show.CollectScooter)));
        Row("ROUTE", ("LY5", Num(show.SetRoute, 0f)), ("BRIDGE", Num(show.SetRoute, 0.35f)), ("A3", Num(show.SetRoute, 0.65f)),
            ("A1", Num(show.SetRoute, 1f)));
        Row("MESSAGES", ("TIP", Do(show.ShowTip)), ("WARNING", Do(show.ShowWarning)), ("SUCCESS", Do(show.ShowSuccess)),
            ("QUEUE", Do(show.ShowQueue)));
        Row("SCREENS", ("PAUSE", Do(show.ShowPause)), ("WIN", Do(show.ShowWin)), ("LOSE", Do(show.ShowLose)),
            ("FINAL WIN", Do(show.ShowFinal)));
        Row("SCENE", ("RESET ALL", Do(show.ResetAll)));
        kit.Body(p, "Hint", "RETRY, RESTART OR RESUME BRINGS YOU BACK HERE", 30, RetroPalette.Orange,
            new Vector2(0, 252 - 7 * 82 + 6), new Vector2(1400, 40));

        var sounds = new (string text, UnityAction<Button> wire)[]
        {
            ("MENU MUSIC", Str(show.PlayTrack, RetroAudio.MenuMusic)), ("LEVEL MUSIC", Str(show.PlayTrack, RetroAudio.LevelMusic)),
            ("EXAM MUSIC", Str(show.PlayTrack, RetroAudio.ExamMusic)), ("STOP MUSIC", Do(show.StopMusic))
        }.Concat(new[]
        {
            RetroAudio.Select, RetroAudio.Press, RetroAudio.Back, RetroAudio.Pop, RetroAudio.Coin, RetroAudio.Warning,
            RetroAudio.Alarm, RetroAudio.Type, RetroAudio.Pause, RetroAudio.Win, RetroAudio.Lose, RetroAudio.Victory,
            RetroAudio.Collapse, RetroAudio.Whoosh, RetroAudio.ScooterBell, RetroAudio.GooseHonk, RetroAudio.PuddleSplash
        }.Select(clip => (text: clip.ToUpperInvariant(), wire: Str(show.PlaySound, clip)))).ToArray();
        for (int i = 0; i < sounds.Length; i++)
            Make("Sound " + sounds[i].text, sounds[i].text, new Vector2(321 + i % 3 * 184, 252 - i / 3 * 82), sounds[i].wire);

        return group;
    }

    private static void Bind(Object target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field) ??
            throw new ArgumentException($"{target.GetType().Name} has no field '{field}'");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
