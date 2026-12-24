using UnityEngine;

// Pixel art for the wake-up introduction: the student's bedroom, the bed, the student
// asleep and awake, and the ringing alarm clock. Drawn at 8 screen pixels per art pixel
// (the bedroom is 240x135 art pixels = 1920x1080).
public sealed partial class RetroPixelArt
{
    public const float IntroScale = 8f;
    public const int RoomWidth = 240, RoomHeight = 135;

    // Colours of a real XMUM LY5 twin room.
    private static readonly Color DormWall = RetroPalette.Hex(0xEEF0EA), DormWallShade = RetroPalette.Hex(0xDCE0D8);
    private static readonly Color DormTile = RetroPalette.Hex(0xE5DFD2), DormGrout = RetroPalette.Hex(0xCFC8BA);
    private static readonly Color Mint = RetroPalette.Hex(0x93C48A), MintShade = RetroPalette.Hex(0x74A56C);
    private static readonly Color MintLight = RetroPalette.Hex(0xB4DCA8), SteelWhite = RetroPalette.Hex(0xF0EEE8);
    private static readonly Color Sage = RetroPalette.Hex(0x8CA88E), SageFold = RetroPalette.Hex(0x728F76);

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
        ".....KJJjJJK....",
        ".....KJJJJJK....",
        ".....KJJJJJK....",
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
        LoadIntroProps(art);
        LoadRoomSecrets(art);
        UnityEditor.AssetDatabase.SaveAssets();
        return art;
    }

    // Tiny 5-pixel-high letters, only the ones the room needs.
    private static void DrawTinyText(Color[,] p, int x, int y, string text, Color color)
    {
        foreach (char c in text)
        {
            string[] rows = TinyGlyph(c);
            for (int row = 0; row < rows.Length; row++)
            for (int column = 0; column < rows[row].Length; column++)
                if (rows[row][column] == '#')
                    p[x + column, y + rows.Length - 1 - row] = color;
            x += rows[0].Length + 1;
        }
    }

    private static string[] TinyGlyph(char c)
    {
        switch (c)
        {
            case 'S': return new[] { "###", "#..", "###", "..#", "###" };
            case 'W': return new[] { "#...#", "#...#", "#.#.#", "##.##", "#...#" };
            case 'E': return new[] { "###", "#..", "##.", "#..", "###" };
            case '3': return new[] { "###", "..#", ".##", "..#", "###" };
            case '0': return new[] { "###", "#.#", "#.#", "#.#", "###" };
            case '5': return new[] { "###", "#..", "###", "..#", "###" };
            case '8': return new[] { "###", "#.#", "###", "#.#", "###" };
            case 'N': return new[] { "#..#", "##.#", "#.##", "#..#", "#..#" };
            case 'T': return new[] { "###", ".#.", ".#.", ".#.", ".#." };
            case 'D': return new[] { "##.", "#.#", "#.#", "#.#", "##." };
            case 'H': return new[] { "#.#", "#.#", "###", "#.#", "#.#" };
            case 'I': return new[] { "#", "#", "#", "#", "#" };
            case 'F': return new[] { "###", "#..", "##.", "#..", "#.." };
            case '!': return new[] { "#", "#", "#", ".", "#" };
            case ':': return new[] { ".", "#", ".", "#", "." };
            case 'A': return new[] { ".#.", "#.#", "###", "#.#", "#.#" };
            case 'M': return new[] { "#...#", "##.##", "#.#.#", "#...#", "#...#" };
            default: return new[] { ".", ".", ".", ".", "." };
        }
    }

    // Mattress, blanket and the mint frame with two storage drawers. The headboard is part of the
    // room picture so the student can sit up in front of it.
    private static Color[,] DrawBed()
    {
        const int w = 92, h = 34;
        var p = new Color[w, h];
        Color blanket = RetroPalette.Hex(0x3FA7D6), stripe = RetroPalette.Hex(0x2F86B0);

        FillRect(p, 0, 0, 91, 12, Ink);                      // frame
        FillRect(p, 1, 1, 90, 11, Mint);
        FillRect(p, 1, 11, 90, 11, MintLight);
        FillRect(p, 1, 1, 90, 1, MintShade);
        DrawDrawer(p, 4, 2, 42, 9);
        DrawDrawer(p, 45, 2, 83, 9);
        FillRect(p, 1, 12, 90, 16, Ink);                     // mattress
        FillRect(p, 2, 13, 89, 15, RetroPalette.Cream);
        FillRect(p, 8, 16, 26, 22, Ink);                     // pillow
        FillRect(p, 9, 17, 25, 21, RetroPalette.Hex(0xFFF6E0));
        FillRect(p, 24, 12, 91, 21, Ink);                    // blanket
        for (int x = 25; x <= 90; x++)
        for (int y = 13; y <= 20; y++)
            p[x, y] = (x / 6) % 2 == 0 ? blanket : stripe;
        FillRect(p, 85, 0, 91, 25, Ink);                     // footboard
        FillRect(p, 86, 1, 90, 24, Mint);
        FillRect(p, 86, 23, 90, 24, MintLight);
        FillRect(p, 90, 1, 90, 22, MintShade);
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
