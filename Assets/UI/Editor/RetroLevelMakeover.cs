using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Level 1 makeover, added on top of the retro art by Tools > XMUM UI > 6:
//  - a wider three-lane road (the player can use all of it),
//  - smarter animals (RetroHazard) and three times as many of them,
//  - oncoming e-scooters and falling durians (RetroLevelDirector),
//  - a tighter clock and more tiring running (a copy of the level settings, the original is untouched),
//  - a living campus full of XMUM easter eggs.
// Everything it adds lives under one "XMUM Retro Level" object, rebuilt on every run.
public sealed partial class RetroPixelArt
{
    private const int RoadRows = 71;
    private const float RoadBottom = -4.18f;                       // back kerb stays at y = 0.57
    private static readonly Vector2 RetroLanes = new Vector2(-2.85f, 0.25f);
    private const string RootName = "XMUM Retro Level";
    private const string SettingsPath = "Assets/UI/Gameplay/Level 1 Retro Settings.asset";

    private const int OrderSky = -60, OrderBehindTrees = -16, OrderFootpath = -10, OrderBridgeDecor = -38;

    private sealed class MakeoverArt
    {
        public LevelArt Level;
        public Sprite[] Monkey, Snake, Lizard, Rider, Flag, Duck, Bird, Steam;
        public Sprite[][] Walkers;
        public Sprite Warning, Durian, Shadow, Gate, BusStop, EScooter, FoodCart, Statue, Banner, Bench, Cat,
            MonkeySit, MonkeySign, BridgeBanner, Bulletin;
    }

    // ---------- Art ----------

    private static MakeoverArt LoadMakeoverArt(LevelArt level)
    {
        Sprite S(string name, Color[,] pixels) => SaveLevelSprite(name, pixels);

        var art = new MakeoverArt { Level = level };
        art.Monkey = new[] { level.Sprites["Monkey"], S("Monkey 2", Grid(Join(MonkeyBody, MonkeyLegsIn), 18, 14, 0)) };
        art.Lizard = new[] { level.Sprites["Lizard"], S("Lizard 2", Grid(LizardFrames[1], 20, 6, 0)) };
        art.Snake = new[] { level.Sprites["Snake"], S("Snake 2", Grid(SnakeRows2, 20, 8, 0)) };

        var purple = new Dictionary<char, Color> { { 'R', RetroPalette.Hex(0x8E5BD6) }, { 'W', RetroPalette.Hex(0xFF7A3D) } };
        art.Rider = new[]
        {
            S("E-Scooter Rider 1", Recolor(Grid(ScooterRider, 26, 20, 0), purple)),
            S("E-Scooter Rider 2", Recolor(Grid(ScooterRider, 26, 20, 0), purple, 1)),
        };

        (int shirt, int bag, int hair)[] looks =
        {
            (0xE63946, 0x3A3A5C, 0x3B2416), (0x5BC970, 0x2E6B7E, 0x1B1B2F),
            (0xFFD23F, 0xFF7A3D, 0x6E4520), (0x9B7FD1, 0x1B1B2F, 0x1B1B2F),
        };
        art.Walkers = new Sprite[looks.Length][];
        for (int i = 0; i < looks.Length; i++)
        {
            var colors = new Dictionary<char, Color>
            {
                { 'W', RetroPalette.Hex(looks[i].shirt) }, { 'B', RetroPalette.Hex(looks[i].bag) },
                { 'b', RetroPalette.Hex(looks[i].bag) }, { 'H', RetroPalette.Hex(looks[i].hair) },
            };
            art.Walkers[i] = new[]
            {
                S($"Student {i + 1} Walk 1", Recolor(Grid(Join(StudentHead, StudentArmForward, StudentStride), 19, 23, 1), colors)),
                S($"Student {i + 1} Walk 2", Recolor(Grid(Join(StudentHead, StudentArmBack, StudentPass), 19, 23, 1), colors)),
            };
        }

        art.Flag = new[] { S("Flag 1", DrawFlag(0)), S("Flag 2", DrawFlag(1)), S("Flag 3", DrawFlag(2)) };
        var duckColors = new Dictionary<char, Color> { { 'W', RetroPalette.Hex(0xF4F8FF) }, { 'Y', RetroPalette.Orange } };
        art.Duck = new[] { S("Duck 1", Recolor(Grid(DuckRows[0], 10, 7, 0), duckColors)), S("Duck 2", Recolor(Grid(DuckRows[1], 10, 7, 0), duckColors)) };
        art.Bird = new[] { S("Bird 1", Grid(BirdFrames[0], 9, 4, 0)), S("Bird 2", Grid(BirdFrames[1], 9, 4, 0)) };
        art.Steam = new[] { S("Cart Steam 1", DrawCartSteam(0)), S("Cart Steam 2", DrawCartSteam(1)), S("Cart Steam 3", DrawCartSteam(2)) };

        art.Warning = S("Warning", DrawWarning());
        art.Durian = S("Durian", DrawDurian());
        art.Shadow = S("Shadow", DrawShadow());
        art.Gate = S("XMUM Gate", DrawGate());
        art.BusStop = S("Bus Stop", DrawBusStop());
        art.EScooter = S("Parked E-Scooter", DrawParkedScooter());
        art.FoodCart = S("Food Cart", DrawFoodCart());
        art.Statue = S("Founder Statue", DrawStatue());
        art.Banner = S("Motto Banner", DrawBanner(84, 30));
        art.BridgeBanner = S("Bridge Banner", DrawHangingBanner(100, 14));
        art.Bench = S("Bench", DrawBench());
        Palette['C'] = RetroPalette.Hex(0xE8954A);   // cat fur, same as the dorm cat
        Palette['c'] = RetroPalette.Hex(0xB86A2E);
        art.Cat = S("Sleeping Cat", Grid(CatCurled, 20, 9, 0));
        art.MonkeySit = S("Monkey Sitting", Grid(MonkeySitRows, 14, 12, 0));
        art.MonkeySign = S("Monkey Sign", DrawMonkeySign());
        art.Bulletin = S("Notice Board", DrawNoticeBoard());
        AssetDatabase.SaveAssets();
        return art;
    }

    private static readonly string[] SnakeRows2 =
    {
        "...............KKK..",
        "..............KLLLK.",
        "...KKK.......KLLKLK.",
        "..KLYLK.....KLYLKKR.",
        ".KLLKLYKK..KLLLK....",
        "KLLK..KLLKKLYLK.....",
        "KK.....KKLLLKK......",
    };

    private static readonly string[][] DuckRows =
    {
        new[] { "..KKK.....", ".KWWWK....", "KYKWWK....", ".KKWWKKKK.", "..KWWWWWWK", "..KWWWWWK.", "...KKKKK.." },
        new[] { "..KKK.....", ".KWWWK....", "KYKWWK...K", ".KKWWKKKWK", "..KWWWWWWK", "..KWWWWWK.", "...KKKKK.." },
    };

    private static readonly string[] MonkeySitRows =
    {
        "....KKKK......",
        "...KMMMMK.....",
        "..KMFFKFK.....",
        "..KMFFFFFK....",
        "...KMFFFK.....",
        "..KMMKKKMK....",
        ".KMMMMMMMMK.KK",
        ".KMMFFFMMMK.KM",
        ".KMMFFFMMMKKMK",
        "..KMMMMMMMMMK.",
        "..KMmK..KmMK..",
        "..KKK....KKK..",
    };

    private static Color[,] Recolor(Color[,] pixels, Dictionary<char, Color> swaps, int lift = 0)
    {
        var map = new Dictionary<Color, Color>();
        foreach (KeyValuePair<char, Color> swap in swaps)
            if (Palette.TryGetValue(swap.Key, out Color from))
                map[from] = swap.Value;

        int w = pixels.GetLength(0), h = pixels.GetLength(1);
        var result = new Color[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            int source = y - lift;
            if (source < 0)
                continue;
            Color c = pixels[x, source];
            result[x, y] = map.TryGetValue(c, out Color to) ? to : c;
        }

        return result;
    }

    private static Color[,] DrawFlag(int frame)
    {
        // Malaysian-style flag (stripes, blue canton with a yellow star) waving on a pole.
        var p = new Color[20, 62];
        Box(p, 1, 0, 2, 61, StoneDark);
        Box(p, 0, 0, 3, 1, Stone);
        Dot(p, 1, 61, RetroPalette.Yellow);
        for (int x = 3; x < 19; x++)
        {
            int wave = Mathf.RoundToInt(Mathf.Sin((x + frame * 3) * 0.55f) * 1.2f * (x - 3) / 15f);
            for (int r = 0; r < 10; r++)
            {
                int y = 50 + r + wave;
                Color c = r % 2 == 0 ? RetroPalette.Red : White;
                if (x < 10 && r >= 5)
                    c = (x == 6 && r == 7) || (x == 7 && r == 7) ? RetroPalette.Yellow : RetroPalette.Hex(0x1F3A8F);
                Dot(p, x, y, c);
            }
        }

        return p;
    }

    private static Color[,] DrawCartSteam(int frame)
    {
        var p = new Color[8, 12];
        for (int r = 0; r < 12; r++)
        {
            if ((r + frame) % 4 == 3)
                continue;
            int x = 3 + Mathf.RoundToInt(Mathf.Sin((r + frame * 3) * 0.8f) * 1.8f);
            Dot(p, x, r, new Color(1f, 1f, 1f, 0.8f - r * 0.05f));
            Dot(p, x + 1, r, new Color(1f, 1f, 1f, 0.5f - r * 0.03f));
        }

        return p;
    }

    private static Color[,] DrawWarning()
    {
        var p = new Color[11, 13];
        Box(p, 0, 0, 10, 12, Ink);
        Box(p, 1, 1, 9, 11, RetroPalette.Red);
        Box(p, 4, 5, 6, 10, RetroPalette.Cream);
        Box(p, 4, 2, 6, 3, RetroPalette.Cream);
        return p;
    }

    private static Color[,] DrawDurian()
    {
        var p = new Color[12, 13];
        Color shell = RetroPalette.Hex(0x9DBF3A), spike = RetroPalette.Hex(0x5E7F22);
        for (int x = 0; x < 12; x++)
        for (int y = 0; y < 11; y++)
        {
            float dx = x - 5.5f, dy = y - 5f;
            if (dx * dx / 30f + dy * dy / 25f <= 1f)
                p[x, y] = (x + y) % 3 == 0 ? spike : shell;
        }

        Box(p, 5, 11, 6, 12, Wood);
        Outline(p);
        return p;
    }

    private static Color[,] DrawShadow()
    {
        var p = new Color[16, 5];
        for (int x = 0; x < 16; x++)
        for (int y = 0; y < 5; y++)
        {
            float dx = (x - 7.5f) / 8f, dy = (y - 2f) / 2.5f;
            if (dx * dx + dy * dy <= 1f)
                p[x, y] = new Color(0.05f, 0.05f, 0.12f, 0.4f);
        }

        return p;
    }

    // The XMUM main gate: two white pavilions on round columns and a stone sign wall between them.
    private static Color[,] DrawGate()
    {
        var p = new Color[124, 52];
        foreach (int gx in new[] { 2, 88 })
        {
            Box(p, gx, 0, gx + 33, 2, Stone);
            for (int c = 0; c < 4; c++)
            {
                int cx = gx + 3 + c * 9;
                Box(p, cx, 3, cx + 3, 33, White);
                Box(p, cx + 3, 3, cx + 3, 33, WhiteShade);
            }

            Box(p, gx - 2, 34, gx + 35, 39, White);
            Box(p, gx - 2, 34, gx + 35, 34, WhiteShade);
            Box(p, gx, 40, gx + 33, 42, WhiteShade);
        }

        Box(p, 40, 0, 83, 20, Stone);
        Box(p, 40, 20, 83, 21, RetroPalette.Hex(0xB4B4C6));
        Box(p, 43, 6, 80, 17, RetroPalette.Hex(0x3A3A4C));                       // plaque for the name
        Box(p, 44, 16, 79, 16, RetroPalette.Hex(0xC9A94A));
        for (int x = 36; x <= 39; x += 3)
            Box(p, x, 0, x, 18, Ink);                                              // iron fence bits
        for (int x = 84; x <= 87; x += 3)
            Box(p, x, 0, x, 18, Ink);
        Outline(p);
        return p;
    }

    private static Color[,] DrawBusStop()
    {
        var p = new Color[64, 40];
        Box(p, 0, 0, 63, 1, Stone);
        Box(p, 4, 2, 5, 30, StoneDark);
        Box(p, 58, 2, 59, 30, StoneDark);
        Box(p, 8, 2, 56, 26, RetroPalette.Hex(0x9CCFEA, 0.35f));                  // glass back panel
        Box(p, 12, 8, 50, 9, Wood);                                                // bench
        Box(p, 14, 2, 15, 7, Ink);
        Box(p, 47, 2, 48, 7, Ink);
        Box(p, 0, 31, 63, 34, Roof);
        Box(p, 0, 31, 63, 31, RoofDark);
        Box(p, 10, 35, 53, 39, RetroPalette.Hex(0x1F4E5F));                         // name board
        Box(p, 10, 39, 53, 39, RetroPalette.Hex(0x2E6B7E));
        Box(p, 40, 12, 54, 24, Lobby);                                             // timetable screen
        Box(p, 41, 13, 53, 23, RetroPalette.Hex(0x16213E));
        Outline(p);
        return p;
    }

    private static Color[,] DrawParkedScooter()
    {
        var p = new Color[14, 16];
        Color purple = RetroPalette.Hex(0x8E5BD6), dark = RetroPalette.Hex(0x5E3A9A);
        Box(p, 2, 3, 11, 4, purple);
        Box(p, 10, 4, 11, 13, dark);
        Box(p, 8, 13, 13, 14, Ink);
        Box(p, 1, 0, 3, 2, Ink);
        Box(p, 10, 0, 12, 2, Ink);
        Box(p, 3, 5, 6, 5, RetroPalette.Yellow);
        Outline(p);
        return p;
    }

    private static Color[,] DrawFoodCart()
    {
        var p = new Color[58, 46];
        Box(p, 4, 6, 53, 22, RetroPalette.Cream);
        Box(p, 4, 6, 53, 8, Wood);
        Box(p, 4, 22, 53, 23, Wood);
        Box(p, 30, 23, 40, 28, StoneDark);                                         // pot
        Box(p, 29, 28, 41, 29, Stone);
        Box(p, 44, 23, 48, 27, RetroPalette.Hex(0x9B5E2A));                        // teh tarik cups
        Box(p, 8, 0, 12, 5, Ink);                                                  // wheels
        Box(p, 44, 0, 48, 5, Ink);
        Box(p, 6, 23, 7, 38, Wood);
        Box(p, 50, 23, 51, 38, Wood);
        for (int x = 0; x < 58; x++)                                               // striped awning
        for (int y = 38; y <= 44; y++)
        {
            int edge = y == 38 && x % 6 >= 3 ? -1 : 0;
            if (edge == 0)
                p[x, y] = (x / 6) % 2 == 0 ? RetroPalette.Red : White;
        }

        Outline(p);
        return p;
    }

    // Statue of the university's founder on a stone plinth.
    private static Color[,] DrawStatue()
    {
        var p = new Color[24, 52];
        Color bronze = RetroPalette.Hex(0x8C6A3E), bronzeDark = RetroPalette.Hex(0x5E4528), bronzeLight = RetroPalette.Hex(0xB08A52);
        Box(p, 1, 0, 22, 16, Stone);
        Box(p, 1, 16, 22, 17, RetroPalette.Hex(0xB4B4C6));
        Box(p, 2, 5, 21, 12, RetroPalette.Hex(0x3A3A4C));                           // plaque
        Box(p, 7, 18, 10, 28, bronze);                                             // legs and shoes
        Box(p, 13, 18, 16, 28, bronzeDark);
        Box(p, 6, 18, 10, 19, bronzeDark);
        Box(p, 7, 27, 16, 40, bronze);                                             // coat
        Box(p, 14, 27, 16, 40, bronzeDark);
        Box(p, 11, 27, 11, 36, bronzeDark);                                        // coat opening and collar
        Box(p, 10, 37, 12, 40, bronzeLight);
        Box(p, 8, 29, 8, 38, bronzeLight);
        Box(p, 5, 29, 6, 39, bronze);                                              // arms
        Box(p, 17, 29, 18, 39, bronzeDark);
        Box(p, 5, 27, 6, 28, bronzeLight);                                         // hands
        Box(p, 17, 27, 19, 28, bronzeLight);
        Box(p, 20, 18, 20, 29, bronzeDark);                                        // walking stick
        Box(p, 10, 41, 13, 41, bronzeDark);                                        // neck
        Box(p, 9, 42, 14, 47, bronze);                                             // head
        Box(p, 9, 42, 10, 46, bronzeLight);
        Box(p, 9, 47, 14, 49, bronzeDark);                                         // hair
        Box(p, 14, 43, 14, 49, bronzeDark);
        Dot(p, 10, 45, Ink);                                                       // glasses
        Dot(p, 12, 45, Ink);
        Dot(p, 11, 45, bronzeDark);
        Box(p, 11, 43, 12, 43, bronzeDark);
        Outline(p);
        return p;
    }

    private static Color[,] DrawBanner(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 1, 0, 2, h - 1, StoneDark);
        Box(p, w - 3, 0, w - 2, h - 1, StoneDark);
        Box(p, 3, h - 13, w - 4, h - 3, RetroPalette.Hex(0xA82834));
        Box(p, 3, h - 13, w - 4, h - 13, RetroPalette.Yellow);
        Box(p, 3, h - 3, w - 4, h - 3, RetroPalette.Yellow);
        Outline(p);
        return p;
    }

    private static Color[,] DrawHangingBanner(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 0, 0, w - 1, h - 1, RetroPalette.Cream);
        Box(p, 1, 1, w - 2, h - 2, RetroPalette.Hex(0x1F3A8F));
        Box(p, 2, 2, w - 3, 2, RetroPalette.Yellow);
        return p;
    }

    private static Color[,] DrawBench()
    {
        var p = new Color[26, 10];
        Box(p, 0, 5, 25, 6, Wood);
        Box(p, 0, 8, 25, 9, Wood);
        Box(p, 2, 0, 3, 8, Ink);
        Box(p, 22, 0, 23, 8, Ink);
        return p;
    }

    private static Color[,] DrawMonkeySign()
    {
        // Yellow diamond road sign with a little monkey on it: "Caution - monkeys!"
        var p = new Color[17, 30];
        Box(p, 7, 0, 9, 14, StoneDark);
        for (int x = 0; x < 17; x++)
        for (int y = 13; y < 30; y++)
        {
            int d = Mathf.Abs(x - 8) + Mathf.Abs(y - 21);
            if (d <= 8)
                p[x, y] = d == 8 ? Ink : RetroPalette.Yellow;
        }

        Box(p, 6, 18, 10, 21, Ink);                                                // monkey silhouette
        Box(p, 7, 22, 9, 24, Ink);
        Dot(p, 5, 18, Ink);
        Dot(p, 11, 19, Ink);
        Dot(p, 11, 20, Ink);
        return p;
    }

    private static Color[,] DrawNoticeBoard()
    {
        var p = new Color[30, 30];
        Box(p, 3, 0, 4, 12, Wood);
        Box(p, 25, 0, 26, 12, Wood);
        Box(p, 0, 12, 29, 29, Wood);
        Box(p, 2, 14, 27, 27, RetroPalette.Hex(0xC9A06A));                         // cork
        Box(p, 4, 18, 12, 25, RetroPalette.Cream);                                 // posters
        Box(p, 15, 20, 25, 26, RetroPalette.Hex(0xFFD23F));
        Box(p, 14, 15, 21, 19, RetroPalette.Hex(0x9CCFEA));
        Dot(p, 8, 25, RetroPalette.Red);
        Dot(p, 20, 26, RetroPalette.Red);
        Outline(p);
        return p;
    }

    // ---------- Installer ----------

    private static void ApplyMakeover(Scene scene, MakeoverArt art)
    {
        T Find<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == RootName)
                Object.DestroyImmediate(root);

        var manager = Find<GameManager>();
        var road = Find<PrototypeRoad>();
        var player = Find<TestPlayerMovement>();
        if (manager == null || road == null || player == null)
        {
            Debug.LogError("Level 1 makeover: GameManager, PrototypeRoad or player not found.");
            return;
        }

        WidenRoad(scene, road, new Vector2(34f, 67f));                             // the river is at 34-67
        ApplySettings(manager);

        var rootObject = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        Transform rootTransform = rootObject.transform;

        var director = rootObject.AddComponent<RetroLevelDirector>();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RetroUIKit.FontsFolder + "PressStart2P SDF.asset");
        SetField(director, "manager", p => p.objectReferenceValue = manager);
        SetField(director, "player", p => p.objectReferenceValue = player);
        SetField(director, "font", p => p.objectReferenceValue = font);
        SetField(director, "lanes", p => p.vector2Value = RetroLanes);
        SetField(director, "finishX", p => p.floatValue = road.Finish);
        SetArray(director, "riderFrames", art.Rider);
        SetField(director, "warning", p => p.objectReferenceValue = art.Warning);
        SetField(director, "durian", p => p.objectReferenceValue = art.Durian);
        SetField(director, "shadow", p => p.objectReferenceValue = art.Shadow);

        UpgradeHazards(scene, art, rootTransform);
        AddSnacks(scene, rootTransform);
        BuildCampusLife(rootTransform, art, font);
        EditorUtility.SetDirty(rootObject);
    }

    // Three lanes instead of two. Hedges inside `river` (world x) are hidden.
    private static void WidenRoad(Scene scene, PrototypeRoad road, Vector2 river)
    {
        // Wider road: the player can use all three lanes.
        SetField(road, "lanes", p => p.vector2Value = RetroLanes);

        // Checkpoints must catch the player in every lane.
        foreach (DestinationCheckpoint checkpoint in scene.GetRootGameObjects()
                     .SelectMany(r => r.GetComponentsInChildren<DestinationCheckpoint>(true)))
            foreach (BoxCollider2D lane in checkpoint.GetComponents<BoxCollider2D>())
            {
                lane.size = new Vector2(lane.size.x, 4.6f);
                lane.offset = new Vector2(lane.offset.x, -0.75f);
                Record(lane);
            }

        // Front planting moves down to the bottom of the screen so it never hides the lowest lane.
        foreach (SpriteRenderer plant in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true)))
            if (plant.sprite != null && plant.sprite.name == "Shrub" && plant.sortingOrder >= 100)
            {
                // No hedges floating over the river under the bridge.
                plant.enabled = !(plant.transform.position.x > river.x && plant.transform.position.x < river.y);
                Vector3 position = plant.transform.position;
                plant.transform.position = new Vector3(position.x, -5.45f, position.z);
                Record(plant.transform);
            }
    }

    private static void ApplySettings(GameManager manager)
    {
        var serialized = new SerializedObject(manager);
        SerializedProperty property = serialized.FindProperty("settings");
        var current = property.objectReferenceValue as LevelSettings;
        if (current == null)
            return;

        LevelSettings retro = current;
        if (AssetDatabase.GetAssetPath(current) != SettingsPath)
        {
            if (!AssetDatabase.IsValidFolder("Assets/UI/Gameplay"))
                AssetDatabase.CreateFolder("Assets/UI", "Gameplay");
            retro = AssetDatabase.LoadAssetAtPath<LevelSettings>(SettingsPath);
            if (retro == null)
            {
                retro = Object.Instantiate(current);
                AssetDatabase.CreateAsset(retro, SettingsPath);
            }
            else
            {
                EditorUtility.CopySerialized(current, retro);
            }
        }

        // Tighter clock and more tiring running: you need to rest, breathe or grab snacks.
        retro.duration = 115f;
        retro.movementDrain = 2.6f;
        EditorUtility.SetDirty(retro);
        AssetDatabase.SaveAssets();

        property.objectReferenceValue = retro;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Record(manager);
    }

    private static void UpgradeHazards(Scene scene, MakeoverArt art, Transform root)
    {
        var templates = new Dictionary<RetroHazard.Kind, GameObject>();
        var hazards = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PrototypeRoadHazard>(true)).ToList();
        foreach (PrototypeRoadHazard old in hazards)
        {
            GameObject animal = old.gameObject;
            if (!TryKind(animal.GetComponent<SpriteRenderer>().sprite, art, out RetroHazard.Kind kind))
                continue;
            Object.DestroyImmediate(old);
            ConfigureHazard(animal, kind, art);
            if (!templates.ContainsKey(kind))
                templates[kind] = animal;
        }

        // Re-runs: the animals were already upgraded, find them by their RetroHazard.
        foreach (RetroHazard hazard in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RetroHazard>(true)))
        {
            if (hazard.transform.IsChildOf(root))
                continue;
            if (TryKind(hazard.GetComponent<SpriteRenderer>().sprite, art, out RetroHazard.Kind kind))
            {
                ConfigureHazard(hazard.gameObject, kind, art);
                if (!templates.ContainsKey(kind))
                    templates[kind] = hazard.gameObject;
            }
        }

        var extras = new (RetroHazard.Kind kind, float x, float y)[]
        {
            (RetroHazard.Kind.Monkey, 47f, -0.4f),
            (RetroHazard.Kind.Monkey, 69f, -2.2f), (RetroHazard.Kind.Monkey, 97f, -1.0f),
            (RetroHazard.Kind.Monkey, 140f, -0.6f),
            (RetroHazard.Kind.Snake, 58f, -2.8f),
            (RetroHazard.Kind.Snake, 80f, -2.8f), (RetroHazard.Kind.Snake, 104f, 0.2f),
            (RetroHazard.Kind.Snake, 133f, -2.8f), (RetroHazard.Kind.Snake, 150f, 0.2f),
            (RetroHazard.Kind.Lizard, 90f, -0.5f),
            (RetroHazard.Kind.Lizard, 128f, -1.5f), (RetroHazard.Kind.Lizard, 161f, -2.5f),
        };

        var parent = new GameObject("Extra Animals").transform;
        parent.SetParent(root, false);
        int index = 0;
        foreach ((RetroHazard.Kind kind, float x, float y) in extras)
        {
            if (!templates.TryGetValue(kind, out GameObject template))
                continue;
            GameObject copy = Object.Instantiate(template, parent);
            copy.name = $"{kind} {++index}";
            copy.transform.position = new Vector3(x, y, 0f);
            copy.SetActive(true);
        }
    }

    private static bool TryKind(Sprite sprite, MakeoverArt art, out RetroHazard.Kind kind)
    {
        kind = RetroHazard.Kind.Monkey;
        if (sprite == null) return false;
        if (art.Monkey.Contains(sprite) || sprite.name == "Monkey") { kind = RetroHazard.Kind.Monkey; return true; }
        if (art.Snake.Contains(sprite) || sprite.name == "Snake") { kind = RetroHazard.Kind.Snake; return true; }
        if (art.Lizard.Contains(sprite) || sprite.name == "Lizard") { kind = RetroHazard.Kind.Lizard; return true; }
        return false;
    }

    private static void ConfigureHazard(GameObject animal, RetroHazard.Kind kind, MakeoverArt art)
    {
        RetroHazard hazard = animal.GetComponent<RetroHazard>() ?? animal.AddComponent<RetroHazard>();
        Sprite[] frames = kind == RetroHazard.Kind.Monkey ? art.Monkey : kind == RetroHazard.Kind.Snake ? art.Snake : art.Lizard;
        float cost = kind == RetroHazard.Kind.Monkey ? 12f : kind == RetroHazard.Kind.Snake ? 9f : 10f;
        var serialized = new SerializedObject(hazard);
        serialized.FindProperty("kind").enumValueIndex = (int)kind;
        serialized.FindProperty("energyCost").floatValue = cost;
        SerializedProperty list = serialized.FindProperty("frames");
        list.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var renderer = animal.GetComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        if (renderer.drawMode != SpriteDrawMode.Simple)
            renderer.size = new Vector2(renderer.size.x, renderer.size.x * frames[0].bounds.size.y / frames[0].bounds.size.x);
        var box = animal.GetComponent<BoxCollider2D>();
        if (box != null)
            box.size = new Vector2(1.1f, 0.5f);
        Record(renderer);
        Record(hazard);
    }

    // Two extra energy snacks in the lower lanes, so using the whole road pays off.
    private static void AddSnacks(Scene scene, Transform root)
    {
        LevelCollectible template = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<LevelCollectible>(true))
            .FirstOrDefault(c => !c.transform.IsChildOf(root) && c.gameObject.activeInHierarchy &&
                                 c.GetComponent<SpriteRenderer>() != null && c.GetComponent<SpriteRenderer>().enabled &&
                                 c.name.Contains("Snack"));
        if (template == null)
            return;

        var parent = new GameObject("Extra Snacks").transform;
        parent.SetParent(root, false);
        var spots = new[] { (75.5f, -2.4f, "retro-snack-1"), (136f, -2.6f, "retro-snack-2") };
        foreach ((float x, float y, string id) in spots)
        {
            GameObject copy = Object.Instantiate(template.gameObject, parent);
            copy.name = "Energy Snack " + id;
            copy.transform.position = new Vector3(x, y, 0f);
            SetField(copy.GetComponent<LevelCollectible>(), "collectibleId", p => p.stringValue = id);
        }
    }

    // ---------- Campus life & easter eggs ----------

    private static void BuildCampusLife(Transform root, MakeoverArt art, TMP_FontAsset font)
    {
        Transform decor = new GameObject("Campus Life").transform;
        decor.SetParent(root, false);
        const float back = 0.9f;                                                   // where buildings stand

        // XMUM main gate with flags, after the dorm.
        Prop(decor, "XMUM Main Gate", art.Gate, 24f, back, OrderBehindTrees);
        TextMeshPro gateName = Label(decor, "Gate Name", "XIAMEN UNIVERSITY\nMALAYSIA", new Vector2(24f, back + 1.0f), 1.15f,
            RetroPalette.Hex(0xE8C86A), OrderBehindTrees + 1, 3.4f, font);
        gateName.transform.localScale = new Vector3(0.88f, 0.88f, 1f);
        foreach (float fx in new[] { 18.2f, 29.8f })
            Mover(Prop(decor, "Flag", art.Flag[0], fx, back, OrderBehindTrees - 1), art.Flag, 0.18f, 0f, default, false, 0f, false);
        Prop(decor, "Monkey Warning Sign", art.MonkeySign, 34.6f, back, OrderFootpath + 2);

        // Bridge banner for today's exam.
        Prop(decor, "Exam Banner", art.BridgeBanner, 57.5f, 0.72f, OrderBridgeDecor);
        Label(decor, "Exam Banner Text", "SWE305 EXAM TODAY 8:00!", new Vector2(57.5f, 1.3f), 1.6f,
            RetroPalette.Cream, OrderBridgeDecor + 1, 7.8f, font);

        // Ducks under the bridge.
        for (int i = 0; i < 2; i++)
            Mover(Prop(decor, "Duck " + (i + 1), art.Duck[0], 42f + i * 9f, -5.25f, OrderBridgeDecor),
                art.Duck, 0.4f, 0.5f + i * 0.2f, new Vector2(39f, 61f), false, 0f, true);

        // Bus stop with the campus clock and rental e-scooters.
        Prop(decor, "Bus Stop", art.BusStop, 70.5f, back, OrderBehindTrees + 2);
        Label(decor, "Bus Stop Name", "UNIVERSITI XIAMEN", new Vector2(70.5f, back + 3.1f), 1.1f,
            RetroPalette.Cream, OrderBehindTrees + 3, 3.4f, font);
        TextMeshPro clock = Label(decor, "Campus Clock", "07:57", new Vector2(71.78f, back + 1.55f), 1.6f,
            RetroPalette.Yellow, OrderBehindTrees + 3, 1.1f, font);
        clock.transform.localScale = new Vector3(0.85f, 0.85f, 1f);   // fits the bus stop screen
        clock.gameObject.AddComponent<RetroCampusClock>();
        for (int i = 0; i < 3; i++)
            Prop(decor, "Parked E-Scooter " + (i + 1), art.EScooter, 74.6f + i * 0.9f, back - 0.05f, OrderFootpath);

        // Food cart between the library and A2.
        Prop(decor, "Food Cart", art.FoodCart, 105f, back, OrderBehindTrees + 2);
        Label(decor, "Food Cart Sign", "NASI LEMAK\nTEH TARIK", new Vector2(105f, back + 1.2f), 0.9f,
            RetroPalette.Ink, OrderBehindTrees + 3, 3.6f, font);
        Mover(Prop(decor, "Cart Steam", art.Steam[0], 107.9f, back + 2.45f, OrderBehindTrees + 3), art.Steam, 0.22f, 0f, default, false, 0f, false);
        Prop(decor, "Bench", art.Bench, 98.6f, back, OrderBehindTrees + 2);
        Prop(decor, "Sleeping Cat", art.Cat, 98.6f, back + 0.75f, OrderBehindTrees + 3);
        Mover(Prop(decor, "Queue Student", art.Walkers[2][1], 102.3f, back - 0.1f, OrderFootpath), new[] { art.Walkers[2][1] },
            1f, 0f, default, false, 0.06f, false);
        Prop(decor, "Notice Board", art.Bulletin, 95.5f, back, OrderBehindTrees + 2);
        Label(decor, "Notice", "LOST:\nMY\nSLEEP", new Vector2(94.96f, back + 1.8f), 0.42f, RetroPalette.Ink,
            OrderBehindTrees + 3, 0.8f, font);

        // Library sign on A3 (the real A3 is the library).
        Label(decor, "Library Sign", "LIBRARY", new Vector2(86.2f, 5.7f), 1.1f, RetroPalette.Cream, -17, 4f, font);

        // Founder's statue and the university motto near A1.
        Prop(decor, "Founder Statue", art.Statue, 142.5f, back, OrderBehindTrees + 2);
        Label(decor, "Statue Plaque", "TAN KAH KEE", new Vector2(142.5f, back + 0.7f), 0.55f, RetroPalette.Hex(0xE8C86A),
            OrderBehindTrees + 3, 1.6f, font);
        Prop(decor, "Motto Banner", art.Banner, 153f, back, OrderBehindTrees + 2);
        Label(decor, "Motto", "PURSUE EXCELLENCE\nSTRIVE FOR PERFECTION", new Vector2(153f, back + 1.75f), 0.72f,
            RetroPalette.Cream, OrderBehindTrees + 3, 6.6f, font);

        // Monkeys watching from the rooftops.
        (float x, float y)[] roofs = { (20.4f, 4.55f), (91.3f, 6.36f), (120.8f, 7.5f), (161.5f, 5.2f) };
        foreach ((float x, float y) in roofs)
            Mover(Prop(decor, "Rooftop Monkey", art.MonkeySit, x, y, -12), new[] { art.MonkeySit }, 1f, 0f, default, false, 0.05f, false);

        // Students also running late on the back footpath.
        (float from, float to, float speed)[] walks = { (12f, 36f, 1.3f), (64f, 99f, -1.6f), (108f, 140f, 1.1f), (138f, 165f, -1.4f) };
        for (int i = 0; i < walks.Length; i++)
        {
            (float from, float to, float speed) = walks[i];
            Mover(Prop(decor, "Student " + (i + 1), art.Walkers[i][0], Mathf.Lerp(from, to, 0.4f), 0.66f, OrderFootpath),
                art.Walkers[i], 0.16f, speed, new Vector2(from, to), false, 0f, false);
        }

        // A monitor lizard sunbathing on the front lawn, and birds crossing the sky.
        Mover(Prop(decor, "Sunbathing Lizard", art.Lizard[0], 33f, -5.05f, 150), art.Lizard, 0.9f, 0f, default, false, 0f, false);
        Mover(Prop(decor, "Sunbathing Lizard 2", art.Lizard[0], 122f, -5.05f, 150), art.Lizard, 1.1f, 0f, default, false, 0f, false);
        for (int i = 0; i < 4; i++)
            Mover(Prop(decor, "Bird " + (i + 1), art.Bird[0], 20f + i * 40f, 7.2f + (i % 2) * 1.3f, -25),
                art.Bird, 0.15f, -(2.2f + i * 0.4f), new Vector2(0f, 178f), true, 0f, false);
    }

    private static SpriteRenderer Prop(Transform parent, string name, Sprite sprite, float x, float y, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static void Mover(SpriteRenderer renderer, Sprite[] frames, float frameTime, float speed, Vector2 range,
        bool wrap, float bob, bool facesLeft) =>
        renderer.gameObject.AddComponent<RetroWorldMover>().Configure(frames, frameTime, speed, range, wrap, bob, facesLeft);

    private static TextMeshPro Label(Transform parent, string name, string text, Vector2 position, float size,
        Color color, int order, float width, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var label = go.AddComponent<TextMeshPro>();
        if (font != null)
            label.font = font;
        label.text = text;
        size *= 4f;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = 0.3f;
        label.enableWordWrapping = false;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.rectTransform.sizeDelta = new Vector2(width, text.Contains("\n") ? 1.1f * (text.Split('\n').Length) * size / 10f : size / 8f);
        label.GetComponent<MeshRenderer>().sortingOrder = order;
        return label;
    }

    private static void SetField(Object target, string field, System.Action<SerializedProperty> set)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field) ??
            throw new System.ArgumentException($"{target.GetType().Name} has no field '{field}'");
        set(property);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Record(target);
    }

    private static void SetArray(Object target, string field, Object[] values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Record(target);
    }
}
