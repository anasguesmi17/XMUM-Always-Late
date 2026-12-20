using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class GameLogicTestSceneSetup
{
    private const string ProductionScenes = "Assets/Scenes/";
    private const string GeneratedRootName = "XMUM Prototype";
    private const string PrototypePath = Root + "Prototype/";

    [MenuItem("Tools/XMUM/Setup Playable Campaign")]
    public static void SetupCampaign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before configuring the campaign.");

        if (Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt)
            .Any(scene => scene.isDirty))
            throw new InvalidOperationException("Save the open scenes before configuring the campaign.");

        var previous = EditorSceneManager.GetSceneManagerSetup();
        LevelSettings[] settings =
        {
            LoadCampaignSettings("Level1"), LoadCampaignSettings("Level2"), LoadCampaignSettings("Level3")
        };

        try
        {
            BuildMenuScene("MainMenu", false);
            BuildMenuScene("Introduction", true);
            for (int level = 1; level <= settings.Length; level++)
                BuildCampaignLevel(level, settings[level - 1]);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previous.Length > 0 && previous.All(setup => !string.IsNullOrEmpty(setup.path)))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }

        Debug.Log("Configured the five playable XMUM campaign scenes.");
    }

    private static LevelSettings LoadCampaignSettings(string name)
    {
        string path = Root + "Configurations/" + name + ".asset";
        LevelSettings settings = AssetDatabase.LoadAssetAtPath<LevelSettings>(path);
        if (settings == null || !settings.ValidateObjectives() || settings.objectives.Length == 0)
            throw new InvalidOperationException($"Assign valid objectives in {path}.");
        return settings;
    }

    private static void BuildMenuScene(string sceneName, bool introduction)
    {
        Scene scene = EditorSceneManager.OpenScene(ProductionScenes + sceneName + ".unity");
        Transform root = RootObject(scene, GeneratedRootName).transform;
        GameSceneNavigation navigation = Component<GameSceneNavigation>(root);
        Canvas canvas = ConfigureCanvas(Child(root, "Prototype Menu Canvas", Vector2.zero, true));

        Transform panel = Panel(canvas.transform, "Menu Card", Center, Vector2.zero, new Vector2(620, 320), Ink);
        Label(panel, "Title", Center, new Vector2(0, 94), new Vector2(565, 60),
            introduction ? "Late for class" : "XMUM: Always Late!", 43, Mint);
        if (introduction)
        {
            Label(panel, "Introduction Text", Center, new Vector2(0, 7), new Vector2(550, 86),
                "You overslept. Get from LY5 to your classroom before the countdown runs out.", 23, Color.white);
            ActionButton(panel, "Continue", Center, new Vector2(0, -90), "Continue", navigation.ContinueToLevelOne);
        }
        else
        {
            ActionButton(panel, "Start Game", Center, new Vector2(0, 5), "Start Game", navigation.StartGame);
            ActionButton(panel, "Quit", Center, new Vector2(0, -59), "Quit", navigation.Quit);
        }

        EnsureCampaignEventSystem(scene, root);
        SaveCampaignScene(scene);
    }

    private static Canvas ConfigureCanvas(GameObject root)
    {
        Canvas canvas = Component<Canvas>(root);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = Component<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Component<GraphicRaycaster>(root);
        return canvas;
    }

    private static void BuildCampaignLevel(int level, LevelSettings settings)
    {
        Scene scene = EditorSceneManager.OpenScene(ProductionScenes + $"Level{level}.unity");
        Transform root = RootObject(scene, GeneratedRootName).transform;
        if (scene.GetRootGameObjects().Where(item => item != root.gameObject)
            .Any(item => item.GetComponentInChildren<GameManager>(true) != null))
            throw new InvalidOperationException($"{scene.path} already has a gameplay manager outside the prototype.");

        GameObject managerObject = Child(root, "GameManager", Vector2.zero);
        GameManager manager = Component<GameManager>(managerObject);
        CountdownTimer timer = Component<CountdownTimer>(managerObject);
        Set(manager, "countdownTimer", timer);
        Set(manager, "settings", settings);

        var camera = scene.GetRootGameObjects()
            .Where(candidate => candidate.CompareTag("MainCamera"))
            .Select(candidate => candidate.GetComponent<Camera>())
            .FirstOrDefault(candidate => candidate != null);
        if (camera == null)
        {
            GameObject cameraObject = Child(root, "Prototype Main Camera", Vector2.zero);
            cameraObject.tag = "MainCamera";
            camera = Component<Camera>(cameraObject);
        }

        if (camera.GetComponents<MonoBehaviour>().Any(component => component == null ||
            (!(component is PrototypeCameraFollow) &&
             component.GetType().FullName != "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData")))
            throw new InvalidOperationException($"{scene.path} has a custom camera. Keep its existing integration.");

        Transform world = Child(root, "Prototype World", Vector2.zero).transform;
        PlayerEnergy energy = level == 3
            ? BuildPrototypeRoute(world, manager, camera)
            : BuildLinearLevel(level, world, manager, camera);
        Sprite clock = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath + "Clock.png");
        Sprite bolt = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath + "Energy.png");
        BuildHud(scene, manager, timer, energy, world.GetComponent<PrototypeRoad>(), clock, bolt, root, level);
        EnsureCampaignEventSystem(scene, root);
        SaveCampaignScene(scene);
    }

    private static PlayerEnergy BuildLinearLevel(int level, Transform world, GameManager manager, Camera camera)
    {
        bool medium = level == 2;
        float finish = medium ? 188.2f : 166.2f;
        var sprites = new PrototypeSprites();
        PrototypeRoad road = Component<PrototypeRoad>(world);
        var routeData = new SerializedObject(road);
        routeData.FindProperty("linearRoute").boolValue = true;
        routeData.ApplyModifiedPropertiesWithoutUndo();
        Set(road, "finish", finish);
        Set(road, "examEnd", finish + 5f);
        Set(road, "worldLimits", new Vector2(0f, finish + 12f));

        GameObject player = Spawn(world, PlayerPrefab(sprites), "Test Player", RouteStart);
        var energy = Component<PlayerEnergy>(player);
        var movement = Component<TestPlayerMovement>(player);
        Set(energy, "gameManager", manager);
        Set(movement, "manager", manager);
        Set(movement, "road", road);

        camera.orthographic = true;
        camera.orthographicSize = 7.9f;
        camera.transform.SetPositionAndRotation(new Vector3(14.05f, 2.5f, -10f), Quaternion.identity);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = medium ? new Color32(91, 135, 153, 255) : new Color32(120, 180, 187, 255);
        var follow = Component<PrototypeCameraFollow>(camera);
        Set(follow, "road", road);
        Set(follow, "player", player.transform);
        Set(follow, "movement", movement);

        Transform far = Child(world, "Parallax Sky", Vector2.zero).transform;
        Transform hills = Child(world, "Parallax Hills", Vector2.zero).transform;
        ConfigureParallax(far, camera.transform, 0.72f);
        ConfigureParallax(hills, camera.transform, 0.42f);
        for (int i = 0; i < 6; i++)
        {
            Color overcast = new Color32(155, 182, 198, 255);
            SpriteRenderer sky = Piece(far, "Sky " + i, sprites["Sky"], 7f + i * 35.8f, -8f, 36f, -100, 23f);
            sky.color = medium ? overcast : Color.white;
            SpriteRenderer hill = Piece(hills, "Hills " + i, sprites["Hills"], 1f + i * 31.9f, -2.65f, 32f, -90, 9.4f);
            hill.color = medium ? overcast : Color.white;
        }

        Transform ground = Child(world, "Continuous Road", Vector2.zero).transform;
        int tiles = Mathf.CeilToInt(road.WorldLimits.y / 11.48f);
        for (int i = 0; i < tiles; i++)
        {
            float x = 5.75f + 11.48f * i;
            Piece(ground, "Grass Verge " + i, sprites["Verge"], x, -6.2f, 11.55f, -50, 4.5f);
            Piece(ground, "Road and Pavement " + i, sprites["Road"], x, -2.68f, 11.55f, -40, 4.45f);
            Piece(ground, "Foreground Planting " + i, sprites["Shrub"], x + 2.4f, -4.23f, 3.1f, 155);
            if (i % 3 != 1)
                Tree(ground, sprites, x + 3f, 4.5f + (i % 4) * 0.53f);
        }

        var scenery = Child(world, "Campuses and Checkpoints", Vector2.zero).transform;
        Piece(scenery, "LY5 Accommodation", sprites["Dormitory"], 10f, 0.91f, 12.9f, -19);
        CampusSign(scenery, "LY5 ACCOMMODATION", sprites, 9.2f, 1.06f, 4.7f);

        Sprite marker = MakeIcon("Marker", (x, y) => x * x + y * y < 190);
        GameObject checkpoint = TriggerPrefab("Destination Checkpoint", false, marker);
        GameObject collectible = TriggerPrefab("Level Collectible", true, marker);
        var patrol = LoadPatrolProfile(level);
        if (medium)
        {
            Landmark("B1", "b1", 90f, "Campus Block");
            Landmark("A5", "a5", finish, "Exam Hall");
            Shelter(scenery, sprites, "West Rain Shelter", 50f);
            Transform eastShelter = Child(scenery, "East Rain Shelter Section", new Vector2(128f, 0f)).transform;
            Shelter(eastShelter, sprites, "East Rain Shelter", 0f);
            Pickup("Rain Route Snack", "rain-snack", 112f, 0.05f, 26f);
            Place("Rain Monkey", "Monkey", 30f, -0.12f, new Vector2(1.45f, 0.3f), 15f);
            Place("Rain Lizard", "Lizard", 39f, -1.1f, new Vector2(1f, 0.35f), 14f);
            Place("Rain Snake", "Snake", 65f, 0.02f, new Vector2(1.45f, 0.22f), 15f);
            Place("B1 Monkey", "Monkey", 77f, -0.65f, new Vector2(2f, 0.64f), 17f);
            Place("B1 Lizard", "Lizard", 102f, 0.04f, new Vector2(1.25f, 0.32f), 16f);
            Place("Wet Road Snake", "Snake", 118f, -1.14f, new Vector2(1.1f, 0.22f), 16f);
            Place("Shelter Monkey", "Monkey", 139f, -0.22f, new Vector2(1.65f, 0.52f), 18f);
            Place("A5 Lizard", "Lizard", 155f, -1.12f, new Vector2(1.35f, 0.47f), 16f);
            Place("A5 Snake", "Snake", 174f, -0.15f, new Vector2(1f, 0.5f), 18f);
        }
        else
        {
            Piece(scenery, "Bridge Deck and Supports", sprites["Bridge"], 50f, -5.6f, 26f, -39, 7.2f);
            Landmark("BRIDGE", "bridge", 50f, null);
            Landmark("A3", "a3", 86f, "Campus Block");
            Landmark("A2", "a2", 124f, "Campus Block");
            Landmark("A1", "a1", finish, "Exam Hall");
            Pickup("Bridge Snack", "bridge-snack", 40f, 0.02f, 22f);
            Pickup("A3 Snack", "a3-snack", 90f, -0.55f, 24f);
            Pickup("A2 Snack", "a2-snack", 135f, -1.06f, 24f);
            Place("Road Monkey", "Monkey", 30f, -0.09f, new Vector2(1.1f, 0.16f), 9f);
            Place("Bridge Lizard", "Lizard", 60f, -1.12f, new Vector2(0.8f, 0.22f), 10f);
            Place("A3 Snake", "Snake", 73f, 0.02f, new Vector2(0.5f, 0.08f), 11f);
            Place("A2 Monkey", "Monkey", 111f, -0.55f, new Vector2(1.1f, 0.34f), 11f);
            Place("A1 Lizard", "Lizard", 151f, -1.05f, new Vector2(0.7f, 0.24f), 12f);
        }

        return energy;

        void Landmark(string name, string id, float x, string buildingSprite)
        {
            if (buildingSprite != null)
                Piece(scenery, name + " Building", sprites[buildingSprite], x, 0.91f, 13.5f, -19);
            CampusSign(scenery, name, sprites, x, 1.06f, 3.4f);
            RouteCheckpoint(world, scenery, checkpoint, manager, name + " Checkpoint", id, x, 1.4f);
        }

        void Pickup(string name, string id, float x, float lane, float amount)
        {
            Snack(world, scenery, collectible, manager, sprites["Energy Snack"], name, id, x, lane, amount);
        }

        void Place(string name, string sprite, float x, float lane, Vector2 movementRange, float damage)
        {
            PrototypeRoadHazard actor = Hazard(scenery, sprites[sprite], name, x, lane, movementRange, damage);
            Set(actor, "settings", patrol);
            Set(actor, "road", road);
            Set(actor, "phaseOffset", x * 0.071f % 1f);
        }
    }

    private static PrototypeTrafficSettings LoadPatrolProfile(int level)
    {
        string path = PrototypePath + $"Level {level} Patrols.asset";
        var settings = AssetDatabase.LoadAssetAtPath<PrototypeTrafficSettings>(path);
        if (settings != null)
            return settings;

        settings = ScriptableObject.CreateInstance<PrototypeTrafficSettings>();
        settings.patrolPeriod = level == 1 ? 3.2f : 1.9f;
        settings.collisionMultiplier = level == 1 ? 1f : 1.15f;
        AssetDatabase.CreateAsset(settings, path);
        return settings;
    }

    private static void EnsureCampaignEventSystem(Scene scene, Transform root)
    {
        if (scene.GetRootGameObjects().Any(item => item.GetComponentInChildren<EventSystem>(true) != null))
            return;

        GameObject input = Child(root, "Prototype EventSystem", Vector2.zero);
        Component<EventSystem>(input);
        Component<StandaloneInputModule>(input);
    }

    private static void SaveCampaignScene(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException($"Could not save {scene.path}.");
    }
}

