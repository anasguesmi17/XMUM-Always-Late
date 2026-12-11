using System;
using System.Globalization;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

public static partial class GameLogicTestSceneSetup
{
    private const string SceneryPath = Root + "Prototype/Scenery/";
    private static readonly Vector2 RouteStart = new Vector2(9.2f, -0.55f);

    private static PlayerEnergy BuildPrototypeRoute(Transform world, GameManager manager, Camera camera)
    {
        var sprites = new PrototypeSprites();
        PrototypeRoad road = Component<PrototypeRoad>(world);
        Set(road, "worldLimits", new Vector2(0, 217));
        Set(road, "finish", 206.2f);
        Set(road, "examEnd", 211.2f);
        PrototypeTrafficSettings trafficSettings = CreateTrafficSettings();

        GameObject player = Spawn(world, PlayerPrefab(sprites), "Test Player", RouteStart);
        PlayerEnergy energy = Component<PlayerEnergy>(player);
        Set(energy, "gameManager", manager);
        TestPlayerMovement movement = Component<TestPlayerMovement>(player);
        Set(movement, "manager", manager);
        Set(movement, "road", road);

        camera.orthographic = true;
        camera.orthographicSize = 7.9f;
        camera.transform.SetPositionAndRotation(new Vector3(14.05f, 2.5f, -10), Quaternion.identity);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(120, 180, 187, 255);
        PrototypeCameraFollow follow = Component<PrototypeCameraFollow>(camera);
        Set(follow, "road", road);
        Set(follow, "player", player.transform);
        Set(follow, "movement", movement);

        BuildLandscape(world, camera.transform, sprites, road);
        Transform ly5 = Child(world, "LY5 Accommodation", Vector2.zero).transform;
        Transform roadSection = Child(world, "Campus Road", new Vector2(29, 0)).transform;
        Transform parking = Child(world, "D5 Parking Section", new Vector2(road.Junction, 0)).transform;
        Transform ride = Child(world, "Scooter Route", new Vector2(road.Junction, 0)).transform;
        float crestY = road.Elevation(PrototypeRoad.Segment.Exam, road.HillEnd);
        Transform ly3 = Child(world, "LY3 Exam Hall", new Vector2(road.HillEnd, crestY)).transform;
        float finishOffset = road.Finish - road.HillEnd;
        Transform crossroads = Child(world, "Junction Signs", new Vector2(road.Junction, 0)).transform;

        Piece(ly5, "Accommodation", sprites["Dormitory"], 10, 0.91f, 12.9f, -19);
        Piece(ly5, "East Wing", sprites["Campus Block"], 23, 0.9f, 9.5f, -22);
        CampusSign(ly5, "LY5 ACCOMMODATION", sprites, 9.2f, 1.06f, 4.7f);
        Tree(ly5, sprites, 3.8f, 4.8f);
        Tree(ly5, sprites, 19, 5.8f);
        Tree(ly5, sprites, 27, 6.4f);

        Piece(roadSection, "Campus Building", sprites["Campus Block"], 18, 0.94f, 12.4f, -21);
        for (int i = 0; i < 4; i++)
        {
            Tree(roadSection, sprites, 31f + i * 13.5f, 5.6f);
            Piece(roadSection, "Road Lamp " + i, sprites["Lamp"], 36f + i * 11.5f, 1f, 0.55f, -15);
        }
        Tree(roadSection, sprites, 2, 5.9f);
        Tree(roadSection, sprites, 11, 6.4f);
        Tree(roadSection, sprites, 29, 5.1f);
        Piece(roadSection, "Campus Road Lamp", sprites["Lamp"], 12.5f, 1f, 0.55f, -15);
        Shelter(roadSection, sprites, "Road Shelter", 24.5f);
        PlaceHazard(roadSection, "Monkey", "Monkey", 7.5f, 0.05f, new Vector2(1.8f, 0.12f), 19f);
        PlaceHazard(roadSection, "Snake", "Snake", 14, -1.16f, new Vector2(0.48f, 0), 23f);
        PlaceHazard(roadSection, "Lizard", "Lizard", 27, -0.64f, new Vector2(0.86f, 0.54f), 18f);
        PlaceHazard(roadSection, "Road Monkey East", "Monkey", 38, 0.04f, new Vector2(1.7f, 0.13f), 22f);
        PlaceHazard(roadSection, "Road Snake East", "Snake", 47, -1.11f, new Vector2(0.63f, 0.15f), 23f);
        PlaceHazard(roadSection, "Junction Lizard", "Lizard", 57.5f, -0.78f, new Vector2(1.8f, 0.5f), 20f);
        PlaceHazard(roadSection, "Junction Monkey", "Monkey", 68, 0.05f, new Vector2(1.45f, 0.1f), 23f);

        PlaceHazard(roadSection, "Pavement Snake", "Snake", 33f, 0.02f, new Vector2(0.55f, 0.12f), 19f);
        PlaceHazard(roadSection, "Road Lizard East", "Lizard", 52f, -0.64f, new Vector2(1.1f, 0.5f), 20f);

        CampusSign(crossroads, "LY3  UPHILL", sprites, -1.0f, 2.7f, 4.2f);
        CampusSign(crossroads, "D5  RIGHT SPUR", sprites, 2.4f, 0.85f, 4.6f);
        Piece(parking, "D5 Building", sprites["Campus Block"], 22.6f, 0.97f, 8.8f, -47);
        CampusSign(parking, "D5 PARKING", sprites, 17.5f, 0.9f, 4.15f);
        Tree(parking, sprites, 15.5f, 4.7f);
        for (int bay = 0; bay < 3; bay++)
            Piece(parking, "Parking Bay " + (bay + 1), sprites["Bay"], 6.2f + bay * 2.45f, -0.31f, 2.23f, -30);
        Retire(parking, "D5 Parking", "Tree 3.1", "Tree 25.8");

        Retire(ride, "Academic Block", "Tree 0.6", "Tree 8.0", "Tree 17.0", "Tree 30.7",
            "East Shelter", "East Shelter Recovery Zone", "SHELTER", "SHELTER Lettering");
        for (int i = 0; i < 4; i++)
        {
            float x = 7f + i * 9.8f;
            float y = road.Elevation(PrototypeRoad.Segment.Exam, road.Junction + x);
            Piece(ride, "Uphill Tree " + i, sprites["Tree"], x, y + 0.8f, 3.05f, -21);
        }
        PlaceHazard(ride, "Crossing Lizard", "Lizard", 16, -0.6f, new Vector2(0.55f, 0.59f), 20f, true);
        PlaceHazard(ride, "Crossing Monkey", "Monkey", 25.5f, 0.05f, new Vector2(1.8f, 0.12f), 23f, true);
        PlaceHazard(ride, "Roadside Snake", "Snake", 35, -1.17f, new Vector2(0.9f, 0.13f), 25f, true);
        PlaceHazard(ly3, "Exam Lizard", "Lizard", 10, -0.68f, new Vector2(0.8f, 0.58f), 20f, true);

        PlaceHazard(ride, "Crest Monkey", "Monkey", 41f, 0.04f, new Vector2(1.4f, 0.10f), 21f, true);
        PlaceHazard(ly3, "Crest Snake", "Snake", 5f, -1.16f, new Vector2(1f, 0.18f), 21f, true);
        PlaceHazard(ly3, "Final Crossing Lizard", "Lizard", 27f, -0.65f, new Vector2(1.2f, 0.62f), 22f, true);
        PlaceHazard(ly3, "Exam Approach Monkey", "Monkey", 43f, 0.01f, new Vector2(1.85f, 0.15f), 23f, true);
        Shelter(ly3, sprites, "Upper Road Shelter", 19f);
        Tree(ly3, sprites, 37.5f, 7.0f);
        Tree(ly3, sprites, 48f, 5.5f);

        Piece(ly3, "Exam Hall", sprites["Exam Hall"], finishOffset - 2.8f, 0.85f, 15.8f, -18);
        Tree(ly3, sprites, 6.4f, 6.7f);
        Tree(ly3, sprites, 26.4f, 5.7f);
        CampusSign(ly3, "LY3 FINAL EXAM", sprites, finishOffset, 1.08f, 5f);

        Sprite marker = MakeIcon("Marker", (x, y) => x * x + y * y < 190);
        GameObject checkpoint = TriggerPrefab("Destination Checkpoint", false, marker);
        GameObject collectible = TriggerPrefab("Level Collectible", true, marker);
        RouteCheckpoint(world, ly5, checkpoint, manager, "LY5", "ly5", 9.2f, 1.65f);
        RouteCheckpoint(world, ly3, checkpoint, manager, "LY3", "ly3", finishOffset, 1.35f);
        Snack(world, roadSection, collectible, manager, sprites["Energy Snack"], "Energy Snack", "snack", 30.5f, -0.55f);
        Transform eastSnack = ride.Find("East Energy Snack");
        if (eastSnack != null)
            eastSnack.SetParent(ly3, false);
        Snack(world, ly3, collectible, manager, sprites["Energy Snack"], "East Energy Snack", "east-snack", 5f, -1.08f);
        Snack(world, parking, collectible, manager, sprites["Energy Snack"], "D5 Energy Snack", "d5-snack", 8f, -0.45f);
        Snack(world, ly3, collectible, manager, sprites["Energy Snack"], "Upper Road Snack", "upper-snack", 35f, 0.11f);
        MountPoint(world, parking, manager, player.GetComponent<ObjectivePlayer>(), energy, sprites);

        var traffic = Component<PrototypeTraffic>(Child(world, "Road Traffic", Vector2.zero));
        Set(traffic, "settings", trafficSettings);
        Set(traffic, "road", road);
        Set(traffic, "manager", manager);
        Set(traffic, "player", movement);
        Set(traffic, "rider", sprites["Oncoming Rider"]);
        return energy;

        void PlaceHazard(Transform section, string name, string sprite, float x, float lane,
            Vector2 patrol, float energyCost, bool uphill = false)
        {
            var segment = uphill ? PrototypeRoad.Segment.Exam : PrototypeRoad.Segment.Approach;
            float y = road.Elevation(segment, section.position.x + x) - section.position.y + lane;
            PrototypeRoadHazard hazard = Hazard(section, sprites[sprite], name, x, y, patrol, energyCost);
            Set(hazard, "road", road);
            Set(hazard, "settings", trafficSettings);
            Set(hazard, "phaseOffset", x * 0.073f % 1f);
            var serialized = new SerializedObject(hazard);
            serialized.FindProperty("segment").enumValueIndex = (int)segment;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static PrototypeTrafficSettings CreateTrafficSettings()
    {
        const string path = Root + "Prototype/Level 3 Traffic.asset";
        var settings = AssetDatabase.LoadAssetAtPath<PrototypeTrafficSettings>(path);
        if (settings != null)
            return settings;

        settings = ScriptableObject.CreateInstance<PrototypeTrafficSettings>();
        AssetDatabase.CreateAsset(settings, path);
        return settings;
    }

    private static void Retire(Transform parent, params string[] names)
    {
        foreach (string name in names)
        {
            Transform old = parent.Find(name);
            if (old != null)
                old.gameObject.SetActive(false);
        }
    }

    private static void BuildLandscape(Transform world, Transform view, PrototypeSprites sprites, PrototypeRoad road)
    {
        Transform far = Child(world, "Parallax Sky", Vector2.zero).transform;
        Transform middle = Child(world, "Parallax Hills", Vector2.zero).transform;
        ConfigureParallax(far, view, 0.72f);
        ConfigureParallax(middle, view, 0.42f);

        for (int i = 0; i < 6; i++)
        {
            Piece(far, "Sky " + i, sprites["Sky"], 7f + 35.8f * i, -8f, 36f, -100, 23f);
            Piece(middle, "Hills " + i, sprites["Hills"], 1f + 31.9f * i, -2.65f, 32f, -90, 9.4f);
        }

        Transform ground = Child(world, "Continuous Road", Vector2.zero).transform;
        for (int i = 0; i < 11; i++)
        {
            float x = 5.75f + 11.48f * i;
            Piece(ground, "Grass Verge " + i, sprites["Verge"], x, -6.2f, 11.55f, -50, 4.5f);
            Piece(ground, "Road and Pavement " + i, sprites["Road"], x, -2.68f, 11.55f, -40, 4.45f);
            float foregroundX = x + (i % 2 == 0 ? -2.8f : 3.4f);
            Piece(ground, "Foreground Planting " + i, sprites["Shrub"], foregroundX, -4.23f, 3.1f, 155);
        }

        for (int i = 11; i < 14; i++)
            Retire(ground, "Grass Verge " + i, "Road and Pavement " + i, "Foreground Planting " + i);

        Transform upper = Child(world, "Uphill Road to LY3", Vector2.zero).transform;
        Piece(upper, "Continuous Embankment", sprites["Hill Embankment"], road.Junction + 38.5f, -18f,
            77f, -51, 38f);
        float embankmentEnd = road.Junction + 77f;
        float plateauWidth = road.WorldLimits.y - embankmentEnd + 0.2f;
        Piece(upper, "Upper Grass Verge", sprites["Verge"], embankmentEnd + plateauWidth * 0.5f - 0.1f,
            road.Elevation(PrototypeRoad.Segment.Exam, road.HillEnd) - 11f, plateauWidth, -51, 11f);
        for (int i = 0; i < 7; i++)
            Retire(upper, "Uphill Pavement " + i);

        BuildUphillSurface(upper, road, sprites["Road"]);
    }

    private static void BuildUphillSurface(Transform upper, PrototypeRoad road, Sprite pavement)
    {
        // Match the rider's vertical lane offsets at every X, including the junction and crest.
        const float tileWidth = 11f;
        const float roadBottom = -2.68f;
        const float roadTop = 1.77f;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        Rect spriteRect = pavement.rect;
        Vector2 textureSize = new Vector2(pavement.texture.width, pavement.texture.height);
        for (float start = road.Junction; start < road.WorldLimits.y;)
        {
            float sectionEnd = start < road.HillEnd ? road.HillEnd : road.WorldLimits.y;
            float end = Mathf.Min(start + tileWidth, sectionEnd);
            float startY = road.Elevation(PrototypeRoad.Segment.Exam, start);
            float endY = road.Elevation(PrototypeRoad.Segment.Exam, end);
            int first = vertices.Count;
            vertices.Add(new Vector3(start, startY + roadBottom));
            vertices.Add(new Vector3(start, startY + roadTop));
            vertices.Add(new Vector3(end, endY + roadTop));
            vertices.Add(new Vector3(end, endY + roadBottom));
            float u0 = spriteRect.xMin / textureSize.x;
            float u1 = (spriteRect.xMin + spriteRect.width * (end - start) / tileWidth) / textureSize.x;
            float v0 = spriteRect.yMin / textureSize.y;
            float v1 = spriteRect.yMax / textureSize.y;
            uvs.Add(new Vector2(u0, v0));
            uvs.Add(new Vector2(u0, v1));
            uvs.Add(new Vector2(u1, v1));
            uvs.Add(new Vector2(u1, v0));
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            start = end;
        }

        const string meshPath = Root + "Prototype/Uphill Road Surface.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Uphill Road Surface" };
            AssetDatabase.CreateAsset(mesh, meshPath);
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        var colors = new List<Color>(vertices.Count);
        foreach (Vector3 vertex in vertices)
            colors.Add(Color.white);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);

        const string materialPath = Root + "Prototype/Uphill Road Surface.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = pavement.texture;
        EditorUtility.SetDirty(material);

        GameObject surface = Child(upper, "Grade-aligned Road Surface", Vector2.zero);
        Component<MeshFilter>(surface).sharedMesh = mesh;
        MeshRenderer renderer = Component<MeshRenderer>(surface);
        renderer.sharedMaterial = material;
        renderer.sortingOrder = -39;
    }

    private static void ConfigureParallax(Transform layer, Transform view, float factor)
    {
        PrototypeParallax parallax = Component<PrototypeParallax>(layer);
        Set(parallax, "view", view);
        Set(parallax, "horizontalFactor", factor);
    }

    private static void Tree(Transform parent, PrototypeSprites sprites, float x, float height)
    {
        Sprite tree = sprites["Tree"];
        string name = "Tree " + x.ToString("0.0", CultureInfo.InvariantCulture);
        Piece(parent, name, tree, x, 0.89f, height * tree.rect.width / tree.rect.height, -15);
    }

    private static void CampusSign(Transform parent, string caption, PrototypeSprites sprites, float x, float y, float width)
    {
        SpriteRenderer sign = Piece(parent, caption, sprites["Sign"], x, y, width, -5, 1.15f);
        Caption(sign.transform.parent, caption + " Lettering", caption, new Vector2(x, y + 0.68f), width, -4, 2.6f);
    }

    private static void Shelter(Transform section, PrototypeSprites sprites, string name, float x)
    {
        Piece(section, name, sprites["Shelter"], x, 0.78f, 4.7f, -14);
        CampusSign(section, "SHELTER", sprites, x, 2.96f, 2.85f);
        GameObject zone = Child(section, name + " Recovery Zone", new Vector2(x, -0.47f));
        var sensor = Component<BoxCollider2D>(zone);
        sensor.size = new Vector2(3.5f, 1.5f);
        sensor.isTrigger = true;
        Component<PrototypeShelter>(zone);
    }

    private static PrototypeRoadHazard Hazard(Transform parent, Sprite sprite, string name, float x, float y, Vector2 patrol, float energy)
    {
        SpriteRenderer visual = Piece(parent, name, sprite, x, y, 1.55f, 50);
        // Scale art independently of the movement and trigger dimensions.
        visual.transform.localScale = Vector3.one;
        visual.drawMode = SpriteDrawMode.Sliced;
        visual.size = new Vector2(1.55f, 1.55f * sprite.rect.height / sprite.rect.width);
        var body = Component<Rigidbody2D>(visual);
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var trigger = Component<BoxCollider2D>(visual);
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.1f, 0.40f);
        trigger.offset = new Vector2(0, 0.14f);
        var hazard = Component<PrototypeRoadHazard>(visual);
        Set(hazard, "patrol", patrol);
        Set(hazard, "energyCost", energy);
        return hazard;
    }

    private static void RouteCheckpoint(Transform world, Transform section, GameObject prefab, GameManager manager,
        string name, string id, float x, float width)
    {
        GameObject instance = RouteInstance(world, section, prefab, name, new Vector2(x, -0.55f));
        var checkpoint = Component<DestinationCheckpoint>(instance);
        Set(checkpoint, "gameManager", manager);
        Set(checkpoint, "objectiveId", id);
        instance.GetComponent<SpriteRenderer>().enabled = false;
        instance.GetComponent<CircleCollider2D>().enabled = false;
        var lane = Component<BoxCollider2D>(instance);
        lane.size = new Vector2(width, 2.7f);
        lane.isTrigger = true;
    }

    private static void Snack(Transform world, Transform section, GameObject prefab, GameManager manager,
        Sprite sprite, string name, string id, float x, float y, float amount = 25f)
    {
        GameObject instance = RouteInstance(world, section, prefab, name, new Vector2(x, y));
        SpriteRenderer visual = Component<SpriteRenderer>(instance);
        visual.sprite = sprite;
        visual.color = Color.white;
        visual.sortingOrder = 52;
        var collider = Component<CircleCollider2D>(instance);
        collider.radius = 0.38f;
        collider.isTrigger = true;
        var collectible = Component<LevelCollectible>(instance);
        Set(collectible, "gameManager", manager);
        Set(collectible, "collectibleId", id);
        Set(collectible, "displayName", "Energy snack");
        Set(collectible, "energyRestored", amount);
    }

    private static void MountPoint(Transform world, Transform parking, GameManager manager,
        ObjectivePlayer player, PlayerEnergy energy, PrototypeSprites sprites)
    {
        Transform legacy = parking.Find("Scooter") ?? world.Find("Scooter");
        GameObject scooter = legacy != null ? legacy.gameObject : Child(parking, "Scooter", Vector2.zero);
        scooter.transform.SetParent(parking, false);
        scooter.transform.localPosition = new Vector2(11f, -0.45f);
        HideLegacyLabel(scooter.transform);
        if (scooter.TryGetComponent(out LevelCollectible oldPickup))
            oldPickup.enabled = false;

        // The version-one prefab used a trigger to auto-collect. Only the proximity action is active now.
        if (scooter.TryGetComponent(out CircleCollider2D oldTrigger))
            oldTrigger.enabled = false;

        var renderer = Component<SpriteRenderer>(scooter);
        renderer.sprite = sprites["Scooter"];
        renderer.color = Color.white;
        renderer.sortingOrder = 55;

        Transform prompt = Child(scooter.transform, "Mount Prompt", new Vector2(0, 1.65f)).transform;
        Piece(prompt, "Prompt Backing", sprites["Sign"], 0, 0, 3.35f, 165, 0.91f);
        Caption(prompt, "Prompt Text", "Approach to mount  /  E", new Vector2(0, 0.54f), 3.35f, 166, 2.4f);
        prompt.gameObject.SetActive(false);

        PrototypeScooter mount = Component<PrototypeScooter>(scooter);
        Set(mount, "manager", manager);
        Set(mount, "player", player);
        Set(mount, "energy", energy);
        Set(mount, "interactionRange", 2.8f);
        Set(mount, "prompt", prompt.gameObject);
    }

    private static GameObject RouteInstance(Transform world, Transform section, GameObject prefab, string name, Vector2 pos)
    {
        Transform existing = section.Find(name) ?? world.Find(name);
        GameObject instance = existing != null ? existing.gameObject :
            (GameObject)PrefabUtility.InstantiatePrefab(prefab, section);
        instance.name = name;
        instance.transform.SetParent(section, false);
        instance.transform.localPosition = pos;
        HideLegacyLabel(instance.transform);
        return instance;
    }

    private static void HideLegacyLabel(Transform instance)
    {
        Transform oldLabel = instance.Find("Label");
        if (oldLabel != null)
            oldLabel.gameObject.SetActive(false);
    }

    private static GameObject Child(Transform parent, string name, Vector2 position, bool rect = false)
    {
        Transform existing = parent.Find(name);
        GameObject child = existing != null ? existing.gameObject :
            rect ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = position;
        return child;
    }

    private static SpriteRenderer Piece(Transform parent, string name, Sprite sprite, float x, float y,
        float width, int order, float height = 0)
    {
        var art = Component<SpriteRenderer>(Child(parent, name, new Vector2(x, y)));
        art.sprite = sprite;
        art.sortingOrder = order;
        art.transform.localScale = new Vector3(width / sprite.bounds.size.x,
            height > 0 ? height / sprite.bounds.size.y : width / sprite.bounds.size.x, 1);
        return art;
    }

    private static void Caption(Transform parent, string name, string text, Vector2 position,
        float width, int order, float size)
    {
        var caption = Component<TextMeshPro>(Child(parent, name, position, true));
        caption.text = text;
        caption.fontSize = size;
        caption.color = new Color32(255, 240, 210, 255);
        caption.alignment = TextAlignmentOptions.Center;
        caption.rectTransform.sizeDelta = new Vector2(width, 0.6f);
        caption.GetComponent<MeshRenderer>().sortingOrder = order;
    }

    private static GameObject PlayerPrefab(PrototypeSprites sprites)
    {
        const string path = Root + "Prototype/Test Player.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            return Prefab(path, "Test Player", player => ConfigurePlayer(player, sprites));

        using (var edit = new PrefabUtility.EditPrefabContentsScope(path))
            ConfigurePlayer(edit.prefabContentsRoot, sprites);

        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static void ConfigurePlayer(GameObject player, PrototypeSprites sprites)
    {
        SpriteRenderer visual = Component<SpriteRenderer>(player);
        visual.sprite = sprites["Student Idle"];
        visual.color = Color.white;
        visual.sortingOrder = 55;
        Rigidbody2D body = Component<Rigidbody2D>(player);
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var collider = Component<CircleCollider2D>(player);
        collider.radius = 0.27f;
        collider.offset = new Vector2(0, 0.17f);
        Component<ObjectivePlayer>(player);
        Component<PlayerEnergy>(player);
        TestPlayerMovement movement = Component<TestPlayerMovement>(player);
        Set(movement, "speed", 5.5f);
        Set(movement, "scooterSpeed", 13f);
        Set(movement, "standing", visual.sprite);
        Set(movement, "strideA", sprites["Student Walk A"]);
        Set(movement, "strideB", sprites["Student Walk B"]);
        Set(movement, "riding", sprites["Student Riding"]);
        Set(movement, "collapsed", sprites["Student Resting"]);
    }

    private sealed class PrototypeSprites
    {
        public Sprite this[string name]
        {
            get
            {
                string path = SceneryPath + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    throw new InvalidOperationException($"Prototype art asset is missing: {path}");

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.textureType != TextureImporterType.Sprite ||
                    settings.spriteAlignment != (int)SpriteAlignment.BottomCenter ||
                    settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.textureType = TextureImporterType.Sprite;
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spritePixelsPerUnit = 48;
                    settings.mipmapEnabled = false;
                    settings.alphaIsTransparency = true;
                    importer.SetTextureSettings(settings);
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }

                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }
    }

    private static void Set(UnityEngine.Object target, string field, Vector2 value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).vector2Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}

