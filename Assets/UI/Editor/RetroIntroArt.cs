using UnityEngine;

// Pixel art for the wake-up introduction: the student's bedroom, the bed, the student
// asleep and awake, and the ringing alarm clock. Drawn at 8 screen pixels per art pixel
// (the bedroom is 240x135 art pixels = 1920x1080).
public sealed partial class RetroPixelArt
{
    public const float IntroScale = 8f;
    public const int RoomWidth = 240, RoomHeight = 135;

    // Colours of a real XMUM LY5 twin room.
    private static readonly Color DormWall = RetroPalette.Hex(0xEAE8E1), DormWallShade = RetroPalette.Hex(0xDAD7CD);
    private static readonly Color DormTile = RetroPalette.Hex(0xE5DFD2), DormGrout = RetroPalette.Hex(0xCFC8BA);
    private static readonly Color Mint = RetroPalette.Hex(0x9EC6A3), MintShade = RetroPalette.Hex(0x82AC88);
    private static readonly Color MintLight = RetroPalette.Hex(0xB9DBBB), SteelWhite = RetroPalette.Hex(0xF0EEE8);
    private static readonly Color Maroon = RetroPalette.Hex(0x6E2233), MaroonLight = RetroPalette.Hex(0x8E3146);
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
        UnityEditor.AssetDatabase.SaveAssets();
        return art;
    }

    // ---------- Bedroom ----------

    // The XMUM LY5 twin room: plaster walls, cream tiles, mint-green furniture, sage curtains.
    private static Color[,] DrawBedroom()
    {
        int w = RoomWidth, h = RoomHeight;
        var p = new Color[w, h];

        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            if (y < 30)
                p[x, y] = DrawTile(x, y);
            else if (y < 33)
                p[x, y] = y == 32 ? DormGrout : DormWallShade;                                     // skirting
            else
                p[x, y] = y > 131 || (y == 131 && x % 2 == 0) ? DormWallShade : DormWall;          // plaster
        }

        // Black aluminium window with the 7:57 sunrise outside.
        FillRect(p, 138, 62, 198, 118, Ink);
        // The glass is left see-through: the animated sky, sun, clouds and birds sit behind it.
        FillRect(p, WindowX0, WindowY0, WindowX1, WindowY1, Clear);
        FillRect(p, 167, 63, 169, 117, Ink);                                                       // sliding frame
        FillRect(p, 140, 64, 140, 116, RetroPalette.Hex(0x4A4A66));                                // metal shine

        DrawCurtain(p, 129, 145);
        DrawCurtain(p, 191, 207);
        FillRect(p, 125, 121, 211, 123, Ink);                                                      // curtain rail
        FillRect(p, 126, 122, 210, 122, RetroPalette.Hex(0x8A8AA8));

        DrawTimetable(p, 20, 74);

        DrawHeadboard(p, 5, 35, 46, 36, 3);      // the student's bed (the rest of it is its own sprite)
        DrawRoommateBed(p);
        DrawWardrobe(p);
        DrawDesk(p);

        // Small mint cabinet where the alarm clock stands.
        FillRect(p, 99, 30, 120, 47, Ink);
        FillRect(p, 100, 31, 119, 46, SteelWhite);
        FillRect(p, 100, 45, 119, 46, MintLight);
        FillRect(p, 101, 38, 118, 43, Mint);
        FillRect(p, 101, 32, 118, 36, Mint);
        FillRect(p, 107, 41, 112, 41, Ink);                                                        // handles
        FillRect(p, 107, 35, 112, 35, Ink);

        DrawRoomDetails(p);
        DrawChair(p);
        return p;
    }

    // Glossy cream floor tiles in perspective: rows get taller and columns wider towards the viewer.
    private static Color DrawTile(int x, int y)
    {
        if (y == 29 || y == 24 || y == 17 || y == 8)
            return DormGrout;
        float width = 20f + (29 - y) * 0.45f;
        int Column(int px) => Mathf.FloorToInt((px - RoomWidth / 2) / width + 0.5f);
        int column = Column(x);
        if (column != Column(x - 1))
            return DormGrout;
        int row = y > 24 ? 0 : y > 17 ? 1 : y > 8 ? 2 : 3;
        int shine = x - RoomWidth / 2 - Mathf.RoundToInt(column * width) - y % 9;                  // soft reflections
        return (column + row + 60) % 4 == 0 && shine >= -5 && shine <= -3 ? RetroPalette.Hex(0xF6F2E8) : DormTile;
    }

    private static void DrawCurtain(Color[,] p, int x0, int x1)
    {
        for (int x = x0; x <= x1; x++)
        for (int y = 58; y <= 121; y++)
        {
            int fold = (x - x0) % 4;
            bool edge = x == x0 || x == x1 || y == 58;
            p[x, y] = edge ? Ink : fold == 0 ? SageFold : fold == 2 ? RetroPalette.Hex(0xA3BDA4) : Sage;
        }
    }

    // A mint-green headboard with rounded corners and six vertical oval cut-outs.
    private static void DrawHeadboard(Color[,] p, int x0, int y0, int width, int height, int slotWidth)
    {
        int x1 = x0 + width - 1, y1 = y0 + height - 1;
        FillRect(p, x0, y0, x1, y1 - 2, Ink);
        FillRect(p, x0 + 1, y1 - 1, x1 - 1, y1 - 1, Ink);
        FillRect(p, x0 + 2, y1, x1 - 2, y1, Ink);
        FillRect(p, x0 + 1, y0, x1 - 1, y1 - 2, Mint);
        FillRect(p, x0 + 2, y1 - 1, x1 - 2, y1 - 1, MintLight);
        FillRect(p, x1 - 1, y0, x1 - 1, y1 - 2, MintShade);

        int pitch = slotWidth * 2 + 1, top = y1 - height / 6, bottom = y1 - height * 3 / 5;
        int first = x0 + (width - (pitch * 5 + slotWidth)) / 2;
        for (int i = 0; i < 6; i++)
        {
            int sx = first + i * pitch;
            if (slotWidth > 2)
            {
                FillRect(p, sx, bottom + 1, sx + slotWidth - 1, top - 1, MintShade);
                FillRect(p, sx + 1, bottom, sx + slotWidth - 2, top, MintShade);
                FillRect(p, sx + 1, bottom + 1, sx + slotWidth - 1, top - 1, DormWallShade);       // wall behind
            }
            else
            {
                FillRect(p, sx, bottom, sx, top, MintShade);
                FillRect(p, sx + 1, bottom, sx + slotWidth - 1, top, DormWallShade);
            }
        }
    }

    // The roommate already left: a bare mattress on the second mint bed, under the window.
    private static void DrawRoommateBed(Color[,] p)
    {
        DrawHeadboard(p, 124, 40, 32, 19, 2);
        FillRect(p, 124, 30, 184, 42, Ink);
        FillRect(p, 125, 31, 183, 41, Mint);
        FillRect(p, 125, 31, 183, 31, MintShade);
        FillRect(p, 126, 42, 184, 47, Ink);                                                        // mattress
        FillRect(p, 127, 43, 183, 46, RetroPalette.Hex(0xF4F2EC));
        FillRect(p, 127, 43, 183, 43, DormGrout);
        foreach (int x in new[] { 128, 155 })
            DrawDrawer(p, x, 33, x + 24, 39);
    }

    private static void DrawDrawer(Color[,] p, int x0, int y0, int x1, int y1)
    {
        FillRect(p, x0, y0, x1, y1, MintShade);
        FillRect(p, x0 + 1, y0 + 1, x1 - 1, y1 - 1, Mint);
        FillRect(p, x0 + 1, y1 - 1, x1 - 1, y1 - 1, MintLight);
        int middle = (x0 + x1) / 2;
        FillRect(p, middle - 3, y1 - 2, middle + 3, y1 - 2, Ink);                                  // grip
    }

    private static void DrawWardrobe(Color[,] p)
    {
        FillRect(p, 218, 27, 239, 118, Ink);
        FillRect(p, 219, 28, 239, 117, Mint);
        FillRect(p, 219, 116, 239, 117, MintLight);
        FillRect(p, 219, 28, 220, 115, MintShade);                                                 // side panel
        FillRect(p, 219, 28, 239, 31, MintShade);                                                  // plinth
        FillRect(p, 219, 92, 239, 92, Ink);                                                        // top cupboard
        FillRect(p, 230, 32, 230, 115, Ink);                                                       // door gap
        FillRect(p, 222, 33, 222, 91, MintLight);
        FillRect(p, 232, 33, 232, 91, MintLight);
        foreach (int y in new[] { 58, 96 })
        {
            FillRect(p, 227, y, 228, y + 8, RetroPalette.Hex(0x8A8AA8));
            FillRect(p, 233, y, 234, y + 8, RetroPalette.Hex(0x8A8AA8));
        }
    }

    // Mint table top on a white steel frame, with a laptop and a lamp.
    private static void DrawDesk(Color[,] p)
    {
        foreach (int x in new[] { 179, 212 })
        {
            FillRect(p, x, 22, x + 4, 50, Ink);
            FillRect(p, x + 1, 23, x + 3, 50, SteelWhite);
        }
        FillRect(p, 179, 44, 216, 49, Ink);
        FillRect(p, 180, 45, 215, 48, SteelWhite);
        FillRect(p, 176, 49, 217, 54, Ink);
        FillRect(p, 177, 50, 217, 53, Mint);
        FillRect(p, 177, 53, 217, 53, MintLight);

        FillRect(p, 193, 55, 209, 56, RetroPalette.Hex(0x8A8AA8));                                 // laptop base
        FillRect(p, 195, 57, 207, 68, Ink);                                                        // laptop lid
        FillRect(p, 196, 58, 206, 67, RetroPalette.Hex(0x3FA7D6));
        FillRect(p, 213, 55, 214, 66, Ink);                                                        // lamp
        FillRect(p, 209, 66, 217, 71, Ink);
        FillRect(p, 210, 67, 216, 70, RetroPalette.Yellow);
    }

    // The dark maroon padded rolling chair, pulled out from the desk.
    private static void DrawChair(Color[,] p)
    {
        FillRect(p, 157, 25, 163, 49, Ink);                                                        // back rest
        FillRect(p, 158, 26, 162, 48, Maroon);
        FillRect(p, 160, 28, 161, 47, MaroonLight);
        FillRect(p, 160, 20, 162, 25, Ink);
        FillRect(p, 160, 17, 182, 23, Ink);                                                        // seat
        FillRect(p, 161, 18, 181, 22, Maroon);
        FillRect(p, 162, 21, 180, 22, MaroonLight);
        FillRect(p, 170, 8, 172, 17, Ink);                                                         // gas lift
        FillRect(p, 171, 8, 171, 16, RetroPalette.Hex(0x8A8AA8));
        FillRect(p, 161, 6, 181, 8, Ink);                                                          // star base
        foreach (int x in new[] { 160, 169, 179 })
            FillRect(p, x, 3, x + 3, 6, Ink);                                                      // wheels
    }

    // Wall timetable with today's red SWE305 8:00 AM class.
    private static void DrawTimetable(Color[,] p, int x0, int y0)
    {
        FillRect(p, x0, y0, x0 + 31, y0 + 37, Ink);
        FillRect(p, x0 + 1, y0 + 1, x0 + 30, y0 + 36, RetroPalette.Hex(0xFFF6E0));
        FillRect(p, x0 + 1, y0 + 28, x0 + 30, y0 + 36, RetroPalette.Hex(0x2F6BB0));
        DrawTinyText(p, x0 + 4, y0 + 30, "SWE305", RetroPalette.Cream);
        FillRect(p, x0 + 2, y0 + 18, x0 + 29, y0 + 26, RetroPalette.Red);
        DrawTinyText(p, x0 + 4, y0 + 20, "8:00AM", RetroPalette.Cream);
        for (int row = 0; row < 3; row++)
        {
            int y = y0 + 12 - row * 5;
            FillRect(p, x0 + 4, y, x0 + 11, y + 2, RetroPalette.Hex(0x8A8AA8));
            FillRect(p, x0 + 14, y, x0 + 27 - row * 3, y + 2, RetroPalette.Hex(0xC9B79C));
        }
    }

    // Tiny 5-pixel-high letters, only the ones the timetable needs.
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
