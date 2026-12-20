using System.Collections.Generic;
using UnityEngine;

// Extra bedroom details and the animated props for the wake-up introduction:
// the view through the window (sky, rising sun, rooftops, clouds), a ceiling fan, fairy lights,
// a cat, mug steam, laptop code and a sunbeam. All in bedroom art pixels (1 = 8 screen pixels).
public sealed partial class RetroPixelArt
{
    // Window glass, in bedroom art pixels.
    public const int WindowX0 = 142, WindowY0 = 66, WindowX1 = 194, WindowY1 = 114;
    public const int WindowWidth = WindowX1 - WindowX0 + 1, WindowHeight = WindowY1 - WindowY0 + 1;

    public Texture2D WindowSky, WindowClouds;
    public Sprite WindowSun, WindowRoofs, Sunbeam, Bulb, CatAwake;
    public Sprite[] Fan, CatAsleep, Steam, LaptopCode;

    private static readonly string[] CatCurled =
    {
        "..KK................",
        ".KCCK.KK............",
        ".KCCKKCCK...........",
        "KCCCCCCCKKKKKKKK....",
        "KCKKCCKCCCCCCCCCKK..",
        "KCCCCCCCCcCCcCCCCCK.",
        ".KCCCCCCCCCCCCCCCCCK",
        ".KCCCCCCcCCCCcCCCCK.",
        "..KKKKKKKKKKKKKKKKK.",
    };

    private static readonly string[] CatSitting =
    {
        "..K...K.......",
        ".KCK.KCK......",
        ".KCCKCCK......",
        "KCYCCCYCK.....",
        "KCCCKCCCK.....",
        ".KCCCCCK......",
        "..KCCCCK......",
        "..KCCCCCK.....",
        ".KCCCCCCCK....",
        ".KCCcCCCCK..K.",
        ".KCCCCCCCKKKCK",
        "..KKKKKKKKKKK.",
    };

    private static void LoadIntroProps(RetroPixelArt art)
    {
        Palette['C'] = RetroPalette.Hex(0xE8954A); // cat fur
        Palette['c'] = RetroPalette.Hex(0xB86A2E);

        art.WindowSky = SaveTexture("Intro Window Sky", DrawWindowSky(), false);
        art.WindowClouds = SaveTexture("Intro Window Clouds", DrawWindowClouds(), true);
        art.WindowSun = SaveSprite("Intro Window Sun", DrawSun(26));
        art.WindowRoofs = SaveSprite("Intro Window Roofs", DrawWindowRoofs());
        art.Sunbeam = SaveSprite("Intro Sunbeam", DrawSunbeam());
        art.Bulb = SaveSprite("Intro Bulb", DrawBulb());
        art.Fan = new[]
        {
            SaveSprite("Intro Fan 1", DrawFan(20)), SaveSprite("Intro Fan 2", DrawFan(13)),
            SaveSprite("Intro Fan 3", DrawFan(5)), SaveSprite("Intro Fan 4", DrawFan(13)),
        };
        art.CatAsleep = new[]
        {
            Character("Intro Cat Asleep 1", CatCurled, 0), Character("Intro Cat Asleep 2", CatCurled, 1),
        };
        art.CatAwake = Character("Intro Cat Awake", CatSitting, 0);
        art.Steam = new[]
        {
            SaveSprite("Intro Steam 1", DrawSteam(0)), SaveSprite("Intro Steam 2", DrawSteam(1)),
            SaveSprite("Intro Steam 3", DrawSteam(2)),
        };
        art.LaptopCode = new[]
        {
            SaveSprite("Intro Laptop 1", DrawLaptopCode(0)), SaveSprite("Intro Laptop 2", DrawLaptopCode(1)),
            SaveSprite("Intro Laptop 3", DrawLaptopCode(2)),
        };
    }

    // Where the fairy-light bulbs hang (bottom-left corner of each bulb), in bedroom art pixels.
    public static List<Vector2Int> BulbPositions()
    {
        var bulbs = new List<Vector2Int>();
        for (int x = 4; x < RoomWidth; x += 9)
            if (x < 120 || x > 214)
                bulbs.Add(new Vector2Int(x, LightWireY(x) - 3));
        return bulbs;
    }

    private static int LightWireY(int x) => 129 - Mathf.RoundToInt(4f * Mathf.Sin(Mathf.PI * (x % 36) / 36f));

    // ---------- Extra room details (drawn into the bedroom texture) ----------

    private static void DrawRoomDetails(Color[,] p)
    {
        Color dark = RetroPalette.Hex(0x6E4520);
        Color green = RetroPalette.Hex(0x4A8F5F), leaf = RetroPalette.Hex(0x2F6B4F);

        // Fairy-light wire along the top of the wall (bulbs are animated separately).
        for (int x = 0; x < RoomWidth; x++)
            if (x < 124 || x > 212)
                p[x, LightWireY(x)] = Ink;

        // Wall shelf with books and a little plant.
        FillRect(p, 58, 96, 124, 99, Ink);
        FillRect(p, 59, 97, 123, 98, Mint);
        FillRect(p, 64, 92, 66, 96, Ink);
        FillRect(p, 116, 92, 118, 96, Ink);
        Color[] books =
        {
            RetroPalette.Red, RetroPalette.Hex(0x3FA7D6), RetroPalette.Yellow, RetroPalette.Green,
            RetroPalette.Orange, RetroPalette.Hex(0x9B7FD1), RetroPalette.Cream
        };
        int bx = 61;
        for (int i = 0; i < 9; i++)
        {
            int width = 3 + i % 2, height = 9 + (i * 5) % 6;
            FillRect(p, bx, 100, bx + width, 100 + height, Ink);
            FillRect(p, bx + 1, 100, bx + width - 1, 99 + height, books[i % books.Length]);
            FillRect(p, bx + 1, 96 + height, bx + width - 1, 96 + height, RetroPalette.Cream);
            bx += width + 1;
        }
        FillRect(p, 106, 100, 108, 113, Ink);                         // leaning book
        FillRect(p, 112, 100, 120, 106, Ink);                         // plant pot
        FillRect(p, 113, 100, 119, 105, RetroPalette.Orange);
        foreach (Vector2Int l in new[]
                 {
                     new Vector2Int(116, 107), new Vector2Int(114, 109), new Vector2Int(118, 110),
                     new Vector2Int(116, 112), new Vector2Int(112, 111), new Vector2Int(120, 108)
                 })
            FillRect(p, l.x - 1, l.y - 1, l.x + 1, l.y + 1, (l.x + l.y) % 2 == 0 ? green : leaf);

        // Wall calendar with today's exam circled.
        FillRect(p, 62, 62, 84, 88, Ink);
        FillRect(p, 63, 63, 83, 87, RetroPalette.Cream);
        FillRect(p, 63, 82, 83, 87, RetroPalette.Red);
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 5; col++)
            FillRect(p, 65 + col * 4, 75 - row * 5, 66 + col * 4, 76 - row * 5, RetroPalette.Hex(0x8A8AA8));
        FillRect(p, 72, 64, 79, 71, RetroPalette.Red);                // circled day
        FillRect(p, 74, 66, 77, 69, RetroPalette.Cream);

        // Clothes on the floor next to the bed (shirt, pyjama trousers, a sock).
        FillRect(p, 8, 2, 30, 9, Ink);
        FillRect(p, 9, 3, 20, 8, RetroPalette.Hex(0x3FA7D6));
        FillRect(p, 18, 3, 29, 7, RetroPalette.Hex(0x9B7FD1));
        FillRect(p, 32, 2, 38, 5, Ink);
        FillRect(p, 33, 3, 37, 4, RetroPalette.Cream);

        // Trainers by the nightstand.
        foreach (int sx in new[] { 100, 110 })
        {
            FillRect(p, sx, 2, sx + 8, 6, Ink);
            FillRect(p, sx + 1, 3, sx + 7, 5, RetroPalette.Red);
            FillRect(p, sx + 1, 3, sx + 7, 3, RetroPalette.Cream);
        }

        // Backpack leaning against the desk.
        FillRect(p, 190, 2, 204, 24, Ink);
        FillRect(p, 191, 3, 203, 23, RetroPalette.Red);
        FillRect(p, 191, 15, 203, 23, RetroPalette.Hex(0xA82834));
        FillRect(p, 196, 13, 198, 14, RetroPalette.Yellow);
        FillRect(p, 193, 24, 201, 26, Ink);

        // Coffee mug on the desk (its steam is animated).
        FillRect(p, 181, 55, 187, 62, Ink);
        FillRect(p, 182, 56, 186, 61, RetroPalette.Orange);
        FillRect(p, 188, 57, 189, 60, Ink);
        FillRect(p, 182, 61, 186, 61, dark);
    }

    // ---------- Window view ----------

    private static Color[,] DrawWindowSky()
    {
        var p = new Color[WindowWidth, WindowHeight];
        Color[] bands =
        {
            RetroPalette.Hex(0xFFC46B), RetroPalette.Hex(0xF08A5D), RetroPalette.Hex(0xC24F6E),
            RetroPalette.Hex(0x7A3B7E), RetroPalette.Hex(0x4A2A6E)
        };
        for (int x = 0; x < WindowWidth; x++)
        for (int y = 0; y < WindowHeight; y++)
        {
            int band = Mathf.Clamp(y / 10, 0, bands.Length - 1);
            bool dither = y % 10 == 9 && (x + y) % 2 == 0 && band + 1 < bands.Length;
            p[x, y] = bands[dither ? band + 1 : band];
        }

        return p;
    }

    // XMUM rooftops at sunrise: cream blocks under curved red Minnan roofs with swallow-tail tips.
    private static Color[,] DrawWindowRoofs()
    {
        var p = new Color[WindowWidth, 30];
        DrawMinnanHall(p, 43, 12, 11, RetroPalette.Hex(0xB98A86), RetroPalette.Hex(0x8E3A3A), RetroPalette.Hex(0x6E2A35));
        DrawMinnanHall(p, 11, 13, 13, RetroPalette.Hex(0xF2E6C8), RetroPalette.Hex(0xD2482F), RetroPalette.Hex(0xA33424));
        DrawMinnanHall(p, 35, 11, 5, RetroPalette.Hex(0xF2E6C8), RetroPalette.Hex(0xD2482F), RetroPalette.Hex(0xA33424));
        for (int x = 0; x < WindowWidth; x++)                                   // tree tops
        for (int y = 0; y < 3 + (x * 5 / 3) % 3; y++)
            p[x, y] = RetroPalette.Hex(0x2F6B4F);
        return p;
    }

    private static void DrawMinnanHall(Color[,] p, int cx, int half, int wallTop, Color wall, Color roof, Color roofDark)
    {
        FillRect(p, cx - half + 3, 0, cx + half - 3, wallTop, wall);
        for (int x = cx - half + 5; x <= cx + half - 5; x += 3)                 // lit windows
        for (int y = 2; y < wallTop - 1; y += 4)
            FillRect(p, x, y, x, y + 1, RetroPalette.Hex(0x4A4A66));

        const int roofHeight = 8;
        for (int x = cx - half; x <= cx + half; x++)
        {
            if (x < 0 || x >= p.GetLength(0))
                continue;
            float fromEdge = half - Mathf.Abs(x - cx);
            int lift = fromEdge < 1 ? 3 : fromEdge < 3 ? 1 : 0;                 // upturned eaves
            int bottom = wallTop + lift;
            float slope = Mathf.Clamp01(fromEdge / (half * 0.55f));
            int top = bottom + 1 + Mathf.RoundToInt((roofHeight - 1 - lift) * slope * slope);
            for (int y = bottom; y <= top; y++)
                p[x, y] = y == bottom ? roofDark : (x - cx + 60) % 3 == 0 ? roofDark : roof;
        }

        int ridge = wallTop + roofHeight + 1, reach = Mathf.RoundToInt(half * 0.5f);
        FillRect(p, cx - reach, ridge, cx + reach, ridge, roofDark);
        FillRect(p, cx - reach - 1, ridge + 1, cx - reach, ridge + 1, roofDark); // swallow tails
        FillRect(p, cx + reach, ridge + 1, cx + reach + 1, ridge + 1, roofDark);
    }

    private static Color[,] DrawWindowClouds()
    {
        var p = new Color[WindowWidth * 2, WindowHeight];
        Color body = RetroPalette.Hex(0xFFD6C4), shade = RetroPalette.Hex(0xE89A9A);
        void Cloud(int cx, int cy, int w)
        {
            for (int x = -w; x <= w; x++)
            for (int y = -3; y <= 3; y++)
            {
                float d = x * x / (float)(w * w) + y * y / 9f;
                if (d <= 1f && cy + y >= 0)
                    p[(cx + x + p.GetLength(0)) % p.GetLength(0), cy + y] = y < 0 ? shade : body;
            }
        }

        Cloud(14, 38, 9);
        Cloud(24, 40, 6);
        Cloud(70, 30, 11);
        Cloud(84, 33, 7);
        return p;
    }

    private static Color[,] DrawSunbeam()
    {
        const int w = 112, h = 66;
        var p = new Color[w, h];
        var light = new Color(1f, 0.9f, 0.55f, 0.2f);
        for (int y = 0; y < h; y++)
        {
            int left = 2 + Mathf.RoundToInt(45f * y / (h - 1));
            for (int x = left; x <= left + WindowWidth && x < w; x++)
                p[x, y] = (x + y) % 7 == 0 ? new Color(1f, 0.95f, 0.7f, 0.3f) : light;
        }

        return p;
    }

    // ---------- Props ----------

    private static Color[,] DrawBulb()
    {
        var p = new Color[2, 3];
        Fill(p, Color.white);
        return p;
    }

    private static Color[,] DrawFan(int blade)
    {
        const int w = 44, h = 16;
        var p = new Color[w, h];
        const int c = 21;
        FillRect(p, c, 8, c + 1, 15, Ink);                                  // rod to the ceiling
        FillRect(p, c - blade, 4, c + 1 + blade, 7, Ink);                   // blades
        FillRect(p, c - blade + 1, 5, c + blade, 6, SteelWhite);
        FillRect(p, c - 3, 2, c + 4, 9, Ink);                               // motor
        FillRect(p, c - 2, 3, c + 3, 8, RetroPalette.Hex(0x8A8AA8));
        FillRect(p, c, 0, c + 1, 2, Ink);                                   // light pull
        return p;
    }

    private static Color[,] DrawSteam(int frame)
    {
        var p = new Color[7, 10];
        for (int r = 0; r < 10; r++)
        {
            if ((r + frame) % 4 == 3)
                continue;
            int x = 3 + Mathf.RoundToInt(Mathf.Sin((r + frame * 3) * 0.9f) * 1.6f);
            p[Mathf.Clamp(x, 0, 6), r] = new Color(1f, 0.97f, 0.9f, 0.85f - r * 0.07f);
        }

        return p;
    }

    private static Color[,] DrawLaptopCode(int frame)
    {
        var p = new Color[11, 10];
        Fill(p, RetroPalette.Hex(0x16213E));
        Color[] syntax = { RetroPalette.Green, RetroPalette.Yellow, RetroPalette.Hex(0x3FA7D6), RetroPalette.Cream };
        for (int line = 0; line < 5; line++)
        {
            int seed = line + frame;
            int indent = seed % 3, length = 3 + (seed * 7) % 6;
            int y = 8 - line * 2;
            for (int x = 1 + indent; x < Mathf.Min(10, 1 + indent + length); x++)
                p[x, y] = syntax[(seed + x / 3) % syntax.Length];
        }

        return p;
    }
}
