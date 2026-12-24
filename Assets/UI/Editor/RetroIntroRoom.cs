using System.Collections.Generic;
using UnityEngine;

// The bedroom picture of the wake-up introduction, drawn after the photos of the Block LY twin room
// in the XMUM Accommodation Photobook: white walls, apple-green furniture with cream edges, book cubbies
// above the desk, a black mesh chair, an air conditioner with its yellow energy label and glossy tiles.
// Things that can be clicked (the room secrets) are separate sprites.
public sealed partial class RetroPixelArt
{
    public Sprite SecretPoster, SecretNote, SecretNoodles, SecretTrophy, SecretUmbrella, SecretGecko, SecretMonkey;
    public Sprite[] AirFlow;

    private static readonly Color Cream = RetroPalette.Hex(0xF4EFE0), CreamShade = RetroPalette.Hex(0xD6CEB8);
    private static readonly Color Steel = RetroPalette.Hex(0x8A8AA8), Paper = RetroPalette.Hex(0xFFF6E0);
    private static readonly Color Blue = RetroPalette.Hex(0x3FA7D6), BlueShade = RetroPalette.Hex(0x2F86B0);
    private static readonly Color Lilac = RetroPalette.Hex(0x9B7FD1), LilacShade = RetroPalette.Hex(0x7A5FB0);

    private static readonly Dictionary<char, Color> RoomColours = new Dictionary<char, Color>
    {
        { 'W', Color.white }, { 'O', RetroPalette.Cream }, { 'G', Steel },
        { 'R', RetroPalette.Red }, { 'r', RetroPalette.Hex(0xA82834) }, { 'Y', RetroPalette.Yellow },
        { 'y', RetroPalette.Hex(0xD9A62E) }, { 'B', Blue }, { 'b', BlueShade }, { 'P', Lilac }, { 'p', LilacShade },
        { 'M', RetroPalette.Hex(0x8B5A2B) }, { 'F', RetroPalette.Hex(0xE0B080) }, { 'g', RetroPalette.Hex(0xB9A98C) },
        { 'N', RetroPalette.Orange },
    };

    private static readonly string[] MonkeyFace =
    {
        "...KKKKKKKK...",
        ".KKMMMMMMMMKK.",
        "KMKMFFMMFFMKMK",
        "KFKFWKFFWKFKFK",
        ".KKFFFFFFFFKK.",
        "..KFFKFFKFFK..",
        "..KFKFFFFKFK..",
        "...KFKKKKFK...",
        "....KKKKKK....",
    };

    private static readonly string[] MonkeyHands =
    {
        "KMMK......KMMK",
        "KFFK......KFFK",
        "KKKK......KKKK",
    };

    private static readonly string[] StickyNote =
    {
        "KKKKKKKKKK",
        "KYYYYYYYYK",
        "KYKKKYKKYK",
        "KYYYYYYYYK",
        "KYKKYKKKYK",
        "KYYYYYYYyK",
        "KYKKKYYyyK",
        "KKKKKKKKKK",
    };

    private static readonly string[] CupNoodles =
    {
        "......K.K",
        ".....K.K.",
        "KKKKKKKKK",
        "KWWWWWWWK",
        "KKKKKKKKK",
        ".KRRRRRK.",
        ".KWYWYWK.",
        ".KYWYWYK.",
        ".KRRRRRK.",
        ".KRRRRrK.",
        "..KKKKK..",
    };

    private static readonly string[] Trophy =
    {
        ".KKKKKKKKK.",
        "KKYWYYYYyKK",
        "K.KWYYYyK.K",
        "KKKYYYYyKKK",
        "...KYYyK...",
        "....KyK....",
        "....KyK....",
        "..KKKKKKK..",
        "..KMMMMMK..",
        "..KKKKKKK..",
    };

    private static readonly string[] BlueUmbrella =
    {
        ".KKK...",
        "K...K..",
        "K...K..",
        "....K..",
        "....K..",
        "..KKKKK",
        "..KBbBK",
        "..KBbBK",
        "..KBbBK",
        "..KBbBK",
        "..KKKKK",
        "..KWWWK",
        "..KKKKK",
        "..KBbBK",
        "..KBbBK",
        "..KBbBK",
        "..KBbBK",
        "..KBbBK",
        "...KbK.",
        "...KbK.",
        "....K..",
    };

    private static readonly string[] Gecko =
    {
        "....K....K....",
        "...KgK..KgKKK.",
        "K..KgKKKKgggYK",
        "gK.KggggggggK.",
        ".gKggggggggK..",
        "..KKKgKKKgKK..",
        "....KgK..KgK..",
        ".....K....K...",
    };

    private static readonly string[] FloorClothes =
    {
        "...KKKK...KKKK......",
        ".KKBBBBKKKBBBBKK....",
        "KBBBBBBbbBBBBBBBK...",
        "KBBKBBBBBBBBBKBBKK..",
        ".KKKBBbBBBBBBKKKPPKK",
        "...KBBBbbBBBBKPPPPPK",
        "...KBBBBBBbBBKPPpPPK",
        "...KbbbbbbbbbKPppPK.",
        "....KKKKKKKKKKKKKK..",
    };

    private static readonly string[] Trainer =
    {
        "..KKK......",
        "..KRRK.....",
        "KKKRRWKKK..",
        "KRRRRRWRRK.",
        "KRRRRRRRRRK",
        "KWWWWWWWWWK",
        "KKKKKKKKKKK",
    };

    private static readonly string[] SchoolBag =
    {
        "....KKKKKKK....",
        "....K.....K....",
        "..KKKKKKKKKKK..",
        ".KRRRRRRRRRRRK.",
        "KRRRRRRRRRRRRRK",
        "KRRRRRRRRRRRRRK",
        "KrrrrrrrrrrrrrK",
        "KRRRRRRYRRRRRRK",
        "KRRRRRRYRRRRRRK",
        "KRKKKKKKKKKKKRK",
        "KRKrrrrrrrrrKRK",
        "KRKrrrrYrrrrKRK",
        "KRKRRRRRRRRRKRK",
        "KRKRRRRRRRRRKRK",
        "KRKRRRRRRRRRKRK",
        "KRKKKKKKKKKKKRK",
        "KrrrrrrrrrrrrrK",
        ".KKKKKKKKKKKKK.",
    };

    private static readonly string[] PaperBall =
    {
        ".KKKK.",
        "KWWOWK",
        "KWOWWK",
        "KOWWOK",
        ".KKKK.",
    };

    private static void LoadRoomSecrets(RetroPixelArt art)
    {
        art.SecretPoster = SaveSprite("Intro Wanted Poster", DrawWantedPoster());
        art.SecretNote = SaveSprite("Intro Sticky Note", Drawing(StickyNote));
        art.SecretNoodles = SaveSprite("Intro Cup Noodles", Drawing(CupNoodles));
        art.SecretTrophy = SaveSprite("Intro Trophy", Drawing(Trophy));
        art.SecretUmbrella = SaveSprite("Intro Blue Umbrella", Drawing(BlueUmbrella));
        art.SecretGecko = SaveSprite("Intro Gecko", Drawing(Gecko));
        art.SecretMonkey = SaveSprite("Intro Window Monkey", Drawing(Join(MonkeyFace, MonkeyHands)));
        art.AirFlow = new[] { SaveSprite("Intro Air 1", DrawAirFlow(0)), SaveSprite("Intro Air 2", DrawAirFlow(1)) };
    }

    // ---------- The room ----------

    private static Color[,] DrawBedroom()
    {
        int w = RoomWidth, h = RoomHeight;
        var p = new Color[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            if (y < 30)
                p[x, y] = DrawTile(x, y);
            else if (y < 34)
                p[x, y] = y == 33 ? DormGrout : DormWallShade;                                      // skirting
            else
                p[x, y] = y >= 132 ? CreamShade : y == 131 ? DormGrout                              // ceiling edge
                    : y > 126 && (x + y) % 2 == 0 ? DormWallShade : DormWall;
        }

        DrawWindowFrame(p);
        DrawAirConditioner(p, 82, 106);
        DrawWallThings(p);

        DrawHeadboard(p, 5, 35, 46, 36, 3);              // the student's bed (the rest of it is its own sprite)
        DrawRoommateBed(p);
        DrawCabinet(p, 99, 30);
        DrawWardrobe(p);
        DrawStudyDesk(p);
        DrawFloorThings(p);

        for (int x = 0; x < w; x++)                       // fairy-light wire (the bulbs are animated)
            if (LightsAt(x))
                p[x, LightWireY(x)] = Ink;
        return p;
    }

    private static bool LightsAt(int x) => x < 80 || x > 190;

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
        int shine = x - RoomWidth / 2 - Mathf.RoundToInt(column * width) - y % 9;                   // soft reflections
        return (column + row + 60) % 4 == 0 && shine >= -5 && shine <= -3 ? RetroPalette.Hex(0xF6F2E8) : DormTile;
    }

    // Black aluminium window. The glass is see-through: sky, sun, clouds and birds are animated behind it.
    private static void DrawWindowFrame(Color[,] p)
    {
        int x0 = WindowX0 - 4, x1 = WindowX1 + 4, middle = (WindowX0 + WindowX1) / 2;
        FillRect(p, x0, 62, x1, 118, Ink);
        FillRect(p, WindowX0, WindowY0, WindowX1, WindowY1, Clear);
        FillRect(p, middle - 1, 63, middle + 1, 117, Ink);
        FillRect(p, middle, WindowY0, middle, WindowY1, RetroPalette.Hex(0x4A4A66));
        FillRect(p, middle + 3, 86, middle + 3, 92, Steel);                                         // latch
        FillRect(p, x0 - 1, 59, x1 + 1, 62, Ink);                                                   // sill
        FillRect(p, x0, 60, x1, 61, Cream);

        DrawCurtain(p, x0 - 7, x0 + 6);
        DrawCurtain(p, x1 - 6, x1 + 7);
        FillRect(p, x0 - 10, 120, x1 + 10, 122, Ink);                                               // curtain rail
        FillRect(p, x0 - 9, 121, x1 + 9, 121, Steel);
    }

    private static void DrawCurtain(Color[,] p, int x0, int x1)
    {
        for (int x = x0; x <= x1; x++)
        for (int y = 57; y <= 120; y++)
        {
            int fold = (x - x0) % 4;
            bool tie = y >= 78 && y <= 80;
            bool edge = x == x0 || x == x1 || y == 57;
            p[x, y] = edge ? Ink : tie ? SageFold : fold == 0 ? SageFold : fold == 2 ? RetroPalette.Hex(0xA3BDA4) : Sage;
        }
    }

    private static void DrawAirConditioner(Color[,] p, int x, int y)
    {
        FillRect(p, x + 1, y, x + 33, y + 13, Ink);
        FillRect(p, x, y + 1, x + 34, y + 12, Ink);
        FillRect(p, x + 1, y + 1, x + 33, y + 12, Color.white);
        FillRect(p, x + 1, y + 1, x + 33, y + 2, CreamShade);
        FillRect(p, x + 3, y + 3, x + 31, y + 3, Ink);                                              // air outlet
        FillRect(p, x + 3, y + 5, x + 31, y + 5, CreamShade);
        FillRect(p, x + 24, y + 7, x + 30, y + 11, RetroPalette.Yellow);                            // energy label
        FillRect(p, x + 25, y + 9, x + 29, y + 10, RetroPalette.Red);
        FillRect(p, x + 4, y + 8, x + 9, y + 9, Steel);                                             // brand
        p[x + 20, y + 7] = RetroPalette.Green;                                                      // power light
    }

    private static void DrawWallThings(Color[,] p)
    {
        DrawTimetable(p, 8, 78);

        // Calendar: the days are crossed off up to today's exam.
        FillRect(p, 80, 82, 98, 102, Ink);
        FillRect(p, 81, 83, 97, 101, Paper);
        FillRect(p, 81, 97, 97, 101, RetroPalette.Red);
        FillRect(p, 84, 101, 84, 103, Ink);
        FillRect(p, 94, 101, 94, 103, Ink);
        for (int row = 0; row < 4; row++)
        for (int day = 0; day < 5; day++)
            p[83 + day * 3, 94 - row * 3] = p[84 + day * 3, 94 - row * 3] =
                row < 2 || (row == 2 && day < 3) ? Steel : CreamShade;
        FillRect(p, 91, 87, 94, 90, RetroPalette.Red);
        FillRect(p, 92, 88, 93, 89, Paper);

        // Two instant photos: the lake and the student with the cat.
        DrawPhoto(p, 102, 91, Blue, RetroPalette.Hex(0x4A8F5F));
        DrawPhoto(p, 110, 87, RetroPalette.Hex(0xF08A5D), RetroPalette.Hex(0xE8954A));

        // Light switch and wall socket.
        FillRect(p, 53, 60, 58, 66, Ink);
        FillRect(p, 54, 61, 57, 65, Color.white);
        FillRect(p, 55, 63, 56, 64, CreamShade);
        FillRect(p, 88, 38, 95, 43, Ink);
        FillRect(p, 89, 39, 94, 42, Color.white);
        p[90, 41] = p[93, 41] = p[91, 40] = Ink;
    }

    private static void DrawPhoto(Color[,] p, int x, int y, Color sky, Color ground)
    {
        FillRect(p, x, y, x + 8, y + 10, Ink);
        FillRect(p, x + 1, y + 1, x + 7, y + 9, Color.white);
        FillRect(p, x + 2, y + 3, x + 6, y + 8, sky);
        FillRect(p, x + 2, y + 3, x + 6, y + 4, ground);
        p[x + 4, y + 5] = p[x + 4, y + 6] = Ink;
        p[x + 4, y + 10] = RetroPalette.Red;                                                        // pin
    }

    // An apple-green headboard with rounded corners and six vertical cut-outs.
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
            FillRect(p, sx, bottom, sx + slotWidth - 1, top, MintShade);
            FillRect(p, sx + 1, bottom + 1, sx + slotWidth - 1, top - 1, DormWallShade);            // wall behind
        }
    }

    // The roommate left on time: a neatly made bed under the window.
    private static void DrawRoommateBed(Color[,] p)
    {
        FillRect(p, 124, 27, 186, 41, Ink);
        FillRect(p, 125, 28, 185, 40, Mint);
        FillRect(p, 125, 40, 185, 40, MintLight);
        FillRect(p, 125, 28, 185, 28, MintShade);
        DrawDrawer(p, 129, 30, 154, 38);
        DrawDrawer(p, 157, 30, 182, 38);
        FillRect(p, 124, 41, 186, 46, Ink);                                                         // mattress
        FillRect(p, 125, 42, 185, 45, Paper);
        FillRect(p, 143, 41, 186, 49, Ink);                                                         // folded-flat blanket
        FillRect(p, 144, 42, 185, 48, RetroPalette.Hex(0xC9CCDD));
        FillRect(p, 144, 42, 185, 43, Steel);
        FillRect(p, 144, 48, 148, 48, Color.white);
        FillRect(p, 126, 46, 141, 52, Ink);                                                         // pillow
        FillRect(p, 127, 47, 140, 51, Color.white);
        FillRect(p, 127, 47, 140, 47, CreamShade);
        FillRect(p, 122, 27, 126, 55, Ink);                                                         // end boards
        FillRect(p, 123, 28, 125, 54, Mint);
        FillRect(p, 123, 54, 125, 54, MintLight);
        FillRect(p, 184, 27, 188, 51, Ink);
        FillRect(p, 185, 28, 187, 50, Mint);
        FillRect(p, 185, 50, 187, 50, MintLight);
    }

    private static void DrawDrawer(Color[,] p, int x0, int y0, int x1, int y1)
    {
        FillRect(p, x0, y0, x1, y1, MintShade);
        FillRect(p, x0 + 1, y0 + 1, x1 - 1, y1 - 1, Mint);
        FillRect(p, x0 + 1, y1 - 1, x1 - 1, y1 - 1, MintLight);
        int middle = (x0 + x1) / 2;
        FillRect(p, middle - 3, y1 - 2, middle + 3, y1 - 2, Ink);                                   // grip
    }

    // Cream top and drawer, two green doors: the alarm clock stands on it.
    private static void DrawCabinet(Color[,] p, int x, int y)
    {
        FillRect(p, x, y, x + 21, y + 17, Ink);
        FillRect(p, x + 1, y + 1, x + 20, y + 16, Mint);
        FillRect(p, x + 1, y + 16, x + 20, y + 16, Color.white);
        FillRect(p, x + 1, y + 15, x + 20, y + 15, CreamShade);
        FillRect(p, x + 1, y + 10, x + 20, y + 14, Cream);
        FillRect(p, x + 7, y + 12, x + 14, y + 12, Steel);
        FillRect(p, x + 1, y + 9, x + 20, y + 9, Ink);
        FillRect(p, x + 1, y + 1, x + 20, y + 1, MintShade);
        FillRect(p, x + 1, y + 8, x + 20, y + 8, MintLight);
        FillRect(p, x + 10, y + 1, x + 11, y + 8, Ink);
        FillRect(p, x + 8, y + 4, x + 8, y + 6, Steel);
        FillRect(p, x + 13, y + 4, x + 13, y + 6, Steel);
    }

    // Tall wardrobe with a cream side panel, cut off by the edge of the screen.
    private static void DrawWardrobe(Color[,] p)
    {
        FillRect(p, 225, 27, 239, 120, Ink);
        FillRect(p, 226, 28, 228, 119, Cream);
        FillRect(p, 226, 28, 226, 119, CreamShade);
        FillRect(p, 230, 28, 239, 119, Mint);
        FillRect(p, 230, 118, 239, 119, MintLight);
        FillRect(p, 230, 28, 239, 31, MintShade);
        FillRect(p, 230, 95, 239, 95, Ink);
        FillRect(p, 238, 33, 238, 93, MintLight);
        FillRect(p, 238, 97, 238, 117, MintLight);
        FillRect(p, 232, 84, 233, 91, Ink);                                                         // handles
        FillRect(p, 232, 85, 232, 90, Steel);
        FillRect(p, 232, 98, 233, 103, Ink);
        FillRect(p, 232, 99, 232, 102, Steel);
    }

    // Green table on a white steel frame, book cubbies above it, laptop, mug and the mesh chair.
    private static void DrawStudyDesk(Color[,] p)
    {
        // Back panel and cubbies.
        FillRect(p, 190, 54, 224, 105, Ink);
        FillRect(p, 191, 54, 223, 104, Mint);
        FillRect(p, 191, 104, 223, 104, MintLight);
        FillRect(p, 193, 54, 221, 71, DormWallShade);                                               // open part above the table
        FillRect(p, 193, 54, 193, 71, DormGrout);
        FillRect(p, 193, 71, 221, 71, Ink);
        FillRect(p, 194, 70, 220, 70, RetroPalette.Yellow);                                         // light strip
        foreach (int x in new[] { 193, 208 })
        foreach (int y in new[] { 74, 89 })
        {
            FillRect(p, x, y, x + 13, y + 13, RetroPalette.Hex(0x5F8A62));
            FillRect(p, x + 1, y, x + 13, y + 12, Cream);
            FillRect(p, x, y, x + 13, y, CreamShade);
        }

        DrawBooks(p, 194, 90, new[] { 9, 11, 8, 10 }, new[] { RetroPalette.Red, Blue, RetroPalette.Yellow, Lilac });
        DrawBooks(p, 194, 75, new[] { 10, 9 }, new[] { RetroPalette.Green, RetroPalette.Orange });
        FillRect(p, 201, 75, 205, 78, Ink);                                                         // plant
        FillRect(p, 202, 75, 204, 77, RetroPalette.Orange);
        foreach (Vector2Int leaf in new[] { new Vector2Int(203, 80), new Vector2Int(201, 82), new Vector2Int(205, 82), new Vector2Int(203, 84) })
        {
            FillRect(p, leaf.x - 1, leaf.y - 1, leaf.x + 1, leaf.y, RetroPalette.Hex(0x2F6B4F));
            FillRect(p, leaf.x - 1, leaf.y, leaf.x, leaf.y, RetroPalette.Hex(0x4A8F5F));
        }

        // Folders and a box on top.
        FillRect(p, 212, 105, 222, 112, Ink);
        FillRect(p, 213, 106, 221, 111, RetroPalette.Hex(0xC98A4B));
        FillRect(p, 216, 106, 218, 111, RetroPalette.Hex(0xE0B080));

        // Table.
        foreach (int x in new[] { 190, 220 })
        {
            FillRect(p, x, 22, x + 4, 46, Ink);
            FillRect(p, x + 1, 23, x + 3, 46, Color.white);
            FillRect(p, x + 3, 23, x + 3, 46, CreamShade);
        }

        FillRect(p, 190, 42, 224, 49, Ink);
        FillRect(p, 191, 43, 223, 48, Cream);
        FillRect(p, 207, 43, 207, 48, Ink);
        FillRect(p, 196, 45, 201, 45, Steel);
        FillRect(p, 213, 45, 218, 45, Steel);
        FillRect(p, 188, 49, 226, 54, Ink);
        FillRect(p, 189, 50, 225, 53, Mint);
        FillRect(p, 189, 53, 225, 53, MintLight);

        // Laptop (its screen is animated) and mug (its steam is animated).
        FillRect(p, 195, 55, 211, 56, Steel);
        FillRect(p, 197, 57, 209, 68, Ink);
        FillRect(p, 213, 55, 219, 61, Ink);
        FillRect(p, 214, 55, 218, 60, RetroPalette.Orange);
        FillRect(p, 214, 60, 218, 60, RetroPalette.Hex(0x6E4520));
        FillRect(p, 220, 56, 220, 59, Ink);

        // Black mesh office chair tucked under the table, seen from behind.
        Color mesh = RetroPalette.Hex(0x33334A), frame = RetroPalette.Hex(0x6B6B85);
        for (int x = 199; x <= 215; x++)
        for (int y = 32; y <= 51; y++)
            if (!((x == 199 || x == 215) && (y == 32 || y == 51)))
                p[x, y] = x == 199 || x == 215 || y == 32 || y == 51 ? Ink
                    : x == 200 || x == 214 || y == 50 ? frame : (x + y) % 2 == 0 ? mesh : RetroPalette.Hex(0x4B4B66);
        FillRect(p, 196, 27, 218, 31, Ink);                                                         // seat
        FillRect(p, 197, 29, 217, 30, mesh);
        FillRect(p, 196, 31, 197, 38, Ink);                                                         // armrests
        FillRect(p, 217, 31, 218, 38, Ink);
        FillRect(p, 194, 38, 198, 40, frame);
        FillRect(p, 216, 38, 220, 40, frame);
        FillRect(p, 206, 21, 208, 27, Ink);
        FillRect(p, 207, 21, 207, 27, Steel);
        FillRect(p, 199, 19, 215, 21, Ink);
        foreach (int x in new[] { 198, 206, 213 })
            FillRect(p, x, 16, x + 2, 19, Ink);
    }

    private static void DrawBooks(Color[,] p, int x, int y, int[] heights, Color[] colours)
    {
        for (int i = 0; i < heights.Length; i++)
        {
            FillRect(p, x, y, x + 2, y + heights[i] - 1, colours[i]);
            FillRect(p, x + 2, y, x + 2, y + heights[i] - 1, Color.Lerp(colours[i], Ink, 0.35f));
            FillRect(p, x, y + heights[i] - 3, x + 2, y + heights[i] - 3, Paper);
            x += 3;
        }
    }

    private static void DrawFloorThings(Color[,] p)
    {
        // Round-ended rug in front of the bed.
        for (int x = 62; x <= 180; x++)
        for (int y = 6; y <= 20; y++)
        {
            float fromEnd = Mathf.Max(0f, Mathf.Max(70 - x, x - 172)) / 8f, up = (y - 13) / 7.5f;
            float d = fromEnd * fromEnd + up * up;
            if (d <= 1f)
                p[x, y] = d > 0.78f || y == 6 || y == 20 ? SageFold : y == 9 || y == 17 ? Cream : Sage;
        }

        Stamp(p, 6, 3, FloorClothes);
        Stamp(p, 30, 14, PaperBall);
        Stamp(p, 38, 4, PaperBall);
        Stamp(p, 100, 20, Trainer);
        Stamp(p, 113, 18, Trainer);
        Stamp(p, 222, 7, SchoolBag);
    }

    // Wall timetable with today's red SWE305 8:00 AM class.
    private static void DrawTimetable(Color[,] p, int x0, int y0)
    {
        FillRect(p, x0, y0, x0 + 31, y0 + 37, Ink);
        FillRect(p, x0 + 1, y0 + 1, x0 + 30, y0 + 36, Paper);
        FillRect(p, x0 + 1, y0 + 28, x0 + 30, y0 + 36, RetroPalette.Hex(0x2F6BB0));
        DrawTinyText(p, x0 + 4, y0 + 30, "SWE305", RetroPalette.Cream);
        FillRect(p, x0 + 2, y0 + 18, x0 + 29, y0 + 26, RetroPalette.Red);
        DrawTinyText(p, x0 + 4, y0 + 20, "8:00AM", RetroPalette.Cream);
        Color[] classes = { Blue, RetroPalette.Yellow, RetroPalette.Green, Lilac, RetroPalette.Orange };
        for (int row = 0; row < 3; row++)
        for (int day = 0; day < 5; day++)
        {
            int x = x0 + 3 + day * 5 + (day > 2 ? 1 : 0), y = y0 + 12 - row * 5;
            FillRect(p, x, y, x + 3, y + 3, (row * 2 + day) % 3 == 0 ? classes[(row + day) % 5] : CreamShade);
        }
        foreach (int x in new[] { x0 + 2, x0 + 29 })                                                // pins
            p[x, y0 + 35] = RetroPalette.Yellow;
    }

    private static Color[,] DrawWantedPoster()
    {
        const int w = 31, h = 34;
        var p = new Color[w, h];
        FillRect(p, 0, 0, w - 1, h - 1, Ink);
        FillRect(p, 1, 1, w - 2, h - 2, RetroPalette.Hex(0xEBD3A0));
        FillRect(p, 1, 1, w - 2, 1, RetroPalette.Hex(0xC9A86B));
        DrawTinyText(p, 2, 26, "WANTED", RetroPalette.Hex(0xA82834));
        FillRect(p, 7, 10, 23, 23, RetroPalette.Hex(0xC9A86B));
        Stamp(p, 8, 12, MonkeyFace);
        DrawTinyText(p, 5, 3, "THIEF!", Ink);
        p[15, h - 2] = RetroPalette.Red;
        return p;
    }

    private static Color[,] DrawAirFlow(int frame)
    {
        var p = new Color[28, 7];
        for (int i = 0; i < 4; i++)
        for (int y = 0; y < 7; y++)
            if ((y + frame + i) % 3 != 0)
                p[2 + i * 7 + ((y + frame) / 2 % 2), y] = new Color(0.45f, 0.72f, 0.86f, 0.25f + y * 0.08f);
        return p;
    }

    // ---------- Drawing from text ----------

    private static Color[,] Drawing(string[] rows)
    {
        int width = 0;
        foreach (string row in rows)
            width = Mathf.Max(width, row.Length);
        var p = new Color[width, rows.Length];
        Stamp(p, 0, 0, rows);
        return p;
    }

    private static void Stamp(Color[,] p, int x, int y, string[] rows)
    {
        for (int r = 0; r < rows.Length; r++)
        for (int c = 0; c < rows[r].Length; c++)
            if (rows[r][c] != '.')
                FillRect(p, x + c, y + rows.Length - 1 - r, x + c, y + rows.Length - 1 - r, rows[r][c] == 'K' ? Ink : RoomColours[rows[r][c]]);
    }
}
