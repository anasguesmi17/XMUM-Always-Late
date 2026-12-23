using UnityEngine;

// Small pixel icons for the in-level HUD: the student's head on the route strip and the status badges.
public sealed partial class RetroPixelArt
{
    private static readonly string[] RainDrop =
    {
        "....KK....",
        "....KK....",
        "...KWWK...",
        "...KWWK...",
        "..KWWWWK..",
        ".KWOWWWWK.",
        ".KWOWWWWK.",
        ".KWWOWWWK.",
        "..KWWWWK..",
        "...KKKK...",
    };

    private static readonly string[] Umbrella =
    {
        ".....KK.....",
        "...KKRRKK...",
        "..KRORRRRK..",
        ".KRORRRRRRK.",
        "KRRRRRRRRRRK",
        "KKRRKRRKRRKK",
        ".KKK.KK.KKK.",
        ".....KK.....",
        ".....KK.....",
        ".....KK.K...",
        ".....KKKK...",
        "......KK....",
    };

    private static readonly string[] DizzyStar =
    {
        "....KK....",
        "...KYYK...",
        "...KYYK...",
        "KKKKYYKKKK",
        "KYYYYYYYYK",
        ".KYYYYYYK.",
        "..KYYYYK..",
        ".KYYYYYYK.",
        ".KYYKKYYK.",
        ".KKK..KKK.",
    };

    private static readonly string[] BreathPuff =
    {
        "....KKKK....",
        "..KKOOOOKK..",
        ".KOOOOOOOOK.",
        "KOOOOOOOOOOK",
        "KOOOOOOOOOOK",
        ".KOOGGOOOGK.",
        "..KKKOOKKK..",
        "....KKK.....",
        "..KK........",
        "..KK........",
    };

    private static readonly string[] ScooterIcon =
    {
        ".......KKKK.",
        ".......KGGK.",
        "........KRK.",
        "........KRK.",
        "........KRK.",
        "KKK.....KRK.",
        "KRRKKKKKRRK.",
        "KKRRRRRRRRK.",
        ".KKKKKKKKKK.",
        "KGOGK..KGOGK",
        ".KKK....KKK.",
    };

    public Sprite HudStudent, HudRain, HudShelter, HudDizzy, HudBreathe, HudScooter;

    public static RetroPixelArt LoadHud()
    {
        var art = new RetroPixelArt
        {
            HudStudent = Character("HUD Student", StudentHead, 0),
            HudRain = Character("HUD Rain", RainDrop, 0),
            HudShelter = Character("HUD Shelter", Umbrella, 0),
            HudDizzy = Character("HUD Dizzy", DizzyStar, 0),
            HudBreathe = Character("HUD Breathe", BreathPuff, 0),
            HudScooter = Character("HUD Scooter", ScooterIcon, 0),
        };
        UnityEditor.AssetDatabase.SaveAssets();
        return art;
    }
}
