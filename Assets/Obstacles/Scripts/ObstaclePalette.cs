using UnityEngine;

/// <summary>
/// Shared 16-bit XMUM retro pixel palette for obstacles, telegraphs, popups, and tropical weather.
/// Matches Member 5's RetroPalette (#1B1B2F 1px ink outline, 12 PPU) across all three levels.
/// </summary>
public static class ObstaclePalette
{
    public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
    public static readonly Color Ink = Hex(0x1B1B2F);
    public static readonly Color Slate = Hex(0x3A3A5C);
    public static readonly Color Cream = Hex(0xF4E9C9);
    public static readonly Color Yellow = Hex(0xFFD23F);
    public static readonly Color Orange = Hex(0xFF7A3D);
    public static readonly Color Red = Hex(0xE63946);
    public static readonly Color Green = Hex(0x5BC970);

    // XMUM Wildlife & Tropical Weather accents
    public static readonly Color VenomGreen = Hex(0x7AE582);
    public static readonly Color RainLight = Hex(0xBCE7FD, 0.85f);
    public static readonly Color RainMid = Hex(0x74B3CE, 0.72f);
    public static readonly Color PuddleSurface = Hex(0x4EA8DE, 0.88f);
    public static readonly Color PuddleDeep = Hex(0x2B6CB0, 0.92f);
    public static readonly Color PuddleHighlight = Hex(0xD8F3FF, 0.95f);
    public static readonly Color GooseWhite = Hex(0xF4F8FF);
    public static readonly Color GooseShade = Hex(0xCBD5E1);
    public static readonly Color GoslingYellow = Hex(0xFFE066);
    public static readonly Color GoslingShade = Hex(0xE6A82E);
    public static readonly Color Bougainvillea = Hex(0xD83A7E);
    public static readonly Color DurianShell = Hex(0x8C9A3C);
    public static readonly Color DurianDark = Hex(0x5F6B24);
    public static readonly Color ShelterTeal = Hex(0x2A9D8F);
    public static readonly Color Terracotta = Hex(0xD2482F);

    public static Color Hex(int rgb, float alpha = 1f)
    {
        return new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >> 8) & 0xFF) / 255f,
            (rgb & 0xFF) / 255f,
            alpha);
    }
}
