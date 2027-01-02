using UnityEngine;

// Small pixel pictures drawn from text, for screens that are built while the game runs.
public static class RetroPixelIcons
{
    // One 14x12 picture per level: sun, storm, exam paper, night deadline, graduation cap.
    private static readonly string[][] Levels =
    {
        new[]
        {
            "......Y.......", "..Y...Y...Y...", "...Y.....Y....", ".....YYY......", "....YYYYY.....", "YY..YYYYY..YY.",
            "....YYYYY.....", ".....YYY......", "...Y.....Y....", "..Y...Y...Y...", "......Y.......", "..............",
        },
        new[]
        {
            "..............", "....WWWW......", "...WWWWWWWW...", ".WWWWWWWWWWW..", "WWWWWWWWWWWWW.", ".SSSSSSSSSSS..",
            "..............", "..B...Y...B...", ".B...YY..B..B.", "....YYY.B..B..", "..B..Y.....B..", ".B..Y.....B...",
        },
        new[]
        {
            "..WWWWWWWW....", "..WIIIIIWW....", "..WWWWWWWW..O.", "..WIIIIWWW.OO.", "..WWWWWWWWOO..", "..WIIIIIWOO...",
            "..WWWWWWOOW...", "..WIIIWIOWW...", "..WWWWWWWWW...", "..WRRWWWWWW...", "..WRRWWWWWW...", "..WWWWWWWWW...",
        },
        new[]
        {
            "....WWW.....Y.", "..WWWW....Y...", ".WWWW.........", ".WWW.......Y..", "WWWW..........", "WWWW...Y......",
            "WWWW..........", ".WWW.......W..", ".WWWW.....WW..", "..WWWWWWWWW...", "....WWWWWW....", "..............",
        },
        new[]
        {
            "......II......", "....IIIIII....", "..IIIIIIIIII..", "IIIIIIIIIIIIII", "..IIIIIIIIII.Y", "....IIIIII...Y",
            "...I.IIII.I..Y", "...IIIIIIII..Y", "...IIIIIIII.YY", "....IIIIII..YY", "..............", "..............",
        },
    };

    private static readonly string[] Padlock =
    {
        "....IIII....", "...I....I...", "...I....I...", "...I....I...", ".YYYYYYYYYY.", ".YYYYYYYYYY.",
        ".YYYYIIYYYY.", ".YYYYIIYYYY.", ".YYYYIIYYYY.", ".YYYYYYYYYY.",
    };

    public static Sprite Level(int level) => Draw("Level Icon " + level, Levels[level - 1]);
    public static Sprite Lock() => Draw("Padlock", Padlock);

    /// <summary>An open paper scroll with a gold border, a crimson ribbon and a gold seal.</summary>
    public static Sprite Diploma()
    {
        const int width = 152, height = 106;
        Color paper = RetroPalette.Hex(0xF7E8C0), shade = RetroPalette.Hex(0xE3CC94), roll = RetroPalette.Hex(0xC9A968),
            gold = RetroPalette.Hex(0xD9A52B), shine = RetroPalette.Hex(0xFFE37A), crimson = RetroPalette.Hex(0xB3203A),
            fold = RetroPalette.Hex(0x7E1428), ink = RetroPalette.Ink;
        var pixels = new Color[width, height];
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            bool rolled = y < 9 || y >= height - 9;
            int side = Mathf.Min(x, width - 1 - x), end = Mathf.Min(y, height - 1 - y);
            if (rolled)
                pixels[x, y] = side == 0 && (end == 0 || end == 8) ? Color.clear
                    : side == 0 || end == 0 || end == 8 ? ink : side < 4 || end == 6 || end == 7 ? roll : end == 2 ? paper : shade;
            else if (side >= 4)
                pixels[x, y] = side == 4 ? ink : side == 5 || end == 9 ? shade
                    : (side == 9 && end >= 13) || (end == 13 && side >= 9) ? gold : paper;
        }

        // Ribbon tails below the seal, in the bottom right corner.
        const int cx = 129, cy = 29;
        for (int i = 0; i < 17; i++)
        for (int w = 0; w < 6; w++)
        {
            bool notch = i > 13 && (w == 2 || w == 3);
            if (notch)
                continue;
            pixels[cx - 7 - i / 4 + w, cy - 4 - i] = w == 0 || w == 5 ? fold : crimson;
            pixels[cx + 2 + i / 4 + w, cy - 4 - i] = w == 0 || w == 5 ? fold : crimson;
        }

        for (int x = -10; x <= 10; x++)
        for (int y = -10; y <= 10; y++)
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            if (distance > 10.3f)
                continue;
            bool star = Mathf.Abs(x) + Mathf.Abs(y) <= 4 || (x == 0 && Mathf.Abs(y) <= 5) || (y == 0 && Mathf.Abs(x) <= 5);
            pixels[cx + x, cy + y] = distance > 9.2f ? ink : star ? crimson : distance > 7.4f && distance < 8.4f ? ink
                : x + y < -6 ? RetroPalette.Hex(0xB98420) : x - y < -5 ? shine : gold;
        }

        return ToSprite("XMUM Diploma", pixels);
    }

    private static Sprite Draw(string name, string[] rows)
    {
        var pixels = new Color[rows[0].Length, rows.Length];
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[0].Length; x++)
            pixels[x, rows.Length - 1 - y] = Ink(rows[y][x]);
        return ToSprite(name, pixels);
    }

    private static Color Ink(char c)
    {
        switch (c)
        {
            case 'Y': return RetroPalette.Yellow;
            case 'O': return RetroPalette.Orange;
            case 'R': return RetroPalette.Red;
            case 'W': return Color.white;
            case 'S': return RetroPalette.Hex(0x8A8AA8);
            case 'B': return RetroPalette.Hex(0x3FA7D6);
            case 'I': return RetroPalette.Ink;
            default: return Color.clear;
        }
    }

    private static Sprite ToSprite(string name, Color[,] pixels)
    {
        int width = pixels.GetLength(0), height = pixels.GetLength(1);
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
            texture.SetPixel(x, y, pixels[x, y]);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 12f);
    }
}
