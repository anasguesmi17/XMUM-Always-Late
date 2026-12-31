using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Procedurally generates original 12-PPU retro pixel-art sprites in Assets/Obstacles/Sprites/
/// matching Member 5's exact technical spec: 12 Pixels Per Unit, FilterMode.Point, Uncompressed RGBA32,
/// and 1px #1B1B2F dark ink outline.
/// </summary>
public static partial class RetroObstaclesBuilder
{
    public const string ObstaclesRoot = "Assets/Obstacles/";
    public const string SpritesFolder = ObstaclesRoot + "Sprites";
    public const string PrefabsFolder = ObstaclesRoot + "Prefabs";
    public const string SettingsFolder = ObstaclesRoot + "Settings";
    public const float PixelsPerUnit = 12f;

    private static readonly Color C = ObstaclePalette.Clear;
    private static readonly Color K = ObstaclePalette.Ink;

    public sealed class GeneratedObstacleArt
    {
        public Sprite MonkeySit;
        public Sprite[] MonkeyHop;
        public Sprite MonkeyPounce;
        public Sprite StolenNote;

        public Sprite[] LizardFrames;
        public Sprite[] GooseWalk;
        public Sprite GooseFlap;
        public Sprite[] GoslingWalk;

        public Sprite VergeBush;
        public Sprite SnakeEyes;
        public Sprite[] SnakeStrike;

        public Sprite DurianFruit;
        public Sprite GroundShadow;
        public Sprite DustPuff;
        public Sprite WaterDrop;

        public Sprite[] PuddleShimmer;
        public Sprite RainStreak;
        public Sprite[] RainSplash;
        public Sprite WhitePixel;
        public Sprite ShelterRoof;

        public Sprite[] ScooterSteady;
        public Sprite[] ScooterWeave;
        public Sprite[] SecurityBuggy;
        public Sprite BuggyHeadlightBeam;
        public Sprite TelegraphAlert;
        public Sprite TelegraphArrow;

        public Sprite ArenaRoadTile;
        public Sprite ArenaVergeTile;
        public Sprite ArenaSignBoard;
    }

    private static readonly Dictionary<char, Color> GridPalette = new Dictionary<char, Color>
    {
        { '.', ObstaclePalette.Clear },
        { 'K', ObstaclePalette.Ink },
        // Monkey
        { 'M', ObstaclePalette.Hex(0x8B5A2B) },
        { 'm', ObstaclePalette.Hex(0x5E3A1A) },
        { 'F', ObstaclePalette.Hex(0xE0B080) },
        // Lizard & Snake
        { 'L', ObstaclePalette.Hex(0x6B8E5A) },
        { 'l', ObstaclePalette.Hex(0x47663B) },
        { 'Y', ObstaclePalette.Yellow },
        { 'R', ObstaclePalette.Red },
        // Furong Goose & Goslings
        { 'W', ObstaclePalette.GooseWhite },
        { 'w', ObstaclePalette.GooseShade },
        { 'O', ObstaclePalette.Orange },
        { 'G', ObstaclePalette.GoslingYellow },
        { 'g', ObstaclePalette.GoslingShade },
        // Scooter & Student Riders
        { 'S', ObstaclePalette.Hex(0xF2B48A) },
        { 'H', ObstaclePalette.Hex(0x2B1D14) },
        { 'P', ObstaclePalette.Hex(0x2E2E48) },
        { 'A', ObstaclePalette.Hex(0x8A8AA8) },
        { 'C', ObstaclePalette.Cream },
        { 'V', ObstaclePalette.Hex(0x8E5BD6) },
        { 'T', ObstaclePalette.Hex(0x3FA7D6) },
    };

    public static GeneratedObstacleArt GenerateAllSprites()
    {
        EnsureFolders();

        var art = new GeneratedObstacleArt
        {
            MonkeySit = SaveSprite("Monkey_Sit", Grid(MonkeySitRows, true), SpriteAlignment.BottomCenter),
            MonkeyHop = new[]
            {
                SaveSprite("Monkey_Hop1", Grid(MonkeyHop1Rows, true), SpriteAlignment.BottomCenter),
                SaveSprite("Monkey_Hop2", Grid(MonkeyHop2Rows, true), SpriteAlignment.BottomCenter),
            },
            MonkeyPounce = SaveSprite("Monkey_Pounce", Grid(MonkeyPounceRows, true), SpriteAlignment.BottomCenter),
            StolenNote = SaveSprite("Stolen_Note", DrawLectureNote(), SpriteAlignment.Center),

            LizardFrames = new[]
            {
                SaveSprite("Lizard_Bask1", Grid(LizardRows1, true), SpriteAlignment.BottomCenter),
                SaveSprite("Lizard_Run2", Grid(LizardRows2, true), SpriteAlignment.BottomCenter),
            },

            GooseWalk = new[]
            {
                SaveSprite("Furong_Goose_Walk1", Grid(GooseWalk1Rows, true), SpriteAlignment.BottomCenter),
                SaveSprite("Furong_Goose_Walk2", Grid(GooseWalk2Rows, true), SpriteAlignment.BottomCenter),
            },
            GooseFlap = SaveSprite("Furong_Goose_Flap", Grid(GooseFlapRows, true), SpriteAlignment.BottomCenter),
            GoslingWalk = new[]
            {
                SaveSprite("Furong_Gosling1", Grid(Gosling1Rows, true), SpriteAlignment.BottomCenter),
                SaveSprite("Furong_Gosling2", Grid(Gosling2Rows, true), SpriteAlignment.BottomCenter),
            },

            VergeBush = SaveSprite("Verge_Bush", DrawBougainvilleaBush(28, 16), SpriteAlignment.BottomCenter),
            SnakeEyes = SaveSprite("Snake_Eyes", DrawBlinkingViperEyes(), SpriteAlignment.Center),
            SnakeStrike = new[]
            {
                SaveSprite("Snake_Coil", Grid(SnakeCoilRows, true), SpriteAlignment.BottomCenter),
                SaveSprite("Snake_Strike", Grid(SnakeStrikeRows, true), SpriteAlignment.BottomCenter),
            },

            DurianFruit = SaveSprite("Durian_Fruit", DrawDurian(16, 17), SpriteAlignment.BottomCenter),
            GroundShadow = SaveSprite("Ground_Shadow", DrawOvalShadow(18, 7), SpriteAlignment.Center),
            DustPuff = SaveSprite("Dust_Puff", DrawDustPuff(), SpriteAlignment.Center),
            WaterDrop = SaveSprite("Water_Drop", DrawWaterDrop(), SpriteAlignment.Center),

            PuddleShimmer = new[]
            {
                SaveSprite("Slippery_Puddle1", DrawPuddle(30, 11, 0), SpriteAlignment.Center),
                SaveSprite("Slippery_Puddle2", DrawPuddle(30, 11, 1), SpriteAlignment.Center),
            },
            RainStreak = SaveSprite("Rain_Streak", DrawRainStreak(), SpriteAlignment.Center),
            RainSplash = new[]
            {
                SaveSprite("Rain_Splash1", DrawRainSplash(0), SpriteAlignment.BottomCenter),
                SaveSprite("Rain_Splash2", DrawRainSplash(1), SpriteAlignment.BottomCenter),
            },
            WhitePixel = SaveSprite("White_Pixel", DrawSolidBox(4, 4, Color.white), SpriteAlignment.Center),
            ShelterRoof = SaveSprite("Campus_Shelter_Roof", DrawCampusShelter(60, 38), SpriteAlignment.BottomCenter),

            ScooterSteady = new[]
            {
                SaveSprite("Scooter_Steady1", Grid(ScooterSteadyRows, true, 0), SpriteAlignment.BottomCenter),
                SaveSprite("Scooter_Steady2", Grid(ScooterSteadyRows, true, 1), SpriteAlignment.BottomCenter),
            },
            ScooterWeave = new[]
            {
                SaveSprite("Scooter_Weave1", Grid(ScooterWeaveRows, true, 0), SpriteAlignment.BottomCenter),
                SaveSprite("Scooter_Weave2", Grid(ScooterWeaveRows, true, 1), SpriteAlignment.BottomCenter),
            },
            SecurityBuggy = new[]
            {
                SaveSprite("Security_Buggy1", DrawSecurityBuggy(36, 22, 0), SpriteAlignment.BottomCenter),
                SaveSprite("Security_Buggy2", DrawSecurityBuggy(36, 22, 1), SpriteAlignment.BottomCenter),
            },
            BuggyHeadlightBeam = SaveSprite("Buggy_HeadlightBeam", DrawHeadlightBeam(68, 22), SpriteAlignment.RightCenter),
            TelegraphAlert = SaveSprite("Telegraph_Alert", DrawAlertBadge(), SpriteAlignment.Center),
            TelegraphArrow = SaveSprite("Telegraph_LaneArrow", DrawLaneArrow(), SpriteAlignment.Center),

            ArenaRoadTile = SaveSprite("Arena_RoadTile", DrawThreeLaneRoad(138, 71), SpriteAlignment.BottomCenter),
            ArenaVergeTile = SaveSprite("Arena_VergeTile", DrawGrassVerge(138, 48), SpriteAlignment.BottomCenter),
            ArenaSignBoard = SaveSprite("Arena_SignBoard", DrawRetroSignBoard(58, 16), SpriteAlignment.BottomCenter),
        };

        AssetDatabase.SaveAssets();
        return art;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(SpritesFolder))
            AssetDatabase.CreateFolder("Assets/Obstacles", "Sprites");
        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets/Obstacles", "Prefabs");
        if (!AssetDatabase.IsValidFolder(SettingsFolder))
            AssetDatabase.CreateFolder("Assets/Obstacles", "Settings");
    }

    private static Sprite SaveSprite(string name, Color[,] pixels, SpriteAlignment alignment)
    {
        string path = SpritesFolder + "/" + name + ".png";
        int w = pixels.GetLength(0);
        int h = pixels.GetLength(1);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
                tex.SetPixel(x, y, pixels[x, y]);
        }

        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = PixelsPerUnit;
        settings.spriteAlignment = (int)alignment;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.filterMode = FilterMode.Point;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        settings.wrapMode = TextureWrapMode.Clamp;
        importer.SetTextureSettings(settings);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- Pixel Grid & Outline Helpers ----------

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

    private static readonly string[] MonkeyHop1Rows =
    {
        "..........KKKK...",
        ".........KMMMMK..",
        "........KMFFKFK..",
        "........KMFFFFFK.",
        ".KK.....KMMFFFK..",
        "KMMK...KMMMKKK...",
        "K..KKKKMMMMMMK...",
        "....KMMMMMMMMK...",
        "....KMMMMMMMMK...",
        "....KMmKKKKmMK...",
        "...KMK.....KMK...",
        "..KMK.......KMK..",
        "..KK.........KK..",
    };

    private static readonly string[] MonkeyHop2Rows =
    {
        "..........KKKK...",
        ".........KMMMMK..",
        "........KMFFKFK..",
        "........KMFFFFFK.",
        "..KK....KMMFFFK..",
        ".KMMK..KMMMKKK...",
        "..KKKKKMMMMMMK...",
        "....KMMMMMMMMK...",
        "....KMMMMMMMMK...",
        "....KMmKKKKmMK...",
        ".....KMK..KMK....",
        ".....KMK..KMK....",
        ".....KK....KK....",
    };

    private static readonly string[] MonkeyPounceRows =
    {
        "...........KKKK...KK",
        "..........KMMMMK.KFK",
        ".........KMFFKFKKMMK",
        "KK.......KMFFFFFMMK.",
        "KMK.....KMMFFFKMMK..",
        ".KMK..KKMMMMKKKMK...",
        "..KKKKMMMMMMMMK.....",
        "....KMMMMMMMMMK.....",
        "...KMmKKKKKKmMK.....",
        "..KMK........KMK....",
        ".KK...........KK....",
    };

    private static readonly string[] LizardRows1 =
    {
        "..............KKKK....",
        ".............KLLLLK...",
        "KKKKK.......KLLKLLLK..",
        ".KLLLKKKKKKKLLLLLLLLKR",
        "..KLLLLLLLLLLLLLLLKK..",
        "...KKlK..KlKK.KlK.....",
        "....KK....KK...KK.....",
    };

    private static readonly string[] LizardRows2 =
    {
        "..............KKKK....",
        ".............KLLLLK.RR",
        ".KKKK.......KLLKLLLKR.",
        "KLLLLKKKKKKKLLLLLLLLK.",
        "..KLLLLLLLLLLLLLLLKK..",
        "....KlK.KlK...KlK.KlK.",
        "....KK..KK....KK..KK..",
    };

    private static readonly string[] GooseWalk1Rows =
    {
        "..........KKKK....",
        ".........KWWWWK...",
        ".........KWKWOK...",
        ".........KWWWOOOK.",
        ".........KWWWK....",
        "........KWWWK.....",
        "..KK...KWWWWK.....",
        ".KWWKKKWWWWWK.....",
        ".KWWWWWWWWWWWK....",
        ".KWWwwwwWWWWWK....",
        "..KWWWWWWWWWK.....",
        "...KKKKKKKKK......",
        "....KOOK..KOOK....",
        "...KOOOK..KOOOK...",
    };

    private static readonly string[] GooseWalk2Rows =
    {
        "..........KKKK....",
        ".........KWWWWK...",
        ".........KWKWOK...",
        ".........KWWWOOOK.",
        ".........KWWWK....",
        "........KWWWK.....",
        "..KK...KWWWWK.....",
        ".KWWKKKWWWWWK.....",
        ".KWWWWWWWWWWWK....",
        ".KWWwwwwWWWWWK....",
        "..KWWWWWWWWWK.....",
        "...KKKKKKKKK......",
        ".....KOOK.KOOK....",
        "....KOOOK..KOOK...",
    };

    private static readonly string[] GooseFlapRows =
    {
        "....KK......KKKK......",
        "...KWWK....KWWWWK..KK.",
        "..KWWWWK...KWKWOK.KWWK",
        "..KWWWWWK..KWWWOOOKWWK",
        "...KWWWWWK.KWWWK.KWWWK",
        "....KWWWWKKWWWWKKWWWK.",
        "....KWWWWWWWWWWWWWWK..",
        ".....KWWwwwwWWWWWWK...",
        ".....KWWWWWWWWWWWK....",
        "......KKKKKKKKKKK.....",
        ".......KOOK...KOOK....",
        "......KOOOK...KOOOK...",
    };

    private static readonly string[] Gosling1Rows =
    {
        ".....KKKK..",
        "....KGGGGK.",
        "....KGKGOK.",
        ".KK.KGGGGK.",
        "KGGKKGGGGK.",
        ".KGGggGGGK.",
        "..KKKKKKK..",
        "...KOK.KOK.",
    };

    private static readonly string[] Gosling2Rows =
    {
        ".....KKKK..",
        "....KGGGGK.",
        "....KGKGOK.",
        ".KK.KGGGGK.",
        "KGGKKGGGGK.",
        ".KGGggGGGK.",
        "..KKKKKKK..",
        "..KOK...KOK",
    };

    private static readonly string[] SnakeCoilRows =
    {
        "............KKKK....",
        "...........KLLLLK...",
        "..........KLLYKLLK..",
        "..........KLLLLLLKR.",
        "...KKKK....KLLlK....",
        "..KLLLLK..KLLYLK....",
        ".KLLYYLLKKLLLLK.....",
        ".KLLLLLLLLLLLKK.....",
        "..KKKKKKKKKKK.......",
    };

    private static readonly string[] SnakeStrikeRows =
    {
        "................KKKK....",
        "...............KLLLLK.RR",
        "..............KLLYKLLKR.",
        ".....KKKKKK...KLLLLLLK..",
        "...KKLLLLLLKKKLLLLKK....",
        ".KKLLYYLLYYLLLLKK.......",
        "KLLLLLLLLLLLLKK.........",
        ".KKKKKKKKKKKK...........",
    };

    private static readonly string[] ScooterSteadyRows =
    {
        "..........KKKKKK..........",
        ".........KRRRRRRK.........",
        "........KSKSSSRRRK........",
        "........KSSSSSHRRK........",
        "......KAAK.KKKKKK.........",
        "......KAAKSSRRRRKKK.......",
        "......KAAKKRRRRRCCCK......",
        ".....KAAK..KRRRRCCCK......",
        ".....KAAK..KPPPPKKK.......",
        "....KAAK...KPPPK..........",
        "....KAAK....KPPK..........",
        "...KRRRRKKKKKKKKRRRRK.....",
        "..KRAAAARRRRRRRRAAAARK....",
        "..KAKKKAKKKKKKKKAKKKAK....",
        "...KKKKK........KKKKK.....",
    };

    private static readonly string[] ScooterWeaveRows =
    {
        "..........KKKKKK..........",
        ".........KYYYYYYK.........",
        "........KSKSSSYYYK........",
        "........KSSSSSHYYK........",
        "......KAAK.KKKKKK.........",
        "......KAAKSSVVVVKKK.......",
        "......KAAKKVVVVVTTTK......",
        ".....KAAK..KVVVVTTTK......",
        ".....KAAK..KPPPPKKK.......",
        "....KAAK...KPPPK..........",
        "....KAAK....KPPK..........",
        "...KVVVVKKKKKKKKVVVVK.....",
        "..KVAAAAVVVVVVVVAAAAVK....",
        "..KAKKKAKKKKKKKKAKKKAK....",
        "...KKKKK........KKKKK.....",
    };

    private static Color[,] Grid(string[] rows, bool padOnePixel = false, int verticalBob = 0)
    {
        int rawH = rows.Length;
        int rawW = 0;
        for (int i = 0; i < rawH; i++)
            if (rows[i].Length > rawW)
                rawW = rows[i].Length;

        int pad = padOnePixel ? 1 : 0;
        var pixels = new Color[rawW + pad * 2, rawH + pad * 2 + verticalBob];
        for (int r = 0; r < rawH; r++)
        {
            string line = rows[r];
            int y = (rawH - 1 - r) + pad + verticalBob;
            for (int x = 0; x < line.Length; x++)
            {
                if (GridPalette.TryGetValue(line[x], out Color col))
                    pixels[x + pad, y] = col;
            }
        }

        return pixels;
    }

    private static void Outline(Color[,] p)
    {
        int w = p.GetLength(0);
        int h = p.GetLength(1);
        var border = new bool[w, h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (p[x, y].a > 0.05f)
                    continue;
                border[x, y] =
                    (x > 0 && p[x - 1, y].a > 0.05f) ||
                    (x < w - 1 && p[x + 1, y].a > 0.05f) ||
                    (y > 0 && p[x, y - 1].a > 0.05f) ||
                    (y < h - 1 && p[x, y + 1].a > 0.05f);
            }
        }

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (border[x, y])
                    p[x, y] = K;
            }
        }
    }

    private static void Box(Color[,] p, int x0, int y0, int x1, int y1, Color c)
    {
        int w = p.GetLength(0), h = p.GetLength(1);
        for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                p[x, y] = c;
        }
    }

    private static void Dot(Color[,] p, int x, int y, Color c)
    {
        if (x >= 0 && x < p.GetLength(0) && y >= 0 && y < p.GetLength(1))
            p[x, y] = c;
    }

    private static Color[,] DrawSolidBox(int w, int h, Color c)
    {
        var p = new Color[w, h];
        Box(p, 0, 0, w - 1, h - 1, c);
        return p;
    }

    private static Color[,] DrawLectureNote()
    {
        var p = new Color[10, 12];
        Box(p, 1, 1, 8, 10, Color.white);
        Box(p, 2, 8, 6, 8, ObstaclePalette.Slate);
        Box(p, 2, 6, 7, 6, ObstaclePalette.Slate);
        Box(p, 2, 4, 5, 4, ObstaclePalette.Slate);
        Dot(p, 7, 2, ObstaclePalette.Red);
        Dot(p, 6, 3, ObstaclePalette.Red);
        Outline(p);
        return p;
    }

    private static Color[,] DrawBougainvilleaBush(int w, int h)
    {
        var p = new Color[w, h];
        Color leafDark = ObstaclePalette.Hex(0x2D6A3E);
        Color leafMid = ObstaclePalette.Hex(0x4A934A);
        Color leafLight = ObstaclePalette.Hex(0x74C365);
        Color flower = ObstaclePalette.Bougainvillea;
        Color flowerLight = ObstaclePalette.Hex(0xFF75B5);

        for (int x = 2; x < w - 2; x++)
        {
            float nx = (x - w * 0.5f) / (w * 0.46f);
            int maxH = Mathf.RoundToInt((h - 3) * Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx)));
            maxH += (x * 7 % 3) - 1;
            for (int y = 1; y <= Mathf.Min(h - 3, maxH); y++)
            {
                Color c = y < 4 ? leafDark : (y > maxH - 3 ? leafLight : leafMid);
                if (((x * 13 + y * 29) % 17) == 0 && y > 4)
                    c = flower;
                else if (((x * 19 + y * 11) % 23) == 0 && y > 5)
                    c = flowerLight;
                p[x, y] = c;
            }
        }

        // Dark interior alcove where blinking viper eyes glint
        Box(p, w / 2 - 4, 4, w / 2 + 3, 7, ObstaclePalette.Hex(0x16291D));
        Outline(p);
        return p;
    }

    private static Color[,] DrawBlinkingViperEyes()
    {
        var p = new Color[10, 5];
        Box(p, 1, 1, 3, 3, ObstaclePalette.Yellow);
        Dot(p, 2, 2, K);
        Box(p, 6, 1, 8, 3, ObstaclePalette.Yellow);
        Dot(p, 7, 2, K);
        return p;
    }

    private static Color[,] DrawDurian(int w, int h)
    {
        var p = new Color[w, h];
        // Stem
        Box(p, 7, 13, 8, 15, ObstaclePalette.Hex(0x6E4726));
        for (int x = 2; x <= 13; x++)
        {
            for (int y = 2; y <= 12; y++)
            {
                float dx = (x - 7.5f) / 5.5f;
                float dy = (y - 7f) / 5.2f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    bool spike = ((x + y) % 2 == 0);
                    p[x, y] = spike ? ObstaclePalette.DurianShell : ObstaclePalette.DurianDark;
                }
            }
        }

        // Outer spikes
        Dot(p, 1, 7, ObstaclePalette.DurianShell);
        Dot(p, 14, 7, ObstaclePalette.DurianShell);
        Dot(p, 7, 1, ObstaclePalette.DurianShell);
        Dot(p, 3, 11, ObstaclePalette.Yellow);
        Dot(p, 11, 10, ObstaclePalette.Yellow);
        Outline(p);
        return p;
    }

    private static Color[,] DrawOvalShadow(int w, int h)
    {
        var p = new Color[w, h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                float dx = (x - (w - 1) * 0.5f) / (w * 0.48f);
                float dy = (y - (h - 1) * 0.5f) / (h * 0.48f);
                float d = dx * dx + dy * dy;
                if (d <= 1f)
                    p[x, y] = new Color(0.06f, 0.06f, 0.12f, d < 0.6f ? 0.65f : 0.38f);
            }
        }

        return p;
    }

    private static Color[,] DrawDustPuff()
    {
        var p = new Color[7, 6];
        Box(p, 1, 1, 5, 4, ObstaclePalette.Cream);
        Dot(p, 3, 5, Color.white);
        Dot(p, 0, 2, ObstaclePalette.Cream);
        Dot(p, 6, 2, ObstaclePalette.Cream);
        return p;
    }

    private static Color[,] DrawWaterDrop()
    {
        var p = new Color[5, 6];
        Dot(p, 2, 4, ObstaclePalette.PuddleHighlight);
        Box(p, 1, 1, 3, 3, ObstaclePalette.PuddleSurface);
        Dot(p, 1, 3, Color.white);
        Outline(p);
        return p;
    }

    private static Color[,] DrawPuddle(int w, int h, int frame)
    {
        var p = new Color[w, h];
        for (int x = 1; x < w - 1; x++)
        {
            for (int y = 1; y < h - 1; y++)
            {
                float dx = (x - w * 0.5f + Mathf.Sin(y * 0.9f) * 1.4f) / (w * 0.44f);
                float dy = (y - h * 0.5f) / (h * 0.42f);
                float r2 = dx * dx + dy * dy;
                if (r2 <= 1f)
                    p[x, y] = r2 > 0.72f ? ObstaclePalette.PuddleDeep : ObstaclePalette.PuddleSurface;
            }
        }

        // Animated shimmer bars & raindrop ripple ring
        int shift = frame * 3;
        Box(p, 7 + shift, 6, 12 + shift, 6, ObstaclePalette.PuddleHighlight);
        Box(p, 15 - shift, 4, 19 - shift, 4, ObstaclePalette.PuddleHighlight);
        Dot(p, 21, 7 - frame, Color.white);
        Outline(p);
        return p;
    }

    private static Color[,] DrawRainStreak()
    {
        var p = new Color[3, 11];
        for (int y = 0; y < 11; y++)
        {
            float a = Mathf.Lerp(0.95f, 0.25f, y / 10f);
            p[1, y] = new Color(0.80f, 0.94f, 1f, a);
        }

        p[1, 0] = Color.white;
        return p;
    }

    private static Color[,] DrawRainSplash(int frame)
    {
        var p = new Color[9, 5];
        Color c = ObstaclePalette.PuddleHighlight;
        if (frame == 0)
        {
            Box(p, 3, 0, 5, 0, c);
            Dot(p, 2, 1, c);
            Dot(p, 6, 1, c);
            Dot(p, 4, 2, Color.white);
        }
        else
        {
            Dot(p, 1, 2, c);
            Dot(p, 7, 2, c);
            Dot(p, 3, 3, Color.white);
            Dot(p, 5, 3, Color.white);
            Box(p, 2, 0, 6, 0, ObstaclePalette.RainMid);
        }

        return p;
    }

    private static Color[,] DrawCampusShelter(int w, int h)
    {
        var p = new Color[w, h];
        Color pillar = ObstaclePalette.Hex(0xEDE7DA);
        Color pillarShade = ObstaclePalette.Hex(0xC5BEB0);
        Color glass = ObstaclePalette.Hex(0x5282A8, 0.78f);
        Color glassHighlight = ObstaclePalette.Hex(0x9FD0F5, 0.85f);
        Color roof = ObstaclePalette.Terracotta;
        Color roofDark = ObstaclePalette.Hex(0xA33424);
        Color bench = ObstaclePalette.Hex(0x8B5A2B);

        // Pillars
        Box(p, 5, 1, 8, 25, pillar);
        Box(p, 8, 1, 8, 25, pillarShade);
        Box(p, w - 9, 1, w - 6, 25, pillar);
        Box(p, w - 6, 1, w - 6, 25, pillarShade);

        // Back glass rain shield & wooden waiting bench
        Box(p, 10, 5, w - 11, 22, glass);
        for (int x = 13; x < w - 14; x += 7)
            Box(p, x, 7, x + 1, 20, glassHighlight);
        Box(p, 14, 6, w - 15, 8, bench);
        Box(p, 16, 1, 17, 5, pillarShade);
        Box(p, w - 18, 1, w - 17, 5, pillarShade);

        // White beam & XMUM Minnan terracotta pitched shelter roof with upturned swallow-tail eaves!
        Box(p, 3, 25, w - 4, 27, pillar);
        Box(p, 19, 26, w - 20, 26, ObstaclePalette.ShelterTeal);
        for (int row = 0; row < 8; row++)
        {
            int left = 1 + row * 2;
            int right = w - 2 - row * 2;
            Box(p, left, 28 + row, right, 28 + row, row % 2 == 0 ? roof : roofDark);
        }

        // Swallow-tail upturned roof tips
        Dot(p, 1, 30, roof);
        Dot(p, 0, 31, roof);
        Dot(p, w - 2, 30, roof);
        Dot(p, w - 1, 31, roof);

        Outline(p);
        return p;
    }

    private static Color[,] DrawAlertBadge()
    {
        var p = new Color[11, 13];
        Box(p, 2, 2, 8, 10, ObstaclePalette.Yellow);
        Box(p, 3, 3, 7, 9, ObstaclePalette.Red);
        // White '!' mark
        Box(p, 5, 6, 5, 9, Color.white);
        Dot(p, 5, 4, Color.white);
        Outline(p);
        return p;
    }

    private static Color[,] DrawLaneArrow()
    {
        var p = new Color[16, 11];
        for (int i = 0; i < 4; i++)
        {
            Box(p, 2 + i, 5 - i, 4 + i, 5 + i, ObstaclePalette.Orange);
            Box(p, 9 + i, 5 - i, 11 + i, 5 + i, ObstaclePalette.Red);
        }

        Outline(p);
        return p;
    }

    private static Color[,] DrawThreeLaneRoad(int w, int h)
    {
        var p = new Color[w, h];
        Color asphalt = ObstaclePalette.Hex(0x4A4E69);
        Color asphaltDark = ObstaclePalette.Hex(0x3F4360);
        Color paver = ObstaclePalette.Hex(0xC8553D);
        Color paverDark = ObstaclePalette.Hex(0x9E412E);
        Color kerb = ObstaclePalette.Hex(0xE8E4D8);

        for (int x = 0; x < w; x++)
        {
            // Front red-brick campus footpath
            for (int y = 0; y < 12; y++)
                p[x, y] = (y % 4 == 0 || (x + (y / 4) * 3) % 6 == 0) ? paverDark : paver;

            p[x, 12] = K;
            p[x, 13] = kerb;
            p[x, 14] = K;

            // 3-lane asphalt roadway (rows 15..57)
            for (int y = 15; y <= 57; y++)
            {
                bool laneDash = (y == 29 || y == 43) && (x % 18 < 10);
                p[x, y] = laneDash ? ObstaclePalette.Cream : ((x * 7 + y * 13) % 19 == 0 ? asphaltDark : asphalt);
            }

            p[x, 58] = K;
            p[x, 59] = kerb;
            // Upper red-brick campus walkway
            for (int y = 60; y < h - 1; y++)
                p[x, y] = (y % 4 == 0 || (x + (y / 4) * 3) % 6 == 0) ? paverDark : paver;
            p[x, h - 1] = K;
        }

        return p;
    }

    private static Color[,] DrawGrassVerge(int w, int h)
    {
        var p = new Color[w, h];
        Color grass = ObstaclePalette.Hex(0x5BAA4A);
        Color grassDark = ObstaclePalette.Hex(0x4A8F3E);
        Color grassLight = ObstaclePalette.Hex(0x7CC45E);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                int hash = (x * 37 + y * 91) & 31;
                p[x, y] = hash == 0 ? grassLight : (hash < 7 ? grassDark : grass);
            }
        }

        return p;
    }

    private static Color[,] DrawRetroSignBoard(int w, int h)
    {
        var p = new Color[w, h];
        Box(p, 6, 0, 8, 4, ObstaclePalette.Hex(0x6E4726));
        Box(p, w - 9, 0, w - 7, 4, ObstaclePalette.Hex(0x6E4726));
        Box(p, 2, 4, w - 3, h - 3, ObstaclePalette.Slate);
        Box(p, 3, h - 4, w - 4, h - 3, ObstaclePalette.Terracotta);
        Outline(p);
        return p;
    }

    private static Color[,] DrawSecurityBuggy(int w, int h, int frame)
    {
        var p = new Color[w, h];
        Color bodyWhite = ObstaclePalette.GooseWhite;
        Color bodyShade = ObstaclePalette.GooseShade;
        Color navyStripe = ObstaclePalette.Hex(0x1D3557);
        Color guardSuit = ObstaclePalette.Hex(0x23395B);
        Color skin = ObstaclePalette.Hex(0xF2B48A);
        Color tire = ObstaclePalette.Hex(0x222236);
        Color rim = ObstaclePalette.Hex(0x9BA4B5);
        Color glass = ObstaclePalette.Hex(0x9FD0F5, 0.85f);
        Color headlight = ObstaclePalette.Hex(0xFFF3B0);
        Color beaconBright = frame == 0 ? ObstaclePalette.Yellow : ObstaclePalette.Orange;
        Color beaconDim = frame == 0 ? ObstaclePalette.Orange : ObstaclePalette.Hex(0x9E412E);

        int bob = frame == 1 ? 1 : 0;

        // Lower golf-cart chassis & navy SECURITY stripe (facing left)
        Box(p, 4, 4 + bob, 31, 9 + bob, bodyWhite);
        Box(p, 4, 4 + bob, 31, 5 + bob, bodyShade);
        Box(p, 6, 6 + bob, 29, 7 + bob, navyStripe);
        // Gold badge accent on door
        Box(p, 15, 6 + bob, 17, 7 + bob, ObstaclePalette.Yellow);

        // Rear cargo box & bumper
        Box(p, 27, 9 + bob, 32, 11 + bob, bodyShade);
        Box(p, 31, 4 + bob, 33, 6 + bob, navyStripe);

        // Front hood, bumper & glowing twin headlights on left nose
        Box(p, 3, 7 + bob, 10, 10 + bob, bodyWhite);
        Box(p, 2, 6 + bob, 4, 8 + bob, headlight);
        Dot(p, 2, 7 + bob, Color.white);

        // Security officer seated inside cab (cap + uniform + hands on steering wheel)
        Box(p, 16, 10 + bob, 20, 13 + bob, guardSuit);
        Box(p, 15, 14 + bob, 19, 16 + bob, skin);
        Box(p, 14, 16 + bob, 20, 17 + bob, navyStripe);
        Dot(p, 14, 16 + bob, ObstaclePalette.Yellow);
        // Steering column & hands
        Box(p, 11, 10 + bob, 12, 12 + bob, tire);
        Box(p, 12, 12 + bob, 15, 12 + bob, skin);

        // Seat backrest
        Box(p, 22, 10 + bob, 24, 13 + bob, tire);

        // Windshield & roof canopy pillars
        Box(p, 9, 10 + bob, 10, 17 + bob, glass);
        Box(p, 25, 10 + bob, 26, 17 + bob, bodyShade);
        Box(p, 8, 17 + bob, 28, 18 + bob, bodyWhite);
        Box(p, 9, 17 + bob, 27, 17 + bob, navyStripe);

        // Rotating amber security roof beacon
        Box(p, 16, 19 + bob, 18, 20 + bob, frame == 0 ? beaconBright : beaconDim);
        Box(p, 19, 19 + bob, 21, 20 + bob, frame == 1 ? beaconBright : beaconDim);

        // Front & rear rubber tires (grounded at y = 1..6)
        DrawBuggyWheel(p, 9, 3, tire, rim, frame);
        DrawBuggyWheel(p, 26, 3, tire, rim, frame);

        Outline(p);
        return p;
    }

    private static void DrawBuggyWheel(Color[,] p, int cx, int cy, Color tire, Color rim, int frame)
    {
        for (int dx = -3; dx <= 3; dx++)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                if (dx * dx + dy * dy <= 10)
                    Dot(p, cx + dx, cy + dy, tire);
            }
        }

        Dot(p, cx, cy, rim);
        if (frame == 0)
        {
            Dot(p, cx - 1, cy, Color.white);
            Dot(p, cx + 1, cy, rim);
        }
        else
        {
            Dot(p, cx, cy + 1, Color.white);
            Dot(p, cx, cy - 1, rim);
        }
    }

    private static Color[,] DrawHeadlightBeam(int w, int h)
    {
        // Pivot is RightCenter (x = w - 1, y = h / 2): warm dithered pixel cone expanding right -> left
        var p = new Color[w, h];
        float midY = (h - 1) * 0.5f;
        for (int x = 0; x < w; x++)
        {
            // t = 0 at right origin (bright narrow lamp), t = 1 at far left tip (wide soft fade)
            float t = 1f - (x / (float)(w - 1));
            float halfSpan = Mathf.Lerp(2.0f, midY - 0.5f, t);
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y - midY);
                if (dy > halfSpan)
                    continue;

                float edgeFactor = 1f - (dy / Mathf.Max(0.5f, halfSpan));
                float distFactor = 1f - t * 0.82f;
                float intensity = distFactor * Mathf.Lerp(0.55f, 1f, edgeFactor);

                // Pixel-stepped ordered dithering near cone outer/far edges so it stays 100% retro 12-PPU
                bool checker = ((x + y) & 1) == 0;
                bool sparse = ((x & 1) == 0) && ((y & 1) == 0);
                if (t > 0.78f && !sparse)
                    continue;
                if ((t > 0.48f || edgeFactor < 0.35f) && !checker)
                    continue;

                Color warm = t < 0.25f
                    ? Color.Lerp(Color.white, ObstaclePalette.Yellow, t * 2.5f)
                    : Color.Lerp(ObstaclePalette.Yellow, ObstaclePalette.Orange, (t - 0.25f) * 0.6f);
                warm.a = Mathf.Clamp(intensity * 0.78f, 0.14f, 0.82f);
                p[x, y] = warm;
            }
        }

        return p;
    }
}
