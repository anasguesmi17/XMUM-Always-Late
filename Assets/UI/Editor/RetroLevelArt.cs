using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Object = UnityEngine.Object;

// Retro pixel-art versions of the level scenery and characters, drawn in code in the same style and
// palette as the menu and intro. The buildings follow the real XMUM campus: cream academic blocks
// with terracotta roofs and curved white gables, the big tower with its two-tier red roof, and the
// red-brick Lingyun dorms with white floor bands and a curved entrance canopy.
//
// Tools > XMUM UI > 6. Apply Retro Art To Level 1 swaps the art in the Level 1 scene only.
// Every object keeps its position and size in the world, so the level layout and the game logic
// do not change. Running it again is safe.
public sealed partial class RetroPixelArt
{
    public const string LevelFolder = RetroUIKit.SpritesFolder + "Level";
    public const float LevelPixelsPerUnit = 12f;           // 1 art pixel = 1/12 of a world unit
    private const string PrototypeScenery = "Assets/GameLogic/Prototype/Scenery/";
    private const string Level1Scene = "Assets/Scenes/Level1.unity";

    // Level palette (shares Ink with the UI).
    private static readonly Color Grass = RetroPalette.Hex(0x5BAA4A), GrassDark = RetroPalette.Hex(0x4A8F3E);
    private static readonly Color GrassDeep = RetroPalette.Hex(0x3B7A35), GrassLight = RetroPalette.Hex(0x7CC45E);
    private static readonly Color Asphalt = RetroPalette.Hex(0x4A4E69), AsphaltDark = RetroPalette.Hex(0x3F4360);
    private static readonly Color Paver = RetroPalette.Hex(0xC8553D), PaverDark = RetroPalette.Hex(0x9E412E);
    private static readonly Color Kerb = RetroPalette.Hex(0xE8E4D8), KerbShade = RetroPalette.Hex(0xB8B4A8);
    private static readonly Color Wall = RetroPalette.Hex(0xF2E6C8), WallShade = RetroPalette.Hex(0xD9C9A3);
    private static readonly Color White = RetroPalette.Hex(0xEDE7DA), WhiteShade = RetroPalette.Hex(0xC9C2B3);
    private static readonly Color Roof = RetroPalette.Hex(0xD2482F), RoofDark = RetroPalette.Hex(0xA33424);
    private static readonly Color RoofLight = RetroPalette.Hex(0xE86A45);
    private static readonly Color Glass = RetroPalette.Hex(0x3F6E9E), GlassLight = RetroPalette.Hex(0x8CB8E0);
    private static readonly Color Brick = RetroPalette.Hex(0xB5523B), BrickDark = RetroPalette.Hex(0x9A4532);
    private static readonly Color Stone = RetroPalette.Hex(0x9A9AAE), StoneDark = RetroPalette.Hex(0x7E7E94);
    private static readonly Color Lobby = RetroPalette.Hex(0x2B2B44), Wood = RetroPalette.Hex(0x7A4A2A);

    private sealed class LevelArt
    {
        public readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        public Sprite Palm;
    }

    // ---------- Installer ----------

    [MenuItem("Tools/XMUM UI/6. Apply Retro Level 1 Makeover", priority = 16)]
    public static void ApplyRetroArtToLevel1()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before applying the retro level art.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        LevelArt art = LoadLevelArt();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var scene = EditorSceneManager.OpenScene(Level1Scene, OpenSceneMode.Single);
        int swapped = ApplyLevelArt(scene, art);
        ApplyMakeover(scene, LoadMakeoverArt(art));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (setup.Length > 0)
            EditorSceneManager.RestoreSceneManagerSetup(setup);
        Debug.Log($"Retro makeover applied to Level 1 ({swapped} sprites swapped). Press Play to see it.");
    }

    private static int ApplyLevelArt(UnityEngine.SceneManagement.Scene scene, LevelArt art)
    {
        // Old (prototype) and new (retro) sprites both map to the same key, so a re-run re-applies cleanly.
        var keys = new Dictionary<Sprite, string>();
        foreach (KeyValuePair<string, Sprite> pair in art.Sprites)
        {
            var old = AssetDatabase.LoadAssetAtPath<Sprite>(PrototypeScenery + pair.Key + ".png");
            if (old != null)
                keys[old] = pair.Key;
            keys[pair.Value] = pair.Key;
        }

        keys[art.Palm] = "Tree";

        int swapped = 0, trees = 0;
        TMP_FontAsset pixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RetroUIKit.FontsFolder + "PressStart2P SDF.asset");
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.sprite == null || !keys.TryGetValue(renderer.sprite, out string key))
                    continue;

                Sprite next = key == "Tree" && trees++ % 2 == 1 ? art.Palm : art.Sprites[key];
                Vector2 oldSize = renderer.sprite.bounds.size, newSize = next.bounds.size;
                if (key == "Road")
                {
                    // The road is now taller (three lanes): native height, bottom moved down.
                    Transform t = renderer.transform;
                    float parentY = t.parent != null ? t.parent.lossyScale.y : 1f;
                    if (renderer.drawMode == SpriteDrawMode.Simple)
                        t.localScale = new Vector3(t.localScale.x * oldSize.x / newSize.x, 1f / parentY, t.localScale.z);
                    else
                        renderer.size = new Vector2(renderer.size.x, newSize.y / (t.lossyScale.y == 0f ? 1f : t.lossyScale.y));
                    t.position = new Vector3(t.position.x, RoadBottom, t.position.z);
                    Record(t);
                    Record(renderer);
                }
                else if (renderer.drawMode == SpriteDrawMode.Simple)
                {
                    // Keep the object exactly as big in the world as before.
                    Vector3 scale = renderer.transform.localScale;
                    renderer.transform.localScale = new Vector3(scale.x * oldSize.x / newSize.x,
                        scale.y * oldSize.y / newSize.y, scale.z);
                    Record(renderer.transform);
                }
                else
                {
                    // Sliced hazards: same width, height follows the new art's shape.
                    renderer.size = new Vector2(renderer.size.x, renderer.size.x * newSize.y / newSize.x);
                }

                renderer.sprite = next;
                Record(renderer);
                swapped++;
            }

            // Sprites that scripts swap in while playing (the player's walking frames).
            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour is TMP_Text)
                    continue;
                var serialized = new SerializedObject(behaviour);
                SerializedProperty property = serialized.GetIterator();
                bool changed = false;
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference ||
                        !(property.objectReferenceValue is Sprite sprite) ||
                        !keys.TryGetValue(sprite, out string key) || sprite == art.Sprites[key])
                        continue;
                    property.objectReferenceValue = art.Sprites[key];
                    changed = true;
                }

                if (changed)
                {
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    Record(behaviour);
                }
            }

            // Campus sign lettering in the same pixel font as the UI.
            foreach (TextMeshPro text in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (pixelFont == null)
                    break;
                if (!text.enableAutoSizing)
                {
                    text.fontSizeMax = text.fontSize;
                    text.fontSizeMin = 0.5f;
                    text.enableAutoSizing = true;
                }

                text.font = pixelFont;
                text.enableWordWrapping = false;
                Record(text);
            }
        }

        return swapped;
    }

    private static void Record(Object target)
    {
        EditorUtility.SetDirty(target);
        if (PrefabUtility.IsPartOfPrefabInstance(target))
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }

    // ---------- Art ----------

    private static LevelArt LoadLevelArt()
    {
        if (!AssetDatabase.IsValidFolder(LevelFolder))
            AssetDatabase.CreateFolder(RetroUIKit.SpritesFolder.TrimEnd('/'), "Level");

        var art = new LevelArt();
        void Add(string key, Color[,] pixels) => art.Sprites[key] = SaveLevelSprite(key, pixels);

        // World size x 12 = art size, so every art pixel is the same size on screen.
        Add("Sky", DrawLevelSky(432, 276));
        Add("Hills", DrawLevelHills(384, 113));
        Add("Road", DrawLevelRoad(138, RoadRows));
        Add("Verge", DrawLevelVerge(138, 54));
        Add("Shrub", DrawHedge(37, 19));
        Add("Tree", DrawRainTree(36, 57));
        art.Palm = SaveLevelSprite("Palm", DrawPalm(36, 57));
        Add("Bridge", DrawLevelBridge(312, 86));
        Add("Sign", DrawCampusSign(56, 14));
        Add("Campus Block", DrawAcademicBlock(162, 101));
        Add("Exam Hall", DrawCampusTower(162, 104));
        Add("Dormitory", DrawLingyunDorm(155, 99));
        Add("Energy Snack", DrawSnack(12, 12));
        Add("Monkey", Grid(Join(MonkeyBody, MonkeyLegsOut), 18, 14, 0));
        Add("Lizard", Grid(LizardFrames[0], 20, 6, 0));
        Add("Snake", Grid(SnakeRows, 20, 8, 0));

        // The player: exactly the prototype frame size (76x92 at 48 px/unit = 19x23 at 12 px/unit),
        // because the walking frames are swapped while playing without rescaling.
        Add("Student Idle", Grid(Join(StudentHead, StudentArmBack, StudentPass), 19, 23, 1));
        Add("Student Walk A", Grid(Join(StudentHead, StudentArmForward, StudentStride), 19, 23, 1));
        Add("Student Walk B", Grid(Join(StudentHead, StudentArmBack, StudentPass), 19, 23, 2));
        Add("Student Resting", Grid(RestingRows, 19, 23, 0));
        AssetDatabase.SaveAssets();
        return art;
    }

    private static readonly string[] SnakeRows =
    {
        "...............KKK..",
        "..............KLLLK.",
        "..KKKK.......KLLKLKR",
        ".KLYLLK.....KLYLKK..",
        "KLLKKLYK...KLLLK....",
        "KLK..KLLKKKLYLK.....",
        ".K....KKLLLLKK......",
    };

    private static readonly string[] RestingRows =
    {
        "............KKKKK..",
        "...........KHHHHHK.",
        ".KKKKKKKKKKKHHSSSK.",
        "KOPPPPPKWWWWKSSSSK.",
        "KOPPPPPKWWWWKKSSK..",
        ".KKKKKKKKKKKKKKK...",
    };

    // A text grid (menu palette) on a fixed canvas, bottom aligned.
    private static Color[,] Grid(string[] rows, int width, int height, int xOffset)
    {
        var p = new Color[width, height];
        for (int r = 0; r < rows.Length; r++)
        {
            int y = rows.Length - 1 - r;
            if (y >= height)
                continue;
            for (int c = 0; c < rows[r].Length; c++)
            {
                int x = c + xOffset;
                if (x < width && Palette.TryGetValue(rows[r][c], out Color color))
                    p[x, y] = color;
            }
        }

        return p;
    }

    private static Sprite SaveLevelSprite(string name, Color[,] pixels)
    {
        string path = LevelFolder + "/" + name + ".png";
        int w = pixels.GetLength(0), h = pixels.GetLength(1);
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
            texture.SetPixel(x, y, pixels[x, y]);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = LevelPixelsPerUnit;
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.filterMode = FilterMode.Point;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        settings.wrapMode = TextureWrapMode.Clamp;
        importer.SetTextureSettings(settings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
               throw new InvalidOperationException("Could not import level sprite " + path);
    }

    // ---------- Drawing helpers ----------

    private static void Box(Color[,] p, int x0, int y0, int x1, int y1, Color c)
    {
        for (int x = Mathf.Max(0, x0); x <= Mathf.Min(p.GetLength(0) - 1, x1); x++)
        for (int y = Mathf.Max(0, y0); y <= Mathf.Min(p.GetLength(1) - 1, y1); y++)
            p[x, y] = c;
    }

    private static void Dot(Color[,] p, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < p.GetLength(0) && y < p.GetLength(1))
            p[x, y] = c;
    }

    private static int Noise(int x, int y) => ((x * 73856093) ^ (y * 19349663) ^ 0x5bd1e995) & 0x7fffffff;

    // Ink outline around every opaque shape (drawn into the transparent pixels next to it).
    private static void Outline(Color[,] p)
    {
        int w = p.GetLength(0), h = p.GetLength(1);
        var edge = new bool[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            if (p[x, y].a > 0f)
                continue;
            edge[x, y] = (x > 0 && p[x - 1, y].a > 0f) || (x < w - 1 && p[x + 1, y].a > 0f) ||
                         (y > 0 && p[x, y - 1].a > 0f) || (y < h - 1 && p[x, y + 1].a > 0f);
        }

        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
            if (edge[x, y])
                p[x, y] = Ink;
    }

    private static void Window(Color[,] p, int x, int y, int w, int h, bool lit)
    {
        Box(p, x, y, x + w - 1, y + h - 1, White);
        Box(p, x + 1, y + 1, x + w - 2, y + h - 2, lit ? RetroPalette.Yellow : Glass);
        if (!lit)
            Dot(p, x + 1, y + h - 2, GlassLight);
    }

    // Tiled roof: hard rows with a darker line every third row.
    private static void RoofRows(Color[,] p, int y0, int rows, Func<int, int> left, Func<int, int> right)
    {
        for (int i = 0; i < rows; i++)
        {
            int y = y0 + i;
            Color c = i % 3 == 2 ? RoofDark : i == rows - 1 ? RoofLight : Roof;
            Box(p, left(i), y, right(i), y, c);
            Dot(p, left(i), y, RoofDark);
        }
    }

    // ---------- Sky and hills ----------

    private static Color[,] DrawLevelSky(int w, int h)
    {
        Color[] bands =
        {
            RetroPalette.Hex(0xFFE3B0), RetroPalette.Hex(0xBFE3EC), RetroPalette.Hex(0x9CCFEA),
            RetroPalette.Hex(0x7FB8E6), RetroPalette.Hex(0x5F9DDE), RetroPalette.Hex(0x4A84D2),
        };
        var p = new Color[w, h];
        float bandHeight = h / (float)bands.Length;
        for (int y = 0; y < h; y++)
        {
            int band = Mathf.Min(bands.Length - 1, Mathf.FloorToInt(y / bandHeight));
            int into = y - Mathf.FloorToInt(band * bandHeight);
            for (int x = 0; x < w; x++)
            {
                // Checkerboard dither in the 3 rows where two bands meet.
                bool dither = band > 0 && into < 3 && (x + y) % 2 == 0 && (into < 2 || x % 4 == 0);
                p[x, y] = bands[dither ? band - 1 : band];
            }
        }

        // Puffy pixel clouds, kept away from the edges so the tiles join without seams.
        void Cloud(int cx, int cy, int size)
        {
            Color body = RetroPalette.Hex(0xF4F8FF), shade = RetroPalette.Hex(0xD4DCF0);
            int[] offsets = { -size, -size / 2, 0, size / 2, size };
            for (int i = 0; i < offsets.Length; i++)
            {
                int r = i == 2 ? size : size * 2 / 3;
                for (int x = -r; x <= r; x++)
                for (int y = 0; y <= r; y++)
                    if (x * x + y * y <= r * r)
                        Dot(p, cx + offsets[i] + x, cy + y, y < 2 ? shade : body);
            }
        }

        Cloud(70, 190, 12);
        Cloud(230, 230, 9);
        Cloud(345, 170, 14);
        return p;
    }

    private static Color[,] DrawLevelHills(int w, int h)
    {
        var p = new Color[w, h];
        Color far = RetroPalette.Hex(0x8B84C2), farLight = RetroPalette.Hex(0xA49DD6);
        Color near = RetroPalette.Hex(0x5E9E5A), nearDark = RetroPalette.Hex(0x4A8A4E);
        float Tri(float u) => 2f * Mathf.Abs(2f * (u - Mathf.Floor(u)) - 1f) - 1f;
        float Wave(int x, int k, float phase) => Mathf.Sin(2f * Mathf.PI * k * x / w + phase);

        for (int x = 0; x < w; x++)
        {
            int farTop = 90 + Mathf.RoundToInt(12f * Tri(3f * x / w) + 5f * Wave(x, 7, 0.4f));
            int nearTop = 68 + Mathf.RoundToInt(6f * Wave(x, 2, 1f) + 3f * Wave(x, 5, 2f));
            for (int y = 0; y <= Mathf.Min(farTop, h - 1); y++)
                p[x, y] = y >= farTop - 1 ? farLight : far;
            for (int y = 0; y <= nearTop; y++)
                p[x, y] = (y < nearTop - 6 && (x + y) % 2 == 0) || y < nearTop - 10 ? nearDark : near;

            // Round treetops along the hill line.
            int bump = x % 11;
            int bumpHeight = bump < 7 ? Mathf.RoundToInt(2.5f * Mathf.Sin(Mathf.PI * bump / 7f)) : 0;
            for (int y = nearTop + 1; y <= nearTop + bumpHeight; y++)
                p[x, y] = RetroPalette.Hex(0x3F7A45);
        }

        // Two tiny red-roofed campus buildings far away on the hills.
        foreach (int bx in new[] { 64, 262 })
        {
            int top = 68 + Mathf.RoundToInt(6f * Wave(bx, 2, 1f) + 3f * Wave(bx, 5, 2f));
            Box(p, bx, top - 2, bx + 11, top + 4, Wall);
            for (int i = 0; i < 3; i++)
                Box(p, bx - 1 + i, top + 5 + i, bx + 12 - i, top + 5 + i, Roof);
            for (int i = 0; i < 3; i++)
                Dot(p, bx + 2 + i * 3, top + 1, Glass);
        }

        return p;
    }

    // ---------- Ground ----------

    private static Color PaverAt(int x, int y, int baseY)
    {
        int row = (y - baseY) / 3;
        if ((y - baseY) % 3 == 2 || (x + row * 3) % 6 == 0)
            return PaverDark;
        return (x / 6 + row) % 7 == 0 ? Stone : Paver;          // a few grey pavers, like the campus paths
    }

    private static Color[,] DrawLevelRoad(int w, int h)
    {
        var p = new Color[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            // Three-lane campus road (71 rows): back lawn, footpath, kerb, asphalt with two dashed
            // lines, edge line, kerb, front footpath, lawn. The back kerb stays where it always was.
            Color c;
            if (y >= 65) c = Noise(x, y) % 9 == 0 ? GrassDark : Grass;            // back lawn
            else if (y >= 58) c = PaverAt(x, y, 58);                               // back footpath
            else if (y == 57) c = Kerb;
            else if (y == 56) c = KerbShade;
            else if (y >= 16)
            {
                bool dash = (y == 29 || y == 30 || y == 42 || y == 43) && x % 23 < 12;
                c = dash ? RetroPalette.Cream : Noise(x, y) % 13 == 0 ? AsphaltDark : Asphalt;
            }
            else if (y == 15) c = RetroPalette.Cream;                              // edge line
            else if (y >= 13) c = Asphalt;
            else if (y == 12) c = Ink;                                             // gutter
            else if (y == 11) c = Kerb;
            else if (y >= 7) c = PaverAt(x, y, 7);                                 // front footpath
            else c = y >= 5 ? GrassDark : Noise(x, y) % 9 == 0 ? GrassDark : Grass;
            p[x, y] = c;
        }

        return p;
    }

    private static Color[,] DrawLevelVerge(int w, int h)
    {
        var p = new Color[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            bool stripe = (y / 6) % 2 == 0;                                        // mowed lawn stripes
            Color c = stripe ? Grass : GrassDark;
            int n = Noise(x, y) % 31;
            if (n == 0) c = GrassLight;
            else if (n == 1) c = GrassDeep;
            else if (n == 2 && y % 6 == 3) c = RetroPalette.Hex(0xF4E9C9);           // tiny flowers
            p[x, y] = y < 8 && (x + y) % 2 == 0 ? GrassDeep : c;
        }

        return p;
    }

    private static Color[,] DrawHedge(int w, int h)
    {
        var p = new Color[w, h];
        for (int x = 2; x <= w - 3; x++)
        for (int y = 2; y <= 10; y++)
        {
            bool corner = (y >= 9 || y <= 2) && (x <= 3 || x >= w - 4);
            if (corner)
                continue;
            Color c = y >= 8 ? GrassLight : y <= 3 ? GrassDeep : Grass;
            if (Noise(x, y) % 7 == 0) c = GrassDark;
            if (y >= 5 && Noise(x, y) % 11 == 0) c = RetroPalette.Hex(0xE85D9A);   // bougainvillea
            p[x, y] = c;
        }

        Outline(p);
        return p;
    }

    private static Color[,] DrawRainTree(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 16, 0, 19, 36, Wood);                                                // reaches up into the leaves
        Box(p, 19, 0, 19, 36, RetroPalette.Hex(0x5E3A1A));
        Box(p, 14, 0, 21, 1, Wood);                                                 // roots
        for (int i = 0; i < 8; i++)                                                 // branches
        {
            Box(p, 15 - i, 20 + i, 15 - i, 22 + i, Wood);
            Box(p, 20 + i, 22 + i, 20 + i, 24 + i, RetroPalette.Hex(0x5E3A1A));
        }

        (int x, int y, int r)[] blobs = { (18, 41, 12), (9, 34, 8), (27, 34, 8), (18, 49, 7), (11, 44, 7), (25, 45, 7) };
        foreach ((int cx, int cy, int r) in blobs)
            for (int x = cx - r; x <= cx + r; x++)
            for (int y = cy - r; y <= cy + r; y++)
            {
                int dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > r * r || x < 1 || x > w - 2 || y < 1 || y > h - 2)
                    continue;
                float light = (dx * 0.6f + dy) / r;
                Color c = light > 0.45f ? GrassLight : light > -0.35f ? Grass : GrassDeep;
                if (light > -0.35f && light <= 0.45f && Noise(x, y) % 5 == 0) c = GrassDark;
                p[x, y] = c;
            }

        Outline(p);
        return p;
    }

    private static Color[,] DrawPalm(int w, int h)
    {
        var p = new Color[w, h];
        Color trunk = RetroPalette.Hex(0x9C7A50), ring = RetroPalette.Hex(0x6E5434);
        int topX = 18, topY = 40;
        for (int y = 0; y <= topY; y++)
        {
            int x = 16 + Mathf.RoundToInt(2.5f * Mathf.Sin(y / 13f));
            Box(p, x, y, x + 2, y, y % 3 == 0 ? ring : trunk);
            topX = x + 1;
        }

        float[] angles = { 10f, 40f, 75f, 105f, 140f, 170f };
        foreach (float a in angles)
        {
            float rad = a * Mathf.Deg2Rad;
            for (int t = 0; t <= 15; t++)
            {
                int x = topX + Mathf.RoundToInt(Mathf.Cos(rad) * t);
                int y = topY + Mathf.RoundToInt(Mathf.Sin(rad) * t * 0.8f - 0.045f * t * t);
                Color c = t % 4 == 0 ? GrassDeep : Grass;
                Dot(p, x, y, c);
                Dot(p, x, y - 1, t > 3 ? GrassDark : c);
                if (t > 2 && t < 13)
                    Dot(p, x, y + 1, GrassLight);
            }
        }

        Box(p, topX - 1, topY - 2, topX + 1, topY - 1, RetroPalette.Hex(0x6E5434));  // coconuts
        Outline(p);
        return p;
    }

    private static Color[,] DrawLevelBridge(int w, int h)
    {
        var p = new Color[w, h];
        Color water = RetroPalette.Hex(0x3F7FA8), deep = RetroPalette.Hex(0x2F6A94), foam = RetroPalette.Hex(0x7FC4DE);
        Color concrete = RetroPalette.Hex(0x8E8A99), concreteDark = RetroPalette.Hex(0x5E5A6E);
        Color rail = RetroPalette.Hex(0x2C575B);
        // The bridge's rows line its three lanes up exactly with the main road's.
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y <= 14; y++)
                p[x, y] = y % 4 == 1 && (x + y * 7) % 19 < 3 ? foam : y < 6 ? deep : water;
            for (int y = 15; y <= 21; y++)
                p[x, y] = y == 15 ? Ink : y == 21 ? RetroPalette.Hex(0xA8A4B3) : x % 26 == 0 ? concreteDark : concrete;
            p[x, 22] = WallShade;
            p[x, 23] = RetroPalette.Cream;
            for (int y = 24; y <= 27; y++)                                         // low front balustrade
                p[x, y] = x % 12 < 2 ? rail : y == 27 ? RetroPalette.Cream : concreteDark;
            p[x, 28] = Kerb;
            p[x, 29] = Ink;
            for (int y = 30; y <= 72; y++)                                         // three lanes like the road
            {
                bool dash = (y == 46 || y == 47 || y == 59 || y == 60) && x % 23 < 12;
                p[x, y] = y == 32 || dash ? RetroPalette.Cream : Noise(x, y) % 13 == 0 ? AsphaltDark : Asphalt;
            }

            p[x, 73] = KerbShade;
            p[x, 74] = Kerb;
            for (int y = 75; y <= 83; y++)                                         // back railing
                p[x, y] = x % 12 < 2 || y == 79 ? rail : Clear;
            p[x, 84] = RetroPalette.Cream;
            p[x, 85] = Ink;
        }

        foreach (int px in new[] { 21, 97, 200, 276 })
        {
            Box(p, px, 0, px + 15, 14, RetroPalette.Hex(0xA09CAD));
            Box(p, px + 12, 0, px + 15, 14, concreteDark);
            Box(p, px - 1, 0, px - 1, 14, Ink);
            Box(p, px + 16, 0, px + 16, 14, Ink);
            Box(p, px, 0, px + 15, 1, foam);                                       // ripples at the base
        }

        return p;
    }

    private static Color[,] DrawCampusSign(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 8, 0, 9, 2, Ink);
        Box(p, w - 10, 0, w - 9, 2, Ink);
        Box(p, 0, 3, w - 1, h - 1, Ink);
        Box(p, 1, 4, w - 2, h - 2, RetroPalette.Hex(0x1F4E5F));
        Box(p, 2, 5, w - 3, 5, RetroPalette.Hex(0x163845));
        Box(p, 1, h - 2, w - 2, h - 2, RetroPalette.Hex(0x2E6B7E));
        return p;
    }

    private static Color[,] DrawSnack(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 3, 1, 8, 10, Ink);
        Box(p, 4, 2, 7, 8, RetroPalette.Red);
        Box(p, 4, 9, 7, 9, StoneDark);
        Box(p, 4, 4, 7, 6, RetroPalette.Cream);
        Dot(p, 6, 6, RetroPalette.Yellow);
        Dot(p, 5, 5, RetroPalette.Yellow);
        Dot(p, 6, 4, RetroPalette.Yellow);
        Box(p, 4, 2, 4, 8, RetroPalette.Hex(0xF07A84));
        return p;
    }

    // ---------- Buildings ----------

    // XMUM academic block (A-series): cream walls, terracotta hip roofs, a curved white gable in
    // the middle and small red-roofed pavilions on the corners.
    private static Color[,] DrawAcademicBlock(int w, int h)
    {
        var p = new Color[w, h];
        const int left = 6, right = 155, centreL = 58, centreR = 103;

        Box(p, left - 2, 0, right + 2, 5, Stone);
        Box(p, left - 2, 5, right + 2, 5, RetroPalette.Hex(0xB4B4C6));
        Box(p, left, 6, right, 62, Wall);
        Box(p, centreL, 6, centreR, 70, Wall);
        Box(p, centreL, 6, centreL, 70, WallShade);
        Box(p, centreR, 6, centreR, 70, WallShade);

        foreach (int y in new[] { 20, 33, 46, 59 })
            Box(p, left, y, right, y, WallShade);                                 // floor lines

        for (int floor = 0; floor < 4; floor++)
        {
            int y = 12 + floor * 13;
            for (int x = left + 4; x + 4 <= right; x += 8)
                if (x + 4 < centreL - 1 || x > centreR + 1)
                    Window(p, x, y, 5, 6, Noise(x, y) % 9 == 0);
        }

        // Centre: tall arched windows and the arched entrance.
        for (int col = 0; col < 3; col++)
        {
            int x = 65 + col * 11;
            for (int floor = 0; floor < 3; floor++)
            {
                int y = 25 + floor * 14;
                Box(p, x, y, x + 6, y + 8, White);
                Box(p, x + 1, y + 1, x + 5, y + 7, Glass);
                Box(p, x + 1, y + 8, x + 5, y + 8, White);
                Dot(p, x + 1, y + 7, White);
                Dot(p, x + 5, y + 7, White);
                Dot(p, x + 2, y + 6, GlassLight);
            }
        }

        Box(p, 72, 6, 89, 19, White);
        Box(p, 74, 6, 87, 17, Lobby);
        Box(p, 75, 18, 86, 18, Lobby);
        Box(p, 70, 6, 71, 19, White);
        Box(p, 90, 6, 91, 19, White);
        Box(p, 66, 2, 95, 5, RetroPalette.Hex(0xB4B4C6));                         // front steps
        Box(p, 69, 3, 92, 3, Stone);

        // Wing roofs (hip roof over the whole block).
        RoofRows(p, 63, 14, i => left - 3 + i, i => right + 3 - i);
        Box(p, left + 12, 77, right - 12, 77, RoofDark);

        // Centre roof behind the gable.
        RoofRows(p, 71, 18, i => centreL - 3 + i, i => centreR + 3 - i);

        // Curved white gable (the XMUM "Jiageng" look).
        for (int x = 62; x <= 99; x++)
        {
            float dx = Mathf.Abs(x - 80.5f);
            int top = dx <= 12f ? 92 - Mathf.RoundToInt(dx * dx / 24f) : 80;
            Box(p, x, 71, x, top, White);
            Dot(p, x, top, WhiteShade);
        }

        for (int x = -3; x <= 3; x++)
        for (int y = -3; y <= 3; y++)
            if (x * x + y * y <= 9)
                Dot(p, 80 + x, 82 + y, x * x + y * y >= 7 ? WhiteShade : Glass);
        Box(p, 79, 93, 82, 94, Roof);                                              // capstone

        // Corner pavilions with little pyramid roofs.
        foreach (int px in new[] { left, right - 14 })
        {
            Box(p, px, 63, px + 14, 74, Wall);
            Window(p, px + 5, 66, 5, 6, false);
            for (int i = 0; i < 17; i++)
            {
                int y = 75 + i;
                int l = px - 3 + i * 9 / 17, r = px + 17 - i * 9 / 17;
                Box(p, l, y, r, y, i % 3 == 2 ? RoofDark : Roof);
            }

            Dot(p, px - 4, 76, Roof);                                              // upturned eaves
            Dot(p, px + 18, 76, Roof);
            Box(p, px + 7, 92, px + 7, 94, Ink);                                   // finial
        }

        Outline(p);
        return p;
    }

    // The big campus tower (library / administration): a grid of windows, a glass centre bay and
    // a wide two-tier red Chinese roof, with lower wings on both sides.
    private static Color[,] DrawCampusTower(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 2, 0, w - 3, 6, Stone);
        Box(p, 2, 6, w - 3, 6, RetroPalette.Hex(0xB4B4C6));

        // Wings.
        foreach ((int l, int r) in new[] { (4, 44), (117, 157) })
        {
            Box(p, l, 7, r, 40, Wall);
            for (int floor = 0; floor < 2; floor++)
                for (int x = l + 3; x + 4 <= r - 2; x += 8)
                    Window(p, x, 14 + floor * 14, 5, 6, Noise(x, floor) % 7 == 0);
            Box(p, l, 26, r, 26, WallShade);
            RoofRows(p, 41, 10, i => l - 2 + i, i => r + 2 - i);
        }

        // Tower body.
        Box(p, 40, 7, 121, 82, Wall);
        for (int x = 40; x <= 121; x += 9)
            Box(p, x, 7, x, 82, WallShade);                                         // pilasters
        for (int y = 14; y <= 74; y += 8)
            for (int x = 43; x + 4 <= 118; x += 9)
                if (x + 4 < 71 || x > 90)
                    Window(p, x, y, 5, 6, Noise(x, y) % 11 == 0);

        // Glass centre bay.
        Box(p, 71, 7, 90, 82, Glass);
        for (int y = 9; y <= 81; y += 4)
            Box(p, 71, y, 90, y, GlassLight);
        for (int x = 74; x <= 88; x += 5)
            Box(p, x, 7, x, 82, RetroPalette.Hex(0x2F5683));
        Box(p, 71, 7, 71, 82, White);
        Box(p, 90, 7, 90, 82, White);

        // Entrance portico.
        Box(p, 58, 19, 103, 21, White);
        for (int x = 60; x <= 100; x += 6)
            Box(p, x, 7, x + 1, 18, White);
        Box(p, 62, 7, 99, 16, Lobby);
        for (int x = 60; x <= 100; x += 6)
            Box(p, x, 7, x + 1, 18, White);

        // Two-tier Chinese roof with upturned eaves.
        RoofRows(p, 83, 8, i => 30 + i * 2 + (i > 5 ? 1 : 0), i => 131 - i * 2 - (i > 5 ? 1 : 0));
        Box(p, 27, 85, 29, 85, Roof);
        Dot(p, 26, 86, Roof);
        Box(p, 132, 85, 134, 85, Roof);
        Dot(p, 135, 86, Roof);
        Box(p, 48, 91, 113, 93, Wall);
        for (int x = 52; x <= 108; x += 7)
            Box(p, x, 92, x + 3, 92, Lobby);
        RoofRows(p, 94, 8, i => 44 + i * 2, i => 117 - i * 2);
        Box(p, 41, 96, 43, 96, Roof);
        Dot(p, 40, 97, Roof);
        Box(p, 118, 96, 120, 96, Roof);
        Dot(p, 121, 97, Roof);
        Box(p, 58, 102, 103, 102, RoofDark);
        Dot(p, 57, 103, RoofDark);
        Dot(p, 104, 103, RoofDark);

        Outline(p);
        return p;
    }

    // Lingyun (LY) dorm: red brick with white floor bands, a light stair core with balconies,
    // a curved white entrance canopy on columns and a small red roof crown.
    private static Color[,] DrawLingyunDorm(int w, int h)
    {
        var p = new Color[w, h];
        const int left = 18, right = 137, coreL = 96, coreR = 116;

        Box(p, left - 2, 0, right + 2, 5, Stone);
        for (int x = left; x <= right; x++)
        for (int y = 6; y <= 90; y++)
            p[x, y] = y % 2 == 0 && (x + (y % 4 < 2 ? 0 : 2)) % 4 == 0 ? BrickDark : Brick;

        for (int y = 21; y <= 85; y += 8)
        {
            Box(p, left, y, right, y, White);
            Box(p, left, y - 1, right, y - 1, WhiteShade);
        }

        for (int y = 23; y <= 85; y += 8)
            for (int x = left + 5; x + 5 <= right - 2; x += 10)
                if (x + 5 < coreL - 1 || x > coreR + 1)
                    Window(p, x, y, 6, 4, Noise(x, y) % 8 == 0);

        // Light stair core with balcony rails.
        Box(p, coreL, 13, coreR, 90, White);
        for (int y = 15; y <= 89; y += 4)
        {
            Box(p, coreL + 2, y, coreR - 2, y + 2, Lobby);
            Box(p, coreL + 2, y, coreR - 2, y, StoneDark);
        }

        // Roof: white parapet and a red pitched crown.
        Box(p, left - 2, 91, right + 2, 92, White);
        RoofRows(p, 93, 6, i => 40 + i * 2, i => 115 - i * 2);

        // Ground floor lobby with columns, under a curved white canopy.
        Box(p, 40, 6, 115, 12, Lobby);
        for (int x = 42; x <= 112; x += 14)
            Box(p, x, 6, x + 1, 12, White);
        for (int x = 34; x <= 121; x++)
        {
            bool end = x <= 35 || x >= 120;
            Box(p, x, end ? 14 : 13, x, end ? 16 : 17, White);
        }

        Box(p, 36, 13, 119, 13, WhiteShade);
        Box(p, 60, 15, 95, 16, Ink);                                               // name strip

        Outline(p);
        return p;
    }
}
