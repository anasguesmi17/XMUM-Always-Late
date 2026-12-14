using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Tools > XMUM UI > 5. Build And Install Retro Intro
// Builds the wake-up introduction (bedroom, alarm, story text, fade) as a prefab and puts it in the
// Introduction scene. The prototype intro card is hidden, not deleted.
public static class RetroIntroBuilder
{
    private const string PrefabPath = RetroUIKit.PrefabsFolder + "Retro Intro.prefab";
    private const string IntroScene = "Assets/Scenes/Introduction.unity";
    private const string InstanceName = "XMUM Retro Intro";
    private const string PrototypeCanvasName = "Prototype Menu Canvas";
    private const float S = RetroPixelArt.IntroScale;

    [MenuItem("Tools/XMUM UI/5. Build And Install Retro Intro", priority = 5)]
    public static void BuildAndInstall()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode before using the XMUM UI tools.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        RetroUIKit kit = RetroUIKit.Load();
        RetroPixelArt art = RetroPixelArt.LoadIntro();
        GameObject root = Build(kit, art);
        GameObject prefab;
        try
        {
            prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Scene scene = EditorSceneManager.OpenScene(IntroScene, OpenSceneMode.Single);
        foreach (GameObject old in scene.GetRootGameObjects().Where(r => r.name == InstanceName))
            Object.DestroyImmediate(old);
        foreach (GameObject r in scene.GetRootGameObjects())
        foreach (Transform child in r.GetComponentsInChildren<Transform>(true))
            if (child.name == PrototypeCanvasName)
                child.gameObject.SetActive(false);

        var intro = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        intro.name = InstanceName;
        if (!scene.GetRootGameObjects().Any(r => r.GetComponentInChildren<EventSystem>(true) != null))
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(events, scene);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = intro;
        Debug.Log("Retro intro installed in " + IntroScene + ". Press Play to watch it.");
    }

    // One click for everything: fonts, sprites, sounds, menu, in-game UI and intro.
    [MenuItem("Tools/XMUM UI/0. Build And Install Everything", priority = 0)]
    public static void BuildEverything()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode before using the XMUM UI tools.");
            return;
        }

        RetroSoundGenerator.Generate();
        RetroMainMenuBuilder.InstallInMainMenu();
        RetroGameUIBuilder.InstallInLevels();
        BuildAndInstall();
    }

    private static GameObject Build(RetroUIKit kit, RetroPixelArt art)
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
        var intro = root.AddComponent<RetroIntro>();

        Image letterbox = RetroUIKit.Stretch(RetroUIKit.Node("Letterbox", root.transform)).gameObject.AddComponent<Image>();
        letterbox.color = Color.black;

        // The bedroom always fills the screen (16:9, cropped on other shapes).
        RectTransform room = RetroUIKit.Place(RetroUIKit.Node("Bedroom", root.transform), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1920, 1080));
        var fitter = room.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        RectTransform shake = RetroUIKit.Stretch(RetroUIKit.Node("Shake", room));
        RawImage walls = RetroUIKit.Stretch(RetroUIKit.Node("Room", shake)).gameObject.AddComponent<RawImage>();
        walls.texture = art.Bedroom;
        walls.raycastTarget = false;

        GameObject awake = Art(shake, "Student Awake", art.StudentAwake, 18, 44).gameObject;
        Art(shake, "Bed", art.Bed, 6, 24);
        GameObject asleep = Art(shake, "Student Asleep", art.StudentAsleep, 16, 40).gameObject;

        Image clock = Art(shake, "Alarm Clock", art.AlarmClock, 96, 47);
        clock.rectTransform.pivot = new Vector2(0.5f, 0f);
        clock.rectTransform.anchoredPosition += new Vector2(clock.rectTransform.sizeDelta.x / 2f, 0f);

        Image dark = RetroUIKit.Stretch(RetroUIKit.Node("Darkness", shake)).gameObject.AddComponent<Image>();
        dark.color = RetroPalette.Hex(0x0B0B22);
        dark.raycastTarget = false;
        var darkness = dark.gameObject.AddComponent<CanvasGroup>();
        darkness.blocksRaycasts = false;
        darkness.alpha = 0.8f;
        // Labels stay bright above the dark room.
        Image badge = kit.Panel(shake, "Clock Badge", Vector2.zero, new Vector2(220, 74), RetroPalette.Ink, 6f);
        Corner(badge.rectTransform, new Vector2(107 * S, 78 * S));
        TextMeshProUGUI time = kit.Title(badge.transform, "Time", "07:56", 34, RetroPalette.Red, new Vector2(0, 2),
            new Vector2(210, 70));

        TextMeshProUGUI snore = kit.Title(shake, "Snore", "Z z z", 34, RetroPalette.Cream, Vector2.zero,
            new Vector2(240, 60), true);
        Corner(snore.rectTransform, new Vector2(40 * S, 62 * S));
        snore.gameObject.AddComponent<RetroBlink>().Configure(0.7f, 0.4f);

        TextMeshProUGUI ring = kit.Title(shake, "Ring", "RING! RING!", 52, RetroPalette.Yellow, Vector2.zero,
            new Vector2(700, 80), true);
        Corner(ring.rectTransform, new Vector2(107 * S, 96 * S));
        ring.gameObject.AddComponent<RetroBlink>().Configure(0.18f, 0.1f);

        TextMeshProUGUI surprise = kit.Title(shake, "Surprise", "!", 72, RetroPalette.Yellow, Vector2.zero,
            new Vector2(80, 100), true);
        Corner(surprise.rectTransform, new Vector2(26 * S, 62 * S));


        // Story text box along the bottom.
        Image box = kit.Panel(root.transform, "Caption Box", Vector2.zero, new Vector2(1500, 210), RetroPalette.Slate, 10f);
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0.5f, 0f);
        box.rectTransform.anchoredPosition = new Vector2(0, 40);
        TextMeshProUGUI caption = kit.Title(box.transform, "Caption", "", 30, RetroPalette.Cream, new Vector2(0, 18),
            new Vector2(1400, 150));
        caption.lineSpacing = 30f;
        TextMeshProUGUI prompt = kit.Body(box.transform, "Prompt", "PRESS ENTER TO RUN!  >", 38, RetroPalette.Yellow,
            new Vector2(380, -72), new Vector2(620, 44), TextAlignmentOptions.Right);
        prompt.gameObject.AddComponent<RetroBlink>().Configure(0.5f, 0.3f);
        kit.Body(box.transform, "Hint", "ENTER / CLICK: NEXT", 30, RetroPalette.Hex(0x8A8AA8), new Vector2(-470, -76),
            new Vector2(420, 40), TextAlignmentOptions.Left);

        TextMeshProUGUI skip = kit.Body(root.transform, "Skip Hint", "ESC: SKIP", 34, RetroPalette.Cream, Vector2.zero,
            new Vector2(260, 50), TextAlignmentOptions.Right, true);
        skip.rectTransform.anchorMin = skip.rectTransform.anchorMax = skip.rectTransform.pivot = new Vector2(1f, 1f);
        skip.rectTransform.anchoredPosition = new Vector2(-30, -24);

        Image black = RetroUIKit.Stretch(RetroUIKit.Node("Screen Fade", root.transform)).gameObject.AddComponent<Image>();
        black.color = new Color(0f, 0f, 0f, 0f);
        black.raycastTarget = false;
        var fader = black.gameObject.AddComponent<RetroScreenFader>();

        Bind(intro, "navigation", navigation);
        Bind(intro, "fader", fader);
        Bind(intro, "shakeRoot", shake);
        Bind(intro, "darkness", darkness);
        Bind(intro, "asleep", asleep);
        Bind(intro, "awake", awake);
        Bind(intro, "snore", snore.gameObject);
        Bind(intro, "ring", ring.gameObject);
        Bind(intro, "surprise", surprise.gameObject);
        Bind(intro, "clock", clock.rectTransform);
        Bind(intro, "clockTime", time);
        Bind(intro, "captionBox", box.gameObject);
        Bind(intro, "caption", caption);
        Bind(intro, "prompt", prompt.gameObject);
        return root;
    }

    // A sprite placed by its bottom-left corner in bedroom art pixels.
    private static Image Art(Transform parent, string name, Sprite sprite, int artX, int artY)
    {
        if (sprite == null)
            throw new InvalidOperationException("Missing intro sprite " + name);

        RectTransform rect = RetroUIKit.Node(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(artX * S, artY * S);
        rect.sizeDelta = sprite.rect.size * S;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    // Moves a centred element so its centre sits at a point measured from the bedroom's bottom-left.
    private static void Corner(RectTransform rect, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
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
