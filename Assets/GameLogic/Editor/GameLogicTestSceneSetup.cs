using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class GameLogicTestSceneSetup
{
    public const string ScenePath = "Assets/Scenes/Testing/GameLogicTest.unity";
    private const string Root = "Assets/GameLogic/";
    private const string IconPath = Root + "Prototype/Icons/";
    private static readonly Color Ink = new Color32(17, 30, 43, 255);
    private static readonly Color Surface = new Color32(29, 49, 65, 255);
    private static readonly Color Mint = new Color32(116, 237, 182, 255);
    private static readonly Color Amber = new Color32(251, 199, 112, 255);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = Vector2.one;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

    [MenuItem("Tools/XMUM/Setup Game Logic Test Scene")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before configuring the test scene.");

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        LevelSettings settings = CreateSettings();
        Sprite clock = MakeIcon("Clock", (x, y) =>
        {
            float distance = x * x + y * y;
            return (distance >= 145 && distance <= 199) ||
                (Mathf.Abs(x) < 1.6f && y >= 0 && y <= 8) ||
                (Mathf.Abs(y) < 1.6f && x >= 0 && x <= 7);
        });
        Sprite bolt = MakeIcon("Energy", (x, y) =>
            (y >= -2 && y <= 13 && x >= 0.65f * y - 7 && x <= 0.3f * y + 3) ||
            (y <= 2 && y >= -13 && x >= 0.3f * y - 3 && x <= 0.65f * y + 7));

        GameObject managerObject = RootObject(scene, "GameManager");
        CountdownTimer timer = Component<CountdownTimer>(managerObject);
        GameManager manager = Component<GameManager>(managerObject);
        Set(manager, "countdownTimer", timer);
        Set(manager, "settings", settings);

        GameObject world = RootObject(scene, "Game Logic Test World");
        Camera camera = Component<Camera>(RootObject(scene, "Main Camera"));
        PlayerEnergy energy = BuildPrototypeRoute(world.transform, manager, camera);

        if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<EventSystem>(true) != null))
        {
            GameObject events = RootObject(scene, "EventSystem");
            Component<EventSystem>(events);
            Component<StandaloneInputModule>(events);
        }

        BuildHud(scene, manager, timer, energy, world.GetComponent<PrototypeRoad>(), clock, bolt);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException($"Could not save {ScenePath}.");

        AssetDatabase.SaveAssets();
        Debug.Log("Level 3 side-scrolling prototype configured.");
    }

    private static LevelSettings CreateSettings()
    {
        const string scenes = "Assets/Scenes/";
        Settings("Level1", 180, scenes + "Level2.unity", 2f, Objective("bridge", "Cross the bridge"),
            Objective("a3", "Reach A3"), Objective("a2", "Reach A2"), Objective("a1", "Reach A1"));
        Settings("Level2", 150, scenes + "Level3.unity", 2f, Objective("b1", "Reach B1"), Objective("a5", "Reach A5"));
        Settings("Level3", 63, "", 1.4f, Objective("ly3", "Reach LY3 for the final exam"));

        return Settings("GameLogicTest", 63, scenes + "Level1.unity", 1.4f, Objective("ly5", "Depart LY5 accommodation"),
            Objective("ly3", "Reach LY3 for the final exam"));
    }

    private static LevelSettings.Objective Objective(string id, string description, string required = "") =>
        new LevelSettings.Objective { id = id, description = description, requiredCollectible = required };

    private static LevelSettings Settings(string name, float duration, string next, float movementDrain,
        params LevelSettings.Objective[] objectives)
    {
        string path = Root + "Configurations/" + name + ".asset";
        LevelSettings settings = AssetDatabase.LoadAssetAtPath<LevelSettings>(path);
        if (settings != null)
            return settings;

        settings = ScriptableObject.CreateInstance<LevelSettings>();
        settings.duration = duration;
        settings.movementDrain = movementDrain;
        settings.nextScenePath = next;
        settings.objectives = objectives;
        AssetDatabase.CreateAsset(settings, path);
        return settings;
    }

    private static GameObject TriggerPrefab(string name, bool collectible, Sprite sprite)
    {
        return Prefab(Root + "Prefabs/" + name + ".prefab", name, gameObject =>
        {
            CircleCollider2D collider = Component<CircleCollider2D>(gameObject);
            collider.isTrigger = true;
            collider.radius = 0.55f;
            SpriteRenderer renderer = Component<SpriteRenderer>(gameObject);
            renderer.sprite = sprite;
            renderer.color = collectible ? Amber : Mint;
            if (collectible)
                Component<LevelCollectible>(gameObject);
            else
                Component<DestinationCheckpoint>(gameObject);
        });
    }

    private static GameObject Prefab(string path, string name, Action<GameObject> configure)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        var gameObject = new GameObject(name);
        try
        {
            configure(gameObject);
            return PrefabUtility.SaveAsPrefabAsset(gameObject, path);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(gameObject);
        }
    }

    private static GameObject Spawn(Transform parent, GameObject prefab, string name, Vector2 position)
    {
        Transform existing = parent.Find(name);
        GameObject gameObject = existing != null ? existing.gameObject :
            (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        gameObject.name = name;
        gameObject.transform.localPosition = position;
        return gameObject;
    }

    private static void BuildHud(Scene scene, GameManager manager, CountdownTimer timer, PlayerEnergy energy,
        PrototypeRoad road, Sprite clock, Sprite bolt, Transform prototypeRoot = null, int level = 0)
    {
        GameObject canvasObject = prototypeRoot == null ? RootObject(scene, "Canvas", true) :
            Child(prototypeRoot, "Prototype HUD Canvas", Vector2.zero, true);
        Canvas canvas = Component<Canvas>(canvasObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = Component<CanvasScaler>(canvasObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Component<GraphicRaycaster>(canvasObject);

        Transform hud = Rect(canvas.transform, "Game Logic HUD", Center, Vector2.zero, Vector2.zero);
        if (level == 2)
        {
            var rainRect = Rect(canvas.transform, "Rain Overlay", Center, Vector2.zero, Vector2.zero);
            rainRect.anchorMin = Vector2.zero;
            rainRect.anchorMax = Vector2.one;
            rainRect.offsetMin = Vector2.zero;
            rainRect.offsetMax = Vector2.zero;
            rainRect.SetAsFirstSibling();
            var rain = Component<PrototypeRain>(rainRect);
            rain.color = new Color32(175, 223, 255, 115);
            Set(rain, "energy", energy);
        }

        var hudRect = (RectTransform)hud;
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        Transform vitals = Panel(hud, "Vitals", TopLeft, new Vector2(142, -53), new Vector2(248, 74), Ink);
        Picture(vitals, "Clock Icon", new Vector2(-102, 17), clock, Color.white);
        Picture(vitals, "Energy Icon", new Vector2(-102, -17), bolt, Mint);
        TMP_Text oldTimer = canvas.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "TimerText");
        if (oldTimer != null && oldTimer.transform.parent != vitals)
            oldTimer.transform.SetParent(vitals, false);
        TMP_Text timerText = Label(vitals, "TimerText", Center, new Vector2(-40, 17), new Vector2(87, 31),
            timer.GetFormattedTime(), 24, Color.white);
        TimerDisplay display = manager.GetComponent<TimerDisplay>();
        if (display == null)
            display = Component<TimerDisplay>(timerText.gameObject);
        Set(display, "countdownTimer", timer);
        Set(display, "timerText", timerText);

        Transform track = Panel(vitals, "Energy Track", Center, new Vector2(14, -17), new Vector2(188, 22), Surface);
        var fill = Component<Image>(Rect(track, "Fill", Center, Vector2.zero, new Vector2(188, 22)));
        fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.raycastTarget = false;
        TMP_Text energyLabel = Label(track, "Energy Text", Center, Vector2.zero, new Vector2(186, 22), "100 energy",
            14, Color.white);
        energyLabel.outlineWidth = 0.21f;

        Transform route = Panel(hud, "Route", new Vector2(0.5f, 1f), new Vector2(0, -53),
            new Vector2(470, 74), Ink);
        TMP_Text objective = Label(route, "Objective", Center, new Vector2(0, 15), new Vector2(450, 28),
            "Depart LY5 accommodation", 22, Color.white);
        TMP_Text scooter = Label(route, level > 0 ? "Route Status" : "Scooter", Center, new Vector2(0, -15), new Vector2(450, 22),
            "On foot", 16, Amber);
        Transform toast = Panel(hud, "Feedback Toast", new Vector2(0.5f, 1f), new Vector2(0, -104),
            new Vector2(410, 23), Ink);
        Transform oldFeedback = hud.Find("Feedback");
        if (oldFeedback != null)
            oldFeedback.SetParent(toast, false);
        TMP_Text feedback = Label(toast, "Feedback", Center, Vector2.zero, new Vector2(400, 23), "", 15, Mint);
        toast.gameObject.SetActive(false);
        Button pause = ActionButton(hud, "Pause", TopRight, new Vector2(-90, -40), "Pause", manager.PauseGame);
        Transform routeProgress = Panel(hud, "Progress", TopRight, new Vector2(-90, -78),
            new Vector2(144, 25), Ink);
        TMP_Text progressLabel = Label(routeProgress, "Progress Text", Center, Vector2.zero,
            new Vector2(144, 24), "Route  0%", 13, Color.white);
        Transform progressTrack = Panel(routeProgress, "Progress Track", Center, new Vector2(0, -12),
            new Vector2(144, 4), Surface);
        Image progressFill = Component<Image>(Rect(progressTrack, "Progress Fill", Center, Vector2.zero,
            new Vector2(144, 4)));
        progressFill.sprite = fill.sprite;
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillAmount = 0f;
        progressFill.color = Mint;
        progressFill.raycastTarget = false;

        Transform help = Panel(hud, "Controls Backing", Bottom, new Vector2(0, 25),
            new Vector2(512, 28), Ink);
        Transform oldControls = hud.Find("Controls");
        if (oldControls != null)
            oldControls.SetParent(help, false);
        string controls = level == 0 || level == 3
            ? "WASD / Arrows  Move     E  Mount     Space  Breathe     Esc  Pause"
            : "WASD / Arrows  Move     Space  Breathe     Esc  Pause";
        Label(help, "Controls", Center, Vector2.zero, new Vector2(505, 24), controls, 14, Color.white);

        Transform pausePanel = Dialog(hud, "Pause Menu", "Paused", "Take a moment before heading back.");
        bool inCampaign = level > 0;
        ActionButton(pausePanel, "Resume", Center, new Vector2(inCampaign ? -150 : -87, -45), "Resume", manager.ResumeGame);
        ActionButton(pausePanel, "Restart", Center, new Vector2(inCampaign ? 0 : 87, -45), "Restart", manager.RestartLevel);
        bool finalLevel = manager.Settings != null && manager.Settings.isFinalLevel;
        Transform victory = Dialog(hud, "Victory", finalLevel ? "Game Completed" : "Level Completed",
            finalLevel ? "Congratulations! You finished the XMUM campaign." : "You reached your destination on time.");
        Button next = ActionButton(victory, "Next Level", Center, new Vector2(-87, -45), "Next Level", manager.NextLevel);
        if (inCampaign && finalLevel)
            ActionButton(victory, "Return to Main Menu", Center, new Vector2(0, -45), "Main Menu", manager.ReturnToMainMenu);
        else if (inCampaign)
            ActionButton(victory, "Victory Main Menu", Center, new Vector2(87, -45), "Main Menu", manager.ReturnToMainMenu);
        else
            ActionButton(victory, "Restart", Center, new Vector2(87, -45), "Restart", manager.RestartLevel);
        Transform loss = Dialog(hud, "Game Over", "You arrived late", "The countdown ran out.");
        ActionButton(loss, "Retry", Center, new Vector2(inCampaign ? -87 : 0, -45), "Retry", manager.RestartLevel);
        if (inCampaign)
        {
            ActionButton(pausePanel, "Pause Main Menu", Center, new Vector2(150, -45), "Main Menu", manager.ReturnToMainMenu);
            ActionButton(loss, "Game Over Main Menu", Center, new Vector2(87, -45), "Main Menu", manager.ReturnToMainMenu);
        }

        var presenter = Component<GameLogicTestHud>(hud);
        var hudSetup = new SerializedObject(presenter);
        hudSetup.FindProperty("levelNumber").intValue = level;
        hudSetup.ApplyModifiedPropertiesWithoutUndo();
        Set(presenter, "manager", manager);
        Set(presenter, "energy", energy);
        Set(presenter, "road", road);
        Set(presenter, "movement", energy.GetComponent<TestPlayerMovement>());
        Set(presenter, "progress", progressFill);
        Set(presenter, "progressLabel", progressLabel);
        Set(presenter, "objective", objective);
        Set(presenter, "scooter", scooter);
        Set(presenter, "feedback", feedback);
        Set(presenter, "feedbackToast", toast.gameObject);
        Set(presenter, "energyLabel", energyLabel);
        Set(presenter, "energyFill", fill);
        Set(presenter, "pauseButton", pause.gameObject);
        Set(presenter, "pausePanel", pausePanel.gameObject);
        Set(presenter, "victoryPanel", victory.gameObject);
        Set(presenter, "lossPanel", loss.gameObject);
        Set(presenter, "nextButton", next.gameObject);

        pausePanel.gameObject.SetActive(false);
        victory.gameObject.SetActive(false);
        loss.gameObject.SetActive(false);
    }

    private static Transform Dialog(Transform parent, string name, string title, string detail)
    {
        Transform dialog = Panel(parent, name, Center, Vector2.zero, new Vector2(460, 220), Ink);
        dialog.GetComponent<Image>().raycastTarget = true;
        Label(dialog, "Title", Center, new Vector2(0, 66), new Vector2(400, 48), title, 40, Mint);
        Label(dialog, "Detail", Center, new Vector2(0, 20), new Vector2(410, 32), detail, 19, Color.white);
        return dialog;
    }

    private static Button ActionButton(Transform parent, string name, Vector2 anchor, Vector2 position,
        string caption, UnityAction action)
    {
        Transform button = Panel(parent, name, anchor, position, new Vector2(144, 47), Mint);
        Image image = button.GetComponent<Image>();
        image.raycastTarget = true;
        Button component = Component<Button>(button);
        component.targetGraphic = image;
        Label(button, "Caption", Center, Vector2.zero, new Vector2(140, 43), caption, 21, Ink);

        if (!Enumerable.Range(0, component.onClick.GetPersistentEventCount()).Any(index =>
                component.onClick.GetPersistentTarget(index) == (UnityEngine.Object)action.Target &&
                component.onClick.GetPersistentMethodName(index) == action.Method.Name))
            UnityEventTools.AddPersistentListener(component.onClick, action);

        return component;
    }

    private static Transform Panel(Transform parent, string name, Vector2 anchor, Vector2 position,
        Vector2 size, Color color)
    {
        Transform rect = Rect(parent, name, anchor, position, size);
        Image image = Component<Image>(rect);
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text Label(Transform parent, string name, Vector2 anchor, Vector2 position,
        Vector2 size, string caption, int fontSize, Color color)
    {
        var label = Component<TextMeshProUGUI>(Rect(parent, name, anchor, position, size));
        label.text = caption;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static void Picture(Transform parent, string name, Vector2 position, Sprite sprite, Color tint)
    {
        Image image = Component<Image>(Rect(parent, name, Center, position, new Vector2(22, 22)));
        image.sprite = sprite;
        image.color = tint;
        image.raycastTarget = false;
    }

    private static Sprite MakeIcon(string name, Func<float, float, bool> isVisible)
    {
        string path = IconPath + name + ".png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
            return existing;

        Directory.CreateDirectory(IconPath);
        var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                texture.SetPixel(x, y, isVisible(x - 15.5f, y - 15.5f) ? Color.white : Color.clear);

        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 40;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Transform child = parent.Find(name);
        var rect = child != null ? (RectTransform)child : new GameObject(name, typeof(RectTransform))
            .GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.pivot = Center;
        rect.anchoredPosition3D = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static GameObject RootObject(Scene scene, string name, bool ui = false)
    {
        GameObject existing = scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        if (existing != null)
            return existing;

        return ui ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
    }

    private static T Component<T>(UnityEngine.Component component) where T : UnityEngine.Component =>
        Component<T>(component.gameObject);

    private static T Component<T>(GameObject gameObject) where T : UnityEngine.Component =>
        gameObject.TryGetComponent(out T component) ? component : gameObject.AddComponent<T>();

    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(UnityEngine.Object target, string field, string value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(UnityEngine.Object target, string field, float value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}

