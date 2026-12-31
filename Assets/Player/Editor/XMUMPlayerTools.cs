using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Member 2 editor tools (Tools > XMUM Player):
///  1. Build Student Player Prefab  -> Assets/Player/Prefabs/XMUM_StudentPlayer.prefab
///  2. Build Player Test Scene      -> Assets/Scenes/Testing/PlayerTest.unity (interactive demo)
///  3. Upgrade Player In Current Scene -> adds PlayerController + animation to the scene's
///     TestPlayerMovement player (optional: PlayerRuntimeInstaller already does this when a level loads).
///  0. Build Animations (XMUMPlayerAnimationBuilder) -> Animator clips, controllers and the art library.
/// </summary>
public static class XMUMPlayerTools
{
    private const string Root = "Assets/Player";
    private const string Sprites = Root + "/Sprites";
    private const string PrefabPath = Root + "/Prefabs/XMUM_StudentPlayer.prefab";
    private const string TestSettingsPath = Root + "/Settings/PlayerTestSettings.asset";
    private const string TestScenePath = "Assets/Scenes/Testing/PlayerTest.unity";
    private const string NightLampName = "Night Lamp Preview";
    private const float LabelWorldY = 1.45f;

    // ------------------------------------------------------------------ menus

    [MenuItem("Tools/XMUM Player/1. Build Student Player Prefab")]
    public static void BuildPrefab()
    {
        Debug.Log("[XMUM Player] Building XMUM_StudentPlayer prefab...");
        FixSpriteImportSettings();
        EnsureFolder(Root + "/Prefabs");
        PlayerArtLibrary library = Library();

        // Edit the existing prefab in place so scenes that reference it keep their links.
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        GameObject go = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("XMUM_StudentPlayer");
        try
        {
            go.tag = "Player";
            var renderer = Ensure<SpriteRenderer>(go);
            renderer.sprite = Load("Idle/Student_Idle_0");
            renderer.sortingOrder = 55;

            var body = Ensure<Rigidbody2D>(go);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            var box = Ensure<BoxCollider2D>(go);
            box.size = new Vector2(0.8f, 0.8f);
            box.offset = new Vector2(0f, 0.17f);

            Ensure<PlayerEnergy>(go);
            Ensure<ObjectivePlayer>(go);

            // Compatibility layer for scripts that still look for TestPlayerMovement (HUD, hazards, traffic).
            var legacy = Ensure<TestPlayerMovement>(go);
            AssignLegacySprites(legacy);
            legacy.enabled = false;

            var anim = Ensure<PlayerAnimationController>(go);
            anim.Configure(library);
            Ensure<PlayerController>(go);

            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Debug.Log($"[XMUM Player] Saved {PrefabPath}");
        }
        finally
        {
            if (exists) PrefabUtility.UnloadPrefabContents(go);
            else Object.DestroyImmediate(go);
        }
    }

    [MenuItem("Tools/XMUM Player/2. Build Player Test Scene")]
    public static void BuildTestScene()
    {
        Debug.Log("[XMUM Player] Building PlayerTest scene...");
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("XMUM Player", "Stop Play mode first (press the Play button again), then run this menu.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.LogWarning("[XMUM Player] Cancelled - choose Save or Don't Save to continue.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            BuildPrefab();

        var scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
        foreach (GameObject rootObject in scene.GetRootGameObjects())
            Object.DestroyImmediate(rootObject);

        // Game manager so PlayerEnergy and the controller run exactly like in a level.
        var managerGo = new GameObject("GameManager");
        var timer = managerGo.AddComponent<CountdownTimer>();
        var manager = managerGo.AddComponent<GameManager>();
        var managerSo = new SerializedObject(manager);
        managerSo.FindProperty("countdownTimer").objectReferenceValue = timer;
        managerSo.FindProperty("settings").objectReferenceValue = TestSettings();
        managerSo.ApplyModifiedPropertiesWithoutUndo();

        // Arena: grass verges, 3-lane asphalt road, curbs and lane dashes.
        var arena = new GameObject("Arena").transform;
        Tiled("Grass_Top", arena, "TestArena/Grass", new Vector2(0f, 3.1f), new Vector2(44f, 4.5f), -30);
        Tiled("Road", arena, "TestArena/Asphalt", new Vector2(0f, -1.3f), new Vector2(44f, 4.4f), -30);
        Tiled("Grass_Bottom", arena, "TestArena/Grass", new Vector2(0f, -5.6f), new Vector2(44f, 4.2f), -30);
        Tiled("Curb_Top", arena, "TestArena/Curb", new Vector2(0f, 0.95f), new Vector2(44f, 0.25f), -20);
        Tiled("Curb_Bottom", arena, "TestArena/Curb", new Vector2(0f, -3.55f), new Vector2(44f, 0.25f), -20);
        Tiled("Lane_1", arena, "TestArena/LaneDash", new Vector2(0f, -0.55f), new Vector2(44f, 0.17f), -20);
        Tiled("Lane_2", arena, "TestArena/LaneDash", new Vector2(0f, -2.05f), new Vector2(44f, 0.17f), -20);

        // Player.
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = new Vector3(-10f, -1.3f, 0f);

        // Feature stations, left to right.
        Station("Station_Puddle", "TestArena/Puddle", PlayerTestStation.Kind.Puddle, new Vector2(-5f, -1.3f), new Vector2(1.4f, 0.6f), "PUDDLE\nslow");
        Station("Station_Monkey", "TestArena/Monkey", PlayerTestStation.Kind.Hazard, new Vector2(-1f, -1.3f), new Vector2(0.8f, 0.8f), "MONKEY\nhit");
        Station("Station_Drain", "TestArena/PadDrain", PlayerTestStation.Kind.Drain, new Vector2(4f, -1.3f), new Vector2(2f, 3f), "DRAIN\nstand here: dizzy -> collapse");
        Station("Station_Rest", "TestArena/PadRest", PlayerTestStation.Kind.Rest, new Vector2(9f, -1.3f), new Vector2(2f, 3f), "REST\nhold SPACE");

        var scooter = new GameObject("Parked_EScooter");
        scooter.transform.position = new Vector3(14f, -1.3f, 0f);
        var scooterRenderer = scooter.AddComponent<SpriteRenderer>();
        scooterRenderer.sprite = Load("TestArena/ParkedScooter");
        scooterRenderer.sortingOrder = 40;
        var trigger = scooter.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.6f, 3.2f);
        scooter.AddComponent<ScooterController>();
        Label(scooter.transform, "E-SCOOTER\nwalk in / press E", LabelWorldY - scooter.transform.position.y);

        NightLampStation();

        // Camera.
        var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = cameraGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x2B, 0x2D, 0x42, 0xFF);
        cameraGo.transform.position = new Vector3(-7.5f, 1.2f - 1.3f, -10f);
        var follow = cameraGo.AddComponent<PlayerCameraController>();
        var followSo = new SerializedObject(follow);
        followSo.FindProperty("target").objectReferenceValue = player.transform;
        followSo.FindProperty("offset").vector3Value = new Vector3(2.5f, -0.4f, -10f);
        followSo.ApplyModifiedPropertiesWithoutUndo();

        var hud = new GameObject("PlayerTestHud").AddComponent<PlayerTestHud>();
        var hudSo = new SerializedObject(hud);
        hudSo.FindProperty("player").objectReferenceValue = player.GetComponent<PlayerController>();
        hudSo.FindProperty("animationController").objectReferenceValue = player.GetComponent<PlayerAnimationController>();
        hudSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        Debug.Log("[XMUM Player] PlayerTest.unity is ready - press Play.");
        EditorUtility.DisplayDialog("XMUM Player", "PlayerTest scene built and saved.\n\nPress Play and walk right through the pads.", "OK");
    }

    [MenuItem("Tools/XMUM Player/5. Add Night Lamp Station To Player Test")]
    public static void AddNightLampStation()
    {
        var scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
        if (GameObject.Find(NightLampName) == null)
        {
            NightLampStation();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[XMUM Player] Night Lamp preview station is in PlayerTest - press Play, then N.");
    }

    /// <summary>A lamp for testing NightVision (key N) before the Level 4 lamps are placed.</summary>
    private static void NightLampStation()
    {
        var lamp = new GameObject(NightLampName);
        lamp.transform.position = new Vector3(6.6f, 1.05f, 0f);
        var renderer = lamp.AddComponent<SpriteRenderer>();
        renderer.sprite = Load("TestArena/NightLamp");
        renderer.sortingOrder = -5;
        Label(lamp.transform, "NIGHT LAMP\npress N", 3.3f);
    }

    [MenuItem("Tools/XMUM Player/3. Upgrade Player In Current Scene")]
    public static void UpgradeCurrentScene()
    {
        FixSpriteImportSettings();
        var legacy = Object.FindObjectOfType<TestPlayerMovement>(true);
        if (legacy == null)
        {
            EditorUtility.DisplayDialog("XMUM Player", "No TestPlayerMovement found in the open scene.", "OK");
            return;
        }

        GameObject go = legacy.gameObject;
        Undo.RegisterFullObjectHierarchyUndo(go, "Upgrade XMUM Player");
        if (!go.TryGetComponent(out PlayerAnimationController anim))
            anim = Undo.AddComponent<PlayerAnimationController>(go);
        anim.Configure(Library());
        if (!go.TryGetComponent(out PlayerController _))
            Undo.AddComponent<PlayerController>(go);

        Camera main = Camera.main;
        if (main != null && !main.TryGetComponent(out PlayerCameraController _))
            Undo.AddComponent<PlayerCameraController>(main.gameObject); // shake layer only (no target)

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log($"[XMUM Player] Upgraded '{go.name}' in {go.scene.name}. Review, then save the scene.");
    }

    [MenuItem("Tools/XMUM Player/Play Level 1", false, 100)] private static void PlayLevel1() => PlayScene("Assets/Scenes/Level1.unity");
    [MenuItem("Tools/XMUM Player/Play Level 2", false, 101)] private static void PlayLevel2() => PlayScene("Assets/Scenes/Level2.unity");
    [MenuItem("Tools/XMUM Player/Play Level 3", false, 102)] private static void PlayLevel3() => PlayScene("Assets/Scenes/Level3.unity");
    [MenuItem("Tools/XMUM Player/Play Level 3 at D5 Scooter", false, 103)]
    private static void PlayLevel3Scooter()
    {
        SessionState.SetBool(PlayerRuntimeInstaller.StartAtScooterKey, true);
        PlayScene("Assets/Scenes/Level3.unity");
    }

    [MenuItem("Tools/XMUM Player/Play Level 4", false, 104)] private static void PlayLevel4() => PlayScene("Assets/Scenes/Level4.unity");
    [MenuItem("Tools/XMUM Player/Play Level 5", false, 105)] private static void PlayLevel5() => PlayScene("Assets/Scenes/Level5.unity");
    [MenuItem("Tools/XMUM Player/Play Player Test", false, 106)] private static void PlayTest() => PlayScene(TestScenePath);

    /// <summary>Opens a scene (without saving anything else) and enters Play mode - quick level check.</summary>
    private static void PlayScene(string path)
    {
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
            return;
        }

        // Leave Play mode first; open the scene once the editor is back in Edit mode.
        void OnChange(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode)
                return;
            EditorApplication.playModeStateChanged -= OnChange;
            PlayScene(path);
        }

        EditorApplication.playModeStateChanged += OnChange;
        EditorApplication.isPlaying = false;
    }

    // ------------------------------------------------------------------ helpers

    public static void FixSpriteImportSettings()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Sprites }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                continue;

            bool dirty = importer.textureType != TextureImporterType.Sprite ||
                         importer.spritePixelsPerUnit != 12f ||
                         importer.filterMode != FilterMode.Point ||
                         importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (!dirty)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 12f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    private static Sprite Load(string relative) =>
        AssetDatabase.LoadAssetAtPath<Sprite>($"{Sprites}/{relative}.png");

    private static PlayerArtLibrary Library()
    {
        var library = AssetDatabase.LoadAssetAtPath<PlayerArtLibrary>(XMUMPlayerAnimationBuilder.LibraryPath);
        return library != null && library.body != null ? library : XMUMPlayerAnimationBuilder.BuildAll();
    }

    private static T Ensure<T>(GameObject go) where T : Component =>
        go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

    private static void AssignLegacySprites(TestPlayerMovement legacy)
    {
        var so = new SerializedObject(legacy);
        so.FindProperty("standing").objectReferenceValue = Load("Idle/Student_Idle_0");
        so.FindProperty("strideA").objectReferenceValue = Load("Run/Student_Run_0");
        so.FindProperty("strideB").objectReferenceValue = Load("Run/Student_Run_2");
        so.FindProperty("riding").objectReferenceValue = Load("Riding/Student_Riding_0");
        so.FindProperty("collapsed").objectReferenceValue = Load("Collapsed/Student_Collapsed_0");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static LevelSettings TestSettings()
    {
        var settings = AssetDatabase.LoadAssetAtPath<LevelSettings>(TestSettingsPath);
        if (settings != null)
            return settings;

        EnsureFolder(Root + "/Settings");
        settings = ScriptableObject.CreateInstance<LevelSettings>();
        settings.duration = 999f;
        settings.nextScenePath = "";
        settings.isFinalLevel = false;
        AssetDatabase.CreateAsset(settings, TestSettingsPath);
        AssetDatabase.SaveAssets();
        return settings;
    }

    private static void Tiled(string name, Transform parent, string sprite, Vector2 position, Vector2 size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Load(sprite);
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = size;
        renderer.sortingOrder = order;
    }

    private static void Station(string name, string sprite, PlayerTestStation.Kind kind, Vector2 position, Vector2 size, string label)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Load(sprite);
        if (kind == PlayerTestStation.Kind.Drain || kind == PlayerTestStation.Kind.Rest)
        {
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
        }

        renderer.sortingOrder = kind == PlayerTestStation.Kind.Hazard ? 45 : -10;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = size;
        var station = go.AddComponent<PlayerTestStation>();
        var so = new SerializedObject(station);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.ApplyModifiedPropertiesWithoutUndo();
        Label(go.transform, label, LabelWorldY - position.y); // labels sit on the top verge, off the road
    }

    private static void Label(Transform parent, string text, float height)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, height, 0f);
        var mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 48;
        mesh.characterSize = 0.06f;
        mesh.anchor = TextAnchor.LowerCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = new Color32(0xF4, 0xE9, 0xC9, 0xFF);
        var meshRenderer = go.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = mesh.font.material;
        meshRenderer.sortingOrder = 200;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
