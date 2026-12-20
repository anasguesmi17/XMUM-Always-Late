using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Draws the retro characters in code, so they are original, consistent and easy to tweak.
// They are text grids (one letter = one pixel colour). The menu scenery is in RetroMenuArt.cs.
public sealed partial class RetroPixelArt
{
    public const string Folder = RetroUIKit.SpritesFolder + "Menu/";

    // Every art pixel becomes a 5x5 block on the 1920x1080 canvas.
    public const float Scale = 5f;

    public Sprite Star;
    public Sprite[] StudentRun, MonkeyRun, Scooter, Bird, Lizard;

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

        art.Star = SaveSprite("Star", DrawStar());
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
