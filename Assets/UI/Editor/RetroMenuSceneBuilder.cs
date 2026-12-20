using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Assembles the animated main menu background from the pictures in RetroMenuArt.cs:
// sky, hills, residences, buildings, entrance plaza and road, each a layer that moves at its own speed,
// plus the people, animals, traffic and hidden secrets that live on them.
public static class RetroMenuSceneBuilder
{
    private const float S = RetroPixelArt.MenuScale;
    private const int SecretCount = 8;

    private static List<Graphic> actors;
    private static List<CanvasGroup> night;

    public static RetroMenuScene Build(Transform parent, RetroUIKit kit, RetroMenuSecrets secrets,
        TMP_Text clock, TMP_Text clockNote, RectTransform bubble, TMP_Text bubbleText)
    {
        RetroPixelArt.MenuArt art = RetroPixelArt.LoadMenuArt();
        RetroPixelArt characters = RetroPixelArt.Load();
        actors = new List<Graphic>();
        night = new List<CanvasGroup>();
        var layers = new List<RetroMenuScene.Layer>();

        RectTransform background = RetroUIKit.Stretch(RetroUIKit.Node("Background", parent));
        background.SetAsFirstSibling();
        var scene = background.gameObject.AddComponent<RetroMenuScene>();

        // ----- Sky: fills the screen, never moves sideways -----
        RetroMenuScene.Layer sky = Layer(background, "Sky", art.Sky, 0, 0f);
        RetroUIKit.Stretch(sky.root);
        RetroUIKit.Stretch((RectTransform)sky.back.transform);
        RetroUIKit.Stretch((RectTransform)sky.front.transform);
        layers.Add(sky);

        CanvasGroup stars = NightGroup(sky.root, "Stars");
        Sprite star = characters.Star;
        var random = new System.Random(8);
        for (int i = 0; i < 46; i++)
        {
            Image dot = Picture(stars.transform, "Star " + (i + 1), star, random.Next(-1000, 1000) / S, random.Next(190, 355), random.Next(3) == 0 ? 3f : 2f);
            dot.gameObject.AddComponent<CanvasGroup>();
            dot.gameObject.AddComponent<RetroBlink>().Configure(0.8f + (float)random.NextDouble() * 2.5f, 0.1f + (float)random.NextDouble() * 0.3f);
        }

        RectTransform sun = Picture(sky.root, "Sun", art.Sun, 88, 213, S).rectTransform;
        RectTransform moon = Picture(sky.root, "Moon", art.Moon, -60, 40, S).rectTransform;

        for (int i = 0; i < 6; i++)
        {
            Image cloud = Actor(sky.root, "Cloud " + (i + 1), art.Clouds[i % 3], -300 + i * 118, 262 - i * 37 % 60 + i % 2 * 34);
            Run(cloud, new[] { cloud.sprite }, 1f, -8f - i % 3 * 5f, 200f);
        }

        // A little plane tows a message across the sky now and then.
        Image plane = Actor(sky.root, "Banner Plane", art.Plane, 250, 236);
        Run(plane, new[] { art.Plane }, 1f, 62f, 900f);
        Image banner = kit.Panel(plane.transform, "Plane Banner", new Vector2(-250, 0), new Vector2(350, 42), RetroPalette.Cream, 0f);
        kit.Body(banner.transform, "Plane Text", "SWE305 EXAM TODAY 8:00 AM!", 28, RetroPalette.Ink, Vector2.zero, new Vector2(340, 40));
        Secret(plane, "plane", "Whoosh", "EVEN THE SKY KNOWS ABOUT THE EXAM", "NEXT STOP: KLIA. TAKE ME WITH YOU");

        for (int i = 0; i < 4; i++)
        {
            Run(Actor(sky.root, "Bird " + (i + 1), characters.Bird[0], 60 + i * 26, 214 + i % 2 * 9), characters.Bird, 0.18f + i * 0.03f, -70f - i * 6f, 500f);
        }

        // ----- Far layers -----
        layers.Add(Layer(background, "Hills", art.Hills, 98, 0.12f));
        layers.Add(Layer(background, "Residences", art.Residences, 100, 0.28f));

        // ----- Main buildings -----
        RetroMenuScene.Layer buildings = Layer(background, "Campus Buildings", art.Buildings, 104, 0.5f);
        layers.Add(buildings);
        Image tower = Hotspot(buildings.root, "Tower Window", 192, 60, 150, 60);
        Secret(tower, "tower", "Type", new[] { "A1 TOWER: 8:00 EXAM ON THE TOP FLOOR", "THE LIFT IS FULL. OF COURSE" },
            new[] { "WHO IS STILL CODING AT MIDNIGHT?", "ONE LIGHT ON: THE FINAL YEAR PROJECT" });
        Image canteen = Hotspot(buildings.root, "D6 Canteen", 377, 4, 160, 60);
        Secret(canteen, "d6", "Coin", "D6: ONE MORE NASI LEMAK, THEN CLASS", "THE QUEUE IS LONGER THAN THE LECTURE");

        // ----- Entrance plaza -----
        RetroMenuScene.Layer plaza = Layer(background, "Entrance Plaza", art.Plaza, 78, 0.78f);
        layers.Add(plaza);

        float[] palms = { -122, -100, 290, 334, 376 };
        for (int i = 0; i < palms.Length; i++)
            Run(Actor(plaza.root, "Fan Palm " + (i + 1), art.Palm[0], palms[i], 24), art.Palm, 0.7f + i * 0.09f, 0f, 0f);
        Run(Actor(plaza.root, "Malaysia Flag", art.Flag[0], 8, 24), art.Flag, 0.16f, 0f, 0f);
        Run(Actor(plaza.root, "XMUM Flag", art.XmumFlag[0], 174, 24), art.XmumFlag, 0.18f, 0f, 0f);

        TextMeshProUGUI name = kit.Title(plaza.root, "Name Wall", "XIAMEN UNIVERSITY MALAYSIA", 15, RetroPalette.Hex(0xFFD35A),
            Vector2.zero, new Vector2(440, 30));
        Bottom(name.rectTransform, 90, 37.5f);

        float[] jets = { 4, 177 };                                             // either side of the name wall
        for (int i = 0; i < jets.Length; i++)
            Run(Actor(plaza.root, "Fountain Jet " + (i + 1), art.Jet[i % 3], jets[i], 12), art.Jet, 0.1f + i * 0.01f, 0f, 0f);
        Image fountain = Hotspot(plaza.root, "Fountain", 90, 0, 190, 50);
        Secret(fountain, "fountain", "Coin", "YOU TOSS A COIN. WISH: FIVE MORE MINUTES", "SPLASH! WISH NOT GRANTED", "THAT WAS YOUR BUS MONEY");

        Image cat = Actor(plaza.root, "Gate Cat", art.Cat, -34, 68);
        Secret(cat, "cat", "Select", new[] { "MEOW. (YOU ARE LATE)", "PURRR..." }, new[] { "ZZZ..." });
        Image monkey = Actor(plaza.root, "Gate Monkey", art.MonkeySit, 224, 68);
        Secret(monkey, "monkey", "Pop", "OOK! NICE LECTURE NOTES YOU HAVE THERE", "OOK OOK! (GIVE BANANA)");

        // Students crossing the plaza in both directions.
        (float x, float y, float speed)[] walks = { (-260, 1, 46f), (-60, -1, -38f), (140, 0, 52f), (300, -2, -44f) };
        for (int i = 0; i < walks.Length; i++)
        {
            Image student = Actor(plaza.root, "Student " + (i + 1), art.Walkers[i][0], walks[i].x, walks[i].y);
            if (walks[i].speed < 0f)
                student.transform.localScale = new Vector3(-1f, 1f, 1f);
            Run(student, art.Walkers[i], 0.17f, walks[i].speed, -300f);
        }

        CanvasGroup glows = NightGroup(plaza.root, "Lamp Light");
        foreach (int x in RetroPixelArt.MenuLamps)
            Picture(glows.transform, "Lamp Glow", art.Glow, x, 43, S);
        for (int i = 0; i < 9; i++)                                             // fireflies over the lawn
        {
            Image fly = Picture(glows.transform, "Firefly " + (i + 1), star, random.Next(-420, 420), random.Next(20, 60), 2f);
            fly.color = RetroPalette.Hex(0xD8FF7A);
            fly.gameObject.AddComponent<CanvasGroup>();
            fly.gameObject.AddComponent<RetroBlink>().Configure(0.5f + i * 0.13f, 0.7f + i * 0.21f);
        }

        // ----- Road -----
        RetroMenuScene.Layer road = Layer(background, "Road", art.Road, 0, 1f);
        layers.Add(road);
        Run(Actor(road.root, "Campus Bus", art.Bus, -560, 52), new[] { art.Bus }, 1f, 210f, 900f);
        TextMeshProUGUI busName = kit.Title(road.root.Find("Campus Bus"), "Bus Name", "XMUM SHUTTLE", 13, RetroPalette.Cream,
            new Vector2(-18, -13), new Vector2(230, 20));
        busName.raycastTarget = false;
        Run(Actor(road.root, "Scooter", characters.Scooter[0], 420, 34), characters.Scooter, 0.1f, -420f, 500f);
        Image lizard = Actor(road.root, "Lizard", characters.Lizard[0], 120, 21);
        Run(lizard, characters.Lizard, 0.25f, 34f, -250f);
        Secret(lizard, "lizard", "Whoosh", "MONITOR LIZARD: I WAS HERE BEFORE THE UNI", "*SLOW BLINK*");

        // The hero of the game, forever late, with the monkey that stole the notes right behind.
        Run(Actor(road.root, "Running Student", characters.StudentRun[0], -40, 29), characters.StudentRun, 0.1f, 190f, 60f);
        Run(Actor(road.root, "Chasing Monkey", characters.MonkeyRun[0], -78, 29), characters.MonkeyRun, 0.11f, 190f, 60f);

        // ----- Secret monkey stampede (cheat code) -----
        RectTransform stampede = RetroUIKit.Node("Monkey Stampede", background);
        Bottom(stampede, 0, 29);
        stampede.sizeDelta = new Vector2(1300, 160);
        for (int i = 0; i < 14; i++)
        {
            Image one = Picture(stampede, "Monkey " + (i + 1), characters.MonkeyRun[i % 2], -205 + i * 31, i * 7 % 24, S);
            Run(one, characters.MonkeyRun, 0.07f + i % 3 * 0.015f, 0f, 0f);
        }

        TextMeshProUGUI counter = HintStrip(background, kit);

        // ----- The alarm clock changes the time of day -----
        Image badge = clock.transform.parent.GetComponent<Image>();
        badge.raycastTarget = true;
        Secret(badge, "clock", "Alarm", true, "TIME FLIES WHEN YOU ARE LATE", "SNOOZE... SNOOZE...");

        scene.Configure(layers.ToArray(), actors.ToArray(), night.ToArray(), sun, moon, clock, clockNote);
        secrets.Configure(scene, bubble, bubbleText, counter, stampede, SecretCount + 1);
        return scene;
    }

    // Dark strip along the bottom with the controls hint and the secrets counter.
    private static TextMeshProUGUI HintStrip(Transform background, RetroUIKit kit)
    {
        RectTransform strip = RetroUIKit.Node("Hint Strip", background);
        strip.anchorMin = new Vector2(0, 0);
        strip.anchorMax = new Vector2(1, 0);
        strip.pivot = new Vector2(0.5f, 0);
        strip.anchoredPosition = Vector2.zero;
        strip.sizeDelta = new Vector2(0, 56);
        Image shade = strip.gameObject.AddComponent<Image>();
        shade.color = RetroPalette.Hex(0x1B1B2F, 0.88f);
        shade.raycastTarget = false;
        kit.Body(strip, "Controls Hint", "ARROWS / MOUSE: CHOOSE      ENTER / CLICK: SELECT      ESC: BACK", 32,
            RetroPalette.Cream, Vector2.zero, new Vector2(1100, 56));
        TextMeshProUGUI version = kit.Body(strip, "Course Tag", "SWE305 - XMUM 2026", 28, RetroPalette.Yellow,
            Vector2.zero, new Vector2(300, 56), TextAlignmentOptions.Right);
        RetroUIKit.Place(version.rectTransform, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(300, 56));
        TextMeshProUGUI counter = kit.Body(strip, "Secrets Counter", "SECRETS 0/9", 28, RetroPalette.Yellow,
            Vector2.zero, new Vector2(300, 56), TextAlignmentOptions.Left);
        RetroUIKit.Place(counter.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(300, 56));
        return counter;
    }

    // ---------- Building blocks ----------

    private static RetroMenuScene.Layer Layer(Transform parent, string name, Texture2D[] times, float bottom, float depth)
    {
        RectTransform root = RetroUIKit.Node(name, parent);
        Bottom(root, 0, bottom);
        root.sizeDelta = new Vector2(times[0].width, times[0].height) * S;
        var layer = new RetroMenuScene.Layer { root = root, times = times, depth = depth };
        RawImage Sheet(string label)
        {
            RectTransform rect = RetroUIKit.Stretch(RetroUIKit.Node(label, root));
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = times[0];
            image.raycastTarget = false;
            return image;
        }

        layer.back = Sheet("Picture");
        layer.front = Sheet("Next Time Of Day");
        return layer;
    }

    // Position in art pixels: x from the middle, y up from the bottom edge of the parent.
    private static void Bottom(RectTransform rect, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x * S, y * S);
    }

    private static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float scale)
    {
        RectTransform rect = RetroUIKit.Node(name, parent);
        Bottom(rect, x, y);
        rect.sizeDelta = sprite.rect.size * scale;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    // A picture that changes colour with the time of day.
    private static Image Actor(Transform parent, string name, Sprite sprite, float x, float y)
    {
        Image image = Picture(parent, name, sprite, x, y, S);
        actors.Add(image);
        return image;
    }

    private static void Run(Image image, Sprite[] frames, float frameTime, float speed, float margin) =>
        image.gameObject.AddComponent<RetroRunner>().Configure(frames, frameTime, speed, margin, 0f, 1f, S);

    private static CanvasGroup NightGroup(Transform parent, string name)
    {
        RectTransform rect = RetroUIKit.Stretch(RetroUIKit.Node(name, parent));
        var group = rect.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        night.Add(group);
        return group;
    }

    // An invisible clickable area over part of a picture.
    private static Image Hotspot(Transform parent, string name, float x, float y, float width, float height)
    {
        RectTransform rect = RetroUIKit.Node(name + " Hotspot", parent);
        Bottom(rect, x, y);
        rect.sizeDelta = new Vector2(width, height) * S;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        return image;
    }

    private static void Secret(Image image, string id, string sound, params string[] lines) =>
        Secret(image, id, sound, lines, null);

    private static void Secret(Image image, string id, string sound, bool changesTime, params string[] lines)
    {
        image.raycastTarget = true;
        image.gameObject.AddComponent<RetroSecret>().Configure(id, sound, changesTime, lines);
    }

    private static void Secret(Image image, string id, string sound, string[] lines, string[] nightLines)
    {
        image.raycastTarget = true;
        image.gameObject.AddComponent<RetroSecret>().Configure(id, sound, false, lines, nightLines);
    }
}
