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
        // Shrink: the 1920x1080 room always covers the screen, whatever its shape (the edges are cropped).
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
        root.AddComponent<GraphicRaycaster>();
        var navigation = root.AddComponent<GameSceneNavigation>();
        var intro = root.AddComponent<RetroIntro>();

        Image letterbox = RetroUIKit.Stretch(RetroUIKit.Node("Letterbox", root.transform)).gameObject.AddComponent<Image>();
        letterbox.color = Color.black;

        // The bedroom always fills the screen (16:9, cropped on other shapes).
        RectTransform room = RetroUIKit.Place(RetroUIKit.Node("Bedroom", root.transform), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1920, 1080));

        RectTransform shake = RetroUIKit.Stretch(RetroUIKit.Node("Shake", room));

        // The view through the window sits behind the room picture (the glass is see-through).
        BuildWindowView(shake, art);

        RawImage walls = RetroUIKit.Stretch(RetroUIKit.Node("Room", shake)).gameObject.AddComponent<RawImage>();
        walls.texture = art.Bedroom;
        walls.raycastTarget = false;

        // Fairy lights twinkling along the top of the wall.
        Color[] lights = { RetroPalette.Yellow, RetroPalette.Red, RetroPalette.Green, RetroPalette.Hex(0x3FA7D6), RetroPalette.Orange };
        int bulbIndex = 0;
        foreach (Vector2Int bulb in RetroPixelArt.BulbPositions())
        {
            Image light = Art(shake, "Bulb " + (bulbIndex + 1), art.Bulb, bulb.x, bulb.y);
            light.gameObject.AddComponent<RetroColorCycle>().Configure(lights, 0.45f, bulbIndex++);
        }

        // Cold air, laptop code, mug steam.
        Animate(Art(shake, "Cold Air", art.AirFlow[0], 86, 99), art.AirFlow, 0.3f);
        Image laptop = Art(shake, "Laptop Screen", art.LaptopCode[0], 198, 58);
        Animate(laptop, art.LaptopCode, 0.35f);
        Animate(Art(shake, "Mug Steam", art.Steam[0], 213, 62), art.Steam, 0.25f);

        // Things to find in the room.
        Secret(laptop, "laptop", RetroAudio.Type, "ASSIGNMENT: 99% DONE. IT HAS BEEN 99% SINCE FRIDAY.");
        Secret(Art(shake, "Wanted Poster", art.SecretPoster, 45, 76), "poster", RetroAudio.Warning,
            "WANTED: THE MONKEY WHO STOLE MY NASI LEMAK.");
        Secret(Art(shake, "Sticky Note", art.SecretNote, 154, 47), "note", RetroAudio.Pop,
            "ROOMMATE: \"I LEFT AT 7. YOU SAID 5 MORE MINUTES.\"");
        Secret(Art(shake, "Cup Noodles", art.SecretNoodles, 211, 75), "noodles", RetroAudio.Pop,
            "READY IN 3 MINUTES. SO IS YOUR EXAM.");
        Secret(Art(shake, "Trophy", art.SecretTrophy, 210, 90), "trophy", RetroAudio.Coin,
            "1ST PLACE: LATEST STUDENT OF THE YEAR.");
        Secret(Art(shake, "Blue Umbrella", art.SecretUmbrella, 229, 66), "umbrella", RetroAudio.Coin,
            "SO THAT'S WHERE IT WAS! YOU WILL FORGET IT AGAIN.");
        Secret(Art(shake, "Gecko", art.SecretGecko, 194, 108), "gecko", RetroAudio.Pop,
            "CICAK: LIVES HERE. PAYS NO RENT.");

        // The cat sleeping by the wardrobe; it wakes up with the alarm.
        GameObject catAsleep = Art(shake, "Cat Asleep", art.CatAsleep[0], 193, 4).gameObject;
        Animate(catAsleep.GetComponent<Image>(), art.CatAsleep, 0.8f);
        Image catAwakeImage = Art(shake, "Cat Awake", art.CatAwake, 197, 4);
        Secret(catAwakeImage, "cat", RetroAudio.Pop, "MEOW. BREAKFAST FIRST, EXAM LATER.");
        GameObject catAwake = catAwakeImage.gameObject;

        GameObject awake = Art(shake, "Student Awake", art.StudentAwake, 25, 43).gameObject;
        Art(shake, "Bed", art.Bed, 6, 24);
        Image asleepImage = Art(shake, "Student Asleep", art.StudentAsleep, 16, 40);
        asleepImage.gameObject.AddComponent<RetroBob>().Configure(S, 1.8f);   // breathing
        GameObject asleep = asleepImage.gameObject;

        Image clock = Art(shake, "Alarm Clock", art.AlarmClock, 99, 47);
        clock.rectTransform.pivot = new Vector2(0.5f, 0f);
        clock.rectTransform.anchoredPosition += new Vector2(clock.rectTransform.sizeDelta.x / 2f, 0f);
        Secret(clock, "clock", RetroAudio.Alarm, "SNOOZED 5 TIMES. IT HAS GIVEN UP ON YOU.");

        // Morning light through the window.
        Image beam = Art(shake, "Sunbeam", art.Sunbeam, WindowBeamX, 0);

        // The student running out of the room at the end (hidden until then).
        Image runner = Art(shake, "Student Running", art.StudentRun[0], 24, 4);
        runner.gameObject.SetActive(false);

        Image dark = RetroUIKit.Stretch(RetroUIKit.Node("Darkness", shake)).gameObject.AddComponent<Image>();
        dark.color = RetroPalette.Hex(0x0B0B22);
        dark.raycastTarget = false;
        var darkness = dark.gameObject.AddComponent<CanvasGroup>();
        darkness.blocksRaycasts = false;
        darkness.alpha = 0.8f;
        // Labels stay bright above the dark room.
        Image badge = kit.Panel(shake, "Clock Badge", Vector2.zero, new Vector2(220, 74), RetroPalette.Ink, 6f);
        Corner(badge.rectTransform, new Vector2(110 * S, 75 * S));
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

        TextMeshProUGUI surprise = kit.Title(shake, "Surprise", "!", 72, RetroPalette.Red, Vector2.zero,
            new Vector2(80, 100), true);
        Corner(surprise.rectTransform, new Vector2(34 * S, 68 * S));


        // Story text box along the bottom.
        // Narrower than the screen so the cat, clothes and backpack on the floor stay visible.
        Image box = kit.Panel(root.transform, "Caption Box", Vector2.zero, new Vector2(1120, 200), RetroPalette.Slate, 10f);
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0.5f, 0f);
        box.rectTransform.anchoredPosition = new Vector2(0, 30);
        TextMeshProUGUI caption = kit.Title(box.transform, "Caption", "", 26, RetroPalette.Cream, new Vector2(0, 18),
            new Vector2(1040, 140));
        caption.lineSpacing = 30f;
        TextMeshProUGUI prompt = kit.Body(box.transform, "Prompt", "PRESS ENTER TO RUN!  >", 36, RetroPalette.Yellow,
            new Vector2(290, -70), new Vector2(480, 44), TextAlignmentOptions.Right);
        prompt.gameObject.AddComponent<RetroBlink>().Configure(0.5f, 0.3f);
        TextMeshProUGUI hint = kit.Body(box.transform, "Hint", "ENTER: NEXT", 28, RetroPalette.Hex(0x8A8AA8),
            new Vector2(-265, -72), new Vector2(530, 40), TextAlignmentOptions.Left);
        TextMeshProUGUI secretLine = kit.Body(box.transform, "Secret Line", "", 34, RetroPalette.Yellow,
            new Vector2(0, -70), new Vector2(1060, 44), TextAlignmentOptions.Center);
        root.AddComponent<RetroRoomSecrets>().Configure(box.gameObject, hint, prompt, secretLine,
            root.GetComponentsInChildren<RetroSecret>(true).Length);

        // On a dark plate so it stays readable on the bright dorm wall.
        Image skipPlate = kit.Panel(root.transform, "Skip Plate", Vector2.zero, new Vector2(210, 60), RetroPalette.Slate, 6f);
        skipPlate.rectTransform.anchorMin = skipPlate.rectTransform.anchorMax = skipPlate.rectTransform.pivot = Vector2.one;
        skipPlate.rectTransform.anchoredPosition = new Vector2(-24, -20);
        kit.Body(skipPlate.transform, "Skip Hint", "ESC: SKIP", 34, RetroPalette.Cream, Vector2.zero,
            new Vector2(200, 50), TextAlignmentOptions.Center);

        Image black = RetroUIKit.Stretch(RetroUIKit.Node("Screen Fade", root.transform)).gameObject.AddComponent<Image>();
        black.color = new Color(0f, 0f, 0f, 0f);
        black.raycastTarget = false;
        var fader = black.gameObject.AddComponent<RetroScreenFader>();

        Bind(intro, "navigation", navigation);
        Bind(intro, "fader", fader);
        Bind(intro, "shakeRoot", shake);
        Bind(intro, "darkness", darkness);
        Bind(intro, "asleep", asleep);
        Bind(intro, "catAsleep", catAsleep);
        Bind(intro, "catAwake", catAwake);
        Bind(intro, "runner", runner);
        BindArray(intro, "runFrames", art.StudentRun);
        Bind(intro, "sunbeam", beam.gameObject);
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

    // The sunbeam texture starts 47 art pixels right of its own left edge, under the window.
    private const int WindowBeamX = RetroPixelArt.WindowX0 - 47;

    // Sky, rising sun, rooftops, drifting clouds and birds, clipped to the window glass.
    private static void BuildWindowView(Transform parent, RetroPixelArt art)
    {
        RectTransform view = RetroUIKit.Node("Window View", parent);
        view.anchorMin = view.anchorMax = view.pivot = Vector2.zero;
        view.anchoredPosition = new Vector2(RetroPixelArt.WindowX0 * S, RetroPixelArt.WindowY0 * S);
        view.sizeDelta = new Vector2(RetroPixelArt.WindowWidth * S, RetroPixelArt.WindowHeight * S);
        view.gameObject.AddComponent<RectMask2D>();

        RawImage sky = RetroUIKit.Stretch(RetroUIKit.Node("Sky", view)).gameObject.AddComponent<RawImage>();
        sky.texture = art.WindowSky;
        sky.raycastTarget = false;

        Image sun = Art(view, "Sun", art.WindowSun, (RetroPixelArt.WindowWidth - 26) / 2, -14);
        sun.gameObject.AddComponent<RetroDrift>().Configure(new Vector2(0f, 1.2f * S), 20 * S, S);

        Art(view, "Rooftops", art.WindowRoofs, 0, 0);
        Secret(Art(view, "Window Monkey", art.SecretMonkey, 28, 0), "monkey", RetroAudio.Warning,
            "HE KNOWS YOU HAVE SNACKS. HE IS WAITING OUTSIDE.");

        RawImage clouds = RetroUIKit.Stretch(RetroUIKit.Node("Clouds", view)).gameObject.AddComponent<RawImage>();
        clouds.texture = art.WindowClouds;
        clouds.raycastTarget = false;
        clouds.gameObject.AddComponent<RetroScroller>().Configure(3f, S);

        for (int i = 0; i < 2; i++)
        {
            Sprite[] frames = art.Bird;
            RectTransform bird = RetroUIKit.Place(RetroUIKit.Node("Bird " + (i + 1), view), new Vector2(0.5f, 0.5f),
                new Vector2(120 - i * 150, 70 + i * 40), frames[0].rect.size * RetroPixelArt.Scale);
            Image image = bird.gameObject.AddComponent<Image>();
            image.sprite = frames[0];
            image.raycastTarget = false;
            bird.gameObject.AddComponent<RetroRunner>()
                .Configure(frames, 0.15f, -55f - i * 15f, 60f, 0f, 1f, RetroPixelArt.Scale);
        }
    }

    // Makes something in the room clickable. It grows from its middle when clicked.
    private static void Secret(Image image, string id, string sound, string line)
    {
        RectTransform rect = image.rectTransform;
        var centre = new Vector2(0.5f, 0.5f);
        if (id != "clock")                                      // the clock swings around its feet
        {
            rect.anchoredPosition += Vector2.Scale(rect.sizeDelta, centre - rect.pivot);
            rect.pivot = centre;
        }

        image.raycastTarget = true;
        image.gameObject.AddComponent<RetroSecret>().Configure(id, sound, false, new[] { line });
    }

    // Flips an image through its frames in place.
    private static void Animate(Image image, Sprite[] frames, float seconds) =>
        image.gameObject.AddComponent<RetroRunner>().Configure(frames, seconds, 0f, 0f, 0f, 1f, 0f);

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
