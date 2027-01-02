using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Tools > XMUM UI: builds the in-level retro UI (HUD, pop-ups, pause, results, fades) as one prefab
// and installs it in the levels. The prototype HUD is hidden, not deleted; the prototype rain overlay stays.
public static class RetroGameUIBuilder
{
    private const string PrefabPath = RetroUIKit.PrefabsFolder + "Retro Game UI.prefab";
    private const string InstanceName = "XMUM Retro Game UI";
    private const string PrototypeHudName = "Game Logic HUD";
    private const string Icons = "Assets/GameLogic/Prototype/Icons/";
    private static readonly string[] LevelScenes =
    {
        "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity", "Assets/Scenes/Level3.unity"
    };

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    // The HUD is drawn at this size so it covers less of the level.
    private const float HudScale = 0.66f;
    private static readonly Vector2 TopLeft = new Vector2(0, 1);
    private static readonly Vector2 TopCenter = new Vector2(0.5f, 1);
    private static readonly Vector2 TopRight = new Vector2(1, 1);

    [MenuItem("Tools/XMUM UI/3. Build Retro Game UI Prefab", priority = 3)]
    public static void BuildPrefab() => Build();

    [MenuItem("Tools/XMUM UI/4. Install Retro Game UI In Levels 1-3", priority = 4)]
    public static void InstallInLevels()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode before using the XMUM UI tools.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject prefab = Build();
        if (prefab == null)
            return;

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string path in LevelScenes)
                Install(prefab, path);
        }
        finally
        {
            if (previous.Length > 0 && previous.All(setup => !string.IsNullOrEmpty(setup.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    // Updates the shared prefab, which every level uses, and adds it only to levels that do not have it yet.
    [MenuItem("Tools/XMUM UI/4b. Refresh Retro Game UI In All 5 Levels", priority = 5)]
    public static void RefreshAllLevels()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject prefab = Build();
        string guid = AssetDatabase.AssetPathToGUID(PrefabPath);
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        for (int level = 1; level <= 5; level++)
        {
            string path = $"Assets/Scenes/Level{level}.unity";
            if (System.IO.File.Exists(path) && !System.IO.File.ReadAllText(path).Contains(guid))
                Install(prefab, path);
        }

        if (previous.Length > 0 && previous.All(setup => !string.IsNullOrEmpty(setup.path)))
            EditorSceneManager.RestoreSceneManagerSetup(previous);
        Debug.Log("Retro game UI is up to date in all 5 levels.");
    }

    private static void Install(GameObject prefab, string path)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        foreach (GameObject old in scene.GetRootGameObjects().Where(root => root.name == InstanceName))
            Object.DestroyImmediate(old);

        int hidden = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == PrototypeHudName)
            {
                child.gameObject.SetActive(false);
                hidden++;
            }

        if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<GameManager>(true) != null))
            Debug.LogWarning($"{path} has no GameManager; the retro HUD will stay hidden there.");

        var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        ui.name = InstanceName;

        if (!scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<EventSystem>(true) != null))
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(events, scene);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Retro game UI installed in {path} (prototype HUD hidden: {hidden}).");
    }

    private static GameObject Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode before using the XMUM UI tools.");
            return null;
        }

        RetroUIKit kit = RetroUIKit.Load();

        // Rebuild inside the existing prefab, so the scenes keep their links to it.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            using (var scope = new PrefabUtility.EditPrefabContentsScope(PrefabPath))
            {
                RetroUIKit.Clear(scope.prefabContentsRoot);
                BuildUI(kit, RetroPixelArt.LoadHud(), scope.prefabContentsRoot);
            }

            Debug.Log("Updated " + PrefabPath);
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        GameObject root = BuildUI(kit, RetroPixelArt.LoadHud(),
            new GameObject(InstanceName, typeof(RectTransform)) { layer = 5 });
        try
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Built " + PrefabPath);
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ---------- Layout ----------

    private static GameObject BuildUI(RetroUIKit kit, RetroPixelArt art, GameObject root)
    {
        var canvas = RetroUIKit.Get<Canvas>(root);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = RetroUIKit.Get<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        RetroUIKit.Get<GraphicRaycaster>(root);
        var ui = RetroUIKit.Get<RetroGameUI>(root);

        // ----- HUD -----
        RectTransform hud = RetroUIKit.Stretch(RetroUIKit.Node("HUD", root.transform));
        Bind(ui, "hud", hud.gameObject);

        // Time and energy, top left.
        Image vitals = kit.Panel(hud, "Vitals", Vector2.zero, new Vector2(470, 150), RetroPalette.Slate, 10f);
        Anchor(vitals.rectTransform, TopLeft, new Vector2(14, -14));
        vitals.rectTransform.localScale = Vector3.one * HudScale;
        Icon(vitals.transform, "Clock Icon", Icons + "Clock.png", new Vector2(-190, 32), RetroPalette.Yellow);
        Bind(ui, "timerText", kit.Title(vitals.transform, "Timer", "03:00", 48, RetroPalette.Cream,
            new Vector2(20, 32), new Vector2(320, 64), true, TextAlignmentOptions.Left));

        RectTransform energyRow = RetroUIKit.Place(RetroUIKit.Node("Energy", vitals.transform), Center,
            new Vector2(0, -36), new Vector2(450, 50));
        Bind(ui, "energyRow", energyRow.gameObject);
        Icon(energyRow, "Energy Icon", Icons + "Energy.png", new Vector2(-190, 0), RetroPalette.Yellow);
        var cells = new Image[10];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = kit.Panel(energyRow, "Energy Block " + (i + 1), new Vector2(-146 + i * 28, 0),
                new Vector2(24, 36), RetroPalette.Green, 0f, 0.5f);
        BindArray(ui, "energyCells", cells);
        Bind(ui, "energyLabel", kit.Title(energyRow, "Energy State", "OK", 16, RetroPalette.Cream,
            new Vector2(182, 0), new Vector2(90, 40)));

        // Level and objective, top centre.
        // Compact objective bar: small level line, the goal, and a one-line status.
        Image objective = kit.Panel(hud, "Objective", Vector2.zero, new Vector2(700, 112), RetroPalette.Slate, 10f);
        Anchor(objective.rectTransform, TopCenter, new Vector2(0, -14));
        objective.rectTransform.localScale = Vector3.one * HudScale;
        Bind(ui, "levelText", kit.Title(objective.transform, "Level", "LEVEL 1", 15, RetroPalette.Yellow,
            new Vector2(0, 34), new Vector2(660, 26)));
        TextMeshProUGUI goal = kit.Body(objective.transform, "Goal", "REACH CLASS", 40, RetroPalette.Cream,
            new Vector2(0, 2), new Vector2(660, 40), TextAlignmentOptions.Center, true);
        TextMeshProUGUI status = kit.Body(objective.transform, "Status", "", 28, RetroPalette.Orange,
            new Vector2(0, -32), new Vector2(660, 30));
        FitOneLine(goal, 26);
        FitOneLine(status, 20);
        Bind(ui, "objectiveText", goal);
        Bind(ui, "statusText", status);

        // Pause button, top right.
        RetroButton pause = kit.MakeButton(hud, "Pause Button", "PAUSE", Vector2.zero, new Vector2(250, 70), 24);
        Anchor((RectTransform)pause.transform, TopRight, new Vector2(-14, -14));
        pause.transform.localScale = Vector3.one * HudScale;
        Bind(ui, "pauseButton", pause.gameObject);
        UnityEventTools.AddPersistentListener(Click(pause), ui.Pause);

        BuildBadges(ui, kit, art, hud);
        BuildRouteStrip(ui, kit, art, hud);

        // Controls reminder along the bottom.
        RectTransform strip = RetroUIKit.Node("Controls Strip", hud);
        strip.anchorMin = Vector2.zero;
        strip.anchorMax = new Vector2(1, 0);
        strip.pivot = new Vector2(0.5f, 0);
        strip.anchoredPosition = Vector2.zero;
        strip.sizeDelta = new Vector2(0, 34);
        Image stripImage = strip.gameObject.AddComponent<Image>();
        stripImage.color = RetroPalette.Hex(0x1B1B2F, 0.8f);
        stripImage.raycastTarget = false;
        Bind(ui, "controlsText", kit.Body(strip, "Controls", "", 24, RetroPalette.Cream, Vector2.zero,
            new Vector2(1600, 34)));
        strip.gameObject.AddComponent<RetroFadeAfter>().Configure(12f, 1f);   // get out of the way once learned

        // Pop-up message banner.
        RectTransform toastRoot = RetroUIKit.Place(RetroUIKit.Node("Toast", hud), TopCenter, new Vector2(0, -104),
            new Vector2(1240, 70));
        toastRoot.localScale = Vector3.one * 0.72f;
        RetroToast toast = toastRoot.gameObject.AddComponent<RetroToast>();
        Image toastBox = kit.Panel(toastRoot, "Toast Box", Vector2.zero, new Vector2(1240, 70), RetroPalette.Cream, 8f);
        toastBox.gameObject.AddComponent<RetroPanelPop>();
        TextMeshProUGUI toastText = kit.Title(toastBox.transform, "Toast Text", "", 20, RetroPalette.Ink,
            new Vector2(0, 2), new Vector2(1200, 66));
        FitOneLine(toastText, 12);
        Bind(toast, "box", toastBox.gameObject);
        Bind(toast, "background", toastBox);
        Bind(toast, "label", toastText);
        Bind(ui, "toast", toast);
        toastBox.gameObject.SetActive(false);

        // "You collapsed" warning (gameplay continues underneath).
        RectTransform collapsed = RetroUIKit.Place(RetroUIKit.Node("Collapsed Warning", hud), Center,
            new Vector2(0, 40), new Vector2(1400, 220));
        kit.Title(collapsed, "Collapsed Title", "YOU COLLAPSED!", 60, RetroPalette.Red, new Vector2(0, 40),
            new Vector2(1400, 90), true);
        TextMeshProUGUI breathe = kit.Body(collapsed, "Breathe Hint", "HOLD SPACE TO CATCH YOUR BREATH", 46,
            RetroPalette.Cream, new Vector2(0, -40), new Vector2(1400, 60), TextAlignmentOptions.Center, true);
        breathe.gameObject.AddComponent<CanvasGroup>();
        breathe.gameObject.AddComponent<RetroBlink>().Configure(0.5f, 0.3f);
        Bind(ui, "collapsedOverlay", collapsed.gameObject);
        collapsed.gameObject.SetActive(false);

        // ----- Screens -----
        RectTransform dimmer = RetroUIKit.Stretch(RetroUIKit.Node("Dimmer", root.transform));
        Image dim = dimmer.gameObject.AddComponent<Image>();
        dim.color = RetroPalette.Hex(0x1B1B2F, 0.72f);
        Bind(ui, "dimmer", dimmer.gameObject);
        dimmer.gameObject.SetActive(false);

        // Pause. RetroGameUI adds SETTINGS and its screen when a level starts.
        Image pausePanel = Screen(root.transform, kit, "Pause Menu", "PAUSED", RetroPalette.Orange,
            new Vector2(640, 520));
        RetroButton resume = kit.MakeButton(pausePanel.transform, "RESUME Button", "RESUME", new Vector2(0, 100),
            new Vector2(460, 72));
        RetroButton restart = kit.MakeButton(pausePanel.transform, "RESTART Button", "RESTART", new Vector2(0, 12),
            new Vector2(460, 72));
        RetroButton pauseMenu = kit.MakeButton(pausePanel.transform, "MAIN MENU Button", "MAIN MENU",
            new Vector2(0, -76), new Vector2(460, 72));
        kit.Body(pausePanel.transform, "Hint", "ESC: RESUME", 32, RetroPalette.Cream, new Vector2(0, -180),
            new Vector2(560, 40));
        UnityEventTools.AddPersistentListener(Click(resume), ui.Resume);
        UnityEventTools.AddPersistentListener(Click(restart), ui.Restart);
        UnityEventTools.AddPersistentListener(Click(pauseMenu), ui.MainMenu);
        Focus(pausePanel, resume);
        Bind(ui, "pausePanel", pausePanel.gameObject);

        // Level complete.
        Image win = Screen(root.transform, kit, "Level Complete", "LEVEL COMPLETE!", RetroPalette.Green,
            new Vector2(820, 580));
        kit.Body(win.transform, "Message", "YOU MADE IT TO CLASS ON TIME!", 42, RetroPalette.Cream,
            new Vector2(0, 150), new Vector2(760, 50));
        Bind(ui, "winStats", kit.Body(win.transform, "Stats", "", 42, RetroPalette.Cream, new Vector2(0, 50),
            new Vector2(520, 110), TextAlignmentOptions.Left));
        Bind(ui, "winGrade", kit.Title(win.transform, "Grade", "GRADE: A", 34, RetroPalette.Yellow,
            new Vector2(0, -60), new Vector2(760, 60), true));
        RetroButton next = kit.MakeButton(win.transform, "NEXT LEVEL Button", "NEXT", new Vector2(-250, -190),
            new Vector2(230, 72), 22);
        RetroButton winRetry = kit.MakeButton(win.transform, "RETRY Button", "RETRY", new Vector2(0, -190),
            new Vector2(230, 72), 22);
        RetroButton winMenu = kit.MakeButton(win.transform, "MENU Button", "MENU", new Vector2(250, -190),
            new Vector2(230, 72), 22);
        UnityEventTools.AddPersistentListener(Click(next), ui.NextLevel);
        UnityEventTools.AddPersistentListener(Click(winRetry), ui.Restart);
        UnityEventTools.AddPersistentListener(Click(winMenu), ui.MainMenu);
        Bind(ui, "nextButton", next.gameObject);
        Focus(win, next);
        Bind(ui, "winPanel", win.gameObject);

        // Final victory with confetti.
        RectTransform final = RetroUIKit.Stretch(RetroUIKit.Node("Final Victory", root.transform));
        RetroUIKit.Stretch(RetroUIKit.Node("Confetti", final)).gameObject.AddComponent<RetroConfetti>();
        Image finalPanel = Screen(final, kit, "Victory Panel", "FINAL EXAM PASSED!", RetroPalette.Yellow,
            new Vector2(940, 600));
        finalPanel.gameObject.SetActive(true);
        kit.Body(finalPanel.transform, "Message",
            "CONGRATULATIONS! YOU BEAT THE CLOCK AND\nMADE IT TO EVERY CLASS ON TIME!", 40, RetroPalette.Cream,
            new Vector2(0, 140), new Vector2(880, 100));
        Bind(ui, "finalStats", kit.Body(finalPanel.transform, "Stats", "", 42, RetroPalette.Cream, new Vector2(0, 20),
            new Vector2(520, 110), TextAlignmentOptions.Left));
        kit.Title(finalPanel.transform, "Trophy", "* YOU GRADUATED ON TIME *", 24, RetroPalette.Yellow,
            new Vector2(0, -80), new Vector2(880, 50), true);
        RetroButton finalMenu = kit.MakeButton(finalPanel.transform, "MAIN MENU Button", "MAIN MENU",
            new Vector2(-180, -200), new Vector2(320, 72), 22);
        RetroButton finalAgain = kit.MakeButton(finalPanel.transform, "PLAY AGAIN Button", "PLAY AGAIN",
            new Vector2(180, -200), new Vector2(320, 72), 22);
        UnityEventTools.AddPersistentListener(Click(finalMenu), ui.MainMenu);
        UnityEventTools.AddPersistentListener(Click(finalAgain), ui.Restart);
        Focus(finalPanel, finalMenu);
        Bind(ui, "finalPanel", final.gameObject);
        final.gameObject.SetActive(false);

        // Game over.
        Image lose = Screen(root.transform, kit, "Game Over", "YOU WERE LATE!", RetroPalette.Red,
            new Vector2(820, 540));
        Bind(ui, "loseMessage", kit.Body(lose.transform, "Message", "", 42, RetroPalette.Cream, new Vector2(0, 120),
            new Vector2(760, 100)));
        Bind(ui, "loseStats", kit.Title(lose.transform, "Stats", "", 22, RetroPalette.Yellow, new Vector2(0, 0),
            new Vector2(760, 50), true));
        RetroButton retry = kit.MakeButton(lose.transform, "RETRY Button", "RETRY", new Vector2(-180, -170),
            new Vector2(320, 72), 24);
        RetroButton loseMenu = kit.MakeButton(lose.transform, "MAIN MENU Button", "MAIN MENU",
            new Vector2(180, -170), new Vector2(320, 72), 22);
        UnityEventTools.AddPersistentListener(Click(retry), ui.Restart);
        UnityEventTools.AddPersistentListener(Click(loseMenu), ui.MainMenu);
        Focus(lose, retry);
        Bind(ui, "losePanel", lose.gameObject);

        // Fade to black, on top of everything.
        RectTransform fade = RetroUIKit.Stretch(RetroUIKit.Node("Screen Fade", root.transform));
        Image black = fade.gameObject.AddComponent<Image>();
        // Transparent in the editor so the Game view stays visible; the fader turns it black at runtime.
        black.color = new Color(0f, 0f, 0f, 0f);
        black.raycastTarget = false;
        Bind(ui, "fader", fade.gameObject.AddComponent<RetroScreenFader>());

        return root;
    }

    // Status badges stacked under the time and energy box. Hidden ones take no space.
    private static void BuildBadges(RetroGameUI ui, RetroUIKit kit, RetroPixelArt art, Transform hud)
    {
        RectTransform stack = RetroUIKit.Place(RetroUIKit.Node("Status Badges", hud), TopLeft,
            new Vector2(14, -14 - 168 * HudScale), new Vector2(380, 200));
        stack.localScale = Vector3.one * HudScale;
        var layout = stack.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.spacing = 12f;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var badges = stack.gameObject.AddComponent<RetroStatusBadges>();
        Bind(badges, "rain", Badge(stack, kit, "Rain Badge", art.HudRain, "RAIN! SEEK SHELTER",
            RetroPalette.Hex(0x2F6BB0), RetroPalette.Cream));
        Bind(badges, "sheltered", Badge(stack, kit, "Sheltered Badge", art.HudShelter, "SHELTERED +ENERGY",
            RetroPalette.Green, RetroPalette.Ink));
        Bind(badges, "dizzy", Badge(stack, kit, "Dizzy Badge", art.HudDizzy, "DIZZY! STAND STILL",
            RetroPalette.Orange, RetroPalette.Ink));
        Bind(badges, "breathe", Badge(stack, kit, "Breathe Badge", art.HudBreathe, "HOLD SPACE TO BREATHE",
            RetroPalette.Red, RetroPalette.Cream));
        Bind(badges, "scooter", Badge(stack, kit, "Scooter Badge", art.HudScooter, "E-SCOOTER ACTIVE",
            RetroPalette.Yellow, RetroPalette.Ink));
        Bind(ui, "badges", badges);
    }

    private static GameObject Badge(Transform parent, RetroUIKit kit, string name, Sprite icon, string text,
        Color color, Color textColor)
    {
        Image pill = kit.Panel(parent, name, Vector2.zero, new Vector2(380, 56), color, 6f, 0.5f);
        PixelIcon(pill.transform, icon, new Vector2(-160, 1), 3f);
        kit.Body(pill.transform, "Text", text, 36, textColor, new Vector2(30, 2), new Vector2(310, 50),
            TextAlignmentOptions.Left);
        pill.gameObject.SetActive(false);
        return pill.gameObject;
    }

    // LY5 --*-- BRIDGE ---- A3 ---- A1, bottom centre.
    private static void BuildRouteStrip(RetroGameUI ui, RetroUIKit kit, RetroPixelArt art, Transform hud)
    {
        Image panel = kit.Panel(hud, "Route Strip", Vector2.zero, new Vector2(900, 92), RetroPalette.Slate, 8f);
        Anchor(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 44));
        panel.rectTransform.localScale = Vector3.one * HudScale;
        var strip = panel.gameObject.AddComponent<RetroRouteStrip>();

        Image track = kit.Panel(panel.transform, "Track", new Vector2(-40, 14), new Vector2(700, 18),
            RetroPalette.Hex(0x2A2A44), 0f, 0.5f);
        RectTransform fill = RetroUIKit.Node("Fill", track.transform);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0, 1);
        fill.offsetMin = new Vector2(4, 4);
        fill.offsetMax = new Vector2(-4, -4);
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.color = RetroPalette.Green;
        fillImage.raycastTarget = false;

        const int count = 7;
        var stops = new RectTransform[count];
        var nodes = new Image[count];
        var labels = new TextMeshProUGUI[count];
        for (int i = 0; i < count; i++)
        {
            stops[i] = RetroUIKit.Place(RetroUIKit.Node("Stop " + (i + 1), panel.transform), Center, Vector2.zero,
                new Vector2(110, 92));
            nodes[i] = kit.Panel(stops[i], "Node", new Vector2(0, 14), new Vector2(26, 26), RetroPalette.Cream, 0f, 0.5f);
            labels[i] = kit.Body(stops[i], "Name", "", 32, RetroPalette.Cream, new Vector2(0, -23), new Vector2(130, 34));
        }

        Image student = PixelIcon(panel.transform, art.HudStudent, new Vector2(0, 22), 4f);
        student.name = "Student";
        TextMeshProUGUI percent = kit.Title(panel.transform, "Percent", "0%", 18, RetroPalette.Cream,
            new Vector2(392, 2), new Vector2(90, 40));

        Bind(strip, "track", track.rectTransform);
        Bind(strip, "fill", fill);
        Bind(strip, "student", student.rectTransform);
        Bind(strip, "percent", percent);
        BindArray(strip, "stops", stops);
        BindArray(strip, "nodes", nodes);
        BindArray(strip, "labels", labels);
        Bind(ui, "routeStrip", strip);
        Bind(ui, "progressGroup", panel.gameObject);
    }

    private static Image PixelIcon(Transform parent, Sprite sprite, Vector2 position, float scale)
    {
        Image image = RetroUIKit.Place(RetroUIKit.Node("Icon", parent), Center, position, sprite.rect.size * scale)
            .gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    // A centred pop-up panel with a coloured header strip; starts hidden.
    private static Image Screen(Transform parent, RetroUIKit kit, string name, string heading, Color headerColor,
        Vector2 size)
    {
        Image panel = kit.Panel(parent, name, Vector2.zero, size, RetroPalette.Slate);
        panel.raycastTarget = true;
        panel.gameObject.AddComponent<RetroPanelPop>();
        Image header = kit.Panel(panel.transform, "Header", new Vector2(0, size.y / 2f - 58), new Vector2(size.x - 70, 80),
            headerColor, 6f);
        kit.Title(header.transform, "Heading", heading, heading.Length > 16 ? 30 : 36, RetroPalette.Ink,
            new Vector2(0, 2), new Vector2(size.x - 100, 80));
        panel.gameObject.SetActive(false);
        return panel;
    }

    // Long texts shrink to stay on one line instead of wrapping over the next row.
    private static void FitOneLine(TextMeshProUGUI text, float minSize)
    {
        text.enableWordWrapping = false;
        text.enableAutoSizing = true;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = minSize;
    }

    private static void Focus(Image panel, RetroButton first) =>
        panel.gameObject.AddComponent<RetroPanelFocus>().Configure(first.GetComponent<Selectable>());

    private static void Anchor(RectTransform rect, Vector2 corner, Vector2 offset)
    {
        Vector2 size = rect.sizeDelta;
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    private static void Icon(Transform parent, string name, string path, Vector2 position, Color color)
    {
        Image image = RetroUIKit.Place(RetroUIKit.Node(name, parent), Center, position, new Vector2(44, 44))
            .gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (image.sprite == null)
            Debug.LogWarning("Retro UI: missing icon " + path);
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static Button.ButtonClickedEvent Click(RetroButton button) => button.GetComponent<Button>().onClick;

    // Sets a private [SerializeField] by name; a typo fails loudly instead of silently leaving it empty.
    private static void Bind(Object target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field) ??
            throw new ArgumentException($"{target.GetType().Name} has no field '{field}'");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BindArray(Object target, string field, Object[] values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field) ??
            throw new ArgumentException($"{target.GetType().Name} has no field '{field}'");
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
