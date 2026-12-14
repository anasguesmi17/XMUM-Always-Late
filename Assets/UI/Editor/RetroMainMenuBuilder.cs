using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tools > XMUM UI menu: builds the retro main menu as a prefab and installs it in the MainMenu scene.
public static class RetroMainMenuBuilder
{
    private const string PrefabPath = RetroUIKit.PrefabsFolder + "Retro Main Menu.prefab";
    private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";
    private const string InstanceName = "XMUM Retro Main Menu";
    private const string PrototypeCanvasName = "Prototype Menu Canvas";
    private const string Scenery = "Assets/GameLogic/Prototype/Scenery/";
    private const string Icons = "Assets/GameLogic/Prototype/Icons/";

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // Text kept here so it is easy to edit. Fill in your teammates' names in CreditsText.
    private const string ControlsText =
        "WASD / ARROWS  MOVE\n" +
        "SHIFT          SPRINT\n" +
        "SPACE          CATCH BREATH\n" +
        "E              INTERACT\n" +
        "ESC            PAUSE";

    private const string GoalText =
        "Get to class before the timer hits 00:00!\n\n" +
        "Running uses ENERGY. Rain drains it faster. Rest or hide in a shelter to recover. " +
        "At zero energy you collapse.\n\n" +
        "Dodge monkeys, lizards, snakes and scooters.";

    private const string CreditsText =
        "SWE305 GAME DESIGN & DEVELOPMENT\n" +
        "XIAMEN UNIVERSITY MALAYSIA\n\n" +
        "ENVIRONMENT & MAP ........ MEMBER 1\n" +
        "PLAYER & MOVEMENT ........ MEMBER 2\n" +
        "OBSTACLES & WEATHER ...... MEMBER 3\n" +
        "GAME LOGIC & PROGRESSION . MEMBER 4\n" +
        "UI, INTRO & AUDIO ........ MEMBER 5\n\n" +
        "FONTS: PRESS START 2P (CODEMAN38), VT323 (PETER HULL)\n" +
        "SIL OPEN FONT LICENSE  -  MADE WITH UNITY";

    [MenuItem("Tools/XMUM UI/1. Build Retro Main Menu Prefab", priority = 1)]
    public static void BuildPrefab() => BuildPrefab(false);

    [MenuItem("Tools/XMUM UI/2. Install Retro Main Menu In MainMenu Scene", priority = 2)]
    public static void InstallInMainMenu()
    {
        if (!CanEdit() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? BuildPrefab(false);
        Scene scene = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Single);

        foreach (GameObject old in scene.GetRootGameObjects().Where(root => root.name == InstanceName))
            Object.DestroyImmediate(old);

        // Keep the prototype (its EventSystem stays in use) but hide its old menu canvas.
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == PrototypeCanvasName)
                child.gameObject.SetActive(false);

        var menu = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        menu.name = InstanceName;

        if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<EventSystem>(true) != null))
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(events, scene);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = menu;
        Debug.Log("Retro main menu installed in " + MainMenuScene + ". Press Play to try it.");
    }

    [MenuItem("Tools/XMUM UI/Rebuild Fonts And Sprites", priority = 20)]
    public static void RebuildEverything() => BuildPrefab(true);

    private static bool CanEdit()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            return true;

        Debug.LogError("Stop Play Mode before using the XMUM UI tools.");
        return false;
    }

    private static GameObject BuildPrefab(bool rebuildAssets)
    {
        if (!CanEdit())
            return null;

        RetroUIKit kit = RetroUIKit.Load(rebuildAssets);
        GameObject root = BuildMenu(kit);
        try
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Built " + PrefabPath);
            Selection.activeObject = prefab;
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject BuildMenu(RetroUIKit kit)
    {
        var root = new GameObject(InstanceName, typeof(RectTransform)) { layer = 5 };
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        var navigation = root.AddComponent<GameSceneNavigation>();
        var controller = root.AddComponent<RetroMenuController>();

        BuildBackground(root.transform, kit);
        BuildTitle(root.transform, kit);
        BuildAlarmClock(root.transform, kit);

        // ----- Main button list -----
        Image main = kit.Panel(root.transform, "Main Panel", new Vector2(0, -60), new Vector2(620, 520),
            RetroPalette.Slate);
        main.gameObject.AddComponent<RetroPanelPop>();

        string[] labels = { "PLAY", "HOW TO PLAY", "SETTINGS", "CREDITS", "QUIT" };
        var buttons = new RetroButton[labels.Length];
        for (int i = 0; i < labels.Length; i++)
            buttons[i] = kit.MakeButton(main.transform, labels[i] + " Button", labels[i],
                new Vector2(0, 176 - i * 88), new Vector2(500, 72));

        // ----- Sub screens -----
        GameObject howToPlay = SubPanel(root.transform, kit, "How To Play Panel", "HOW TO PLAY",
            out RetroButton howBack);
        BuildHowToPlay(howToPlay.transform, kit);

        GameObject settings = SubPanel(root.transform, kit, "Settings Panel", "SETTINGS", out RetroButton settingsBack);
        Selectable settingsFirst = BuildSettings(settings, kit);

        GameObject credits = SubPanel(root.transform, kit, "Credits Panel", "CREDITS", out RetroButton creditsBack);
        kit.Body(credits.transform, "Credits Text", CreditsText, 36, RetroPalette.Cream, new Vector2(0, 20),
            new Vector2(980, 420));

        // ----- Wiring (saved in the prefab, visible in each button's On Click list) -----
        UnityEventTools.AddPersistentListener(Click(buttons[0]), navigation.StartGame);
        UnityEventTools.AddObjectPersistentListener(Click(buttons[1]), controller.ShowPanel, howToPlay);
        UnityEventTools.AddObjectPersistentListener(Click(buttons[2]), controller.ShowPanel, settings);
        UnityEventTools.AddObjectPersistentListener(Click(buttons[3]), controller.ShowPanel, credits);
        UnityEventTools.AddPersistentListener(Click(buttons[4]), navigation.Quit);
        foreach (RetroButton back in new[] { howBack, settingsBack, creditsBack })
            UnityEventTools.AddPersistentListener(Click(back), controller.Back);

        controller.Configure(main.gameObject, buttons[0].GetComponent<Selectable>(),
            new[] { howToPlay, settings, credits },
            new[] { howBack.GetComponent<Selectable>(), settingsFirst, creditsBack.GetComponent<Selectable>() });

        foreach (GameObject panel in new[] { howToPlay, settings, credits })
            panel.SetActive(false);

        return root;
    }

    private static Button.ButtonClickedEvent Click(RetroButton button) => button.GetComponent<Button>().onClick;

    // ---------- Pieces ----------

    private static void BuildBackground(Transform parent, RetroUIKit kit)
    {
        RetroPixelArt art = RetroPixelArt.Load();
        RectTransform background = RetroUIKit.Stretch(RetroUIKit.Node("Background", parent));

        // Sky and sunrise.
        RawImage sky = background.gameObject.AddComponent<RawImage>();
        sky.texture = art.Sky;
        sky.raycastTarget = false;

        var random = new System.Random(8);
        for (int i = 0; i < 12; i++)
        {
            Image star = Pixel(background, "Star " + (i + 1), art.Star, random.Next(-900, 900), -random.Next(4, 30), true);
            star.gameObject.AddComponent<CanvasGroup>();
            star.gameObject.AddComponent<RetroBlink>().Configure(0.5f + (float)random.NextDouble() * 1.5f,
                0.2f + (float)random.NextDouble() * 0.6f);
        }

        Pixel(background, "Sun", art.Sun, -560, 108);
        for (int i = 0; i < 4; i++)
        {
            Image cloud = Pixel(background, "Cloud " + (i + 1), art.Clouds[i % art.Clouds.Length],
                -800 + i * 560, -2 - i % 2 * 4, true);
            cloud.gameObject.AddComponent<RetroRunner>().Configure(new[] { cloud.sprite }, 1f, -24f - i * 6f, 300f,
                0f, 1f, RetroPixelArt.Scale);
        }

        for (int i = 0; i < 3; i++)
        {
            Image bird = Pixel(background, "Bird " + (i + 1), art.Bird[0], 300 + i * 90, 150 + i % 2 * 8);
            bird.gameObject.AddComponent<RetroRunner>().Configure(art.Bird, 0.18f + i * 0.03f, -110f - i * 10f,
                400f, 0f, 1f, RetroPixelArt.Scale);
        }

        // Parallax layers: the further away, the slower they scroll.
        Strip(background, "Mountains", art.Mountains, 80, 64, 4f);
        Strip(background, "Campus Skyline", art.Skyline, 52, 96, 10f);
        Strip(background, "Trees", art.Trees, 52, 44, 24f);
        Strip(background, "Road", art.Road, 0, 52, 60f);

        // Traffic and wildlife on the road (back lane first so the front lane draws on top).
        Image scooter = Pixel(background, "Scooter", art.Scooter[0], 1200, 26);
        scooter.gameObject.AddComponent<RetroRunner>().Configure(art.Scooter, 0.1f, -650f, 900f, 0f, 1f,
            RetroPixelArt.Scale);
        Image lizard = Pixel(background, "Lizard", art.Lizard[0], 700, 20);
        lizard.gameObject.AddComponent<RetroRunner>().Configure(art.Lizard, 0.25f, -300f, 400f, 0f, 1f,
            RetroPixelArt.Scale);

        // The late student running for class, a monkey hot on his heels.
        Image monkey = Pixel(background, "Chasing Monkey", art.MonkeyRun[0], -200, 12);
        monkey.gameObject.AddComponent<RetroRunner>().Configure(art.MonkeyRun, 0.11f, 0f, 0f, 50f, 2.3f,
            RetroPixelArt.Scale);
        Image student = Pixel(background, "Running Student", art.StudentRun[0], 40, 12);
        student.gameObject.AddComponent<RetroRunner>().Configure(art.StudentRun, 0.1f, 0f, 0f, 30f, 3.1f,
            RetroPixelArt.Scale);

        // Dark strip along the bottom with the controls hint.
        RectTransform strip = RetroUIKit.Node("Hint Strip", background);
        strip.anchorMin = new Vector2(0, 0);
        strip.anchorMax = new Vector2(1, 0);
        strip.pivot = new Vector2(0.5f, 0);
        strip.anchoredPosition = Vector2.zero;
        strip.sizeDelta = new Vector2(0, 56);
        Image stripImage = strip.gameObject.AddComponent<Image>();
        stripImage.color = RetroPalette.Hex(0x1B1B2F, 0.85f);
        stripImage.raycastTarget = false;
        kit.Body(strip, "Controls Hint", "ARROWS / MOUSE: CHOOSE      ENTER / CLICK: SELECT      ESC: BACK", 32,
            RetroPalette.Cream, new Vector2(0, 0), new Vector2(1500, 56));
        TextMeshProUGUI version = kit.Body(strip, "Course Tag", "SWE305 - XMUM 2026", 28, RetroPalette.Yellow,
            Vector2.zero, new Vector2(320, 56), TextAlignmentOptions.Right);
        RetroUIKit.Place(version.rectTransform, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(320, 56));
    }

    // A full-width repeating strip sitting `bottom` art pixels above the bottom of the screen.
    private static RawImage Strip(Transform parent, string name, Texture2D texture, float bottom, float height,
        float speed)
    {
        RectTransform rect = RetroUIKit.Node(name, parent);
        rect.anchorMin = new Vector2(0, 0);
        rect.anchorMax = new Vector2(1, 0);
        rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = new Vector2(0, bottom * RetroPixelArt.Scale);
        rect.sizeDelta = new Vector2(0, height * RetroPixelArt.Scale);
        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        rect.gameObject.AddComponent<RetroScroller>().Configure(speed, RetroPixelArt.Scale);
        return image;
    }

    // A pixel sprite at its true pixel size, feet `bottom` art pixels above the bottom of the screen.
    // With fromTop, `bottom` is instead measured down from the top edge (negative = below the top).
    private static Image Pixel(Transform parent, string name, Sprite sprite, float x, float bottom,
        bool fromTop = false)
    {
        Vector2 size = sprite.rect.size * RetroPixelArt.Scale;
        RectTransform rect = RetroUIKit.Node(name, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, fromTop ? 1 : 0);
        rect.pivot = new Vector2(0.5f, fromTop ? 1 : 0);
        rect.anchoredPosition = new Vector2(x, bottom * RetroPixelArt.Scale);
        rect.sizeDelta = size;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
    private static void BuildTitle(Transform parent, RetroUIKit kit)
    {
        RectTransform title = RetroUIKit.Place(RetroUIKit.Node("Title", parent), Center, new Vector2(0, 330),
            new Vector2(1500, 240));
                kit.Title(title, "XMUM", "XMUM:", 52, RetroPalette.Yellow, new Vector2(0, 62), new Vector2(1500, 70), true);
        TextMeshProUGUI late = kit.Title(title, "Always Late", "ALWAYS LATE!", 100, RetroPalette.Orange, new Vector2(0, -30),
            new Vector2(1500, 130), true);
        late.gameObject.AddComponent<RetroTextWave>().Configure(16f, 5f, 0.45f, 4f);
    }

    private static void BuildAlarmClock(Transform parent, RetroUIKit kit)
    {
        Image badge = kit.Panel(parent, "Alarm Clock", Vector2.zero, new Vector2(330, 120), RetroPalette.Ink, 8f);
        RetroUIKit.Place(badge.rectTransform, new Vector2(1, 1), new Vector2(-205, -96), new Vector2(330, 120));
        badge.rectTransform.pivot = Center;
        badge.gameObject.AddComponent<RetroShake>().Configure(6f, 0.6f, 2.4f);

        Image icon = RetroUIKit.Place(RetroUIKit.Node("Clock Icon", badge.transform), Center, new Vector2(-112, 8),
            new Vector2(56, 56)).gameObject.AddComponent<Image>();
        icon.sprite = Load<Sprite>(Icons + "Clock.png");
        icon.color = RetroPalette.Yellow;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        TextMeshProUGUI time = kit.Title(badge.transform, "Time", "07:57", 44, RetroPalette.Red, new Vector2(40, 14),
            new Vector2(230, 60));
        time.gameObject.AddComponent<CanvasGroup>();
        time.gameObject.AddComponent<RetroBlink>().Configure(0.6f, 0.35f);
        kit.Body(badge.transform, "Class Time", "CLASS STARTS 8:00!", 28, RetroPalette.Cream, new Vector2(30, -34),
            new Vector2(270, 34));
    }

    private static GameObject SubPanel(Transform parent, RetroUIKit kit, string name, string heading,
        out RetroButton back)
    {
        Image panel = kit.Panel(parent, name, new Vector2(0, -110), new Vector2(1120, 640), RetroPalette.Slate);
        panel.gameObject.AddComponent<RetroPanelPop>();

        Image header = kit.Panel(panel.transform, "Header", new Vector2(0, 262), new Vector2(1040, 76),
            RetroPalette.Orange, 6f);
        kit.Title(header.transform, "Heading", heading, 34, RetroPalette.Ink, new Vector2(0, 2), new Vector2(1000, 76));

        back = kit.MakeButton(panel.transform, "BACK Button", "BACK", new Vector2(0, -250), new Vector2(320, 72));
        return panel.gameObject;
    }

    private static void BuildHowToPlay(Transform panel, RetroUIKit kit)
    {
        kit.Title(panel, "Controls Heading", "CONTROLS", 26, RetroPalette.Yellow, new Vector2(-270, 180),
            new Vector2(460, 40), false, TextAlignmentOptions.Left);
        kit.Body(panel, "Controls", ControlsText, 38, RetroPalette.Cream, new Vector2(-270, 30), new Vector2(460, 240),
            TextAlignmentOptions.TopLeft);
        kit.Title(panel, "Goal Heading", "THE GOAL", 26, RetroPalette.Yellow, new Vector2(270, 180),
            new Vector2(460, 40), false, TextAlignmentOptions.Left);
        kit.Body(panel, "Goal", GoalText, 34, RetroPalette.Cream, new Vector2(270, 30), new Vector2(460, 260),
            TextAlignmentOptions.TopLeft);
    }

    private static Selectable BuildSettings(GameObject panel, RetroUIKit kit)
    {
        RetroStepper music = Stepper(panel.transform, kit, "MUSIC", 150);
        RetroStepper sfx = Stepper(panel.transform, kit, "SOUND FX", 50);
        RetroButton fullscreen = kit.MakeButton(panel.transform, "Fullscreen Button", "FULLSCREEN: ON",
            new Vector2(0, -70), new Vector2(560, 72), 24);
        UnityEventTools.AddPersistentListener(Click(fullscreen),
            panel.AddComponent<RetroSettingsPanel>().ToggleFullscreen);
        panel.GetComponent<RetroSettingsPanel>().Configure(music, sfx, fullscreen);
        return music;
    }

    private static RetroStepper Stepper(Transform parent, RetroUIKit kit, string label, float y)
    {
        kit.Title(parent, label + " Label", label, 26, RetroPalette.Cream, new Vector2(-330, y),
            new Vector2(300, 60), false, TextAlignmentOptions.Left);

        Image frame = kit.Panel(parent, label + " Volume", new Vector2(150, y), new Vector2(640, 64),
            RetroPalette.Cream, 6f);
        frame.raycastTarget = true;
        RetroStepper stepper = frame.gameObject.AddComponent<RetroStepper>();
        stepper.transition = Selectable.Transition.None;
        stepper.targetGraphic = frame;

        var cells = new Image[10];
        for (int i = 0; i < cells.Length; i++)
        {
            Image cell = kit.Panel(frame.transform, "Block " + (i + 1), new Vector2(-222 + i * 40, 0),
                new Vector2(34, 40), RetroPalette.Yellow, 0f, 0.5f);
            cell.raycastTarget = true;
            cell.gameObject.AddComponent<RetroStepperCell>().Configure(stepper, i);
            cells[i] = cell;
        }

        Arrow(frame.transform, kit, stepper, "<", -1, -284);
        Arrow(frame.transform, kit, stepper, ">", 1, 190);
        TextMeshProUGUI percent = kit.Title(frame.transform, "Percent", "80%", 20, RetroPalette.Ink,
            new Vector2(262, 0), new Vector2(96, 64));
        stepper.Configure(frame, cells, percent, RetroPalette.Orange, RetroPalette.Hex(0x8A8AA8), RetroPalette.Cream,
            RetroPalette.Yellow);
        return stepper;
    }

    private static void Arrow(Transform parent, RetroUIKit kit, RetroStepper stepper, string text, int step, float x)
    {
        TextMeshProUGUI glyph = kit.Title(parent, text == "<" ? "Left Arrow" : "Right Arrow", text, 26,
            RetroPalette.Ink, new Vector2(x, 2), new Vector2(44, 60));
        glyph.raycastTarget = true;
        var button = glyph.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        UnityEventTools.AddIntPersistentListener(button.onClick, stepper.Step, step);
    }

    private static Image SceneryImage(Transform parent, string name, string file, Vector2 position, Vector2 size)
    {
        Image image = RetroUIKit.Place(RetroUIKit.Node(name, parent), Center, position, size).gameObject
            .AddComponent<Image>();
        image.sprite = Load<Sprite>(Scenery + file);
        image.raycastTarget = false;
        return image;
    }

    private static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            Debug.LogWarning("Retro UI: missing " + path);
        return asset;
    }
}
