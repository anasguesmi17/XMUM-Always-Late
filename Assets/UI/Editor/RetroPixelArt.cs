using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Draws all the retro pixel art for the main menu in code, so it is original, consistent
// and easy to tweak. Characters are drawn as text grids (one letter = one pixel colour);
// scenery strips are generated and tile seamlessly so they can scroll forever.
public sealed partial class RetroPixelArt
{
    public const string Folder = RetroUIKit.SpritesFolder + "Menu/";

    // Every art pixel becomes a 5x5 block on the 1920x1080 canvas.
    public const float Scale = 5f;

    public Texture2D Sky, Mountains, Skyline, Trees, Road;
    public Sprite Sun, Star;
    public Sprite[] Clouds, StudentRun, MonkeyRun, Scooter, Bird, Lizard;

    // ---------- Colours ----------
    private static readonly Color Clear = new Color(0, 0, 0, 0);
    private static readonly Color Ink = RetroPalette.Ink;

    private static readonly Dictionary<char, Color> Palette = new Dictionary<char, Color>
    {
        { '.', Clear }, { 'K', Ink },
        { 'H', RetroPalette.Hex(0x3B2416) },                                   // hair
        { 'S', RetroPalette.Hex(0xF2B48A) }, { 's', RetroPalette.Hex(0xC98257) }, // skin
        { 'W', RetroPalette.Hex(0x3FA7D6) },                                   // shirt
        { 'B', RetroPalette.Red }, { 'b', RetroPalette.Hex(0xA82834) },        // backpack
        { 'P', RetroPalette.Hex(0x2E2E48) },                                   // trousers
        { 'O', RetroPalette.Cream },                                           // shoes
        { 'M', RetroPalette.Hex(0x8B5A2B) }, { 'm', RetroPalette.Hex(0x5E3A1A) }, // monkey fur
        { 'F', RetroPalette.Hex(0xE0B080) },                                   // monkey face
        { 'Y', RetroPalette.Yellow }, { 'R', RetroPalette.Red },               // helmet, scooter
        { 'G', RetroPalette.Hex(0x8A8AA8) },                                   // metal / wheels
        { 'L', RetroPalette.Hex(0x6B8E5A) },                                   // lizard
    };

    // ---------- Characters ----------
    private static readonly string[] StudentHead =
    {
        "......KKKKK.....",
        ".....KHHHHHK....",
        "....KHHHHHHHK...",
        "....KHHHHHHHHK..",
        "....KHHHSSKSK...",
        "....KHHSSSSSSK..",
        "....KHSSSSSSK...",
        ".....KSSSSsK....",
        "......KKSSK.....",
    };

    private static readonly string[] StudentArmForward =
    {
        "....KKKWWWWK....",
        "...KBBKWWWWWK...",
        "...KBBKWWWWWKSK.",
        "...KBBKWWWWWKSSK",
        "...KBbKWWWWWKKK.",
        "...KBbKWWWWK....",
        "....KKKPPPPK....",
    };

    private static readonly string[] StudentArmBack =
    {
        "....KKKWWWWK....",
        "...KBBKWWWWWK...",
        "...KBBKWWWWWK...",
        "...KBBKWWSWWK...",
        "...KBbKWSSWWK...",
        "...KBbKKSSWK....",
        "....KKKPPPPK....",
    };

    private static readonly string[] StudentStride =
    {
        "......KPPKPPK...",
        ".....KPPK.KPPK..",
        "....KPPK...KPPK.",
        "....KPK.....KPK.",
        "...KPK.......KPK",
        "..KOOK......KOOK",
        "..KKK.......KKK.",
    };

    private static readonly string[] StudentPass =
    {
        "......KPPPPK....",
        "......KPPPPK....",
        ".......KPPK.....",
        ".......KPPK.....",
        ".......KPPK.....",
        "......KOOOOK....",
        "......KKKKKK....",
    };

    private static readonly string[] MonkeyBody =
    {
        "...........KKKK...",
        "..........KMMMMK..",
        ".........KMFFKFK..",
        ".........KMFFFFFK.",
        "..KK.....KMMFFFK..",
        ".KMMK...KMMMKKK...",
        ".K..KKKKMMMMMMK...",
        ".....KMMMMMMMMK...",
        ".....KMMMMMMMMK...",
        ".....KMmKKKKmMK...",
    };

    private static readonly string[] MonkeyLegsOut =
    {
        "....KMK.....KMK...",
        "...KMK.......KMK..",
        "...KK.........KK..",
    };

    private static readonly string[] MonkeyLegsIn =
    {
        ".....KMMKKKKMMK...",
        "......KMK..KMK....",
        "......KK...KK.....",
    };

    private static readonly string[] ScooterRider =
    {
        "...........KKKK...........",
        "..........KYYYYK..........",
        ".........KKKKYYYK.........",
        ".........KSSKYYYK.........",
        "..........KSSKKK..........",
        "..........KWWWWK..........",
        ".........KWWWWWWK.........",
        "..KKKKKKKWWWWWWWK.........",
        "..KGK...KWWWWWWWK.........",
        "..KGK...KPPPPPPPK.........",
        "..KRK....KPPPPPPKKKKKK....",
        "..KRRK...KPPKKKRRRRRRRK...",
        "..KRRRKKKKKKRRRRRRRRRRRK..",
        "..KRRRRRRRRRRRRRRRRRRRRK..",
        ".KKKRRRRRRRRRRRRRRRRRKKK..",
        "KGGGK..............KGGGK..",
        "KGKGK..............KGKGK..",
        "KGGGK..............KGGGK..",
        ".KKK................KKK...",
    };

    private static readonly string[][] BirdFrames =
    {
        new[] { "K.......K", ".K.....K.", "..KK.KK..", "....K...." },
        new[] { "....K....", "..KK.KK..", ".K.....K.", "K.......K" },
    };

    private static readonly string[][] LizardFrames =
    {
        new[]
        {
            "..............KKK...",
            "...KKKKKKKKKKKLLLK..",
            "KKKLLLLLLLLLLLLKLLK.",
            "...KKLKKKKKKLKKKKK..",
            "....K.K.....K.K.....",
        },
        new[]
        {
            "..............KKK...",
            "...KKKKKKKKKKKLLLK..",
            "KKKLLLLLLLLLLLLKLLK.",
            "...KKKLKKKKKKKLKKK..",
            ".....K.K.....K.K....",
        },
    };

    public static RetroPixelArt Load()
    {
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder(RetroUIKit.SpritesFolder.TrimEnd('/'), "Menu");
        var art = new RetroPixelArt();

        // Running cycle: stride / pass / stride / pass, with the body bobbing up on the pass frames.
        art.StudentRun = new[]
        {
            Character("Student Run 1", Join(StudentHead, StudentArmForward, StudentStride), 0),
            Character("Student Run 2", Join(StudentHead, StudentArmBack, StudentPass), 1),
            Character("Student Run 3", Join(StudentHead, StudentArmBack, StudentStride), 0),
            Character("Student Run 4", Join(StudentHead, StudentArmForward, StudentPass), 1),
        };
        art.MonkeyRun = new[]
        {
            Character("Monkey Run 1", Join(MonkeyBody, MonkeyLegsOut), 0),
            Character("Monkey Run 2", Join(MonkeyBody, MonkeyLegsIn), 1),
        };
        art.Scooter = new[]
        {
            Character("Scooter 1", ScooterRider, 0),
            Character("Scooter 2", ScooterRider, 1),
        };
        art.Bird = new[] { Character("Bird 1", BirdFrames[0], 0), Character("Bird 2", BirdFrames[1], 0) };
        art.Lizard = new[] { Character("Lizard 1", LizardFrames[0], 0), Character("Lizard 2", LizardFrames[1], 0) };

        art.Sky = SaveTexture("Sky", DrawSky(384, 216), false);
        art.Mountains = SaveTexture("Mountains", DrawMountains(240, 64), true);
        art.Skyline = SaveTexture("Campus Skyline", DrawSkyline(320, 96), true);
        art.Trees = SaveTexture("Trees", DrawTrees(160, 44), true);
        art.Road = SaveTexture("Road", DrawRoad(64, 52), true);
        art.Sun = SaveSprite("Sun", DrawSun(44));
        art.Star = SaveSprite("Star", DrawStar());
        art.Clouds = new[]
        {
            SaveSprite("Cloud 1", DrawCloud(40, 14, 11)), SaveSprite("Cloud 2", DrawCloud(56, 16, 23)),
            SaveSprite("Cloud 3", DrawCloud(30, 12, 37)),
        };

        AssetDatabase.SaveAssets();
        return art;
    }

    // ---------- Character helpers ----------

    internal static string[] Join(params string[][] parts)
    {
        var rows = new List<string>();
        foreach (string[] part in parts)
            rows.AddRange(part);
        return rows.ToArray();
    }

    // bob = 0: one empty row on top; bob = 1: one empty row underneath (drawn one pixel higher).
    internal static Sprite Character(string name, string[] rows, int bob)
    {
        int width = 0;
        foreach (string row in rows)
            width = Mathf.Max(width, row.Length);

        int height = rows.Length + 1;
        var pixels = new Color[width, height];
        for (int r = 0; r < rows.Length; r++)
        for (int x = 0; x < width; x++)
        {
            char key = x < rows[r].Length ? rows[r][x] : '.';
            if (!Palette.TryGetValue(key, out Color color))
                color = Clear;
            int y = height - 1 - (r + (bob == 0 ? 1 : 0));
            pixels[x, y] = color;
        }

        return SaveSprite(name, pixels);
    }

    // ---------- Scenery ----------

    private static Color[,] DrawSky(int width, int height)
    {
        // Dawn sky in hard retro bands, dithered where two bands meet. It's 7:57 AM after all.
        Color[] bands =
        {
            RetroPalette.Hex(0xFFC46B), RetroPalette.Hex(0xF08A5D), RetroPalette.Hex(0xC24F6E),
            RetroPalette.Hex(0x7A3B7E), RetroPalette.Hex(0x4A2A6E), RetroPalette.Hex(0x2B1B4F),
        };
        var pixels = new Color[width, height];
        float bandHeight = height / (float)bands.Length;
        for (int y = 0; y < height; y++)
        {
            float position = y / bandHeight;
            int band = Mathf.Min(bands.Length - 1, Mathf.FloorToInt(position));
            float within = position - band;
            for (int x = 0; x < width; x++)
            {
                bool dither = within > 0.8f && band < bands.Length - 1 && (x + y) % 2 == 0;
                pixels[x, y] = dither ? bands[band + 1] : bands[band];
            }
        }

        return pixels;
    }

    private static Color[,] DrawMountains(int width, int height)
    {
        var pixels = new Color[width, height];
        Color far = RetroPalette.Hex(0x5A3A7E), near = RetroPalette.Hex(0x3E2A5E), rim = RetroPalette.Hex(0x8A5A9E);
        for (int x = 0; x < width; x++)
        {
            float t = x / (float)width * Mathf.PI * 2f;
            // Whole-number frequencies make the strip wrap seamlessly.
            int farTop = Mathf.RoundToInt(40 + 12 * Mathf.Sin(t * 2) + 6 * Mathf.Sin(t * 5 + 1f));
            int nearTop = Mathf.RoundToInt(22 + 8 * Mathf.Sin(t * 3 + 2f) + 4 * Mathf.Sin(t * 7));
            for (int y = 0; y < height; y++)
            {
                if (y <= nearTop)
                    pixels[x, y] = y == nearTop ? rim : near;
                else if (y <= farTop)
                    pixels[x, y] = y == farTop ? rim : far;
                else
                    pixels[x, y] = Clear;
            }
        }

        return pixels;
    }

    private static Color[,] DrawSkyline(int width, int height)
    {
        // Campus blocks with terracotta roofs and lit windows, like the XMUM buildings at sunrise.
        var pixels = new Color[width, height];
        Fill(pixels, Clear);
        Color wall = RetroPalette.Hex(0xD9A38F), shade = RetroPalette.Hex(0xB8806F);
        Color roof = RetroPalette.Hex(0xA8423A), lit = RetroPalette.Yellow, dark = RetroPalette.Hex(0x5A3F5C);
        var random = new System.Random(305);

        int x0 = 0;
        while (x0 < width)
        {
            int w = new[] { 30, 38, 46, 54 }[random.Next(4)];
            if (width - (x0 + w) < 30)
                w = width - x0;
            int h = random.Next(36, 78);
            bool pitched = random.Next(3) > 0;

            for (int x = x0; x < x0 + w; x++)
            for (int y = 0; y < h; y++)
            {
                bool edge = x == x0 || x == x0 + w - 1 || y == h - 1;
                pixels[x, y] = edge ? Ink : x >= x0 + w - 4 ? shade : wall;
            }

            // Windows in a grid; some are lit, some are not.
            for (int wy = 8; wy < h - 6; wy += 8)
            for (int wx = x0 + 4; wx < x0 + w - 6; wx += 7)
            {
                Color window = random.Next(10) < 6 ? lit : dark;
                for (int dx = 0; dx < 3; dx++)
                for (int dy = 0; dy < 4; dy++)
                    pixels[wx + dx, wy + dy] = window;
            }

            if (pitched)
            {
                int roofHeight = Mathf.Min(w / 3, height - h - 1);
                for (int ry = 0; ry < roofHeight; ry++)
                for (int x = x0 + ry; x < x0 + w - ry; x++)
                {
                    bool edge = x == x0 + ry || x == x0 + w - ry - 1 || ry == roofHeight - 1;
                    pixels[x, h + ry] = edge ? Ink : roof;
                }
            }
            else
            {
                for (int x = x0; x < x0 + w; x++)
                {
                    pixels[x, h - 1] = Ink;
                    pixels[x, h - 2] = roof;
                }
            }

            x0 += w;
        }

        return pixels;
    }

    private static Color[,] DrawTrees(int width, int height)
    {
        var pixels = new Color[width, height];
        Fill(pixels, Clear);
        Color leaf = RetroPalette.Hex(0x2F6B4F), light = RetroPalette.Hex(0x4A8F5F);
        Color trunk = RetroPalette.Hex(0x5E3A1A), hedge = RetroPalette.Hex(0x24503C);

        // Low hedge along the whole strip.
        for (int x = 0; x < width; x++)
        for (int y = 0; y < 7; y++)
            pixels[x, y] = y == 6 ? Ink : (x / 3 + y) % 4 == 0 ? leaf : hedge;

        foreach (int cx in new[] { 18, 64, 118 })
        {
            for (int y = 4; y < 20; y++)
            for (int dx = -1; dx <= 1; dx++)
                SetWrapped(pixels, cx + dx, y, dx == -1 ? Ink : trunk);

            for (int y = 16; y < height; y++)
            for (int x = cx - 14; x <= cx + 14; x++)
            {
                float dx = x - cx, dy = (y - 29) * 1.15f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance > 13.5f)
                    continue;
                Color color = distance > 12.5f ? Ink : dx + dy < -6 ? light : leaf;
                SetWrapped(pixels, x, y, color);
            }
        }

        // Street lamp.
        int lamp = 92;
        for (int y = 6; y < 34; y++)
            SetWrapped(pixels, lamp, y, Ink);
        for (int x = lamp - 2; x <= lamp + 2; x++)
        for (int y = 34; y < 38; y++)
            SetWrapped(pixels, x, y, y == 37 || x == lamp - 2 || x == lamp + 2 ? Ink : RetroPalette.Yellow);

        return pixels;
    }

    private static Color[,] DrawRoad(int width, int height)
    {
        var pixels = new Color[width, height];
        Color paver = RetroPalette.Hex(0xC9B79C), joint = RetroPalette.Hex(0xA8957A);
        Color asphalt = RetroPalette.Hex(0x3A3A5C), grit = RetroPalette.Hex(0x34344F);
        Color kerb = RetroPalette.Hex(0x8A8AA8), grass = RetroPalette.Hex(0x4A8F5F);
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            Color color;
            if (y < 14)
                color = y == 13 ? Ink : x % 8 == 0 || y % 7 == 0 ? joint : paver;
            else if (y < 44)
            {
                bool dash = y >= 28 && y <= 30 && x % 32 < 18;
                color = dash ? RetroPalette.Cream : (x * 7 + y * 13) % 23 == 0 ? grit : asphalt;
            }
            else if (y < 48)
                color = y == 44 ? Ink : kerb;
            else
                color = y == 51 ? RetroPalette.Hex(0x2F6B4F) : grass;
            pixels[x, y] = color;
        }

        return pixels;
    }

    private static Color[,] DrawSun(int size)
    {
        // Big retro sunrise with stripes cut through the lower half.
        var pixels = new Color[size, size];
        float radius = size / 2f - 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - radius, dy = y - radius;
            bool inside = dx * dx + dy * dy <= radius * radius;
            int fromBottom = y;
            bool stripe = fromBottom < size / 2 && fromBottom % 5 < 1 + (size / 2 - fromBottom) / 8;
            pixels[x, y] = inside && !stripe
                ? Color.Lerp(RetroPalette.Orange, RetroPalette.Yellow, y / (float)size)
                : Clear;
        }

        return pixels;
    }

    private static Color[,] DrawCloud(int width, int height, int seed)
    {
        var pixels = new Color[width, height];
        Fill(pixels, Clear);
        var random = new System.Random(seed);
        Color body = RetroPalette.Hex(0xFFD6C4), shadow = RetroPalette.Hex(0xE89A9A);
        for (int i = 0; i < 5; i++)
        {
            float cx = width * (0.2f + 0.15f * i) + random.Next(-2, 3);
            float cy = height * 0.4f + random.Next(0, 3);
            float r = height * (0.35f + 0.15f * (float)random.NextDouble()) * (i == 2 ? 1.4f : 1f);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy <= r * r && y >= 1)
                    pixels[x, y] = body;
            }
        }

        // Pink shadow along the underside.
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
            if (pixels[x, y].a > 0 && (y < 3 || pixels[x, y - 1].a == 0))
                pixels[x, y] = shadow;

        return pixels;
    }

    private static Color[,] DrawStar()
    {
        var pixels = new Color[3, 3];
        Fill(pixels, Clear);
        pixels[1, 0] = pixels[0, 1] = pixels[1, 1] = pixels[2, 1] = pixels[1, 2] = RetroPalette.Cream;
        return pixels;
    }

    // ---------- Saving ----------

    internal static void Fill(Color[,] pixels, Color color)
    {
        for (int x = 0; x < pixels.GetLength(0); x++)
        for (int y = 0; y < pixels.GetLength(1); y++)
            pixels[x, y] = color;
    }

    private static void SetWrapped(Color[,] pixels, int x, int y, Color color)
    {
        int width = pixels.GetLength(0);
        if (y < 0 || y >= pixels.GetLength(1))
            return;
        pixels[((x % width) + width) % width, y] = color;
    }

    private static string Write(string name, Color[,] pixels, bool repeat)
    {
        int width = pixels.GetLength(0), height = pixels.GetLength(1);
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
            texture.SetPixel(x, y, pixels[x, y]);

        string path = Folder + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return path;
    }

    internal static Sprite SaveSprite(string name, Color[,] pixels) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(Write(name, pixels, false));

    internal static Texture2D SaveTexture(string name, Color[,] pixels, bool repeat) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>(Write(name, pixels, repeat));
}
