using System;

// Bottom-up pixel grid shared by the editor rebuild and offline export.
internal sealed class CampusPixels
{
    internal const int PrefabCount = 14; // Remaining entries are standalone scenery textures.
    internal static readonly string[] Names = {
        "FurongBridge", "LY5_DormTower", "D5_HostelParking", "Guardhouse",
        "A3_GreatHall", "B1_CoveredWalkway", "LY3_ExamBlock", "Promenade", "HillMarker",
        "Mamak", "NightLamp", "LY5_NightLaptop", "GraduationStage", "GradBanner",
        "GoldenSky", "GoldenHills", "HillEmbankment", "ParkingBay",
        "NightSky", "NightHills", "GradSky"
    };

    const int Ink = 0x1B1B2F, White = 0xFFF5DC, Shade = 0xAFBBC4, Brick = 0xBE503F;
    const int Red = 0xC82834, Gold = 0xFFCC57, Teal = 0x235464;
    internal readonly int Width, Height;
    internal readonly int[] Pixels;

    internal CampusPixels(int index)
    {
        Width = new[] {312, 140, 192, 104, 184, 144, 190, 240, 20, 168, 49, 140, 160, 84, 432, 384, 924, 27, 432, 384, 432}[index];
        Height = new[] {86, 174, 110, 58, 142, 55, 111, 200, 32, 76, 84, 174, 96, 72, 276, 113, 456, 13, 276, 113, 276}[index];
        Pixels = new int[Width * Height];
        switch (index)
        {
            case 9: Mamak(); break;
            case 10: Lamp(); break;
            case 11: Laptop(); break;
            case 12: Festival(true); break;
            case 13: Festival(false); break;
            case 18: Sky(true); return;
            case 19: NightHills(); return;
            case 20: Sky(false); return;
            case 14: Sunrise(); return;
            case 15: Ridges(); return;
            case 16: Terrace(); return;
            case 17: Bay(); return;
            case 0: Bridge(); break;
            case 1: Dorm(); break;
            case 2: Parking(); break;
            case 3: Gate(); break;
            case 4: Hall(); break;
            case 5: Walkway(); break;
            case 6: Exam(); break;
            case 7: Garden(); return;
            case 8:
                Rect(8, 1, 4, 17, White);
                Rect(1, 17, 18, 14, Gold);
                for (int i = 0; i < 6; i++)
                    Rect(5 + i, 22 + i, 4, 3, Ink);
                Rect(8, 26, 7, 2, Ink);
                Rect(13, 21, 2, 7, Ink);
                break;
        }
        var original = (int[])Pixels.Clone();
        // Translucent lamp glow should fade out without a dark border.
        if (index == 10)
            for (int i = 0; i < original.Length; i++)
                if (original[i] > 0xFFFFFF) original[i] = 0;
        for (int i = 0; i < Pixels.Length; i++)
            if (Pixels[i] == 0 && ((i >= Width && original[i - Width] != 0) ||
                (i + Width < Pixels.Length && original[i + Width] != 0) ||
                (i % Width > 0 && original[i - 1] != 0) ||
                (i % Width < Width - 1 && original[i + 1] != 0)))
                Pixels[i] = Ink;
    }

    void Rect(int x, int y, int w, int h, int color)
    {
        for (int row = y; row < y + h; row++)
            for (int col = x; col < x + w; col++)
                Pixels[row * Width + col] = color;
    }

    // Three bits per row, from top to bottom.
    void Sign(string text, int center, int y, int bg = Teal, int fg = White)
    {
        const string keys = " ABCDEFGHIJKLMNOPQRSTUVWXYZ123456";
        string[] rows = { "00000","25755","65656","34443","65556","74647","74644",
            "34553","55755","72227","11152","55655","44447","57755","57775","25552",
            "65644","25573","65655","34216","72222","55557","55552","55775","55255",
            "55222","71247","26227","61247","61216","55711","74616","34757" };
        int x = center - text.Length * 2;
        Rect(x - 3, y, text.Length * 4 + 5, 11, Ink);
        Rect(x - 2, y + 1, text.Length * 4 + 3, 9, bg);
        foreach (char c in text)
        {
            string glyph = rows[keys.IndexOf(c)];
            for (int j = 0; j < 5; j++)
                for (int k = 0; k < 3; k++)
                    if (((glyph[j] - '0') & (4 >> k)) != 0)
                        Rect(x + k, y + 7 - j, 1, 1, fg);
            x += 4;
        }
    }

    void Glass(int x, int y, int w, int h)
    {
        Rect(x, y, w, h, Ink);
        Rect(x + 1, y + 1, w - 2, h - 2, Teal);
        Rect(x + 1, y + h / 2, w - 2, h / 2 - 1, 0x5997A7);
        Rect(x + 2, y + 2, 1, h - 4, 0xACE0D8);
        Rect(x + w / 2, y, 1, h, Ink);
    }

    void Block(int x, int y, int bays, int floors)
    {
        int w = bays * 12 + 6;
        Rect(x, y, w, floors * 12, White);
        for (int j = 0; j < floors; j++)
        {
            int b = y + j * 12;
            Rect(x, b, w, 2, Shade);
            Rect(x, b + 10, w, 2, Brick);
            for (int i = 0; i < bays; i++)
            {
                Glass(x + 4 + i * 12, b + 2, 8, 8);
                if ((i + 3 * j) % 7 == 1) Rect(x + 5 + i * 12, b + 3, 3, 5, Gold);
            }
        }
    }

    void Roof(int x, int y, int w, int color = Red)
    {
        Rect(x, y, w, 3, Ink);
        for (int j = 0; j < 12; j++)
        {
            Rect(x + j * 2, y + 3 + j, w - j * 4, 1, color);
            for (int i = 2 * j + 2; i < w - j * 2; i += 7)
                Rect(x + i, y + 3 + j, 1, 1, 0xFF8354);
        }
        Rect(x + 20, y + 15, w - 40, 2, 0x812E37);
    }

    void Bridge()
    {
        Rect(0, 0, 312, 22, 0x65784E);
        for (int i = 0; i < 108; i++)
            Rect(i * 73 % 301, i * 13 % 21, 2 + i % 9, 1, i % 3 == 0 ? 0xB7C479 : 0x405E49);
        for (int x = 14; x < 312; x += 56)
        {
            Rect(x, 5, 13, 18, Ink);
            Rect(x + 1, 6, 7, 16, 0x817578);
            Rect(x - 3, 4, 19, 1, 0xD4CE87);
        }
        Rect(0, 21, 312, 40, Ink);
        for (int x = 0; x < 312; x += 8)
        {
            Rect(x, 26, 7, 33, 0x484D57);
            Rect(x, 26, 1, 33, 0x686372);
            Rect(x + 4, 29 + x % 17, 1, 9, 0x393945);
        }
        for (int x = 0; x < 312; x++)
        {
            int top = 80 - (x - 156) * (x - 156) / 1217;
            if (x % 12 < 3)
            {
                Rect(x, 59, 1, top - 58, Red);
                Rect(x, 22, 1, 6, Red);
            }
            Rect(x, top - 2, 1, 5, Ink);
            Rect(x, top - 1, 1, 3, Red);
            Rect(x, top + 1, 1, 1, 0xFF7962);
        }
        Rect(0, 61, 312, 2, Red);
        Rect(0, 27, 312, 3, Red);
        Rect(0, 30, 312, 1, 0xFF7962);
        Sign("FURONG", 156, 11, Red);
    }

    void Dorm()
    {
        Block(9, 1, 9, 11);
        Block(36, 1, 5, 13);
        Rect(60, 1, 19, 156, Brick);
        for (int j = 0; j < 11; j++) Glass(64, 14 + 12 * j, 11, 9);
        Roof(22, 155, 95);
        Roof(3, 132, 53);
        Roof(84, 132, 53);
        Glass(48, 1, 44, 20);
        for (int i = -35; i <= 35; i++)
        {
            int h = 24 - i * i / 160;
            Rect(70 + i, h, 1, 6, Shade);
            Rect(70 + i, h + 2, 1, 5, White);
        }
        Sign("LY5", 70, 144, Red);
    }

    void Parking()
    {
        Block(9, 20, 14, 6);
        Roof(3, 91, 186, Brick);
        for (int x = 9; x < 180; x += 42) Rect(x, 20, 6, 72, Brick);
        Sign("D5 HOSTEL", 62, 72, Red);
        Sign("D6 CAI FAN", 147, 24, Gold, Ink);
        Rect(1, 1, 190, 19, 0x505567);
        for (int j = 0; j < 9; j++)
        {
            int x = j * 21 + 3;
            for (int i = 0; i < 16; i++) Rect(x + i / 4, i + 2, 1, 1, White);
            if (j % 3 == 1) continue;
            Rect(x + 4, 5, 15, 13, Ink);
            Rect(x + 5, 6, 13, 11, j % 2 == 0 ? Shade : Red);
            Rect(x + 6, 10, 11, 4, Teal);
            Rect(x + 6, 7, 3, 2, Gold);
            Rect(x + 14, 7, 3, 2, Gold);
        }
    }

    void Gate()
    {
        Rect(9, 1, 47, 35, White);
        Rect(9, 1, 47, 6, Brick);
        Glass(12, 11, 24, 19);
        Glass(38, 1, 15, 29);
        Roof(2, 35, 61, 0xEF712F);
        Sign("GUARD", 32, 29);
        Rect(61, 1, 6, 18, Gold);
        Rect(62, 16, 40, 4, White);
        for (int i = 0; i < 5; i++) Rect(62 + i * 8, 16, 4, 4, Red);
    }

    void Hall()
    {
        Block(44, 20, 8, 9);
        Roof(36, 124, 118);
        Block(6, 1, 14, 4);
        Roof(1, 48, 182, Brick);
        for (int i = 0; i < 6; i++) Rect(58 + i * 13, 1, 7, 47, White);
        Glass(77, 1, 30, 26);
        Sign("A3 LINC", 95, 114, Red);
        Sign("KOPI", 32, 14, 0x713E34);
        for (int x = 15; x < 49; x += 4) Rect(x, 10, 4, 5, x % 8 == 3 ? Red : White);
    }

    void Walkway()
    {
        for (int x = 8; x < 144; x += 31)
        {
            Rect(x, 1, 6, 34, Shade);
            Rect(x, 1, 4, 34, White);
            Rect(x - 2, 1, 10, 5, Brick);
        }
        Roof(2, 34, 140);
        Sign("B1 CLINIC", 36, 24);
        Sign("MAYBANK", 104, 24, Gold, Ink);
        Rect(2, 1, 140, 2, Shade);
    }

    void Exam()
    {
        Rect(5, 1, 180, 94, White);
        for (int i = 0; i < 9; i++)
        {
            int x = 5 + i * 20;
            Glass(x + 8, 4, 12, 89);
            for (int j = 18; j < 93; j += 15) Rect(x + 8, j, 12, 2, Shade);
            Rect(x, 1, 8, 94, Brick);
            Rect(x + 6, 1, 2, 94, 0x803735);
            for (int j = 4; j < 94; j += 4) Rect(x + j % 3, j, 4, 1, 0xE77A54);
        }
        Rect(12, 96, 166, 13, Shade);
        Rect(1, 93, 188, 8, White);
        Rect(1, 93, 188, 2, 0x768393);
        Glass(74, 1, 42, 23);
        Sign("LY3 EXAM HALL", 95, 22, Red);
    }

    void Garden()
    {
        Rect(0, 0, 240, 200, 0x85CEE2);
        Rect(0, 0, 240, 103, 0xA1DBDE);
        Rect(0, 0, 240, 70, 0xC3E7D7);
        for (int i = 0; i < 3; i++)
        {
            int x = 8 + 80 * i, y = 118 + i * 37 % 62;
            Rect(x, y, 58, 4, White);
            Rect(x + 9, y, 33, 9, White);
            Rect(x + 17, y, 13, 14, White);
        }
        for (int x = 0; x < 240; x++)
        {
            Rect(x, 0, 1, 51 + (int)(10 * Math.Cos(x * Math.PI / 60)), 0x609F90);
            Rect(x, 0, 1, 34 + (x * 23 % 11), 0x39735E);
        }
        Rect(0, 0, 240, 27, 0x87B756);
        Rect(0, 0, 240, 19, Ink);
        Rect(0, 1, 240, 16, 0xBE8170);
        for (int j = 1; j < 17; j += 4)
        {
            Rect(0, j, 240, 1, 0x985E5C);
            for (int x = j % 8; x < 240; x += 12) Rect(x, j, 1, 4, 0x985E5C);
        }
        Rect(0, 16, 240, 2, White);
    }

    void Sunrise()
    {
        int[] tones = { 0xFFE9A2, 0xFFD58B, 0xFFBA80, 0xFA9E79, 0xED8580, 0xBB7792, 0x88769F };
        for (int y = 0; y < Height; y++)
        {
            Rect(0, y, Width, 1, tones[y / 40]);
            int dy = y - 183;
            if (Math.Abs(dy) <= 26)
            {
                int span = (int)Math.Sqrt(676 - dy * dy);
                Rect(304 - span, y, span * 2 + 1, 1, 0xFFF6BA);
            }
        }
        for (int i = 0; i < 14; i++)
        {
            int x = 8 + i * 137 % 348, y = 118 + i * 43 % 139;
            Rect(x, y, 66, 2, 0xFFDC99);
            Rect(x + 9, y + 2, 46, 4, 0xFFE6B3);
            Rect(x + 17, y + 6, 19, 4, 0xFFE6B3);
            Rect(x + 21, y + 10, 11, 2, White);
        }
        for (int i = 0; i < 5; i++)
        {
            int x = 85 + i * 14, y = 198 - Math.Abs(i - 2) * 6;
            Rect(x, y, 3, 1, Ink);
            Rect(x - 2, y + 1, 2, 1, Ink);
            Rect(x + 3, y + 1, 2, 1, Ink);
        }
    }

    void Ridges()
    {
        for (int x = 0; x < Width; x++)
        {
            double a = 2 * Math.PI * x / Width;
            int far = 83 + (int)(15 * Math.Sin(2 * a) + 8 * Math.Cos(5 * a));
            int near = 55 + (int)(9 * Math.Sin(3 * a) + 5 * Math.Cos(8 * a));
            Rect(x, 0, 1, far, 0xC08079);
            Rect(x, far - 2, 1, 2, 0xFFBC75);
            Rect(x, far, 1, 1, Ink);
            Rect(x, 0, 1, near, 0x766476);
            Rect(x, near - 3, 1, 3, 0xDF9460);
        }
        for (int x = 0; x < Width; x += 8)
        {
            int h = 31 + (int)(5 * Math.Sin(x * Math.PI / 48)) + (x / 8 * 13 % 5);
            Rect(x, 0, 8, h, 0x405958);
            Rect(x + 1, h, 6, 2, 0x9DAB60);
            Rect(x + 3, h + 2, 2, 1, Gold);
        }
    }

    void Terrace()
    {
        // 77 x 38 world units. The first 44 units climb 19, then the grade levels off.
        for (int x = 0; x < Width; x++)
        {
            int surface = 198 + Math.Min(228, x * 19 / 44);
            for (int y = 0; y < surface; y++)
            {
                int depth = (surface - y) % 54;
                int stone = (x + y / 6 % 2 * 7) % 15;
                int color = depth < 3 ? 0xB4CB61 : depth < 15 ? 0x689749 : 0x416B42;
                if (depth > 24)
                    color = y % 6 == 0 || stone == 0 ? 0x544955 :
                        y % 6 == 5 ? 0xD0AE88 : (x / 15 + y / 6) % 3 == 0 ? 0x947E76 : 0xAA9180;
                if (depth == 1 || depth == 25) color = Ink;
                Rect(x, y, 1, 1, color);
            }
            for (int y = surface - 23; y > 0; y -= 54)
            {
                int leaf = (x + y / 54 * 17) % 41;
                if (leaf > 22) continue;
                int h = 4 + (int)(6 * Math.Abs(Math.Sin(leaf * .28)));
                Rect(x, y, 1, h, 0x254F45);
                Rect(x, y + 2, 1, h - 2, 0x478348);
                Rect(x, y + h, 1, 2, 0x96BF52);
                Rect(x, y + h + 2, 1, 1, Ink);
            }
        }
    }

    void Bay()
    {
        Rect(0, 0, Width, Height, Ink);
        Rect(1, 1, 25, 11, 0x454858);
        Rect(2, 2, 2, 9, White);
        Rect(23, 2, 2, 9, White);
        Rect(4, 9, 19, 2, Gold);
        for (int x = 6; x < 22; x += 5) Rect(x, 2, 3, 1, Gold);
        Rect(12, 4, 3, 4, White);
        Rect(10, 7, 7, 1, White);
    }

    const int Wine = 0x892540, Mint = 0x44BCAB, Cream = 0xFFF6AC;

    void Disc(int x, int y, int r, int color)
    {
        for (int j = -r; j <= r; j++)
        {
            int d = (int)Math.Sqrt(r * r - j * j);
            Rect(x - d, y + j, d * 2 + 1, 1, color);
        }
    }

    void Chair(int x, int y, int c)
    {
        Rect(x, y, 2, 8, c);
        Rect(x + 8, y, 2, 8, c);
        Rect(x, y + 6, 10, 9, Ink);
        Rect(x + 1, y + 7, 8, 7, c);
        Rect(x + 2, y + 12, 6, 1, White);
        Rect(x + 3, y + 9, 4, 2, Ink);
    }

    void Mamak()
    {
        Rect(30, 2, 108, 51, Ink);
        Rect(34, 6, 100, 41, 0xA04634);
        for (int x = 36; x < 132; x += 12)
        {
            Rect(x, 23, 10, 17, Gold);
            Rect(x, 25, 10, 14, Cream);
            Rect(x + 2, 23, 6, 5 + x % 7, Teal);
            Rect(x + 3, 26, 2, 2, Mint);
            Rect(x, 5, 10, 11, Wine);
        }
        Rect(27, 17, 114, 6, Ink);
        Rect(28, 20, 112, 2, Shade);
        for (int x = 68; x < 104; x += 12)
        {
            Rect(x, 23, 11, 6, Shade);
            Rect(x, 28, 11, 2, White);
            Rect(x + 4, 30, 3, 2, Ink);
        }
        for (int i = 0; i < 12; i++)
        {
            int x = 24 + i * 10;
            int c = i % 2 == 0 ? Red : White;
            Rect(x, 45, 10, 13, c);
            Rect(x, 44, 10, 4, i % 2 == 0 ? Wine : Gold);
            Rect(x + 1, 42, 8, 2, c);
        }
        for (int i = 0; i < 120; i++)
        {
            int d = i % 40 - 20, y = 36 + d * d / 55;
            Rect(i + 24, y, 1, 1, Ink);
            if (i % 8 != 4) continue;
            Disc(i + 24, y - 2, 2, Gold);
            Disc(i + 24, y - 2, 1, White);
        }
        Rect(58, 54, 52, 19, Ink);
        Rect(59, 55, 50, 17, Gold);
        Sign("MAMAK", 84, 58, Wine, Cream);
        for (int x = 3; x < 140; x += 126)
        {
            Chair(x, 1, Red);
            Chair(x + 26, 1, Red);
            Rect(x + 17, 2, 2, 12, Shade);
            Rect(x + 11, 1, 14, 2, Shade);
            Rect(x + 8, 12, 20, 3, Shade);
            Rect(x + 8, 14, 20, 1, White);
            Rect(x + 15, 15, 4, 6, Gold);
            Rect(x + 16, 20, 1, 4, White);
        }
    }

    void Lamp()
    {
        // High byte carries partial alpha for the three rings of light.
        Disc(24, 60, 22, 0x18FFB733);
        Disc(24, 60, 16, 0x30FFC444);
        Disc(24, 60, 11, 0x60FFCF66);
        Rect(22, 1, 5, 53, Ink);
        Rect(23, 3, 1, 48, Shade);
        Rect(19, 1, 11, 4, Ink);
        Rect(18, 52, 13, 16, Ink);
        Rect(19, 54, 11, 12, Gold);
        Rect(21, 55, 7, 10, Cream);
        Rect(24, 54, 1, 12, White);
        for (int i = 0; i < 9; i++) Rect(15 + i, 67 + i, 19 - i * 2, 1, Ink);
        Rect(16, 67, 17, 1, Mint);
    }

    void Laptop()
    {
        Dorm();
        for (int i = 0; i < Pixels.Length; i++)
        {
            int c = Pixels[i];
            if (c == 0 || c == Ink) continue;
            Pixels[i] = c == White ? 0x596280 : c == Shade ? 0x414863 :
                c == Red || c == Brick ? 0x74334A : 0x16213D;
        }
        // Right wing, ninth floor. One lit room with an open laptop silhouette.
        Rect(99, 98, 10, 10, 0xB16A47);
        Rect(100, 99, 8, 8, Gold);
        Rect(101, 100, 6, 6, Cream);
        Rect(102, 100, 4, 3, Ink);
        Rect(101, 99, 6, 1, Ink);
        Rect(103, 101, 2, 1, Mint);
    }

    void Festival(bool stage)
    {
        int mid = Width / 2;
        foreach (int x in new[] { 12, Width - 13 })
        {
            Rect(x - 4, 1, 9, 62, Wine);
            Rect(x - 3, 2, 5, 61, Red);
            for (int i = 0; i < 48; i++) Rect(x - 4 + i % 8, 8 + i, 2, 3, Gold);
            Rect(x - 7, 1, 15, 6, Ink);
            Rect(x - 7, 5, 15, 2, Gold);
            Disc(x, 64, 5, Gold);
        }
        Rect(9, 48, Width - 18, 16, Wine);
        Rect(9, 63, Width - 18, 2, Gold);
        for (int x = 18; x < Width - 20; x += 8)
            for (int j = 0; j < 4; j++) Rect(x + j, 47 - j, 7 - 2 * j, 1, j % 2 == 0 ? Gold : Red);
        Sign(stage ? "GRADUATION" : "CONGRATS", mid, 51, Red, White);
        if (!stage) return;
        Rect(5, 1, Width - 10, 12, Ink);
        Rect(6, 5, Width - 12, 6, 0x955442);
        for (int j = 0; j < 12; j++)
        {
            Rect(mid - 24 + j, j + 1, 48 - j * 2, 1, Gold);
            Rect(mid - 21 + j, j + 1, 42 - j * 2, 1, Red);
        }
        for (int x = 24; x <= 136; x += 14)
            if (Math.Abs(x - mid) > 20) Chair(x - 5, 13, Teal);
        Rect(mid - 10, 13, 20, 21, Wine);
        Rect(mid - 13, 33, 26, 4, Gold);
        Rect(mid + 6, 37, 2, 6, Ink);
        Rect(mid + 3, 42, 5, 2, Ink);
        Disc(mid, 24, 6, Gold);
        Disc(mid, 24, 4, Red);
        for (int i = 0; i <= 24; i++)
        {
            int x = 8 + i * 6, y = 86 - (i - 12) * (i - 12) / 6;
            Disc(x, y, 6, Ink);
            Disc(x, y, 5, i % 3 == 0 ? Red : i % 3 == 1 ? Gold : Mint);
            Rect(x - 3, y + 2, 3, 2, White);
        }
        Sign("CONGRATS", mid, 66, Teal);
    }

    void Sky(bool night)
    {
        int[] colors = night ? new[] {0x504675,0x363665,0x222754,0x151C42,0x0B1130}
                             : new[] {0xFFCF89,0xFFE3A8,0xABE6ED,0x73D5ED,0x55B9EA};
        for (int y = 0; y < Height; y++)
            Rect(0, y, Width, 1, colors[y * 5 / Height]);
        var rng = new Random(305);
        for (int i = 0; i < (night ? 240 : 16); i++)
        {
            int x = rng.Next(4, Width - 40), y = rng.Next(50, Height - 10);
            if (night)
            {
                Rect(x, y, 1, 1, Shade);
                if (i % 9 != 0) continue;
                Rect(x - 1, y, 3, 1, White);
                Rect(x, y - 1, 1, 3, White);
            }
            else
            {
                Rect(x, y, 38, 3, White);
                Rect(x + 9, y + 3, 18, 5, White);
            }
        }
        Disc(302, 154, 20, night ? 0x444878 : Gold);
        Disc(302, 154, 16, Cream);
        if (night) Disc(309, 159, 14, colors[2]);
    }

    void NightHills()
    {
        Ridges();
        for (int i = 0; i < Pixels.Length; i++)
        {
            int c = Pixels[i];
            if (c == 0) continue;
            Pixels[i] = c == Gold ? 0x7095AC : c == 0x405958 ? 0x10263B :
                c == 0x766476 ? 0x203455 : c == 0x9DAB60 ? 0x245062 : 0x374570;
        }
    }
}
