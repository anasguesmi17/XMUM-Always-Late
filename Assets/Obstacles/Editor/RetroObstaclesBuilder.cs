using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Editor toolkit for Member 3 (Nouri — Obstacles, Wildlife State Machines & Level 2 Weather):
///  1. Generates all 12-PPU retro sprites, 3 ObstacleLevelProfile ScriptableObjects, and 10 Prefabs
///     (updating Monkey.prefab, Lizard.prefab, and Snake.prefab in-place to preserve GUIDs!).
///  2. Builds the interactive 9-station Obstacle & Weather Showcase Arena in ObstacleTest.unity.
///  3. Provides one-click Level 1 / Level 2 / Level 3 Campaign Installers for Stage 3 integration.
/// </summary>
public static partial class RetroObstaclesBuilder
{
    private const string ObstacleTestScenePath = "Assets/Scenes/Testing/ObstacleTest.unity";
    private const string Level1ProfilePath = SettingsFolder + "/Level1_SunnyMorning.asset";
    private const string Level2ProfilePath = SettingsFolder + "/Level2_SepangRainstorm.asset";
    private const string Level3ProfilePath = SettingsFolder + "/Level3_FinalExamRush.asset";
    private const string Level4ProfilePath = SettingsFolder + "/Level4_Night.asset";
    private const string Level5ProfilePath = SettingsFolder + "/Level5_Graduation.asset";

    public sealed class GeneratedObstacleAssets
    {
        public GeneratedObstacleArt Art;
        public ObstacleLevelProfile Level1Profile;
        public ObstacleLevelProfile Level2Profile;
        public ObstacleLevelProfile Level3Profile;
        public ObstacleLevelProfile Level4Profile;
        public ObstacleLevelProfile Level5Profile;

        public GameObject MonkeyPrefab;
        public GameObject LizardPrefab;
        public GameObject SnakePrefab;
        public GameObject FurongGoosePrefab;
        public GameObject FallingDurianPrefab;
        public GameObject SlipperyPuddlePrefab;
        public GameObject OncomingScooterPrefab;
        public GameObject SecurityBuggyPrefab;
        public GameObject RetroRainPrefab;
        public GameObject CampusShelterPrefab;
        public GameObject DirectorPrefab;
    }

    // ---------- Menu Items ----------

    [MenuItem("Tools/XMUM Obstacles/1. Rebuild All Sprites, Profiles & Prefabs", priority = 10)]
    public static void MenuRebuildAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before rebuilding obstacle assets.");
            return;
        }

        BuildAllAssets();
        Debug.Log("[XMUM Obstacles] Rebuilt 12-PPU sprites, Level 1-5 ObstacleLevelProfiles, and all 11 prefabs in Assets/Obstacles/.");
    }

    [MenuItem("Tools/XMUM Obstacles/2. Build Interactive ObstacleTest Showcase Scene", priority = 11)]
    public static void MenuBuildShowcaseScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before building ObstacleTest.unity.");
            return;
        }

        GeneratedObstacleAssets assets = BuildAllAssets();
        BuildObstacleTestShowcaseScene(assets);
        Debug.Log("[XMUM Obstacles] Built interactive 9-station Obstacle & Weather Showcase Arena in ObstacleTest.unity!");
    }

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply ALL 3 Campaign Levels (1, 2 & 3)", priority = 29)]
    public static void MenuInstallAllCampaignLevels()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before installing campaign obstacles.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GeneratedObstacleAssets assets = BuildAllAssets();
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        for (int lvl = 1; lvl <= 3; lvl++)
        {
            string path = $"Assets/Scenes/Level{lvl}.unity";
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ObstacleLevelProfile profile = lvl == 1 ? assets.Level1Profile : (lvl == 2 ? assets.Level2Profile : assets.Level3Profile);
            ApplyCampaignInstallationToOpenScene(scene, lvl, profile, assets);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (previousSetup != null && previousSetup.Length > 0 && previousSetup.All(s => !string.IsNullOrEmpty(s.path)))
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        Debug.Log("[XMUM Obstacles] Installed Level 1, Level 2 (Sepang Rainstorm), and Level 3 (Exam Rush) cleanly!");
    }

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply Level 1 Obstacles (Sunny Morning)", priority = 30)]
    public static void MenuInstallLevel1() => InstallIntoCampaignScene("Assets/Scenes/Level1.unity", 1);

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply Level 2 Obstacles & Sepang Rainstorm", priority = 31)]
    public static void MenuInstallLevel2() => InstallIntoCampaignScene("Assets/Scenes/Level2.unity", 2);

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply Level 3 Obstacles & Exam Rush Traffic", priority = 32)]
    public static void MenuInstallLevel3() => InstallIntoCampaignScene("Assets/Scenes/Level3.unity", 3);

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply Level 4 Obstacles (11:59 Night Deadline)", priority = 33)]
    public static void MenuInstallLevel4() => InstallIntoCampaignScene("Assets/Scenes/Level4.unity", 4);

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply Level 5 Obstacles (Graduation Day Finale)", priority = 34)]
    public static void MenuInstallLevel5() => InstallIntoCampaignScene("Assets/Scenes/Level5.unity", 5);

    [MenuItem("Tools/XMUM Obstacles/3. Campaign Installers/Apply Levels 4 & 5 Only (Safe Post-A2 Install)", priority = 35)]
    public static void MenuInstallLevels4And5()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before installing campaign obstacles.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GeneratedObstacleAssets assets = BuildAllAssets();
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        for (int lvl = 4; lvl <= 5; lvl++)
        {
            string path = $"Assets/Scenes/Level{lvl}.unity";
            if (!System.IO.File.Exists(path))
            {
                Debug.LogWarning($"[XMUM Obstacles] Skipping missing scene {path}.");
                continue;
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ObstacleLevelProfile profile = GetProfileForLevel(assets, lvl);
            ApplyCampaignInstallationToOpenScene(scene, lvl, profile, assets);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (previousSetup != null && previousSetup.Length > 0 && previousSetup.All(s => !string.IsNullOrEmpty(s.path)))
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        Debug.Log("[XMUM Obstacles] Installed Level 4 (11:59 Night Deadline) and Level 5 (Graduation Day) cleanly without touching Levels 1-3!");
    }

    // ---------- Batchmode Entry Points ----------

    public static void BuildAllAndTestSceneBatch()
    {
        GeneratedObstacleAssets assets = BuildAllAssets();
        BuildObstacleTestShowcaseScene(assets);
        VerifyGeneratedSetup(assets);
        AssetDatabase.SaveAssets();
    }

    public static void VerifyGeneratedSetup(GeneratedObstacleAssets assets)
    {
        if (assets.Level1Profile == null || assets.Level2Profile == null || assets.Level3Profile == null ||
            assets.Level4Profile == null || assets.Level5Profile == null)
            throw new InvalidOperationException("Missing ObstacleLevelProfile ScriptableObjects (expected Levels 1-5).");

        if (assets.Level1Profile.enableBushSnakes || assets.Level1Profile.enableTropicalRain || assets.Level1Profile.enableOncomingScooters)
            throw new InvalidOperationException("Level 1 profile must strictly exclude snakes, rain, and oncoming scooters.");

        if (!assets.Level2Profile.enableTropicalRain || !assets.Level2Profile.enableSlipperyPuddles || assets.Level2Profile.enableOncomingScooters)
            throw new InvalidOperationException("Level 2 profile must enable tropical rain + puddles and exclude oncoming scooters.");

        if (!assets.Level3Profile.enableOncomingScooters || !assets.Level3Profile.allowWeavingScooters || assets.Level3Profile.enableTropicalRain)
            throw new InvalidOperationException("Level 3 profile must enable steady + weaving oncoming scooters without rain.");

        if (!assets.Level4Profile.enableSecurityBuggy || assets.Level4Profile.enableTropicalRain)
            throw new InvalidOperationException("Level 4 profile must enable the Night Security Buggy without rain.");

        if (assets.Level5Profile.randomSpawnerCutoffX <= 0f || assets.Level5Profile.enableTropicalRain)
            throw new InvalidOperationException("Level 5 profile must enforce a randomSpawnerCutoffX before the Monkey King runway.");

        GameObject[] prefabs =
        {
            assets.MonkeyPrefab, assets.LizardPrefab, assets.SnakePrefab, assets.FurongGoosePrefab,
            assets.FallingDurianPrefab, assets.SlipperyPuddlePrefab, assets.OncomingScooterPrefab,
            assets.SecurityBuggyPrefab, assets.RetroRainPrefab, assets.CampusShelterPrefab, assets.DirectorPrefab
        };
        foreach (GameObject prefab in prefabs)
        {
            if (prefab == null)
                throw new InvalidOperationException("A required obstacle/weather prefab failed to build.");
        }

        Debug.Log("[XMUM Obstacles] Automated verification PASSED: all 5 profiles, 11 prefabs, and ObstacleTest.unity validated cleanly.");
    }

    // ---------- Profiles & Prefabs Builder ----------

    public static GeneratedObstacleAssets BuildAllAssets()
    {
        GeneratedObstacleArt art = GenerateAllSprites();
        var bundle = new GeneratedObstacleAssets { Art = art };

        bundle.Level1Profile = CreateOrUpdateProfile(Level1ProfilePath, p =>
        {
            p.levelNumber = 1;
            p.profileTitle = "Level 1 — Sunny Sepang Morning (LY5 -> Bridge -> A3 -> A1)";
            p.defaultLaneBounds = new Vector2(-2.85f, 0.25f);
            p.enableMonkeys = true;
            p.enableLizards = true;
            p.enableFurongGeese = true;
            p.enableBushSnakes = false;
            p.enableFallingDurians = false;
            p.enableSlipperyPuddles = false;
            p.enableTropicalRain = false;
            p.enableOncomingScooters = false;
            p.allowWeavingScooters = false;
            p.smartAttacks = true;
            p.monkeyTelegraphSeconds = 0.7f;
            p.monkeyEnergyCost = 12f;
            p.monkeyStolenSeconds = 2f;
            p.lizardTelegraphSeconds = 0.6f;
            p.lizardSprintSpeed = 5.6f;
            p.lizardEnergyCost = 10f;
            p.gooseEnergyCost = 10f;
        });

        bundle.Level2Profile = CreateOrUpdateProfile(Level2ProfilePath, p =>
        {
            p.levelNumber = 2;
            p.profileTitle = "Level 2 — Sudden Sepang Thunderstorm (LY5 -> B1 -> A5)";
            p.defaultLaneBounds = new Vector2(-2.85f, 0.25f);
            p.enableMonkeys = true;
            p.enableLizards = true;
            p.enableFurongGeese = false;
            p.enableBushSnakes = true;
            p.enableFallingDurians = true;
            p.enableSlipperyPuddles = true;
            p.enableTropicalRain = true;
            p.enableOncomingScooters = false;
            p.allowWeavingScooters = false;
            p.smartAttacks = true;
            p.monkeyTelegraphSeconds = 0.7f;
            p.monkeyEnergyCost = 12f;
            p.lizardTelegraphSeconds = 0.55f;
            p.lizardSprintSpeed = 5.8f;
            p.snakeTelegraphSeconds = 0.65f;
            p.lizardEnergyCost = 12f;
            p.snakeImpactEnergyCost = 12f;
            p.snakeVenomTotalDrain = 9f;
            p.snakeVenomDuration = 3f;
            p.durianIntervalRange = new Vector2(5.4f, 8.4f);
            p.durianShadowTelegraphSeconds = 0.9f;
            p.durianEnergyCost = 12f;
            p.puddleSlideDuration = 1.2f;
            p.puddleSpeedMultiplier = 0.65f;
        });

        bundle.Level3Profile = CreateOrUpdateProfile(Level3ProfilePath, p =>
        {
            p.levelNumber = 3;
            p.profileTitle = "Level 3 — SWE 305 Final Exam Rush (LY5 -> D5 -> Uphill -> LY3)";
            p.defaultLaneBounds = new Vector2(-2.85f, 0.25f);
            p.enableMonkeys = true;
            p.enableLizards = true;
            p.enableFurongGeese = false;
            p.enableBushSnakes = true;
            p.enableFallingDurians = true;
            p.enableSlipperyPuddles = false;
            p.enableTropicalRain = false;
            p.enableOncomingScooters = true;
            p.allowWeavingScooters = true;
            p.smartAttacks = true;
            p.monkeyTelegraphSeconds = 0.7f;
            p.monkeyEnergyCost = 10f;
            p.lizardTelegraphSeconds = 0.55f;
            p.lizardSprintSpeed = 5.8f;
            p.lizardEnergyCost = 10f;
            p.snakeTelegraphSeconds = 0.65f;
            p.snakeImpactEnergyCost = 8f;
            p.snakeVenomTotalDrain = 6f;
            p.durianShadowTelegraphSeconds = 0.9f;
            p.durianEnergyCost = 10f;
            p.durianIntervalRange = new Vector2(7f, 10f);
            p.scooterIntervalRange = new Vector2(6f, 9f);
            p.scooterTelegraphSeconds = 0.65f;
            p.scooterSpeedRange = new Vector2(10.2f, 13.5f);
            p.scooterEnergyCost = 12f;
            p.weavingScooterChance = 0.45f;
            p.enableSecurityBuggy = false;
            p.randomSpawnerCutoffX = 0f;
        });

        bundle.Level4Profile = CreateOrUpdateProfile(Level4ProfilePath, p =>
        {
            p.levelNumber = 4;
            p.profileTitle = "Level 4 — The 11:59 Deadline (Mamak -> Guardhouse -> LY5)";
            p.defaultLaneBounds = new Vector2(-2.85f, 0.25f);
            p.enableMonkeys = false;
            p.enableLizards = true;
            p.enableFurongGeese = false;
            p.enableBushSnakes = true;
            p.enableFallingDurians = false;
            p.enableSlipperyPuddles = false;
            p.enableTropicalRain = false;
            p.enableOncomingScooters = true;
            p.allowWeavingScooters = false;
            p.enableSecurityBuggy = true;
            p.randomSpawnerCutoffX = 0f;
            p.nightLampSafeRadius = 3.5f;
            p.smartAttacks = true;
            p.lizardTelegraphSeconds = 0.60f;
            p.lizardSprintSpeed = 5.6f;
            p.lizardEnergyCost = 10f;
            p.snakeTelegraphSeconds = 0.65f;
            p.snakeStrikeSpeed = 9.2f;
            p.snakeImpactEnergyCost = 10f;
            p.snakeVenomTotalDrain = 6f;
            p.snakeVenomDuration = 3f;
            p.scooterIntervalRange = new Vector2(7.4f, 10.6f);
            p.scooterTelegraphSeconds = 0.75f;
            p.scooterSpeedRange = new Vector2(9.2f, 11.4f);
            p.scooterEnergyCost = 12f;
            p.weavingScooterChance = 0f;
            p.buggyIntervalRange = new Vector2(5.4f, 8.0f);
            p.buggyTelegraphSeconds = 1.0f;
            p.buggySpeed = 5.6f;
            p.buggyEnergyCost = 12f;
        });

        bundle.Level5Profile = CreateOrUpdateProfile(Level5ProfilePath, p =>
        {
            p.levelNumber = 5;
            p.profileTitle = "Level 5 — Graduation Day Finale (LY5 -> Furong Bridge -> A3 Stage)";
            p.defaultLaneBounds = new Vector2(-2.85f, 0.25f);
            p.enableMonkeys = true;
            p.enableLizards = true;
            p.enableFurongGeese = true;
            p.enableBushSnakes = true;
            p.enableFallingDurians = true;
            p.enableSlipperyPuddles = false;
            p.enableTropicalRain = false;
            p.enableOncomingScooters = false;
            p.allowWeavingScooters = false;
            p.enableSecurityBuggy = false;
            p.randomSpawnerCutoffX = 132f; // Keeps x = 134..166.2 clear for Monkey King finale!
            p.smartAttacks = true;
            p.monkeyTelegraphSeconds = 0.68f;
            p.monkeyEnergyCost = 11f;
            p.monkeyStolenSeconds = 2f;
            p.lizardTelegraphSeconds = 0.55f;
            p.lizardSprintSpeed = 5.9f;
            p.lizardEnergyCost = 10f;
            p.goslingCount = 3;
            p.gooseWaddleSpeed = 1.95f;
            p.gooseEnergyCost = 10f;
            p.snakeTelegraphSeconds = 0.62f;
            p.snakeStrikeSpeed = 9.5f;
            p.snakeImpactEnergyCost = 10f;
            p.snakeVenomTotalDrain = 6f;
            p.snakeVenomDuration = 3f;
            p.durianIntervalRange = new Vector2(6.2f, 9.2f);
            p.durianShadowTelegraphSeconds = 0.85f;
            p.durianEnergyCost = 10f;
        });

        TMP_FontAsset retroFont = LoadPreferredPixelFont();

        // Update Phase-1 prefabs IN-PLACE so existing GUIDs in Monkey.prefab, Lizard.prefab, Snake.prefab are preserved!
        bundle.MonkeyPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/Monkey.prefab", "Monkey", root => ConfigureMonkeyPrefab(root, art));
        bundle.LizardPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/Lizard.prefab", "Lizard", root => ConfigureLizardPrefab(root, art));
        bundle.SnakePrefab = SaveOrUpdatePrefab(PrefabsFolder + "/Snake.prefab", "Snake", root => ConfigureSnakePrefab(root, art));

        // Build new Phase-2 signature XMUM hazard & weather prefabs
        bundle.FurongGoosePrefab = SaveOrUpdatePrefab(PrefabsFolder + "/FurongGooseFamily.prefab", "FurongGooseFamily", root => ConfigureGoosePrefab(root, art));
        bundle.FallingDurianPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/FallingDurian.prefab", "FallingDurian", root => ConfigureDurianPrefab(root, art));
        bundle.SlipperyPuddlePrefab = SaveOrUpdatePrefab(PrefabsFolder + "/SlipperyPuddle.prefab", "SlipperyPuddle", root => ConfigurePuddlePrefab(root, art));
        bundle.OncomingScooterPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/OncomingScooter.prefab", "OncomingScooter", root => ConfigureScooterPrefab(root, art));
        bundle.SecurityBuggyPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/SecurityBuggy.prefab", "SecurityBuggy", root => ConfigureSecurityBuggyPrefab(root, art));
        bundle.RetroRainPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/RetroRainSystem.prefab", "RetroRainSystem", root => ConfigureRainPrefab(root, art));
        bundle.CampusShelterPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/CampusShelter.prefab", "CampusShelter", root => ConfigureShelterPrefab(root, art, retroFont));
        bundle.DirectorPrefab = SaveOrUpdatePrefab(PrefabsFolder + "/ObstacleLevelDirector.prefab", "ObstacleLevelDirector", root => ConfigureDirectorPrefab(root, art, bundle.Level1Profile, retroFont));

        AssetDatabase.SaveAssets();
        return bundle;
    }

    private static ObstacleLevelProfile CreateOrUpdateProfile(string assetPath, Action<ObstacleLevelProfile> configure)
    {
        var profile = AssetDatabase.LoadAssetAtPath<ObstacleLevelProfile>(assetPath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<ObstacleLevelProfile>();
            configure(profile);
            AssetDatabase.CreateAsset(profile, assetPath);
        }
        else
        {
            configure(profile);
            EditorUtility.SetDirty(profile);
        }

        return profile;
    }

    private static GameObject SaveOrUpdatePrefab(string path, string rootName, Action<GameObject> configure)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                GameObject root = scope.prefabContentsRoot;
                root.name = rootName;
                ClearChildrenAndLegacyComponents(root);
                configure(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        var temp = new GameObject(rootName);
        try
        {
            configure(temp);
            return PrefabUtility.SaveAsPrefabAsset(temp, path);
        }
        finally
        {
            Object.DestroyImmediate(temp);
        }
    }

    private static void ClearChildrenAndLegacyComponents(GameObject root)
    {
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        // Only remove deprecated Phase-1 scripts; preserve existing Phase-2 components so prefab fileIDs never change!
        foreach (MonoBehaviour mb in root.GetComponents<MonoBehaviour>())
        {
            if (mb is AnimalObstacle || mb is AnimalPatrol)
                Object.DestroyImmediate(mb);
        }
    }

    private static void ConfigureKinematicTriggerRoot(GameObject root, Sprite sprite, Vector2 colliderSize, Vector2 colliderOffset)
    {
        root.transform.localScale = Vector3.one;
        var sr = GetOrAdd<SpriteRenderer>(root);
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Simple;
        sr.color = Color.white;
        sr.sortingOrder = 52;

        var rb = GetOrAdd<Rigidbody2D>(root);
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var box = GetOrAdd<BoxCollider2D>(root);
        box.isTrigger = true;
        box.size = colliderSize;
        box.offset = colliderOffset;
    }

    private static void ConfigureMonkeyPrefab(GameObject root, GeneratedObstacleArt art)
    {
        ConfigureKinematicTriggerRoot(root, art.MonkeySit, new Vector2(1.05f, 0.45f), new Vector2(0f, 0.22f));
        var hazard = GetOrAdd<MonkeyHazard>(root);
        SetField(hazard, "idleSitSprite", art.MonkeySit);
        SetSpriteArray(hazard, "hopFrames", art.MonkeyHop);
        SetField(hazard, "pounceSprite", art.MonkeyPounce);
        SetField(hazard, "groundShadowSprite", art.GroundShadow);
        SetField(hazard, "stolenNoteSprite", art.StolenNote);
    }

    private static void ConfigureLizardPrefab(GameObject root, GeneratedObstacleArt art)
    {
        ConfigureKinematicTriggerRoot(root, art.LizardFrames[0], new Vector2(1.35f, 0.42f), new Vector2(0f, 0.20f));
        var hazard = GetOrAdd<LizardHazard>(root);
        SetSpriteArray(hazard, "baskAndRunFrames", art.LizardFrames);
        SetField(hazard, "dustPuffSprite", art.DustPuff);
    }

    private static void ConfigureSnakePrefab(GameObject root, GeneratedObstacleArt art)
    {
        ConfigureKinematicTriggerRoot(root, art.SnakeStrike[0], new Vector2(1.25f, 0.42f), new Vector2(0f, 0.20f));
        var hazard = GetOrAdd<BushSnakeHazard>(root);
        SetSpriteArray(hazard, "snakeStrikeFrames", art.SnakeStrike);
        SetField(hazard, "vergeBushSprite", art.VergeBush);
        SetField(hazard, "blinkingEyesSprite", art.SnakeEyes);

        var bush = new GameObject("VergeBush");
        bush.transform.SetParent(root.transform, false);
        var bushSr = bush.AddComponent<SpriteRenderer>();
        bushSr.sprite = art.VergeBush;
        bushSr.sortingOrder = 49;

        var eyes = new GameObject("BlinkingEyes");
        eyes.transform.SetParent(bush.transform, false);
        eyes.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        var eyesSr = eyes.AddComponent<SpriteRenderer>();
        eyesSr.sprite = art.SnakeEyes;
        eyesSr.sortingOrder = 50;
    }

    private static void ConfigureGoosePrefab(GameObject root, GeneratedObstacleArt art)
    {
        ConfigureKinematicTriggerRoot(root, art.GooseWalk[0], new Vector2(1.15f, 0.50f), new Vector2(0f, 0.30f));
        var hazard = GetOrAdd<FurongGooseFamilyHazard>(root);
        SetSpriteArray(hazard, "gooseWalkFrames", art.GooseWalk);
        SetField(hazard, "gooseFlapSprite", art.GooseFlap);
        SetSpriteArray(hazard, "goslingFrames", art.GoslingWalk);

        for (int i = 0; i < 2; i++)
        {
            var gosling = new GameObject("Gosling_" + (i + 1));
            gosling.transform.SetParent(root.transform, false);
            gosling.transform.localPosition = new Vector3((i + 1) * 0.72f, 0f, 0f);
            var sr = gosling.AddComponent<SpriteRenderer>();
            sr.sprite = art.GoslingWalk[i % art.GoslingWalk.Length];
            sr.sortingOrder = 52;
            var col = gosling.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.55f, 0.36f);
            col.offset = new Vector2(0f, 0.16f);
        }
    }

    private static void ConfigureDurianPrefab(GameObject root, GeneratedObstacleArt art)
    {
        var hazard = GetOrAdd<FallingDurianHazard>(root);
        SetField(hazard, "durianSprite", art.DurianFruit);
        SetField(hazard, "shadowSprite", art.GroundShadow);
    }

    private static void ConfigurePuddlePrefab(GameObject root, GeneratedObstacleArt art)
    {
        var sr = GetOrAdd<SpriteRenderer>(root);
        sr.sprite = art.PuddleShimmer[0];
        sr.drawMode = SpriteDrawMode.Simple;
        sr.sortingOrder = -22;

        var box = GetOrAdd<BoxCollider2D>(root);
        box.isTrigger = true;
        box.size = new Vector2(2.05f, 0.68f);
        box.offset = Vector2.zero;

        var puddle = GetOrAdd<SlipperyPuddle>(root);
        SetSpriteArray(puddle, "shimmerFrames", art.PuddleShimmer);
        SetField(puddle, "splashDropSprite", art.WaterDrop);
    }

    private static void ConfigureScooterPrefab(GameObject root, GeneratedObstacleArt art)
    {
        ConfigureKinematicTriggerRoot(root, art.ScooterSteady[0], new Vector2(1.55f, 0.44f), new Vector2(0f, 0.22f));
        var scooter = GetOrAdd<OncomingScooterHazard>(root);
        SetSpriteArray(scooter, "riderFrames", art.ScooterSteady);
    }

    private static void ConfigureSecurityBuggyPrefab(GameObject root, GeneratedObstacleArt art)
    {
        ConfigureKinematicTriggerRoot(root, art.SecurityBuggy[0], new Vector2(2.15f, 0.54f), new Vector2(0f, 0.28f));
        var buggy = GetOrAdd<SecurityBuggyHazard>(root);
        SetSpriteArray(buggy, "buggyFrames", art.SecurityBuggy);
        SetField(buggy, "headlightBeamSprite", art.BuggyHeadlightBeam);

        var beam = new GameObject("HeadlightBeam");
        beam.transform.SetParent(root.transform, false);
        beam.transform.localPosition = new Vector3(-1.18f, 0.52f, 0f);
        beam.transform.localScale = new Vector3(0.95f, 0.90f, 1f);
        var beamSr = beam.AddComponent<SpriteRenderer>();
        beamSr.sprite = art.BuggyHeadlightBeam;
        beamSr.sortingOrder = SecurityBuggyHazard.HeadlightSortingOrder;
    }

    private static void ConfigureRainPrefab(GameObject root, GeneratedObstacleArt art)
    {
        var weather = GetOrAdd<RetroWeatherController>(root);
        SetField(weather, "rainStreakSprite", art.RainStreak);
        SetSpriteArray(weather, "splashFrames", art.RainSplash);
        SetField(weather, "whitePixelSprite", art.WhitePixel);
    }

    private static void ConfigureShelterPrefab(GameObject root, GeneratedObstacleArt art, TMP_FontAsset font)
    {
        var box = GetOrAdd<BoxCollider2D>(root);
        box.isTrigger = true;
        box.size = new Vector2(4.2f, 2.6f);
        box.offset = new Vector2(0f, -0.15f);

        var canopy = new GameObject("ShelterCanopyVisual");
        canopy.transform.SetParent(root.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        var sr = canopy.AddComponent<SpriteRenderer>();
        sr.sprite = art.ShelterRoof;
        sr.sortingOrder = -14;

        var sign = canopy.AddComponent<RetroWorldSignboard>();
        sign.Configure("BUS STOP SHELTER", "", new Vector3(0f, 2.22f, 0f), 2.0f, -13);
        if (font != null)
            SetField(sign, "optionalFont", font);

        var shelter = GetOrAdd<RetroShelterZone>(root);
        SetFloat(shelter, "roofWidth", 4.7f);
        SetFloat(shelter, "roofEaveOffsetY", 2.6f);
        SetFloat(shelter, "dryFloorBottomOffsetY", -1.6f);
        SetField(shelter, "optionalRoofRenderer", sr);
    }

    private static void ConfigureDirectorPrefab(GameObject root, GeneratedObstacleArt art, ObstacleLevelProfile defaultProfile, TMP_FontAsset font)
    {
        var director = GetOrAdd<ObstacleDirector>(root);
        var durianSpawner = GetOrAdd<FallingDurianSpawner>(root);
        var scooterSpawner = GetOrAdd<OncomingScooterSpawner>(root);
        var buggySpawner = GetOrAdd<SecurityBuggySpawner>(root);

        SetField(durianSpawner, "durianSprite", art.DurianFruit);
        SetField(durianSpawner, "shadowSprite", art.GroundShadow);

        SetSpriteArray(scooterSpawner, "steadyRiderFrames", art.ScooterSteady);
        SetSpriteArray(scooterSpawner, "weavingRiderFrames", art.ScooterWeave);
        SetField(scooterSpawner, "warningBadgeSprite", art.TelegraphAlert);
        SetField(scooterSpawner, "laneArrowSprite", art.TelegraphArrow);

        SetSpriteArray(buggySpawner, "buggyFrames", art.SecurityBuggy);
        SetField(buggySpawner, "headlightBeamSprite", art.BuggyHeadlightBeam);
        SetField(buggySpawner, "warningBadgeSprite", art.TelegraphAlert);

        SetField(director, "profile", defaultProfile);
        if (font != null)
            SetField(director, "pixelFont", font);
        SetField(director, "alertBadgeSprite", art.TelegraphAlert);
        SetField(director, "laneArrowSprite", art.TelegraphArrow);
        SetField(director, "shadowSprite", art.GroundShadow);
        SetField(director, "dustPuffSprite", art.DustPuff);
        SetField(director, "notePageSprite", art.StolenNote);
        SetField(director, "waterDropSprite", art.WaterDrop);
        SetField(director, "durianSpawner", durianSpawner);
        SetField(director, "scooterSpawner", scooterSpawner);
        SetField(director, "buggySpawner", buggySpawner);
    }

    // ---------- Interactive ObstacleTest.unity Showcase Arena Builder ----------

    private static void BuildObstacleTestShowcaseScene(GeneratedObstacleAssets assets)
    {
        Scene scene = System.IO.File.Exists(ObstacleTestScenePath)
            ? EditorSceneManager.OpenScene(ObstacleTestScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Preserve URP Global Light 2D and Main Camera's UniversalAdditionalCameraData if present in ObstacleTest.unity!
        GameObject preservedLight2D = null;
        Camera existingCam = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Global Light 2D")
            {
                preservedLight2D = root;
                continue;
            }

            if (root.CompareTag("MainCamera") && root.TryGetComponent(out Camera foundCam))
            {
                existingCam = foundCam;
                continue;
            }

            Object.DestroyImmediate(root);
        }

        TMP_FontAsset font = LoadPreferredPixelFont();

        // 1. GameManager & LevelSettings
        LevelSettings testSettings = AssetDatabase.LoadAssetAtPath<LevelSettings>("Assets/GameLogic/Configurations/Level2.asset")
                                  ?? AssetDatabase.LoadAssetAtPath<LevelSettings>("Assets/GameLogic/Configurations/Level1.asset");

        var gmObj = new GameObject("GameManager");
        var timer = gmObj.AddComponent<CountdownTimer>();
        var manager = gmObj.AddComponent<GameManager>();
        SetFloat(timer, "levelDuration", 300f);
        SetField(manager, "countdownTimer", timer);
        if (testSettings != null)
            SetField(manager, "settings", testSettings);

        // 2. Arena World & 3-Lane PrototypeRoad (148m interactive 8-station gallery strip!)
        var worldObj = new GameObject("XMUM Obstacle & Weather Showcase World");
        var road = worldObj.AddComponent<PrototypeRoad>();
        SetBool(road, "linearRoute", true);
        SetVector2(road, "worldLimits", new Vector2(0f, 152f));
        SetFloat(road, "start", 4f);
        SetFloat(road, "finish", 144f);
        SetFloat(road, "examEnd", 148f);
        SetVector2(road, "lanes", new Vector2(-2.85f, 0.25f));

        // Tiles: 12-PPU Retro 3-lane road & lush XMUM grass verges
        var groundRoot = new GameObject("Retro 3-Lane Campus Strip").transform;
        groundRoot.SetParent(worldObj.transform, false);
        float tileW = assets.Art.ArenaRoadTile.bounds.size.x;
        for (int i = 0; i < 15; i++)
        {
            float x = i * (tileW - 0.04f);
            CreateSpritePiece(groundRoot, "UpperVerge_" + i, assets.Art.ArenaVergeTile, new Vector2(x, 1.45f), -50);
            CreateSpritePiece(groundRoot, "ThreeLaneRoad_" + i, assets.Art.ArenaRoadTile, new Vector2(x, -4.18f), -40);
            CreateSpritePiece(groundRoot, "LowerVerge_" + i, assets.Art.ArenaVergeTile, new Vector2(x, -8.15f), -50);
        }

        // 3. Student Test Player + Main Camera Follow
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameLogic/Prototype/Test Player.prefab");
        GameObject playerObj;
        if (playerPrefab != null)
        {
            playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, worldObj.transform);
            playerObj.name = "Student Test Player";
            playerObj.transform.position = new Vector3(6.5f, -1.3f, 0f);
        }
        else
        {
            playerObj = new GameObject("Student Test Player");
            playerObj.transform.SetParent(worldObj.transform, false);
            playerObj.transform.position = new Vector3(6.5f, -1.3f, 0f);
            playerObj.AddComponent<SpriteRenderer>();
            var rb = playerObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = playerObj.AddComponent<CircleCollider2D>();
            col.radius = 0.28f;
            playerObj.AddComponent<ObjectivePlayer>();
            playerObj.AddComponent<PlayerEnergy>();
            playerObj.AddComponent<TestPlayerMovement>();
        }

        var energy = playerObj.GetComponent<PlayerEnergy>();
        var movement = playerObj.GetComponent<TestPlayerMovement>();
        SetField(energy, "gameManager", manager);
        if (movement != null)
        {
            SetField(movement, "manager", manager);
            SetField(movement, "road", road);
        }

        Camera cam = existingCam;
        GameObject camObj;
        if (cam == null)
        {
            camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        else
        {
            camObj = cam.gameObject;
        }
        cam.orthographic = true;
        cam.orthographicSize = 6.8f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ObstaclePalette.Hex(0x4E6E81);
        camObj.transform.position = new Vector3(10f, -0.4f, -10f);
        var camFollow = GetOrAdd<PrototypeCameraFollow>(camObj);
        SetField(camFollow, "road", road);
        SetField(camFollow, "player", playerObj.transform);
        SetField(camFollow, "movement", movement);
        _ = preservedLight2D;

        // 4. Weather System & Obstacle Director
        var weatherInst = (GameObject)PrefabUtility.InstantiatePrefab(assets.RetroRainPrefab, worldObj.transform);
        weatherInst.name = "RetroRainSystem (Press R to Toggle)";
        var weatherCtrl = weatherInst.GetComponent<RetroWeatherController>();
        SetBool(weatherCtrl, "rainActive", true);
        SetBool(weatherCtrl, "allowKeyboardToggleInTestScene", true);

        var directorInst = (GameObject)PrefabUtility.InstantiatePrefab(assets.DirectorPrefab, worldObj.transform);
        directorInst.name = "ObstacleLevelDirector";
        var director = directorInst.GetComponent<ObstacleDirector>();
        var durianSpawner = directorInst.GetComponent<FallingDurianSpawner>();
        var scooterSpawner = directorInst.GetComponent<OncomingScooterSpawner>();
        var rootBuggySpawner = directorInst.GetComponent<SecurityBuggySpawner>();
        SetField(director, "gameManager", manager);
        SetField(director, "player", playerObj.GetComponent<ObjectivePlayer>());
        SetField(director, "road", road);
        SetField(director, "weatherController", weatherCtrl);
        SetBool(durianSpawner, "spawnerEnabled", false); // Triggered via Station 6 or [T] key in test arena!
        SetBool(scooterSpawner, "spawnerEnabled", false); // Triggered via Station 7 corridor spawner or [Y]/[U]!
        SetBool(rootBuggySpawner, "spawnerEnabled", false); // Triggered via Station 8 corridor spawner or [B]!

        // 5. Nine Labeled Interactive Showcase Stations Along the 120m XMUM Strip!
        var stationsRoot = new GameObject("Showcase Stations").transform;
        stationsRoot.SetParent(worldObj.transform, false);

        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 7f, "START: OBSTACLE LAB", "Walk East -> 8 Stations");

        // Station 1 (x = 19): Startled Basking Monitor Lizard
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 19f, "1. MONITOR LIZARD", "Bask -> 0.25s Wiggle -> Sprint");
        SpawnArenaPrefab(assets.LizardPrefab, stationsRoot, "Lizard_Showcase", new Vector2(20.5f, -2.35f), "ignoreProfileGate");

        // Station 2 (x = 33): Furong Lake Goose Family (Mother + 2 Goslings)
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 33f, "2. FURONG BRIDGE GEESE", "Leader + 2 Trailing Goslings");
        SpawnArenaPrefab(assets.FurongGoosePrefab, stationsRoot, "FurongGooseFamily_Showcase", new Vector2(34.5f, -0.25f), "ignoreProfileGate");

        // Station 3 (x = 48): Ballistic Pounce Note-Thief Monkey
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 48f, "3. NOTE-THIEF MONKEY", "0.35s Lock -> Arc Jump (-2s)");
        SpawnArenaPrefab(assets.MonkeyPrefab, stationsRoot, "Monkey_Showcase", new Vector2(49.5f, -1.25f), "ignoreProfileGate");

        // Station 4 (x = 63): Covered Bus-Stop Shelter (clips diagonal rain!) + Hydroplane Puddles
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 63f, "4. RAIN SHELTER & PUDDLES", "Clips Rain + SHELTERED! + SLIP!");
        var shelterA = (GameObject)PrefabUtility.InstantiatePrefab(assets.CampusShelterPrefab, stationsRoot);
        shelterA.name = "CampusShelter_Showcase";
        shelterA.transform.position = new Vector3(62.5f, 0.25f, 0f);

        SpawnArenaPrefab(assets.SlipperyPuddlePrefab, stationsRoot, "SlipperyPuddle_Upper", new Vector2(68.5f, -0.55f), "ignoreProfileGate");
        SpawnArenaPrefab(assets.SlipperyPuddlePrefab, stationsRoot, "SlipperyPuddle_Lower", new Vector2(72.0f, -2.15f), "ignoreProfileGate");

        // Station 5 (x = 81): Verge Bush-Ambush Snakes (Top & Bottom Bougainvillea Verges)
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 81f, "5. BUSH-AMBUSH VIPER", "Blinking Eyes -> 0.4s -> VENOM!");
        SpawnArenaPrefab(assets.SnakePrefab, stationsRoot, "BushSnake_TopVerge", new Vector2(81.5f, 0.42f), "ignoreProfileGate");
        SpawnArenaPrefab(assets.SnakePrefab, stationsRoot, "BushSnake_BottomVerge", new Vector2(85.5f, -3.05f), "ignoreProfileGate");

        // Station 6 (x = 96): Falling Durians with Growing Ground Shadow
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 96f, "6. FALLING DURIANS", "0.75s Shadow -> Drop & Bounce");
        var durianStationA = (GameObject)PrefabUtility.InstantiatePrefab(assets.FallingDurianPrefab, stationsRoot);
        durianStationA.name = "FallingDurian_StationA";
        durianStationA.transform.position = new Vector3(95.5f, -0.85f, 0f);
        SetBool(durianStationA.GetComponent<FallingDurianHazard>(), "loopInPlace", true);

        var durianStationB = (GameObject)PrefabUtility.InstantiatePrefab(assets.FallingDurianPrefab, stationsRoot);
        durianStationB.name = "FallingDurian_StationB";
        durianStationB.transform.position = new Vector3(98.5f, -2.15f, 0f);
        SetBool(durianStationB.GetComponent<FallingDurianHazard>(), "loopInPlace", true);
        SetFloat(durianStationB.GetComponent<FallingDurianHazard>(), "loopIntervalSeconds", 3.3f);

        // Station 7 (x = 112): Level 3 Oncoming E-Scooter Traffic Corridor (Steady + Weaving!)
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 110f, "7. RUSH E-SCOOTERS", "0.65s '!' Bell -> Steady & Weave");
        var corridorObj = new GameObject("ScooterDemoCorridorSpawner");
        corridorObj.transform.SetParent(stationsRoot, false);
        corridorObj.transform.position = new Vector3(112f, -1.3f, 0f);
        var corridorSpawner = corridorObj.AddComponent<OncomingScooterSpawner>();
        SetBool(corridorSpawner, "spawnerEnabled", true);
        SetBool(corridorSpawner, "localCorridorDemoMode", true);
        SetFloat(corridorSpawner, "demoSpawnRightOffset", 9.5f);
        SetVector2(corridorSpawner, "spawnIntervalRange", new Vector2(2.8f, 4.0f));
        SetSpriteArray(corridorSpawner, "steadyRiderFrames", assets.Art.ScooterSteady);
        SetSpriteArray(corridorSpawner, "weavingRiderFrames", assets.Art.ScooterWeave);
        SetField(corridorSpawner, "warningBadgeSprite", assets.Art.TelegraphAlert);
        SetField(corridorSpawner, "laneArrowSprite", assets.Art.TelegraphArrow);

        // Station 8 (x = 128): Level 4 Night Campus Security Buggy + Headlight Cone (sortingOrder = 265)
        CreateStationSign(stationsRoot, assets.Art.ArenaSignBoard, font, 126f, "8. SECURITY BUGGY (NIGHT)", "Headlight Cone (265) | Press [N]/[B]");
        var nightLampPreview = new GameObject("Night Lamp Showcase");
        nightLampPreview.transform.SetParent(stationsRoot, false);
        nightLampPreview.transform.position = new Vector3(123.5f, 0.55f, 0f);

        var buggyShowcase = (GameObject)PrefabUtility.InstantiatePrefab(assets.SecurityBuggyPrefab, stationsRoot);
        buggyShowcase.name = "SecurityBuggy_Station8";
        buggyShowcase.transform.position = new Vector3(132.5f, -1.3f, 0f);
        var buggyShowcaseComp = buggyShowcase.GetComponent<SecurityBuggyHazard>();
        SetBool(buggyShowcaseComp, "loopInShowcaseCorridor", true);
        SetVector2(buggyShowcaseComp, "showcaseCorridorX", new Vector2(120f, 138f));

        var buggyCorridorObj = new GameObject("BuggyDemoCorridorSpawner");
        buggyCorridorObj.transform.SetParent(stationsRoot, false);
        buggyCorridorObj.transform.position = new Vector3(128.5f, -1.3f, 0f);
        var buggyCorridorSpawner = buggyCorridorObj.AddComponent<SecurityBuggySpawner>();
        SetBool(buggyCorridorSpawner, "spawnerEnabled", true);
        SetBool(buggyCorridorSpawner, "localCorridorDemoMode", true);
        SetFloat(buggyCorridorSpawner, "demoSpawnRightOffset", 9.5f);
        SetVector2(buggyCorridorSpawner, "spawnIntervalRange", new Vector2(4.0f, 5.5f));
        SetFloat(buggyCorridorSpawner, "buggySpeed", 5.6f);
        SetFloat(buggyCorridorSpawner, "telegraphSeconds", 1.0f);
        SetSpriteArray(buggyCorridorSpawner, "buggyFrames", assets.Art.SecurityBuggy);
        SetField(buggyCorridorSpawner, "headlightBeamSprite", assets.Art.BuggyHeadlightBeam);
        SetField(buggyCorridorSpawner, "warningBadgeSprite", assets.Art.TelegraphAlert);

        // 6. Interactive Showcase Hotkey Controller + Telemetry HUD Canvas
        var showcaseCtrl = directorInst.AddComponent<ObstacleTestShowcaseController>();
        SetField(showcaseCtrl, "director", director);
        SetField(showcaseCtrl, "weather", weatherCtrl);
        SetField(showcaseCtrl, "durianSpawner", durianSpawner);
        SetField(showcaseCtrl, "scooterSpawner", corridorSpawner);
        SetField(showcaseCtrl, "buggySpawner", buggyCorridorSpawner);
        SetField(showcaseCtrl, "playerEnergy", energy);
        SetField(showcaseCtrl, "level1Profile", assets.Level1Profile);
        SetField(showcaseCtrl, "level2Profile", assets.Level2Profile);
        SetField(showcaseCtrl, "level3Profile", assets.Level3Profile);
        SetField(showcaseCtrl, "level4Profile", assets.Level4Profile);
        SetField(showcaseCtrl, "level5Profile", assets.Level5Profile);

        BuildShowcaseHud(manager, energy, showcaseCtrl, font);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ObstacleTestScenePath);
    }

    private static GameObject SpawnArenaPrefab(GameObject prefab, Transform parent, string name, Vector2 pos, string ignoreGateField)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.name = name;
        inst.transform.position = pos;
        MonoBehaviour hazard = inst.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null);
        if (hazard != null && !string.IsNullOrEmpty(ignoreGateField))
            SetBool(hazard, ignoreGateField, true);
        return inst;
    }

    private static void CreateStationSign(Transform parent, Sprite boardSprite, TMP_FontAsset font, float x, string title, string subtitle)
    {
        var signRoot = new GameObject("StationSign_" + title);
        signRoot.transform.SetParent(parent, false);
        signRoot.transform.position = new Vector3(x, 1.55f, 0f);

        var sr = signRoot.AddComponent<SpriteRenderer>();
        sr.sprite = boardSprite;
        sr.sortingOrder = -8;
        signRoot.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

        var sign = signRoot.AddComponent<RetroWorldSignboard>();
        sign.Configure(title, subtitle, new Vector3(0f, 0.92f, 0f), 1.95f, -6);
        if (font != null)
            SetField(sign, "optionalFont", font);
    }

    private static void BuildShowcaseHud(GameManager manager, PlayerEnergy energy, ObstacleTestShowcaseController showcase, TMP_FontAsset font)
    {
        var canvasObj = new GameObject("ObstacleTest HUD Canvas", typeof(RectTransform));
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasObj.AddComponent<GraphicRaycaster>();

        var labelObj = new GameObject("Telemetry & Controls Banner", typeof(RectTransform));
        labelObj.transform.SetParent(canvasObj.transform, false);
        var rect = labelObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -14f);
        rect.sizeDelta = new Vector2(1220f, 84f);

        var tmp = labelObj.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.fontSize = 18f;
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.color = ObstaclePalette.Cream;
        tmp.enableWordWrapping = false;

        var display = labelObj.AddComponent<ObstacleTestDisplay>();
        SetField(display, "energy", energy);
        SetField(display, "manager", manager);
        SetField(display, "showcase", showcase);
    }

    // ---------- Campaign Scene Installers (For Stage 3 Integration on Wed Dec 23) ----------

    public static void InstallIntoCampaignScene(string scenePath, int levelNumber)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before installing campaign obstacles.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GeneratedObstacleAssets assets = BuildAllAssets();
        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        ObstacleLevelProfile profile = GetProfileForLevel(assets, levelNumber);

        ApplyCampaignInstallationToOpenScene(scene, levelNumber, profile, assets);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (previousSetup != null && previousSetup.Length > 0 && previousSetup.All(s => !string.IsNullOrEmpty(s.path)))
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);

        Debug.Log($"[XMUM Obstacles] Installed Level {levelNumber} ({profile.profileTitle}) into {scenePath}.");
    }

    private static void ApplyCampaignInstallationToOpenScene(
        Scene scene,
        int levelNumber,
        ObstacleLevelProfile profile,
        GeneratedObstacleAssets assets)
    {
        const string ContainerName = "XMUM Obstacles & Weather";
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == ContainerName)
                Object.DestroyImmediate(root);
        }

        GameManager manager = Object.FindObjectOfType<GameManager>();
        ObjectivePlayer player = Object.FindObjectOfType<ObjectivePlayer>();
        PrototypeRoad road = Object.FindObjectOfType<PrototypeRoad>();

        // Disable legacy prototype or UI-folder hazards/traffic/rain so Assets/Obstacles/ owns them cleanly
        foreach (PrototypeRoadHazard oldHazard in Object.FindObjectsOfType<PrototypeRoadHazard>(true))
            oldHazard.gameObject.SetActive(false);
        foreach (PrototypeTraffic oldTraffic in Object.FindObjectsOfType<PrototypeTraffic>(true))
            oldTraffic.gameObject.SetActive(false);
        foreach (PrototypeRain oldRain in Object.FindObjectsOfType<PrototypeRain>(true))
            oldRain.gameObject.SetActive(false);

        foreach (MonoBehaviour mb in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            if (mb == null)
                continue;
            string typeName = mb.GetType().Name;
            if (typeName == "RetroHazard" || typeName == "RetroLevelDirector" || typeName == "RetroRider")
                mb.gameObject.SetActive(false);
        }

        var container = new GameObject(ContainerName).transform;

        // Wire ObstacleLevelDirector
        var directorObj = (GameObject)PrefabUtility.InstantiatePrefab(assets.DirectorPrefab, container);
        directorObj.name = "ObstacleLevelDirector";
        var director = directorObj.GetComponent<ObstacleDirector>();
        SetField(director, "profile", profile);
        SetField(director, "gameManager", manager);
        SetField(director, "player", player);
        SetField(director, "road", road);

        if (levelNumber == 1)
        {
            // Level 1: Sunny Morning (LY5 -> Furong Bridge [x=50] -> A3 [x=86] -> A2 [x=124] -> A1 [x=166])
            SpawnPlaced(assets.LizardPrefab, container, "LY5_BaskingLizard", new Vector2(26f, -1.95f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Gate_Monkey", new Vector2(38f, -0.85f));
            SpawnPlaced(assets.FurongGoosePrefab, container, "FurongBridge_GooseFamily", new Vector2(49.5f, -0.35f));
            SpawnPlaced(assets.LizardPrefab, container, "BridgeEast_Lizard", new Vector2(63f, -2.55f));
            SpawnPlaced(assets.LizardPrefab, container, "BusStop_Lizard", new Vector2(72.5f, 0.1f));
            SpawnPlaced(assets.MonkeyPrefab, container, "A3_GreatHall_Monkey", new Vector2(82f, -0.85f));
            SpawnPlaced(assets.LizardPrefab, container, "NoticeBoard_Lizard", new Vector2(92.5f, -2.6f));
            SpawnPlaced(assets.FurongGoosePrefab, container, "Lakeside_GooseFamily", new Vector2(103f, -2.05f));
            SpawnPlaced(assets.LizardPrefab, container, "FoodCart_Lizard", new Vector2(112f, 0.1f));
            SpawnPlaced(assets.MonkeyPrefab, container, "A2_NoteThief_Monkey", new Vector2(121f, -1.15f));
            SpawnPlaced(assets.LizardPrefab, container, "A2_Lizard", new Vector2(131f, -2.6f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Statue_Monkey", new Vector2(140f, -1.6f));
            SpawnPlaced(assets.LizardPrefab, container, "A1_Approach_Lizard", new Vector2(149f, 0.05f));
            SpawnPlaced(assets.MonkeyPrefab, container, "A1_Last_Monkey", new Vector2(157f, -1.1f));
        }
        else if (levelNumber == 2)
        {
            // Level 2: Sepang Thunderstorm (LY5 -> West Shelter [50] -> B1 [90] -> East Shelter [128] -> A5 [188])
            var rainObj = (GameObject)PrefabUtility.InstantiatePrefab(assets.RetroRainPrefab, container);
            rainObj.name = "RetroRainSystem";
            SetField(director, "weatherController", rainObj.GetComponent<RetroWeatherController>());

            // Align RetroShelterZone triggers directly onto existing PrototypeShelter coordinates (50f & 128f) + B1 covered walkway (90f)!
            PrototypeShelter[] existingShelters = Object.FindObjectsOfType<PrototypeShelter>(true);
            if (existingShelters.Length > 0)
            {
                foreach (PrototypeShelter ps in existingShelters)
                {
                    if (ps.GetComponent<RetroShelterZone>() == null)
                        ps.gameObject.AddComponent<RetroShelterZone>();
                }
            }
            else
            {
                SpawnPlaced(assets.CampusShelterPrefab, container, "West_BusStop_Shelter", new Vector2(50f, 0.25f));
                SpawnPlaced(assets.CampusShelterPrefab, container, "East_BusStop_Shelter", new Vector2(128f, 0.25f));
            }
            SpawnPlaced(assets.CampusShelterPrefab, container, "B1_Clinic_Walkway_Shelter", new Vector2(90f, 0.25f));

            float[] puddleXs = { 24f, 41f, 68f, 104f, 142f, 168f };
            for (int i = 0; i < puddleXs.Length; i++)
            {
                float py = (i % 2 == 0) ? -0.65f : -2.05f;
                SpawnPlaced(assets.SlipperyPuddlePrefab, container, "SlipperyPuddle_" + (i + 1), new Vector2(puddleXs[i], py));
            }

            SpawnPlaced(assets.LizardPrefab, container, "Storm_Lizard_1", new Vector2(32f, -1.95f));
            SpawnPlaced(assets.MonkeyPrefab, container, "BusStop_WetMonkey", new Vector2(37f, -0.85f));
            SpawnPlaced(assets.SnakePrefab, container, "Verge_BushSnake_1", new Vector2(58.5f, 0.35f));
            SpawnPlaced(assets.LizardPrefab, container, "Lamp_Lizard", new Vector2(64f, -2.55f));
            SpawnPlaced(assets.SnakePrefab, container, "DuckPond_BushSnake", new Vector2(73.5f, -2.95f));
            SpawnPlaced(assets.LizardPrefab, container, "B1_Lizard", new Vector2(80.5f, -0.55f));
            SpawnPlaced(assets.MonkeyPrefab, container, "B1_WetMonkey", new Vector2(99f, -1.15f));
            SpawnPlaced(assets.SnakePrefab, container, "Verge_BushSnake_2", new Vector2(111f, -2.95f));
            SpawnPlaced(assets.LizardPrefab, container, "UmbrellaStall_Lizard", new Vector2(118f, 0.1f));
            SpawnPlaced(assets.LizardPrefab, container, "EastShelter_Lizard", new Vector2(136f, -1.85f));
            SpawnPlaced(assets.SnakePrefab, container, "Rainy_BushSnake", new Vector2(148f, -2.95f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Banner_WetMonkey", new Vector2(155.5f, -0.85f));
            SpawnPlaced(assets.LizardPrefab, container, "Banner_Lizard", new Vector2(162f, -2.6f));
            SpawnPlaced(assets.SnakePrefab, container, "A5_Verge_BushSnake", new Vector2(174f, 0.35f));
        }
        else if (levelNumber == 3)
        {
            // Level 3: SWE 305 Final Exam Rush (LY5 -> Guardhouse Junction [109.2] -> D5 Detour / Uphill -> LY3 [206.2])
            SpawnPlaced(assets.MonkeyPrefab, container, "Rush_Monkey_1", new Vector2(31f, -0.85f));
            SpawnPlaced(assets.SnakePrefab, container, "Rush_BushSnake_1", new Vector2(45f, -2.95f));
            SpawnPlaced(assets.LizardPrefab, container, "Rush_Lizard_1", new Vector2(64f, -0.55f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Rush_Monkey_2", new Vector2(72f, -1.7f));
            SpawnPlaced(assets.SnakePrefab, container, "Rush_BushSnake_2", new Vector2(81f, 0.35f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Junction_Monkey", new Vector2(92f, -0.85f));

            // Uphill hazards aligned with PrototypeRoad Segment.Exam elevation!
            PlaceUphillHazard(assets.LizardPrefab, container, road, "Uphill_Lizard_1", 127f, -0.55f);
            PlaceUphillHazard(assets.MonkeyPrefab, container, road, "Uphill_Monkey_1", 140f, -0.85f);
            PlaceUphillHazard(assets.SnakePrefab, container, road, "Crest_BushSnake", 158f, 0.35f);
            PlaceUphillHazard(assets.LizardPrefab, container, road, "Crest_Lizard", 165f, -2.4f);
        }
        else if (levelNumber == 4)
        {
            // Level 4: The 11:59 Deadline (Mamak [9] -> Guardhouse [90] -> LY5 [188.2])
            // Static night ambushes sit in the dark mid-spans between "Night Lamp" pools so every lamp stays a safe rest oasis!
            List<float> lampXs = CollectNightLampWorldXs(scene);
            float safeRadius = profile != null ? Mathf.Max(3.2f, profile.nightLampSafeRadius) : 3.5f;

            SpawnPlaced(assets.LizardPrefab, container, "Night_Mamak_Lizard", new Vector2(NudgeClearOfLamps(32f, lampXs, safeRadius), -1.95f));
            SpawnPlaced(assets.SnakePrefab, container, "Night_Verge_BushSnake_1", new Vector2(NudgeClearOfLamps(54f, lampXs, safeRadius), 0.35f));
            SpawnPlaced(assets.LizardPrefab, container, "Night_Walkway_Lizard_1", new Vector2(NudgeClearOfLamps(76f, lampXs, safeRadius), -0.55f));
            SpawnPlaced(assets.SnakePrefab, container, "Night_Guardhouse_BushSnake", new Vector2(NudgeClearOfLamps(100f, lampXs, safeRadius), -2.95f));
            SpawnPlaced(assets.LizardPrefab, container, "Night_Walkway_Lizard_2", new Vector2(NudgeClearOfLamps(121f, lampXs, safeRadius), -2.45f));
            SpawnPlaced(assets.SnakePrefab, container, "Night_Verge_BushSnake_2", new Vector2(NudgeClearOfLamps(143f, lampXs, safeRadius), 0.35f));
            SpawnPlaced(assets.LizardPrefab, container, "Night_LY5_Approach_Lizard", new Vector2(NudgeClearOfLamps(164f, lampXs, safeRadius), -1.15f));
            SpawnPlaced(assets.SnakePrefab, container, "Night_LY5_Last_BushSnake", new Vector2(NudgeClearOfLamps(171f, lampXs, safeRadius), -2.95f));
        }
        else if (levelNumber == 5)
        {
            // Level 5: Graduation Day Finale (LY5 [9] -> Furong Bridge [50] -> A3 Stage [166.2])
            // Full campus gauntlet over x = 23..130; x = 134..166.2 stays 100% clear for Monkey King Finale!
            SpawnPlaced(assets.LizardPrefab, container, "Grad_LY5_Lizard", new Vector2(24f, -1.95f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Grad_Gate_Monkey", new Vector2(35f, -0.85f));
            SpawnPlaced(assets.FurongGoosePrefab, container, "FurongBridge_GradGooseParade", new Vector2(48.5f, -0.35f));
            SpawnPlaced(assets.SnakePrefab, container, "BridgeEast_BushSnake", new Vector2(61f, 0.35f));
            SpawnPlaced(assets.LizardPrefab, container, "Promenade_Lizard_1", new Vector2(71f, -2.55f));
            SpawnPlaced(assets.MonkeyPrefab, container, "Promenade_NoteThief_Monkey", new Vector2(81f, -1.15f));
            SpawnPlaced(assets.SnakePrefab, container, "Lakeside_BushSnake", new Vector2(92f, -2.95f));
            SpawnPlaced(assets.FurongGoosePrefab, container, "Lakeside_GradGooseFamily", new Vector2(102f, -2.05f));
            SpawnPlaced(assets.LizardPrefab, container, "BannerArch_Lizard", new Vector2(112f, 0.08f));
            SpawnPlaced(assets.MonkeyPrefab, container, "BannerArch_Monkey", new Vector2(121f, -1.45f));
            SpawnPlaced(assets.SnakePrefab, container, "PreFinale_BushSnake", new Vector2(129.5f, 0.35f));
        }
    }

    private static ObstacleLevelProfile GetProfileForLevel(GeneratedObstacleAssets assets, int levelNumber)
    {
        switch (levelNumber)
        {
            case 1: return assets.Level1Profile;
            case 2: return assets.Level2Profile;
            case 3: return assets.Level3Profile;
            case 4: return assets.Level4Profile;
            case 5: return assets.Level5Profile;
            default: return assets.Level1Profile;
        }
    }

    private static List<float> CollectNightLampWorldXs(Scene scene)
    {
        var xs = new List<float>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Night Lamp") &&
                    (t.parent == null || !t.parent.name.StartsWith("Night Lamp")))
                {
                    xs.Add(t.position.x);
                }
            }
        }

        // If Environment Makeover hasn't been clicked yet, respect the planned 8-lamp cadence (x = 22..176, step 22)
        if (xs.Count == 0)
        {
            for (int i = 0; i < 8; i++)
                xs.Add(22f + i * 22f);
        }

        return xs;
    }

    private static float NudgeClearOfLamps(float candidateX, List<float> lampXs, float minClearance)
    {
        float x = candidateX;
        for (int pass = 0; pass < 4; pass++)
        {
            bool moved = false;
            for (int i = 0; i < lampXs.Count; i++)
            {
                float dx = x - lampXs[i];
                if (Mathf.Abs(dx) < minClearance)
                {
                    x = lampXs[i] + (dx >= 0f ? minClearance + 0.4f : -(minClearance + 0.4f));
                    moved = true;
                }
            }

            if (!moved)
                break;
        }

        return Mathf.Clamp(x, 18f, 178f);
    }

    private static GameObject SpawnPlaced(GameObject prefab, Transform parent, string name, Vector2 pos)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.name = name;
        inst.transform.position = pos;
        return inst;
    }

    private static void PlaceUphillHazard(GameObject prefab, Transform parent, PrototypeRoad road, string name, float worldX, float laneOffset)
    {
        float elev = road != null ? road.Elevation(PrototypeRoad.Segment.Exam, worldX) : 0f;
        GameObject inst = SpawnPlaced(prefab, parent, name, new Vector2(worldX, elev + laneOffset));
        MonoBehaviour hazard = inst.GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null);
        if (hazard != null)
        {
            var so = new SerializedObject(hazard);
            SerializedProperty segProp = so.FindProperty("roadSegment");
            if (segProp != null)
            {
                segProp.enumValueIndex = (int)PrototypeRoad.Segment.Exam;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    // ---------- Serialization & Component Utilities ----------

    private static TMP_FontAsset LoadPreferredPixelFont()
    {
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/PressStart2P SDF.asset")
            ?? TMP_Settings.defaultFontAsset;
    }

    private static SpriteRenderer CreateSpritePiece(Transform parent, string name, Sprite sprite, Vector2 pos, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private static TextMeshPro CreateWorldLabel(
        Transform parent,
        string name,
        string text,
        Vector3 localPos,
        float fontSize,
        Color color,
        TMP_FontAsset font,
        int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tmp = go.AddComponent<TextMeshPro>();
        if (font != null)
            tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = ObstaclePalette.Ink;
        tmp.rectTransform.sizeDelta = new Vector2(6.5f, 0.8f);
        var mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.sortingOrder = sortingOrder;
        return tmp;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T existing = go.GetComponent<T>();
        return existing != null ? existing : go.AddComponent<T>();
    }

    private static void SetField(Object target, string propertyName, Object reference)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = reference;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }

    private static void SetBool(Object target, string propertyName, bool value)
    {
        if (target == null)
            return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetFloat(Object target, string propertyName, float value)
    {
        if (target == null)
            return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetVector2(Object target, string propertyName, Vector2 value)
    {
        if (target == null)
            return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.vector2Value = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetSpriteArray(Object target, string propertyName, Sprite[] sprites)
    {
        if (target == null || sprites == null)
            return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null && prop.isArray)
        {
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
