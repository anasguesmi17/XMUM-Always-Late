using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Level 2 in the same pixel art as Level 1, on a rainy morning: the same three-lane campus road and
// buildings under a storm sky, pixel rain with splashes, street lamps, the campus bus, students with
// umbrellas and a few jokes. Tools > XMUM UI > 6b. Safe to run again.
// Only the looks and the road width change: timer, energy, rain, shelters and animal rules stay as they were.
public sealed partial class RetroPixelArt
{
    private const string Level2Scene = "Assets/Scenes/Level2.unity";

    private sealed class Level2Art
    {
        public MakeoverArt Common;
        public LevelArt Level;
        public Sprite[] Puddle, Splash, Frog;
        public Sprite[][] Umbrellas;
        public Sprite RainFar, RainNear, White, Lamp, Glow, Bus, Stall, WetSign, LeafMonkey;
    }

    [MenuItem("Tools/XMUM UI/6b. Apply Retro Level 2 Makeover", priority = 17)]
    public static void ApplyRetroArtToLevel2()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before applying the retro level art.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Level2Art art = LoadLevel2Art();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        Scene scene = EditorSceneManager.OpenScene(Level2Scene, OpenSceneMode.Single);
        int swapped = ApplyLevelArt(scene, art.Level);
        BuildLevel2(scene, art);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (setup.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        Debug.Log($"Retro makeover applied to Level 2 ({swapped} sprites swapped). Press Play to see it.");
    }

    // ---------- Art ----------

    private static Level2Art LoadLevel2Art()
    {
        LevelArt sunny = LoadLevelArt();
        var art = new Level2Art { Common = LoadMakeoverArt(sunny), Level = new LevelArt { Palm = sunny.Palm } };
        foreach (KeyValuePair<string, Sprite> pair in sunny.Sprites)
            art.Level.Sprites[pair.Key] = pair.Value;

        // Same shapes as Level 1 with rainy-day versions of the sky, hills and road.
        Color storm = RetroPalette.Hex(0x5A6E8C);
        art.Level.Sprites["Sky"] = SaveLevelSprite("Storm Sky", DrawStormSky(432, 276));
        art.Level.Sprites["Hills"] = SaveLevelSprite("Storm Hills", Blend(DrawLevelHills(384, 113), storm, 0.42f));
        art.Level.Sprites["Road"] = SaveLevelSprite("Wet Road", DrawWetRoad(138, RoadRows));
        art.Level.Sprites["Shelter"] = SaveLevelSprite("Shelter", DrawWalkwayShelter(60, 33));

        art.Puddle = Enumerable.Range(0, 3).Select(i => SaveLevelSprite("Puddle " + (i + 1), DrawPuddle(34, 9, i))).ToArray();
        art.Splash = Enumerable.Range(0, 3).Select(i => SaveLevelSprite("Splash " + (i + 1), DrawSplash(i))).ToArray();
        art.Frog = new[] { SaveLevelSprite("Frog 1", Grid(FrogRows[0], 12, 8, 0)), SaveLevelSprite("Frog 2", Grid(FrogRows[1], 12, 8, 0)) };
        art.RainFar = SaveLevelSprite("Rain Far", DrawRainSheet(96, 46, 5, RetroPalette.Hex(0xA9C4DC, 0.45f), 11));
        art.RainNear = SaveLevelSprite("Rain Near", DrawRainSheet(96, 30, 9, RetroPalette.Hex(0xDCEBF7, 0.7f), 29));
        var white = new Color[4, 4];
        Fill(white, Color.white);
        art.White = SaveLevelSprite("White", white);
        art.Lamp = SaveLevelSprite("Street Lamp", DrawStreetLamp());
        art.Glow = SaveLevelSprite("Lamp Glow", DrawGlow(34));
        art.Bus = SaveLevelSprite("Campus Bus", DrawCampusBus(92, 36));
        art.Stall = SaveLevelSprite("Umbrella Stall", DrawUmbrellaStall());
        art.WetSign = SaveLevelSprite("Wet Floor Sign", DrawWetFloorSign());
        art.LeafMonkey = SaveLevelSprite("Monkey Leaf Umbrella", DrawLeafMonkey());

        (int shirt, int bag, int hair, int canopy)[] looks =
        {
            (0xE63946, 0x3A3A5C, 0x3B2416, 0xFFD23F), (0x5BC970, 0x2E6B7E, 0x1B1B2F, 0xE63946),
            (0xFFD23F, 0xFF7A3D, 0x6E4520, 0x3FA7D6), (0x9B7FD1, 0x1B1B2F, 0x1B1B2F, 0x5BC970),
        };
        art.Umbrellas = new Sprite[looks.Length][];
        for (int i = 0; i < looks.Length; i++)
        {
            var colors = new Dictionary<char, Color>
            {
                { 'W', RetroPalette.Hex(looks[i].shirt) }, { 'B', RetroPalette.Hex(looks[i].bag) },
                { 'b', RetroPalette.Hex(looks[i].bag) }, { 'H', RetroPalette.Hex(looks[i].hair) },
            };
            Color canopy = RetroPalette.Hex(looks[i].canopy);
            art.Umbrellas[i] = new[]
            {
                SaveLevelSprite($"Umbrella Student {i + 1} Walk 1",
                    WithUmbrella(Recolor(Grid(Join(StudentHead, StudentArmForward, StudentStride), 19, 23, 1), colors), canopy, 0)),
                SaveLevelSprite($"Umbrella Student {i + 1} Walk 2",
                    WithUmbrella(Recolor(Grid(Join(StudentHead, StudentArmForward, StudentPass), 19, 23, 1), colors), canopy, 1)),
            };
        }

        AssetDatabase.SaveAssets();
        return art;
    }

    private static readonly string[][] FrogRows =
    {
        new[] { "...KK..KK...", "..KLOKKOLK..", "..KLKKKKLK..", ".KLLLLLLLLK.", "KLLLLLLLLLLK", "KLKLLLLLLKLK", ".K.KKKKKK.K." },
        new[] { "...KK..KK...", "..KLOKKOLK..", "..KLKKKKLK..", ".KLLLLLLLLK.", ".KLOOOOOOLK.", "KLLKOOOOKLLK", ".KK.KKKK.KK." },
    };

    private static Color[,] Blend(Color[,] pixels, Color toward, float amount)
    {
        for (int x = 0; x < pixels.GetLength(0); x++)
        for (int y = 0; y < pixels.GetLength(1); y++)
        {
            float a = pixels[x, y].a;
            if (a <= 0f)
                continue;
            Color c = Color.Lerp(pixels[x, y], toward, amount);
            c.a = a;
            pixels[x, y] = c;
        }

        return pixels;
    }

    private static Color[,] DrawStormSky(int w, int h)
    {
        Color[] bands =
        {
            RetroPalette.Hex(0xC9D2D6), RetroPalette.Hex(0xA9BAC8), RetroPalette.Hex(0x8FA5B9),
            RetroPalette.Hex(0x748CA6), RetroPalette.Hex(0x5C7391), RetroPalette.Hex(0x4A5E7C),
        };
        var p = new Color[w, h];
        float bandHeight = h / (float)bands.Length;
        for (int y = 0; y < h; y++)
        {
            int band = Mathf.Min(bands.Length - 1, Mathf.FloorToInt(y / bandHeight));
            int into = y - Mathf.FloorToInt(band * bandHeight);
            for (int x = 0; x < w; x++)
            {
                bool dither = band > 0 && into < 3 && (x + y) % 2 == 0 && (into < 2 || x % 4 == 0);
                p[x, y] = bands[dither ? band - 1 : band];
            }
        }

        // Heavy rain clouds: light tops, dark flat bottoms. Wrapped, so the sky tiles join without seams.
        Color body = RetroPalette.Hex(0x8C9BB0), top = RetroPalette.Hex(0xB4C0CE), under = RetroPalette.Hex(0x66768E);
        (int x, int y, int size)[] clouds =
        {
            (40, 196, 17), (118, 224, 13), (196, 188, 20), (278, 216, 15), (352, 194, 18), (410, 228, 12),
            (80, 158, 9), (312, 156, 10),
        };
        foreach ((int cx, int cy, int size) in clouds)
        foreach ((int dx, int r) in new[]
                 {
                     (-size * 3 / 2, size / 2), (size * 3 / 2, size / 2), (-size * 3 / 4, size * 3 / 4),
                     (size * 3 / 4, size * 3 / 4), (0, size),
                 })
            for (int x = -r; x <= r; x++)
            for (int y = 0; y <= r; y++)
            {
                if (x * x + y * y > r * r)
                    continue;
                bool lit = x * x + y * y > (r - 2) * (r - 2) && y > r / 2;
                SetWrapped(p, cx + dx + x, cy + y, y < 3 ? under : lit ? top : body);
            }

        return p;
    }

    private static Color[,] DrawWetRoad(int w, int h)
    {
        Color[,] p = DrawLevelRoad(w, h);
        Color wet = RetroPalette.Hex(0x3E4C6C), shine = RetroPalette.Hex(0x7E97B4), shineDark = RetroPalette.Hex(0x56698A);
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            bool asphalt = p[x, y] == Asphalt || p[x, y] == AsphaltDark;
            p[x, y] = Color.Lerp(p[x, y], wet, asphalt ? 0.45f : 0.16f);
        }

        // Short horizontal glints where the sky reflects in the wet asphalt.
        for (int i = 0; i < 26; i++)
        {
            int gx = Noise(i, 3) % w, gy = 17 + Noise(i, 8) % 38, length = 4 + Noise(i, 5) % 9;
            if (gy == 29 || gy == 30 || gy == 42 || gy == 43)
                continue;
            for (int x = 0; x < length; x++)
                SetWrapped(p, gx + x, gy, x == 0 || x == length - 1 || i % 3 > 0 ? shineDark : shine);
        }

        return p;
    }

    // Covered walkway: white columns, red tiled roof like the campus buildings, a bench.
    private static Color[,] DrawWalkwayShelter(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 2, 0, w - 3, 2, Stone);
        Box(p, 2, 2, w - 3, 2, RetroPalette.Hex(0xB4B4C6));
        Box(p, 7, 3, w - 8, 20, RetroPalette.Hex(0x9CCFEA, 0.35f));
        Box(p, 12, 8, w - 13, 9, Wood);
        Box(p, 15, 3, 16, 7, Ink);
        Box(p, w - 17, 3, w - 16, 7, Ink);
        foreach (int x in new[] { 5, w / 2 - 2, w - 9 })
        {
            Box(p, x, 3, x + 3, 20, White);
            Box(p, x + 3, 3, x + 3, 20, WhiteShade);
        }

        Box(p, 3, 21, w - 4, 22, White);
        RoofRows(p, 23, 8, i => 1 + i, i => w - 2 - i);
        Box(p, 9, 31, w - 10, 31, RoofDark);
        Outline(p);
        return p;
    }

    private static Color[,] DrawPuddle(int w, int h, int frame)
    {
        var p = new Color[w, h];
        Color water = RetroPalette.Hex(0x6F8FB0), edge = RetroPalette.Hex(0x4A6284), light = RetroPalette.Hex(0xC3D8E8);
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            float dx = (x - (w - 1) / 2f) / (w / 2f), dy = (y - (h - 1) / 2f) / (h / 2f);
            float d = dx * dx + dy * dy + 0.12f * Mathf.Sin(x * 0.9f);
            if (d <= 1f)
                p[x, y] = d > 0.72f ? edge : water;
        }

        void Ripple(int cx, int cy, int r)
        {
            for (int x = -r; x <= r; x++)
            {
                int dy = Mathf.RoundToInt(Mathf.Sqrt(r * r - x * x) * 0.4f);
                foreach (int y in new[] { cy + dy, cy - dy })
                    if (cx + x >= 0 && cx + x < w && y >= 0 && y < h && p[cx + x, y].a > 0f)
                        p[cx + x, y] = light;
            }
        }

        Ripple(10, 4, 1 + frame * 2);
        Ripple(23, 5, 1 + (frame + 1) % 3 * 2);
        return p;
    }

    private static Color[,] DrawSplash(int frame)
    {
        var p = new Color[7, 4];
        Color c = RetroPalette.Hex(0xDCEBF7, 0.9f - frame * 0.2f);
        if (frame == 0)
        {
            Box(p, 3, 0, 3, 2, c);
        }
        else
        {
            int spread = frame + 1;
            Dot(p, 3 - spread, frame == 1 ? 2 : 1, c);
            Dot(p, 3 + spread, frame == 1 ? 2 : 1, c);
            Box(p, 3 - frame, 0, 3 + frame, 0, c);
        }

        return p;
    }

    // Seamless square of slanted streaks (3 pixels sideways for every 10 down).
    private static Color[,] DrawRainSheet(int size, int drops, int length, Color color, int seed)
    {
        var p = new Color[size, size];
        var random = new System.Random(seed);
        for (int i = 0; i < drops; i++)
        {
            int x = random.Next(size), y = random.Next(size);
            for (int s = 0; s < length; s++)
                p[(x + s * 3 / 10) % size, (y + s) % size] = color;
        }

        return p;
    }

    private static Color[,] DrawStreetLamp()
    {
        var p = new Color[16, 54];
        Color post = RetroPalette.Hex(0x2C575B);
        Box(p, 4, 0, 8, 2, StoneDark);
        Box(p, 5, 3, 7, 5, StoneDark);
        Box(p, 6, 6, 6, 48, post);
        Box(p, 6, 49, 14, 49, post);
        Box(p, 10, 45, 14, 48, RetroPalette.Yellow);
        Outline(p);
        return p;
    }

    private static Color[,] DrawGlow(int size)
    {
        var p = new Color[size, size];
        float c = (size - 1) / 2f;
        for (int x = 0; x < size; x++)
        for (int y = 0; y < size; y++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
            float a = d < 0.35f ? 0.32f : d < 0.65f ? 0.18f : d < 1f ? 0.08f : 0f;        // hard retro rings
            if (a > 0f)
                p[x, y] = RetroPalette.Hex(0xFFE28A, a);
        }

        return p;
    }

    private static Color[,] DrawCampusBus(int w, int h)
    {
        var p = new Color[w, h];
        Color body = RetroPalette.Hex(0xF4F1E6), stripe = RetroPalette.Hex(0x1F3A8F), shade = RetroPalette.Hex(0xCFCBBE);
        Box(p, 2, 6, w - 3, h - 4, body);
        Box(p, 2, 6, w - 3, 8, shade);
        Box(p, 4, h - 3, w - 7, h - 2, shade);
        Box(p, 2, 10, w - 3, 10, RetroPalette.Yellow);
        Box(p, 2, 11, w - 3, 16, stripe);
        for (int x = 5; x + 9 < w - 14; x += 11)                                          // windows with passengers
        {
            Box(p, x, 18, x + 8, 29, Ink);
            Box(p, x + 1, 19, x + 7, 28, Glass);
            Box(p, x + 1, 27, x + 3, 28, GlassLight);
            if (Noise(x, 2) % 3 > 0)
            {
                Box(p, x + 3, 19, x + 5, 22, RetroPalette.Hex(0xF2B48A));
                Box(p, x + 3, 23, x + 5, 24, RetroPalette.Hex(0x3B2416));
            }
        }

        Box(p, w - 14, 9, w - 4, 29, Ink);                                                // door and windscreen
        Box(p, w - 13, 10, w - 10, 28, GlassLight);
        Box(p, w - 8, 14, w - 4, 28, Glass);
        Box(p, w - 5, 8, w - 3, 10, RetroPalette.Yellow);
        foreach (int cx in new[] { 18, w - 24 })
            for (int x = -6; x <= 6; x++)
            for (int y = -6; y <= 6; y++)
                if (x * x + y * y <= 36)
                    Dot(p, cx + x, 6 + y, x * x + y * y <= 6 ? Stone : Ink);
        Outline(p);
        return p;
    }

    private static Color[,] DrawUmbrellaStall()
    {
        var p = new Color[52, 44];
        Box(p, 5, 0, 46, 14, Wood);
        Box(p, 5, 14, 46, 15, RetroPalette.Hex(0x9B6236));
        Box(p, 8, 3, 43, 11, RetroPalette.Cream);                                         // price board
        Box(p, 6, 16, 7, 34, Ink);
        Box(p, 44, 16, 45, 34, Ink);
        int[] colors = { 0xE63946, 0xFFD23F, 0x3FA7D6, 0x5BC970 };
        for (int i = 0; i < 4; i++)                                                       // folded umbrellas on display
        {
            int x = 12 + i * 8;
            Box(p, x, 18, x + 2, 28, RetroPalette.Hex(colors[i]));
            Box(p, x + 1, 16, x + 1, 31, Ink);
        }

        for (int x = 1; x <= 50; x++)
        for (int y = 34; y <= 41; y++)
            if (y > 35 || x % 8 < 5)
                p[x, y] = x / 8 % 2 == 0 ? RetroPalette.Hex(0x3FA7D6) : White;
        Outline(p);
        return p;
    }

    private static Color[,] DrawWetFloorSign()
    {
        var p = new Color[13, 17];
        for (int y = 1; y < 15; y++)
            Box(p, 1 + y / 4, y, 11 - y / 4, y, RetroPalette.Yellow);
        Box(p, 6, 8, 6, 11, Ink);                                                         // "!"
        Dot(p, 6, 6, Ink);
        Box(p, 4, 3, 8, 3, Ink);
        Outline(p);
        return p;
    }

    private static void Canopy(Color[,] p, int cx, int cy, int radius, Color color)
    {
        Color dark = Color.Lerp(color, Ink, 0.3f);
        for (int x = -radius; x <= radius; x++)
        {
            int top = Mathf.RoundToInt(Mathf.Sqrt(radius * radius - x * x) * 0.62f);
            for (int y = 0; y <= top; y++)
                if (y > 0 || (x + radius) % 5 != 0)
                    Dot(p, cx + x, cy + y, Mathf.Abs(x) % 6 == 3 || y == 0 ? dark : color);
        }
    }

    private static Color[,] WithUmbrella(Color[,] student, Color canopy, int lift)
    {
        var p = new Color[25, 36];
        for (int x = 0; x < 19; x++)
        for (int y = 0; y < 23; y++)
            p[x + 2, y] = student[x, y];
        Box(p, 17, 11 + lift, 17, 26 + lift, Ink);                                        // pole in the front hand
        var top = new Color[25, 36];
        Canopy(top, 13, 25 + lift, 10, canopy);
        Outline(top);
        for (int x = 0; x < 25; x++)
        for (int y = 0; y < 36; y++)
            if (top[x, y].a > 0f)
                p[x, y] = top[x, y];
        return p;
    }

    private static Color[,] DrawLeafMonkey()
    {
        Color[,] monkey = Grid(MonkeySitRows, 14, 12, 0);
        var p = new Color[22, 22];
        for (int x = 0; x < 14; x++)
        for (int y = 0; y < 12; y++)
            p[x + 4, y] = monkey[x, y];
        Box(p, 4, 5, 4, 14, GrassDeep);
        for (int x = 1; x <= 20; x++)                                                     // a big banana leaf
        {
            int y = 15 + Mathf.RoundToInt(3f * Mathf.Sin(x / 21f * Mathf.PI));
            Box(p, x, y - 1, x, y + 1, x % 4 == 0 ? GrassDark : GrassLight);
            Dot(p, x, y, GrassDeep);
        }

        return p;
    }

    // ---------- Scene ----------

    private static void BuildLevel2(Scene scene, Level2Art art)
    {
        foreach (GameObject old in scene.GetRootGameObjects())
            if (old.name == RootName)
                Object.DestroyImmediate(old);

        List<T> All<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToList();

        var road = All<PrototypeRoad>().FirstOrDefault();
        var energy = All<PlayerEnergy>().FirstOrDefault();
        if (road == null || energy == null)
        {
            Debug.LogError("Level 2 makeover: PrototypeRoad or PlayerEnergy not found.");
            return;
        }

        WidenRoad(scene, road, Vector2.zero);

        // The animals keep their patrols, but three of them now guard the new front lane.
        var frontLane = new Dictionary<string, float> { { "B1 Monkey", -1.9f }, { "Wet Road Snake", -2.5f }, { "A5 Lizard", -2.3f } };
        foreach (PrototypeRoadHazard hazard in All<PrototypeRoadHazard>())
        {
            Transform animal = hazard.transform;
            if (frontLane.TryGetValue(animal.name, out float lane))
            {
                animal.position = new Vector3(animal.position.x, lane, animal.position.z);
                Record(animal);
            }

            if (!TryKind(hazard.GetComponent<SpriteRenderer>().sprite, art.Common, out RetroHazard.Kind kind))
                continue;
            var frames = hazard.GetComponent<RetroFrames>();
            if (frames == null)
                frames = hazard.gameObject.AddComponent<RetroFrames>();
            frames.Configure(kind == RetroHazard.Kind.Monkey ? art.Common.Monkey
                : kind == RetroHazard.Kind.Snake ? art.Common.Snake : art.Common.Lizard, 0.2f);
            Record(frames);
        }

        // The old thin rain lines become see-through. That object still switches the rain rules on.
        foreach (PrototypeRain rain in All<PrototypeRain>())
        {
            Color c = rain.color;
            rain.color = new Color(c.r, c.g, c.b, 0f);
            Record(rain);
        }

        var rootObject = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(rootObject, scene);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RetroUIKit.FontsFolder + "PressStart2P SDF.asset");
        BuildRain(rootObject.transform, art, energy);
        BuildRainyCampus(rootObject.transform, art, font);
        EditorUtility.SetDirty(rootObject);
    }

    private static void BuildRain(Transform root, Level2Art art, PlayerEnergy energy)
    {
        Transform holder = new GameObject("Retro Rain").transform;
        holder.SetParent(root, false);

        SpriteRenderer Sheet(string name, Sprite sprite, int order)
        {
            SpriteRenderer sheet = Prop(holder, name, sprite, 0f, 0f, order);
            sheet.drawMode = SpriteDrawMode.Tiled;
            sheet.size = new Vector2(56f, 40f);
            return sheet;
        }

        SpriteRenderer far = Sheet("Rain Far", art.RainFar, -13), near = Sheet("Rain Near", art.RainNear, 285);
        var splashes = new Object[26];
        for (int i = 0; i < splashes.Length; i++)
            splashes[i] = Prop(holder, "Splash " + (i + 1), art.Splash[0], 0f, 0f, 2);
        SpriteRenderer flash = Prop(holder, "Lightning Flash", art.White, 0f, 0f, -95);
        flash.transform.localScale = new Vector3(150f, 90f, 1f);
        flash.color = new Color(0.9f, 0.95f, 1f, 0f);

        var weather = holder.gameObject.AddComponent<RetroRain>();
        SetField(weather, "energy", p => p.objectReferenceValue = energy);
        SetArray(weather, "sheets", new Object[] { far, near });
        SetArray(weather, "splashes", splashes);
        SetArray(weather, "splashFrames", art.Splash);
        SetField(weather, "lightning", p => p.objectReferenceValue = flash);
    }

    private static void BuildRainyCampus(Transform root, Level2Art art, TMP_FontAsset font)
    {
        Transform decor = new GameObject("Campus Life").transform;
        decor.SetParent(root, false);
        const float back = 0.9f;
        MakeoverArt common = art.Common;

        // Street lamps, switched on because of the dark sky.
        foreach (float x in new[] { 18.5f, 55.5f, 73f, 104.5f, 122.3f, 151f, 178.5f, 198.5f })
        {
            Prop(decor, "Street Lamp", art.Lamp, x, back, OrderBehindTrees + 2);
            Prop(decor, "Lamp Glow", art.Glow, x + 0.35f, back + 2.45f, OrderBehindTrees + 3);
        }

        // The campus bus is here, but the next one is late too.
        Prop(decor, "Campus Bus", art.Bus, 24.6f, back - 0.1f, OrderBehindTrees + 2);
        Label(decor, "Bus Name", "XMUM SHUTTLE", new Vector2(24f, back + 1.04f), 0.6f, RetroPalette.Cream, OrderBehindTrees + 3, 4.2f, font);
        Prop(decor, "Bus Stop", common.BusStop, 36.8f, back, OrderBehindTrees + 2);
        Label(decor, "Bus Stop Name", "BUS 8:15 (LATE)", new Vector2(36.8f, back + 3.1f), 0.95f, RetroPalette.Cream, OrderBehindTrees + 3, 3.4f, font);
        for (int i = 0; i < 2; i++)
            Prop(decor, "Parked E-Scooter " + (i + 1), common.EScooter, 40.3f + i * 0.9f, back - 0.05f, OrderFootpath);

        // Dry company in the two shelters.
        Prop(decor, "Sleeping Cat", common.Cat, 51f, back + 0.72f, -12);
        Prop(decor, "Shelter Monkey Sitting", common.MonkeySit, 126.9f, back + 0.72f, -12);

        Prop(decor, "Notice Board", common.Bulletin, 60.5f, back, OrderBehindTrees + 2);
        Label(decor, "Notice", "LOST:\n1 BLUE\nUMBRELLA", new Vector2(60.2f, back + 1.8f), 0.5f, RetroPalette.Ink, OrderBehindTrees + 3, 0.85f, font);

        Prop(decor, "Umbrella Stall", art.Stall, 107.5f, back, OrderBehindTrees + 2);
        Label(decor, "Stall Sign", "PAYUNG RM10", new Vector2(107.5f, back + 0.6f), 0.7f, RetroPalette.Ink, OrderBehindTrees + 3, 2.7f, font);

        Prop(decor, "Finish Banner", common.Banner, 160f, back, OrderBehindTrees + 2);
        Label(decor, "Banner Text", "A5 THIS WAY!\nRUN, DON'T SLIP", new Vector2(160f, back + 1.75f), 0.6f, RetroPalette.Cream, OrderBehindTrees + 3, 6.6f, font);
        foreach (float x in new[] { 69.5f, 115.5f, 164.8f })
            Prop(decor, "Wet Floor Sign", art.WetSign, x, 0.62f, OrderFootpath + 1);
        Prop(decor, "Monkey Warning Sign", common.MonkeySign, 29.3f, back, OrderFootpath + 2);
        foreach (float x in new[] { 176.2f, 196.3f })
            Mover(Prop(decor, "Flag", common.Flag[0], x, back, OrderBehindTrees - 1), common.Flag, 0.12f, 0f, default, false, 0f, false);

        // Monkeys sheltering under banana leaves, on the bus stop and on the banner.
        Prop(decor, "Leaf Umbrella Monkey", art.LeafMonkey, 37.9f, back + 3.35f, -11);
        Prop(decor, "Leaf Umbrella Monkey 2", art.LeafMonkey, 162.3f, back + 2.4f, -11);

        // Puddles on the footpaths (scenery only), with frogs and ducks enjoying the weather.
        foreach ((float x, float y) in new[]
                 {
                     (14f, 0.75f), (45f, -3.95f), (63.5f, 0.75f), (80f, -3.95f), (101f, 0.75f),
                     (120f, -3.95f), (142.5f, 0.75f), (158f, -3.95f), (173f, 0.75f), (192f, -3.95f),
                 })
            Mover(Prop(decor, "Puddle", art.Puddle[0], x, y, OrderFootpath - 1), art.Puddle, 0.22f, 0f, default, false, 0f, false);
        foreach (float x in new[] { 33f, 87f, 133f, 170f })
            Mover(Prop(decor, "Frog", art.Frog[0], x, -4.95f, 156), art.Frog, 0.5f, 0.7f, new Vector2(x - 2f, x + 2f), false, 0.35f, false);
        for (int i = 0; i < 3; i++)
            Mover(Prop(decor, "Duck " + (i + 1), common.Duck[0], 72f + i * 1.3f, -4.95f, 156), common.Duck, 0.3f, 0.6f,
                new Vector2(70f + i * 1.3f, 84f + i * 1.3f), false, 0f, true);

        // Students hurrying along the back footpath under umbrellas.
        (float from, float to, float speed)[] walks = { (14f, 47f, 1.5f), (56f, 82f, -1.8f), (98f, 125f, 1.3f), (138f, 178f, -1.6f) };
        for (int i = 0; i < walks.Length; i++)
        {
            (float from, float to, float speed) = walks[i];
            Mover(Prop(decor, "Umbrella Student " + (i + 1), art.Umbrellas[i][0], Mathf.Lerp(from, to, 0.35f), 0.66f, OrderFootpath),
                art.Umbrellas[i], 0.16f, speed, new Vector2(from, to), false, 0f, false);
        }
    }
}
