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
