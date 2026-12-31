using UnityEngine;

/// <summary>
/// Data-driven difficulty & hazard progression profile for each XMUM campaign level:
///  - Level 1 (Sunny Morning): Basking Lizards + Furong Bridge Geese + Note-Thief Monkeys
///  - Level 2 (Sepang Thunderstorm): Lizards + Bush-Ambush Snakes + Durians + Puddles + Rain & Shelters
///  - Level 3 (Final Exam Rush): Monkeys + Snakes + Lizards + Durians + Steady & Lane-Weaving Oncoming E-Scooters
///  - Level 4 (The 11:59 Deadline): Night Security Buggy (0.85s Headlight Cone) + Snakes + Lizards + Night Scooters
///  - Level 5 (Graduation Day Finale): Full Campus Gauntlet (x < 134) + Clear Boss Runway for Monkey King Finale
/// </summary>
[CreateAssetMenu(menuName = "XMUM/Obstacles/Obstacle Level Profile", fileName = "ObstacleLevelProfile")]
public sealed class ObstacleLevelProfile : ScriptableObject
{
    [Header("Level Identity")]
    [Range(1, 5)] public int levelNumber = 1;
    public string profileTitle = "Level 1 — Sunny Sepang Morning";
    public Vector2 defaultLaneBounds = new Vector2(-2.85f, 0.25f);

    [Header("Wildlife Hazard Gates")]
    public bool enableMonkeys = true;
    public bool enableLizards = true;
    public bool enableFurongGeese = true;
    public bool enableBushSnakes = false;

    [Header("Environmental & Traffic Gates")]
    public bool enableFallingDurians = false;
    public bool enableSlipperyPuddles = false;
    public bool enableTropicalRain = false;
    public bool enableOncomingScooters = false;
    public bool allowWeavingScooters = false;
    public bool enableSecurityBuggy = false;

    [Header("Route & Set-Piece Guardrails")]
    [Tooltip("If > 0, random spawners (durians, scooters, buggies) stop past this world X so finale set-pieces stay clean.")]
    [Min(0f)] public float randomSpawnerCutoffX = 0f;
    [Tooltip("Minimum safe breathing radius kept free of placed hazards around lit Level 4 'Night Lamp' pools.")]
    [Min(0f)] public float nightLampSafeRadius = 3.5f;

    [Header("Smart Attacks (aim at the path the student is running, always after a clear '!')")]
    public bool smartAttacks = false;

    [Header("Monkey (Note-Thief Pounce)")]
    [Min(0.1f)] public float monkeyTelegraphSeconds = 0.35f;
    [Min(0f)] public float monkeyEnergyCost = 14f;
    [Min(0f)] public float monkeyStolenSeconds = 2f;

    [Header("Monitor Lizard (Startled Sprint)")]
    [Min(0.1f)] public float lizardTelegraphSeconds = 0.25f;
    [Min(1f)] public float lizardSprintSpeed = 7.4f;
    [Min(0f)] public float lizardEnergyCost = 12f;

    [Header("Furong Lake Goose Family")]
    [Range(0, 4)] public int goslingCount = 2;
    [Min(0.5f)] public float gooseWaddleSpeed = 1.85f;
    [Min(0f)] public float gooseEnergyCost = 10f;

    [Header("Verge Bush-Ambush Snake")]
    [Min(0.1f)] public float snakeTelegraphSeconds = 0.40f;
    [Min(2f)] public float snakeStrikeSpeed = 9.5f;
    [Min(0f)] public float snakeImpactEnergyCost = 12f;
    [Min(0f)] public float snakeVenomTotalDrain = 9f;
    [Min(0.5f)] public float snakeVenomDuration = 3f;

    [Header("Falling Durians")]
    public Vector2 durianIntervalRange = new Vector2(5.2f, 8.2f);
    [Min(0.25f)] public float durianShadowTelegraphSeconds = 0.75f;
    [Min(0f)] public float durianEnergyCost = 12f;

    [Header("Level 2 Puddles & Tropical Rain")]
    [Min(0.2f)] public float puddleSlideDuration = 1.2f;
    [Range(0.3f, 0.95f)] public float puddleSpeedMultiplier = 0.65f;
    [Range(24, 160)] public int rainStreakCount = 84;
    public Vector2 thunderIntervalRange = new Vector2(7.5f, 13.5f);

    [Header("Level 3 Oncoming E-Scooters")]
    public Vector2 scooterIntervalRange = new Vector2(4.2f, 7.2f);
    [Min(0.25f)] public float scooterTelegraphSeconds = 0.65f;
    public Vector2 scooterSpeedRange = new Vector2(9.8f, 13.2f);
    [Min(0f)] public float scooterEnergyCost = 16f;
    [Range(0f, 1f)] public float weavingScooterChance = 0.45f;

    [Header("Level 4 Campus Security Buggy (Night Patrol)")]
    public Vector2 buggyIntervalRange = new Vector2(10.5f, 14.5f);
    [Min(0.35f)] public float buggyTelegraphSeconds = 1.0f;
    [Min(2f)] public float buggySpeed = 5.6f;
    [Min(0f)] public float buggyEnergyCost = 12f;
}
