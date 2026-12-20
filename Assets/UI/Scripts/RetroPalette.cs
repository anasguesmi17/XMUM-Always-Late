using UnityEngine;

// Shared colours for every retro UI screen, so menus, HUD and popups all match.
public static class RetroPalette
{
    public static readonly Color Ink = Hex(0x1B1B2F);     // outlines, shadows, dark text
    public static readonly Color Slate = Hex(0x3A3A5C);   // panel backgrounds
    public static readonly Color Cream = Hex(0xF4E9C9);   // buttons, light text
    public static readonly Color Yellow = Hex(0xFFD23F);  // selected / highlight
    public static readonly Color Orange = Hex(0xFF7A3D);  // titles, pressed, accents
    public static readonly Color Red = Hex(0xE63946);     // danger, low time
    public static readonly Color Green = Hex(0x5BC970);   // success, full energy

    public static Color Hex(int rgb, float alpha = 1f) =>
        new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);
}
