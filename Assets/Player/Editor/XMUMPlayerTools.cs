using System.Collections.Generic;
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
///     TestPlayerMovement player (for Member 4 during level integration; does not save the scene).
/// </summary>
public static class XMUMPlayerTools
{
    private const string Root = "Assets/Player";
    private const string Sprites = Root + "/Sprites";
    private const string PrefabPath = Root + "/Prefabs/XMUM_StudentPlayer.prefab";
    private const string TestSettingsPath = Root + "/Settings/PlayerTestSettings.asset";
    private const string TestScenePath = "Assets/Scenes/Testing/PlayerTest.unity";
    private const float LabelWorldY = 1.45f;

    // ------------------------------------------------------------------ menus

    [MenuItem("Tools/XMUM Player/1. Build Student Player Prefab")]
    public static void BuildPrefab()
    {
        Debug.Log("[XMUM Player] Building XMUM_StudentPlayer prefab...");
        FixSpriteImportSettings();
        EnsureFolder(Root + "/Prefabs");

        var go = new GameObject("XMUM_StudentPlayer");
        try
        {
            go.tag = "Player";
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Load("Idle/Student_Idle_0");
            renderer.sortingOrder = 55;

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 0.8f);
            box.offset = new Vector2(0f, 0.17f);

            go.AddComponent<PlayerEnergy>();
            go.AddComponent<ObjectivePlayer>();

            // Compatibility layer for scripts that still look for TestPlayerMovement (HUD, hazards, traffic).
            var legacy = go.AddComponent<TestPlayerMovement>();
            AssignLegacySprites(legacy);
            legacy.enabled = false;

            go.AddComponent<PlayerController>();
            var anim = go.AddComponent<PlayerAnimationController>();
            AddOverlays(go, anim);
            AssignClips(anim);

            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Debug.Log($"[XMUM Player] Saved {PrefabPath}");
        }
        finally
        {
            Object.DestroyImmediate(go);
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
        if (!go.TryGetComponent(out PlayerController _))
            Undo.AddComponent<PlayerController>(go);
        if (!go.TryGetComponent(out PlayerAnimationController anim))
            anim = Undo.AddComponent<PlayerAnimationController>(go);
        AddOverlays(go, anim);
        AssignClips(anim);

        Camera main = Camera.main;
        if (main != null && !main.TryGetComponent(out PlayerCameraController _))
            Undo.AddComponent<PlayerCameraController>(main.gameObject); // shake layer only (no target)

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
        Debug.Log($"[XMUM Player] Upgraded '{go.name}' in {go.scene.name}. Review, then save the scene.");
    }

    // ------------------------------------------------------------------ helpers

    private static void FixSpriteImportSettings()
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

    private static Sprite[] LoadFolder(string folder, string prefix) =>
        AssetDatabase.FindAssets("t:Sprite", new[] { $"{Sprites}/{folder}" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileName(p).StartsWith(prefix))
            .OrderBy(p => p)
            .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p))
            .Where(s => s != null)
            .ToArray();

    private static void AssignClips(PlayerAnimationController anim)
    {
        var so = new SerializedObject(anim);
        SetClip(so, "idle", LoadFolder("Idle", "Student_Idle"));
        SetClip(so, "run", LoadFolder("Run", "Student_Run"));
        SetClip(so, "sprint", LoadFolder("Sprint", "Student_Sprint"));
        SetClip(so, "breathing", LoadFolder("Breathing", "Student_Breathing"));
        SetClip(so, "dizzy", LoadFolder("Dizzy", "Student_Dizzy"));
        SetClip(so, "collapsed", LoadFolder("Collapsed", "Student_Collapsed"));
        SetClip(so, "riding", LoadFolder("Riding", "Student_Riding"));
        SetClip(so, "stars", LoadFolder("Effects", "DizzyStars"));
        SetClip(so, "sweat", LoadFolder("Effects", "Sweat"));
        SetClip(so, "breath", LoadFolder("Effects", "Breath"));
        SetClip(so, "wind", LoadFolder("Effects", "Wind"));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetClip(SerializedObject so, string clip, IReadOnlyList<Sprite> sprites)
    {
        SerializedProperty frames = so.FindProperty(clip).FindPropertyRelative("frames");
        frames.arraySize = sprites.Count;
        for (int i = 0; i < sprites.Count; i++)
            frames.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static void AddOverlays(GameObject go, PlayerAnimationController anim)
    {
        var so = new SerializedObject(anim);
        so.FindProperty("starsRenderer").objectReferenceValue = Child(go, "FX_DizzyStars");
        so.FindProperty("sweatRenderer").objectReferenceValue = Child(go, "FX_Sweat");
        so.FindProperty("breathRenderer").objectReferenceValue = Child(go, "FX_Breath");
        so.FindProperty("windRenderer").objectReferenceValue = Child(go, "FX_Wind");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SpriteRenderer Child(GameObject parent, string name)
    {
        Transform existing = parent.transform.Find(name);
        GameObject child = existing != null ? existing.gameObject : new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        if (!child.TryGetComponent(out SpriteRenderer renderer))
            renderer = child.AddComponent<SpriteRenderer>();
        renderer.enabled = false;
        return renderer;
    }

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
