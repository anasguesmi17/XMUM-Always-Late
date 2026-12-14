using UnityEngine;

// Pixel art for the wake-up introduction: the student's bedroom, the bed, the student
// asleep and awake, and the ringing alarm clock. Drawn at 8 screen pixels per art pixel
// (the bedroom is 240x135 art pixels = 1920x1080).
public sealed partial class RetroPixelArt
{
    public const float IntroScale = 8f;
    public const int RoomWidth = 240, RoomHeight = 135;

    public Texture2D Bedroom;
    public Sprite Bed, StudentAsleep, StudentAwake, AlarmClock;

    private static readonly string[] SleepingHead =
    {
        "..KKKKKKKK..",
        ".KHHHHHHHHK.",
        "KHHHHHHHHHHK",
        "KHHSSSSSSHHK",
        "KHSKKSSKKSHK",
        "KHSSSSSSSSHK",
        ".KSSSSsSSSK.",
        "..KKKKKKKK..",
    };

    private static readonly string[] PajamaTorso =
    {
        "....KKKJJJJK....",
        "...KJJJJJJJJK...",
        "..KSKJJjJJJKSK..",
        "..KSKJJJJjJKSK..",
        "...K.KJJJJJK.K..",
    };

    public static RetroPixelArt LoadIntro()
    {
        RetroPixelArt art = Load();
        Palette['J'] = RetroPalette.Hex(0x9B7FD1); // pyjamas
        Palette['j'] = RetroPalette.Hex(0x7A5FB0);

        art.Bedroom = SaveTexture("Intro Bedroom", DrawBedroom(), false);
        art.Bed = SaveSprite("Intro Bed", DrawBed());
        art.StudentAsleep = Character("Intro Student Asleep", SleepingHead, 0);
        art.StudentAwake = Character("Intro Student Awake", Join(StudentHead, PajamaTorso), 0);
        art.AlarmClock = SaveSprite("Intro Alarm Clock", DrawAlarmClock());
        UnityEditor.AssetDatabase.SaveAssets();
        return art;
    }

    // ---------- Bedroom ----------

    private static Color[,] DrawBedroom()
    {
        int w = RoomWidth, h = RoomHeight;
        var p = new Color[w, h];
        Color wall = RetroPalette.Hex(0x4E3F78), stripe = RetroPalette.Hex(0x463870);
        Color plank = RetroPalette.Hex(0x8B5A2B), plankDark = RetroPalette.Hex(0x6E4520);
        Color skirting = RetroPalette.Hex(0xD9C8A0), wood = RetroPalette.Hex(0x8B5A2B);

        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            if (y < 30)
                p[x, y] = y % 6 == 5 || (x + (y / 6) * 17) % 40 == 0 ? plankDark : plank; // floor boards
            else if (y < 32)
                p[x, y] = skirting;
            else
                p[x, y] = x % 12 < 2 ? stripe : wall;                                      // wallpaper
        }

        // Window with the 7:57 sunrise outside.
        FillRect(p, 138, 62, 198, 118, Ink);
        FillRect(p, 139, 63, 197, 117, wood);
        Color[] sky =
        {
            RetroPalette.Hex(0xFFC46B), RetroPalette.Hex(0xF08A5D), RetroPalette.Hex(0xC24F6E),
            RetroPalette.Hex(0x7A3B7E), RetroPalette.Hex(0x4A2A6E)
        };
        for (int x = 142; x <= 194; x++)
        for (int y = 66; y <= 114; y++)
            p[x, y] = sky[Mathf.Clamp((y - 66) / 10, 0, sky.Length - 1)];
        for (int x = 142; x <= 194; x++)
        for (int y = 66; y <= 114; y++)
        {
            float dx = x - 168, dy = y - 66;
            if (dx * dx + dy * dy <= 13 * 13 && (y - 66) % 4 != 3)
                p[x, y] = RetroPalette.Yellow;                                             // rising sun
        }
        FillRect(p, 142, 66, 150, 70, RetroPalette.Hex(0x3E2A5E));                             // far rooftops
        FillRect(p, 176, 66, 194, 74, RetroPalette.Hex(0x3E2A5E));
        FillRect(p, 167, 63, 169, 117, wood);                                                  // window bars
        FillRect(p, 139, 89, 197, 91, wood);

        // Curtains.
        Color curtain = RetroPalette.Red, fold = RetroPalette.Hex(0xA82834);
        for (int x = 130; x <= 143; x++)
        for (int y = 56; y <= 122; y++)
            p[x, y] = x % 4 == 0 ? fold : curtain;
        for (int x = 193; x <= 206; x++)
        for (int y = 56; y <= 122; y++)
            p[x, y] = x % 4 == 0 ? fold : curtain;
        FillRect(p, 126, 122, 210, 124, Ink);                                                  // curtain rail

        // Poster: "SWE305" style class timetable with a red 8:00 slot.
        FillRect(p, 22, 74, 52, 110, Ink);
        FillRect(p, 23, 75, 51, 109, RetroPalette.Cream);
        FillRect(p, 23, 102, 51, 109, RetroPalette.Orange);
        for (int row = 0; row < 5; row++)
        {
            int y = 96 - row * 5;
            FillRect(p, 26, y, 34, y + 2, RetroPalette.Hex(0x8A8AA8));
            FillRect(p, 37, y, 48, y + 2, row == 0 ? RetroPalette.Red : RetroPalette.Hex(0xC9B79C));
        }

        // Desk with a laptop and a lamp.
        FillRect(p, 206, 50, 239, 54, wood);
        FillRect(p, 206, 53, 239, 54, RetroPalette.Hex(0xA8703C));
        FillRect(p, 208, 30, 210, 50, plankDark);
        FillRect(p, 235, 30, 237, 50, plankDark);
        FillRect(p, 212, 55, 228, 56, RetroPalette.Hex(0x8A8AA8));                             // laptop base
        FillRect(p, 214, 57, 226, 68, Ink);                                                    // laptop lid
        FillRect(p, 215, 58, 225, 67, RetroPalette.Hex(0x3FA7D6));
        FillRect(p, 231, 55, 233, 66, Ink);                                                    // lamp
        FillRect(p, 228, 66, 237, 70, RetroPalette.Yellow);

        // Nightstand where the alarm clock stands.
        FillRect(p, 94, 30, 120, 47, Ink);
        FillRect(p, 95, 31, 119, 46, wood);
        FillRect(p, 95, 38, 119, 39, plankDark);
        FillRect(p, 105, 42, 109, 43, RetroPalette.Yellow);                                    // drawer knob
        return p;
    }

    private static Color[,] DrawBed()
    {
        const int w = 92, h = 34;
        var p = new Color[w, h];
        Color wood = RetroPalette.Hex(0x8B5A2B), dark = RetroPalette.Hex(0x6E4520);
        Color sheet = RetroPalette.Cream, blanket = RetroPalette.Hex(0x3FA7D6), stripe = RetroPalette.Hex(0x2F86B0);

        FillRect(p, 0, 0, 7, 33, Ink);                       // headboard
        FillRect(p, 1, 1, 6, 32, wood);
        FillRect(p, 2, 28, 5, 30, dark);
        FillRect(p, 0, 2, 91, 11, Ink);                      // frame
        FillRect(p, 1, 3, 90, 10, wood);
        FillRect(p, 1, 3, 90, 4, dark);
        FillRect(p, 6, 11, 90, 16, Ink);                     // mattress
        FillRect(p, 7, 12, 89, 15, sheet);
        FillRect(p, 8, 16, 26, 22, Ink);                     // pillow
        FillRect(p, 9, 17, 25, 21, RetroPalette.Hex(0xFFF6E0));
        FillRect(p, 24, 12, 91, 21, Ink);                    // blanket
        for (int x = 25; x <= 90; x++)
        for (int y = 13; y <= 20; y++)
            p[x, y] = (x / 6) % 2 == 0 ? blanket : stripe;
        FillRect(p, 85, 0, 91, 24, Ink);                     // footboard
        FillRect(p, 86, 1, 90, 23, wood);
        return p;
    }

    private static Color[,] DrawAlarmClock()
    {
        const int size = 22;
        var p = new Color[size, size];
        Color body = RetroPalette.Red, face = RetroPalette.Cream, bell = RetroPalette.Yellow;
        const float cx = 10.5f, cy = 9.5f;

        for (int x = 0; x < size; x++)
        for (int y = 0; y < size; y++)
        {
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            if (d <= 8.6f) p[x, y] = Ink;
            if (d <= 7.6f) p[x, y] = body;
            if (d <= 5.6f) p[x, y] = face;
        }

        // Bells and hammer on top.
        foreach (int bx in new[] { 3, 15 })
        {
            FillRect(p, bx, 16, bx + 3, 20, Ink);
            FillRect(p, bx + 1, 17, bx + 2, 19, bell);
        }
        FillRect(p, 10, 18, 11, 21, Ink);

        // Legs.
        FillRect(p, 4, 0, 6, 2, Ink);
        FillRect(p, 15, 0, 17, 2, Ink);

        // Hands pointing at 7:57 and ticks.
        FillRect(p, 10, 9, 11, 14, Ink);   // minute hand (almost 12)
        FillRect(p, 7, 7, 10, 8, Ink);     // hour hand (towards 8)
        p[10, 15] = p[15, 9] = p[5, 9] = p[10, 4] = RetroPalette.Hex(0x8A8AA8);
        return p;
    }

    private static void FillRect(Color[,] p, int x0, int y0, int x1, int y1, Color color)
    {
        for (int x = Mathf.Max(0, x0); x <= Mathf.Min(p.GetLength(0) - 1, x1); x++)
        for (int y = Mathf.Max(0, y0); y <= Mathf.Min(p.GetLength(1) - 1, y1); y++)
            p[x, y] = color;
    }
}
