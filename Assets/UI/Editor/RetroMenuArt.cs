using System;
using System.Collections.Generic;
using UnityEngine;

// The main menu scenery: the real main entrance of Xiamen University Malaysia in pixel art, drawn from
// photos of the campus (used only to look at; every pixel here is our own drawing):
//  - the fountain with the dark granite name wall and gold lettering, between two white gate pavilions,
//  - the big tower with its two-tier red roof (at night its pillars are lit and a blue band glows),
//  - the A-blocks with white gables, the round D6 building with its slim columns,
//  - the white and red-brick LY residence towers, the hills and the power pylon behind the campus.
// Each layer is drawn once with a few "key" colours and then graded into morning, sunset and night.
public sealed partial class RetroPixelArt
{
    public const float MenuScale = 3f;                  // one art pixel = 3 canvas units
    public const int MenuWidth = 960;
    private const int MenuMiddle = MenuWidth / 2;

    // Key colours: they only exist while drawing and become something else in each time of day.
    private static readonly Color KeyWindow = new Color(1f, 0f, 1f), KeyLitWindow = new Color(1f, 0f, 0.5f);
    private static readonly Color KeyPillar = new Color(0.5f, 0f, 1f), KeyBand = new Color(0f, 1f, 0.5f);
    private static readonly Color KeyLamp = new Color(0f, 1f, 1f), KeyGold = new Color(0.5f, 1f, 0f);
    private static readonly Color KeyCanteen = new Color(1f, 0.5f, 0f);

    private static readonly Dictionary<Color, Color[]> Keys = new Dictionary<Color, Color[]>
    {
        { KeyWindow, new[] { RetroPalette.Hex(0x3F5F86), RetroPalette.Hex(0x4A3F66), RetroPalette.Hex(0x1A2142) } },
        { KeyLitWindow, new[] { RetroPalette.Hex(0x5C86B0), RetroPalette.Hex(0xFFC766), RetroPalette.Hex(0xFFD98A) } },
        { KeyPillar, new[] { RetroPalette.Hex(0xF2E6C8), RetroPalette.Hex(0xF0B79A), RetroPalette.Hex(0xF2C960) } },
        { KeyBand, new[] { RetroPalette.Hex(0xD9C9A3), RetroPalette.Hex(0x8A5C9E), RetroPalette.Hex(0x3C50FF) } },
        { KeyLamp, new[] { RetroPalette.Hex(0xF4E9C9), RetroPalette.Hex(0xFFE08A), RetroPalette.Hex(0xFFF1B8) } },
        { KeyGold, new[] { RetroPalette.Hex(0xE0B040), RetroPalette.Hex(0xFFC24A), RetroPalette.Hex(0xFFD35A) } },
        { KeyCanteen, new[] { RetroPalette.Hex(0x8A6A58), RetroPalette.Hex(0xF2A654), RetroPalette.Hex(0xFFC266) } },
    };

    public sealed class MenuArt
    {
        public Texture2D[] Sky, Hills, Residences, Buildings, Plaza, Road;      // morning, sunset, night
        public Sprite Sun, Moon, Glow, Plane, Bus, Cat, MonkeySit;
        public Sprite[] Clouds, Jet, Palm, Flag, XmumFlag;
        public Sprite[][] Walkers;
    }

    public static MenuArt LoadMenuArt()
    {
        MakeoverArt campus = LoadMakeoverArt(LoadLevelArt());           // the same people and animals as in Level 1
        var art = new MenuArt
        {
            Sky = new[]
            {
                SaveTexture("Campus Sky Morning", DrawMenuSky(0), false), SaveTexture("Campus Sky Sunset", DrawMenuSky(1), false),
                SaveTexture("Campus Sky Night", DrawMenuSky(2), false),
            },
            Hills = Graded("Campus Hills", DrawMenuHills()),
            Residences = Graded("Campus Residences", DrawMenuResidences()),
            Buildings = Graded("Campus Buildings", DrawMenuBuildings()),
            Plaza = Graded("Campus Plaza", DrawMenuPlaza()),
            Road = Graded("Campus Road", DrawMenuRoad()),
            Sun = SaveSprite("Campus Sun", DrawDisc(30, RetroPalette.Hex(0xFFF0B0), RetroPalette.Hex(0xFFD23F))),
            Moon = SaveSprite("Campus Moon", DrawMoon(24)),
            Glow = SaveSprite("Campus Glow", DrawGlow(30)),
            Plane = SaveSprite("Banner Plane", DrawPlane()),
            Bus = SaveSprite("Menu Bus", DrawCampusBus(92, 36)),
            Cat = campus.Cat,
            MonkeySit = campus.MonkeySit,
            Walkers = campus.Walkers,
            Flag = new[] { SaveSprite("Menu Flag 1", DrawFlag(0)), SaveSprite("Menu Flag 2", DrawFlag(1)), SaveSprite("Menu Flag 3", DrawFlag(2)) },
        };
        art.XmumFlag = new[] { SaveSprite("XMUM Flag 1", BlueFlag(0)), SaveSprite("XMUM Flag 2", BlueFlag(1)), SaveSprite("XMUM Flag 3", BlueFlag(2)) };
        art.Clouds = new[]
        {
            SaveSprite("Campus Cloud 1", DrawFluffyCloud(84, 26, 4)), SaveSprite("Campus Cloud 2", DrawFluffyCloud(58, 19, 9)),
            SaveSprite("Campus Cloud 3", DrawFluffyCloud(40, 13, 17)),
        };
        art.Jet = new[] { SaveSprite("Fountain 1", DrawJet(0)), SaveSprite("Fountain 2", DrawJet(1)), SaveSprite("Fountain 3", DrawJet(2)) };
        art.Palm = new[] { SaveSprite("Fan Palm 1", DrawFanPalm(0)), SaveSprite("Fan Palm 2", DrawFanPalm(1)) };
        return art;
    }

    // ---------- Time of day ----------

    private static Texture2D[] Graded(string name, Color[,] drawing)
    {
        string[] times = { " Morning", " Sunset", " Night" };
        var result = new Texture2D[3];
        for (int time = 0; time < 3; time++)
        {
            int w = drawing.GetLength(0), h = drawing.GetLength(1);
            var p = new Color[w, h];
            for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                p[x, y] = Grade(drawing[x, y], time);
            result[time] = SaveTexture(name + times[time], p, false);
        }

        return result;
    }

    private static Color Grade(Color c, int time)
    {
        if (c.a <= 0f)
            return Clear;
        if (Keys.TryGetValue(c, out Color[] versions))
            return versions[time];
        float a = c.a;
        if (time == 1)
            c = Color.Lerp(new Color(c.r, c.g * 0.8f, c.b * 0.78f), RetroPalette.Hex(0xB4506E), 0.16f);
        else if (time == 2)
            c = Color.Lerp(new Color(c.r * 0.34f, c.g * 0.38f, c.b * 0.62f), RetroPalette.Hex(0x161C42), 0.2f);
        c.a = a;
        return c;
    }

    // ---------- Sky ----------

    private static Color[,] DrawMenuSky(int time)
    {
        int[][] all =
        {
            new[] { 0xFFE7BD, 0xFFDDB0, 0xD8E6DC, 0xB4DCEC, 0x93CBEA, 0x74B5E4, 0x589CDB, 0x4386CF },
            new[] { 0xFFC861, 0xFFA552, 0xFB7F5E, 0xDE5F78, 0xA94E8E, 0x73479A, 0x4A4292, 0x333A7C },
            new[] { 0x3A4478, 0x2E3869, 0x242D5B, 0x1C254F, 0x161E43, 0x111838, 0x0D132E, 0x0A0F26 },
        };
        const int w = 640, h = 360, horizon = 100;
        var p = new Color[w, h];
        int[] bands = all[time];
        float bandHeight = (h - horizon) / (float)bands.Length;
        for (int y = 0; y < h; y++)
        {
            float at = Mathf.Max(0f, (y - horizon) / bandHeight);
            int band = Mathf.Min(bands.Length - 1, (int)at);
            float into = at - band;
            for (int x = 0; x < w; x++)
            {
                bool dither = band < bands.Length - 1 &&
                              (into > 0.88f ? (x + y) % 2 == 0 : into > 0.74f && x % 4 == (y % 2) * 2 && y % 2 == 0);
                p[x, y] = RetroPalette.Hex(bands[dither ? band + 1 : band]);
            }
        }

        // Long thin evening clouds, like the real sunsets over the campus.
        if (time == 1)
            for (int i = 0; i < 26; i++)
            {
                int cy = 118 + Noise(i, 4) % 170, cx = Noise(i, 9) % w, half = 22 + Noise(i, 2) % 60;
                for (int x = -half; x <= half; x++)
                for (int t = 0; t <= 2; t++)
                {
                    float reach = half * (1f - t * 0.3f);
                    if (Mathf.Abs(x) > reach)
                        continue;
                    Color under = p[((cx + x) % w + w) % w, cy + t];
                    SetWrapped(p, cx + x, cy + t, Color.Lerp(under, RetroPalette.Hex(t == 0 ? 0xFFD08A : 0x7A3F7E), t == 0 ? 0.5f : 0.3f));
                }
            }
        return p;
    }

    private static Color[,] DrawDisc(int size, Color light, Color rim)
    {
        var p = new Color[size, size];
        float c = (size - 1) / 2f;
        for (int x = 0; x < size; x++)
        for (int y = 0; y < size; y++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            if (d <= c + 0.2f)
                p[x, y] = d > c - 3f ? rim : light;
        }

        return p;
    }

    private static Color[,] DrawMoon(int size)
    {
        Color[,] p = DrawDisc(size, RetroPalette.Hex(0xF3F0DC), RetroPalette.Hex(0xF3F0DC));
        Color crater = RetroPalette.Hex(0xCFCBB8);
        foreach ((int cx, int cy, int r) in new[] { (8, 14, 3), (15, 8, 2), (16, 17, 2), (7, 6, 1) })
            for (int x = -r; x <= r; x++)
            for (int y = -r; y <= r; y++)
                if (x * x + y * y <= r * r && p[cx + x, cy + y].a > 0f)
                    p[cx + x, cy + y] = crater;
        return p;
    }

    private static Color[,] DrawFluffyCloud(int w, int h, int seed)
    {
        var p = new Color[w, h];
        Color light = RetroPalette.Hex(0xFFFFFF), body = RetroPalette.Hex(0xEAF1FA), shade = RetroPalette.Hex(0xC3D2E8);
        var puffs = new List<(float x, float r)>();
        for (int i = 0; i < 7; i++)
        {
            float t = (i + 0.5f) / 7f;
            float size = Mathf.Sin(t * Mathf.PI);
            puffs.Add((w * (0.08f + 0.84f * t), Mathf.Max(3f, (h - 2) * (0.35f + 0.6f * size) * (0.8f + Noise(i, seed) % 20 / 100f))));
        }

        for (int x = 0; x < w; x++)
        {
            float top = 0f;
            foreach ((float cx, float r) in puffs)
                if (Mathf.Abs(x - cx) <= r)
                    top = Mathf.Max(top, Mathf.Sqrt(r * r - (x - cx) * (x - cx)));
            int rows = Mathf.Min(h - 1, Mathf.RoundToInt(top));
            for (int y = 0; y <= rows && top > 1f; y++)
                p[x, y] = y < 3 || (y < 5 && (x + y) % 2 == 0) ? shade : y > rows - 3 ? light : body;
        }

        return p;
    }

    // ---------- Background: hills, pylon, residences ----------

    private static Color[,] DrawMenuHills()
    {
        const int w = MenuWidth, h = 92;
        var p = new Color[w, h];
        Color far = RetroPalette.Hex(0x8FA9CF), farTop = RetroPalette.Hex(0xA7BDDC);
        Color mid = RetroPalette.Hex(0x6F9C8B), near = RetroPalette.Hex(0x4F8F56), nearDark = RetroPalette.Hex(0x3F7A48);
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)w * Mathf.PI * 2f;
            int a = 66 + Mathf.RoundToInt(11f * Mathf.Sin(u * 2f + 0.6f) + 6f * Mathf.Sin(u * 5f));
            int b = 48 + Mathf.RoundToInt(8f * Mathf.Sin(u * 3f + 2f) + 4f * Mathf.Sin(u * 8f));
            int c = 32 + Mathf.RoundToInt(5f * Mathf.Sin(u * 4f + 1f)) + Mathf.Abs(x % 9 - 4) / 2 + Noise(x / 9, 3) % 3;
            for (int y = 0; y < h; y++)
                p[x, y] = y <= c ? (y < c - 8 || (x + y) % 2 == 0 && y < c - 4 ? nearDark : near)
                    : y <= b ? mid : y <= a ? (y >= a - 1 ? farTop : far) : Clear;
        }

        // The power pylon on the horizon, visible from all over the real campus.
        Color steel = RetroPalette.Hex(0x5E6E8C);
        int px = MenuMiddle - 20;
        for (int y = 46; y < 91; y++)
        {
            int half = Mathf.Max(1, (90 - y) / 7);
            Dot(p, px - half, y, steel);
            Dot(p, px + half, y, steel);
            if (y % 6 < 3)
                Dot(p, px - half + (y % 6) * half * 2 / 3, y, steel);
        }

        foreach ((int y, int half) in new[] { (72, 9), (79, 7), (86, 5) })
            Box(p, px - half, y, px + half, y, steel);
        return p;
    }

    // Little 3x5 numbers for the residence blocks.
    private static readonly Dictionary<char, string[]> Digits = new Dictionary<char, string[]>
    {
        { '2', new[] { "###", "..#", "###", "#..", "###" } }, { '5', new[] { "###", "#..", "###", "..#", "###" } },
        { '6', new[] { "###", "#..", "###", "#.#", "###" } }, { '7', new[] { "###", "..#", "..#", ".#.", ".#." } },
    };

    private static Color[,] DrawMenuResidences()
    {
        var p = new Color[MenuWidth, 150];
        ResidenceTower(p, MenuMiddle - 420, 104, '7');
        ResidenceTower(p, MenuMiddle - 250, 112, '6');
        ResidenceTower(p, MenuMiddle - 84, 118, '5');
        ResidenceTower(p, MenuMiddle + 286, 116, '2');
        ResidenceTower(p, MenuMiddle + 392, 106, '6');
        return p;
    }

    // LY residence: white upper floors on a red-brick base, stepped sides, a red roof crown on struts.
    private static void ResidenceTower(Color[,] p, int x0, int height, char number)
    {
        const int w = 62;
        Color white = RetroPalette.Hex(0xE9ECF0), shade = RetroPalette.Hex(0xC2CAD6), line = RetroPalette.Hex(0xD2D8E0);
        int side = height - 22, middle = height - 10, brickTop = height / 3;
        for (int x = 0; x < w; x++)
        {
            int top = x >= 17 && x <= 44 ? middle : x >= 9 && x <= 52 ? side + 5 : side;
            for (int y = 0; y <= top; y++)
            {
                bool brick = y < brickTop;
                Color c = brick ? (y % 2 == 0 && (x + y) % 4 == 0 ? BrickDark : Brick) : x > 50 ? shade : white;
                if (y % 8 == 7)
                    c = brick ? WhiteShade : line;
                p[x0 + x, y] = c;
            }
        }

        for (int y = 3; y < middle - 3; y += 4)
        {
            foreach (int x in new[] { 4, 12, 20, 28, 36, 47, 55 })
            {
                bool core = x == 12 || x == 28 || x == 47;
                if (y > (x >= 17 && x <= 44 ? middle : side) - 6)
                    continue;
                Color glass = Noise(x + x0, y) % 4 == 0 ? KeyLitWindow : KeyWindow;
                Box(p, x0 + x, y, x0 + x + (core ? 4 : 2), y + (core ? 2 : 1), glass);
            }
        }

        // Arched window at the top, red struts and roof.
        Box(p, x0 + 27, middle - 9, x0 + 34, middle - 3, KeyWindow);
        Box(p, x0 + 28, middle - 2, x0 + 33, middle - 2, KeyWindow);
        for (int i = 0; i < 9; i++)
            Box(p, x0 + 8 + i * 2, middle + 1 + i, x0 + w - 9 - i * 2, middle + 1 + i, i % 3 == 2 ? RoofDark : Roof);
        foreach (int s in new[] { 10, 13, 48, 51 })
            Box(p, x0 + s, side + 5, x0 + s, middle, Roof);
        string[] digit = Digits[number];
        for (int r = 0; r < 5; r++)
        for (int c = 0; c < 3; c++)
            if (digit[r][c] == '#')
                p[x0 + 54 + c, side - 4 - r] = RetroPalette.Hex(0x3A4256);
        OutlineRegion(p, x0 - 1, 0, x0 + w, height + 1);
    }

    private static void OutlineRegion(Color[,] p, int x0, int y0, int x1, int y1)
    {
        x0 = Mathf.Max(0, x0);
        x1 = Mathf.Min(p.GetLength(0) - 1, x1);
        y1 = Mathf.Min(p.GetLength(1) - 1, y1);
        var part = new Color[x1 - x0 + 1, y1 - y0 + 1];
        for (int x = x0; x <= x1; x++)
        for (int y = y0; y <= y1; y++)
            part[x - x0, y - y0] = p[x, y];
        Outline(part);
        for (int x = x0; x <= x1; x++)
        for (int y = y0; y <= y1; y++)
            p[x, y] = part[x - x0, y - y0];
    }

    private static void Stamp(Color[,] target, Color[,] part, int x0, int y0)
    {
        for (int x = 0; x < part.GetLength(0); x++)
        for (int y = 0; y < part.GetLength(1); y++)
            if (part[x, y].a > 0f)
                Dot(target, x0 + x, y0 + y, part[x, y]);
    }

    // ---------- Main buildings ----------

    private static Color[,] DrawMenuBuildings()
    {
        var p = new Color[MenuWidth, 150];
        Color[,] gable = DrawGableBlock();
        Stamp(p, gable, MenuMiddle - 392, 0);
        Stamp(p, gable, MenuMiddle - 252, 0);
        Stamp(p, gable, MenuMiddle - 112, 0);
        Stamp(p, gable, MenuMiddle - 26, 0);
        Stamp(p, DrawMainTower(), MenuMiddle + 100, 0);
        Stamp(p, DrawCanteenD6(), MenuMiddle + 292, 0);
        return p;
    }

    // The main tower (A1 side of the entrance): rows of windows between cream pillars, a tall arch in the
    // middle, the light band under the eaves and the wide two-tier roof with a white ridge.
    private static Color[,] DrawMainTower()
    {
        const int w = 184;
        var p = new Color[w, 146];
        Color spandrel = RetroPalette.Hex(0xCDBB95);

        void Block(int l, int r, int top)
        {
            Box(p, l, 0, r, top, Wall);
            for (int x = l; x + 10 <= r + 1; x += 12)
            {
                Box(p, x, 8, x + 3, top - 2, KeyPillar);
                Box(p, x + 3, 8, x + 3, top - 2, WallShade);
                for (int y = 10; y + 7 < top; y += 10)
                {
                    Color glass = Noise(x, y) % 3 == 0 ? KeyLitWindow : KeyWindow;
                    Box(p, x + 4, y, x + 10, y + 6, glass);
                    Box(p, x + 7, y, x + 7, y + 6, RetroPalette.Hex(0x6E5A48));
                    Box(p, x + 4, y + 7, x + 10, y + 9, spandrel);
                }
            }

            Box(p, l, top - 1, r, top, White);
        }

        Block(2, 25, 84);                                   // lower end bays
        Block(158, 181, 84);
        Block(20, 163, 102);

        // Tall glass arch in the middle.
        Box(p, 76, 30, 107, 88, White);
        Box(p, 79, 30, 104, 82, KeyWindow);
        for (int i = 0; i < 5; i++)
            Box(p, 80 + i, 83 + i, 103 - i, 83 + i, KeyWindow);
        for (int y = 36; y <= 80; y += 7)
            Box(p, 79, y, 104, y, KeyLitWindow);
        foreach (int x in new[] { 85, 91, 98 })
            Box(p, x, 30, x, 84, RetroPalette.Hex(0x7A6A54));
        Box(p, 88, 84, 95, 92, RetroPalette.Hex(0x3A3A4C));                            // round crest
        Box(p, 90, 86, 93, 90, KeyGold);

        // Entrance portico with round columns.
        Box(p, 60, 0, 123, 22, Wall);
        for (int x = 66; x <= 112; x += 12)
        {
            Box(p, x, 0, x + 6, 13, KeyLitWindow);
            Box(p, x + 1, 14, x + 5, 14, KeyLitWindow);
        }

        for (int x = 61; x <= 121; x += 12)
        {
            Box(p, x, 0, x + 3, 20, White);
            Box(p, x + 3, 0, x + 3, 20, WhiteShade);
        }

        Box(p, 56, 21, 127, 25, White);
        Box(p, 56, 21, 127, 21, WhiteShade);

        // Glowing band, lower roof, set-back top floor, upper roof.
        Box(p, 18, 103, 165, 107, KeyBand);
        for (int x = 18; x <= 165; x += 6)
            Box(p, x, 103, x, 107, RetroPalette.Hex(0x6E5A48));
        RoofRows(p, 108, 9, i => 8 + i * 2, i => 175 - i * 2);
        Box(p, 4, 110, 8, 110, Roof);
        Box(p, 2, 111, 5, 111, Roof);
        Box(p, 175, 110, 179, 110, Roof);
        Box(p, 178, 111, 181, 111, Roof);
        Box(p, 34, 117, 149, 121, RetroPalette.Hex(0x4E3A34));
        for (int x = 36; x <= 146; x += 7)
            Box(p, x, 118, x + 3, 120, KeyLitWindow);
        RoofRows(p, 122, 14, i => 28 + i * 2, i => 155 - i * 2);
        Box(p, 23, 124, 28, 124, Roof);
        Box(p, 20, 125, 24, 125, Roof);
        Box(p, 155, 124, 160, 124, Roof);
        Box(p, 159, 125, 163, 125, Roof);
        Box(p, 52, 136, 131, 138, White);                                              // white ridge, ends curling up
        Box(p, 49, 138, 53, 140, White);
        Box(p, 130, 138, 134, 140, White);
        Outline(p);
        return p;
    }

    // A-block: long red roof, one big white gable on the front with a chimney, curved white gable end.
    private static Color[,] DrawGableBlock()
    {
        var p = new Color[134, 96];
        Box(p, 4, 0, 128, 50, Wall);
        foreach (int y in new[] { 16, 33 })
            Box(p, 4, y, 128, y, WallShade);
        RoofRows(p, 51, 22, i => 14 + i / 2, i => 124 - i / 4);
        for (int x = 8; x < 126; x += 6)
            for (int floor = 0; floor < 3; floor++)
                Box(p, x, 5 + floor * 16, x + 2, 12 + floor * 16, Noise(x, floor + 40) % 4 == 0 ? KeyLitWindow : KeyWindow);

        // Curved gable end on the right.
        for (int y = 40; y <= 80; y++)
        {
            int l = 119 + (80 - y) / 14;
            Box(p, l, y, 129, y, White);
        }

        Box(p, 121, 80, 127, 83, White);

        // Big front gable.
        for (int x = 14; x <= 78; x++)
        {
            float d = Mathf.Abs(x - 46f) / 32f;
            int top = 50 + Mathf.RoundToInt(36f * (1f - Mathf.Pow(d, 0.85f)));
            Box(p, x, 34, x, top, White);
            Box(p, x, top - 1, x, top, WhiteShade);
        }

        Box(p, 43, 84, 49, 90, White);                                                 // chimney
        Box(p, 42, 90, 50, 91, WhiteShade);
        Box(p, 40, 46, 52, 60, KeyWindow);                                             // arched window
        Box(p, 41, 61, 51, 62, KeyWindow);
        Box(p, 43, 63, 49, 63, KeyWindow);
        Box(p, 46, 46, 46, 63, White);
        Box(p, 45, 72, 47, 76, KeyWindow);
        for (int x = 20; x <= 72; x += 5)
            if (x < 37 || x > 54)
                Box(p, x, 36, x + 2, 43, Noise(x, 77) % 4 == 0 ? KeyLitWindow : KeyWindow);

        // Small corner pavilion with its own red hat.
        Box(p, 2, 40, 16, 56, Wall);
        Box(p, 5, 46, 7, 52, KeyWindow);
        Box(p, 11, 46, 13, 52, KeyWindow);
        RoofRows(p, 57, 7, i => i, i => 18 - i);
        Outline(p);
        return p;
    }

    // D6: the round building with slim white columns, planted balconies and the canteen lights.
    private static Color[,] DrawCanteenD6()
    {
        const int w = 170;
        var p = new Color[w, 82];
        Color concrete = RetroPalette.Hex(0xDAD6D2), concreteDark = RetroPalette.Hex(0xAFA9A8), dark = RetroPalette.Hex(0x54383C);
        foreach ((int l, int r) in new[] { (34, 70), (96, 134) })                       // brick boxes on the roof
        {
            Box(p, l, 56, r, 76, Brick);
            for (int y = 58; y < 76; y += 4)
                Box(p, l, y, r, y, BrickDark);
            Box(p, l - 2, 76, r + 2, 78, concrete);
            Box(p, l, 56, l + 3, 76, concrete);
        }

        Box(p, 14, 0, 155, 30, dark);
        Box(p, 20, 36, 149, 52, KeyCanteen);
        for (int x = 24; x < 148; x += 9)                                              // tables and people in the canteen
        {
            Box(p, x, 36, x + 4, 39, RetroPalette.Hex(0x7A3B30));
            Dot(p, x + 2, 41, Ink);
        }

        for (int x = 18; x < 152; x += 14)                                             // slim columns
        {
            Box(p, x, 36, x + 2, 52, concrete);
            Box(p, x - 2, 0, x + 1, 30, concrete);
            Box(p, x + 1, 0, x + 1, 30, concreteDark);
        }

        for (int x = 0; x < w; x++)                                                    // curved slabs
        {
            float d = (x - (w - 1) / 2f) / (w / 2f);
            int sag = Mathf.RoundToInt(5f * d * d);
            if (x >= 6 && x <= 163)
            {
                Box(p, x, 28 + sag, x, 33 + sag, concrete);
                Box(p, x, 28 + sag, x, 28 + sag, concreteDark);
                int leaves = Noise(x, 5) % 4;
                Box(p, x, 33 + sag - leaves, x, 34 + sag, Noise(x, 8) % 3 == 0 ? GrassLight : GrassDark);
            }

            Box(p, x, 53 - sag / 2, x, 57 - sag / 2, concrete);
            Dot(p, x, 53 - sag / 2, concreteDark);
        }

        Outline(p);
        return p;
    }

    // ---------- Entrance plaza ----------

    // 1 = gold. The lettering on the name wall: "Xiamen University" / "Malaysia Campus".
    private static readonly string[] NameLeft =
    {
        "......#......####..####......#.......##.#.#.##..",
        ".##########..#..#..#..#......#.......#...#...#..",
        ".#...........#..#..#..#......#.......##.#.#.##..",
        ".##########..####..####......#.......#...#...#..",
        ".#...#.......#..#..#..#.###########..#..#.#..#..",
        ".#.#######...#..#..#..#......#......###########.",
        ".#.#.#.#.#...####..####.....#.#.....#.........#.",
        ".#.#..#.##...#........#.....#.#.......######....",
        ".#.#######...#........#....#...#..........#.....",
        ".##.#...#....#........#....#...#....###########.",
        ".#...###.....#........#...#.....#........#......",
        "#.###...###..#.......##.##.......##....###......",
    };

    private static readonly string[] NameRight =
    {
        ".##########......#......###########................#...#......#...#.....",
        ".#...#...........#..........#.#.....###########....#...#......#....#....",
        ".#########...#########......#.#........#...#......#.....#.....#.#######.",
        ".#...#........#..#..#....#########.....#...#......#.....#...####........",
        ".#########....#..#..#....#..#.#..#...###...###...#.......#....#...#.#...",
        ".#...#.......#.#.#.#.#...#..#.#..#...#.......#..#.#######.#..###.#...#..",
        ".##########.#...###...#..#..#.#..#...#.......#......#...#....##.#.#.#.#.",
        "..........#.....###......#.#...###...#.......#......#...#...#.#...#.#...",
        ".#.#.#.#..#....#.#.#.....##......#...###...###.....#....#.....#...#.#...",
        ".#.#.#.#..#...#..#..#....#.......#.....#...#.......#....#.....#....#....",
        "#.........#.##...#...##..#########.....#...#......#.....#.....#...#.#...",
        ".......###.......#.......#.......#..###########..#...###......#.##...##.",
    };

    private static Color[,] DrawMenuPlaza()
    {
        const int w = MenuWidth, h = 106;
        var p = new Color[w, h];

        // Trees and shrubs behind the fence.
        Color[,] tree = DrawRainTree(36, 57);
        foreach (int x in new[] { -466, -404, -352, -286, -214, -150, 250, 300, 356, 424 })
            Stamp(p, tree, MenuMiddle + x, 28 + Noise(x + 500, 1) % 5);
        for (int x = 0; x < w; x++)
        {
            int top = 40 + Mathf.RoundToInt(3f * Mathf.Sin(x * 0.45f) + 2f * Mathf.Sin(x * 0.17f));
            for (int y = 26; y <= top; y++)
            {
                if (p[x, y].a > 0f && y > 34)
                    continue;
                p[x, y] = y >= top - 1 ? GrassLight : Noise(x, y) % 4 == 0 ? GrassDeep : GrassDark;
            }
        }

        // Iron fence with gold-tipped posts.
        for (int x = 0; x < w; x++)
        {
            if (x % 5 == 0)
                Box(p, x, 26, x, 48, Ink);
            p[x, 29] = p[x, 45] = Ink;
            if (x % 40 == 0)
            {
                Box(p, x - 1, 26, x + 1, 50, Ink);
                Dot(p, x, 51, KeyGold);
            }
        }

        // Paving: brick-red with pale bands, like the campus paths.
        for (int x = 0; x < w; x++)
        for (int y = 0; y < 27; y++)
        {
            bool joint = y % 4 == 3 || (x + (y / 4) * 4) % 8 == 0;
            Color c = joint ? PaverDark : Paver;
            if (x % 64 < 5 || y >= 24)
                c = joint ? KerbShade : Kerb;
            p[x, y] = c;
        }

        Stamp(p, DrawGatePavilion(), MenuMiddle - 78, 16);
        Stamp(p, DrawGatePavilion(), MenuMiddle + 186, 16);
        DrawFountain(p, MenuMiddle + 90);
        Color[,] hedge = DrawHedge(37, 19);
        foreach (int x in new[] { -330, -290, -250, -210, -170, 300, 340, 380 })
            Stamp(p, hedge, MenuMiddle + x, 14);

        // Lamps: their lights are added as sprites at night.
        foreach (int x in MenuLamps)
            Stamp(p, DrawMenuLamp(), MenuMiddle + x - 3, 12);
        return p;
    }

    public static readonly int[] MenuLamps = { -120, 18, 164, 290 };

    private static Color[,] DrawMenuLamp()
    {
        var p = new Color[7, 50];
        Box(p, 2, 0, 4, 2, StoneDark);
        Box(p, 3, 3, 3, 42, RetroPalette.Hex(0x2B3348));
        Box(p, 1, 43, 5, 47, KeyLamp);
        Box(p, 1, 48, 5, 48, RetroPalette.Hex(0x2B3348));
        Outline(p);
        return p;
    }

    // White gate house: flat overhanging roof on thick round columns, dark glass booth inside.
    private static Color[,] DrawGatePavilion()
    {
        var p = new Color[92, 56];
        Box(p, 8, 0, 83, 3, Stone);
        Box(p, 18, 4, 73, 40, RetroPalette.Hex(0x3A3A4C));
        for (int x = 22; x < 70; x += 13)
        {
            Box(p, x, 14, x + 9, 34, KeyLitWindow);
            Box(p, x, 14, x + 9, 22, KeyWindow);
        }

        foreach (int x in new[] { 10, 28, 46, 64, 76 })
        {
            Box(p, x, 4, x + 6, 40, White);
            Box(p, x + 5, 4, x + 6, 40, WhiteShade);
            Box(p, x - 1, 38, x + 7, 40, White);
        }

        Box(p, 1, 41, 90, 44, WhiteShade);
        Box(p, 0, 45, 91, 49, White);
        Box(p, 4, 50, 87, 52, KerbShade);
        Outline(p);
        return p;
    }

    private static void DrawFountain(Color[,] p, int middle)
    {
        Color granite = RetroPalette.Hex(0x3B3D4C), graniteLight = RetroPalette.Hex(0x555869);
        Color stone = RetroPalette.Hex(0xC9A98A), stoneDark = RetroPalette.Hex(0x9A7C62);
        Color water = RetroPalette.Hex(0x4F93B8), waterDark = RetroPalette.Hex(0x35708F);

        // Round basin.
        for (int x = -100; x <= 100; x++)
        {
            float edge = Mathf.Sqrt(1f - x * x / (101f * 101f));
            int front = 14 - Mathf.RoundToInt(11f * edge), back = 14 + Mathf.RoundToInt(8f * edge);
            Box(p, middle + x, front, middle + x, back, water);
            Box(p, middle + x, front - 1, middle + x, front + 4, (x + 100) % 17 == 0 ? stoneDark : stone);
            Dot(p, middle + x, front + 4, RetroPalette.Hex(0xE6CDB0));
            Dot(p, middle + x, front - 1, Ink);
            Dot(p, middle + x, back, stoneDark);
            if (Noise(x + 100, 6) % 3 == 0)
                Dot(p, middle + x, front + 6 + Noise(x + 100, 9) % 3, waterDark);
        }

        // Name wall with gold lettering, mirrored in the water.
        int l = middle - 74, r = middle + 74;
        Box(p, l, 17, r, 50, granite);
        Box(p, l, 49, r, 50, graniteLight);
        Box(p, l - 1, 17, l - 1, 50, Ink);
        Box(p, r + 1, 17, r + 1, 50, Ink);
        Box(p, l, 51, r, 51, Ink);
        Box(p, l, 17, r, 17, Ink);
        void Letters(string[] rows, int x0)
        {
            for (int row = 0; row < rows.Length; row++)
            for (int c = 0; c < rows[row].Length; c++)
                if (rows[row][c] == '#')
                {
                    Dot(p, x0 + c, 32 - row, KeyGold);
                    if (row > 5 && row % 2 == 0)
                        Dot(p, x0 + c, 4 + row, RetroPalette.Hex(0xA58A4A));
                }
        }

        Letters(NameLeft, middle - 62);
        Letters(NameRight, middle - 8);
    }

    private static Color[,] DrawJet(int frame)
    {
        var p = new Color[21, 30];
        Color water = RetroPalette.Hex(0xBFE4F4), bright = RetroPalette.Hex(0xFFFFFF);
        int height = 24 + frame % 2 * 2;
        for (int y = 0; y < height; y++)
            Dot(p, 10, y, (y + frame) % 3 == 0 ? bright : water);
        foreach (int side in new[] { -1, 1 })
            for (int t = 0; t <= 9; t++)
            {
                int y = height - 1 - t * t * height / 100;
                if ((t + frame) % 3 == 2)
                    continue;
                Dot(p, 10 + side * t, y, water);
                Dot(p, 10 + side * t, y - 1, (t + frame) % 2 == 0 ? bright : water);
            }

        Box(p, 4 + frame, 0, 7, 0, bright);
        Box(p, 13, 0, 16 - frame, 0, bright);
        return p;
    }

    // Fan palm, like the ones along the main drive. Two frames: the leaves stir in the wind.
    private static Color[,] DrawFanPalm(int frame)
    {
        const int w = 46;
        var p = new Color[w, 78];
        Color trunk = RetroPalette.Hex(0xB59A78), ring = RetroPalette.Hex(0x8A7052);
        for (int y = 0; y < 50; y++)
        {
            int half = y < 6 ? 3 : 2;
            Box(p, 22 - half, y, 22 + half, y, y % 4 == 0 ? ring : trunk);
        }

        Box(p, 19, 46, 25, 51, RetroPalette.Hex(0x8C4A2E));                            // fibrous crown
        for (int i = 0; i < 9; i++)
        {
            float angle = (-28f + i * 29.5f + (frame == 0 ? 0f : i % 2 == 0 ? 4f : -4f)) * Mathf.Deg2Rad;
            for (int blade = -3; blade <= 3; blade++)
            {
                float a = angle + blade * 0.13f;
                int length = 20 - Mathf.Abs(blade) * 2;
                for (int t = 3; t <= length; t++)
                {
                    int x = 22 + Mathf.RoundToInt(Mathf.Cos(a) * t), y = 51 + Mathf.RoundToInt(Mathf.Sin(a) * t - t * t * 0.012f);
                    Dot(p, x, y, blade > 1 ? GrassLight : blade < -1 ? GrassDeep : t % 5 == 0 ? GrassDark : Grass);
                }
            }
        }

        Outline(p);
        return p;
    }

    private static Color[,] BlueFlag(int frame)
    {
        Color[,] p = DrawFlag(frame);
        Color blue = RetroPalette.Hex(0x1F3A8F);
        for (int x = 3; x < 20; x++)
        for (int y = 44; y < 62; y++)
            if (p[x, y].a > 0f)
                p[x, y] = p[x, y] == RetroPalette.Yellow ? White : (x - 11) * (x - 11) + (y - 55) * (y - 55) <= 5 ? White : blue;
        return p;
    }

    // Small propeller plane that tows a banner (the campus is close to KLIA airport).
    private static Color[,] DrawPlane()
    {
        var p = new Color[34, 16];
        Color body = RetroPalette.Hex(0xF4F8FF), shade = RetroPalette.Hex(0xB9C6DC);
        Box(p, 4, 5, 28, 9, body);
        Box(p, 4, 5, 28, 5, shade);
        Box(p, 29, 6, 30, 8, RetroPalette.Red);
        Box(p, 32, 3, 32, 11, shade);
        Box(p, 3, 8, 6, 13, RetroPalette.Red);
        Box(p, 12, 2, 20, 3, RetroPalette.Red);
        Box(p, 20, 10, 24, 11, GlassLight);
        Box(p, 8, 7, 18, 7, RetroPalette.Red);
        Outline(p);
        return p;
    }

    // ---------- Road ----------

    private static Color[,] DrawMenuRoad()
    {
        const int w = MenuWidth, h = 82;
        var p = new Color[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            Color c;
            if (y >= 78) c = y == 81 ? KerbShade : Kerb;
            else if (y == 77) c = Ink;
            else if (y >= 28)
            {
                bool crossing = x >= MenuMiddle + 34 && x < MenuMiddle + 106;
                bool dash = (y == 51 || y == 52) && x % 36 < 20 && !crossing;
                bool edge = y == 74 || y == 31;
                bool zebra = crossing && x >= MenuMiddle + 40 && x < MenuMiddle + 100 && (x - MenuMiddle - 40) % 12 < 7 && y > 33 && y < 72;
                c = dash || edge || zebra ? RetroPalette.Cream : Noise(x, y) % 13 == 0 ? AsphaltDark : Asphalt;
            }
            else if (y == 27) c = Ink;
            else if (y >= 24) c = Kerb;
            else c = Noise(x, y) % 17 == 0 ? GrassLight : Noise(x, y) % 9 == 0 ? GrassDeep : y / 5 % 2 == 0 ? Grass : GrassDark;
            p[x, y] = c;
        }

        return p;
    }
}
