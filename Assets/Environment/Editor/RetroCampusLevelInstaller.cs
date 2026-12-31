using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class RetroCampusLevelInstaller
{
    const string Menu = "Tools/XMUM Environment/";
    const string Root = "Assets/Environment/RetroCampus/";
    const string Gallery = "Assets/Scenes/Testing/EnvirnmentTest.unity";
    const string MaterialId = "a97c105638bdf8b4a8650670310a4cd3";
    const string Group = "XMUM Campus Art";
    static string Name(int i) => "XMUM_" + CampusPixels.Names[i];
    static string PathFor(int i) => Root + "Prefabs/" + Name(i) + ".prefab";

    [MenuItem(Menu + "1. Rebuild XMUM Campus Sprites & Prefabs")]
    public static void Rebuild()
    {
        var lit = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(MaterialId));
        if (!lit) throw new InvalidOperationException("Sprite-Lit-Default unavailable");
        Directory.CreateDirectory(Root + "Sprites");
        Directory.CreateDirectory(Root + "Prefabs");
        AssetDatabase.Refresh();
        for (int i = 0; i < CampusPixels.Names.Length; i++)
        {
            var grid = new CampusPixels(i);
            var tex = new Texture2D(grid.Width, grid.Height, TextureFormat.RGBA32, false);
            tex.SetPixels32(Array.ConvertAll(grid.Pixels, c =>
                new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(c == 0 ? 0 : c > 0xFFFFFF ? c >> 24 : 255))));
            tex.Apply();
            string path = Root + "Sprites/" + Name(i) + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spritePivot = new Vector2(.5f, 0);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 12;
            settings.filterMode = FilterMode.Point;
            settings.mipmapEnabled = false;
            importer.SetTextureSettings(settings);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var platform = importer.GetDefaultPlatformTextureSettings();
            platform.format = TextureImporterFormat.RGBA32;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(platform);
            importer.SaveAndReimport();
            // Preserve scene overrides and component file IDs on every rebuild.
            if (i >= CampusPixels.PrefabCount || File.Exists(PathFor(i))) continue;

            var go = new GameObject(Name(i));
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                sr.sharedMaterial = lit;
                sr.sortingOrder = i == 7 ? -100 : -18;
                if (!sr.sprite || !PrefabUtility.SaveAsPrefabAsset(go, PathFor(i)))
                    throw new InvalidOperationException(path);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }

    static GameObject Asset(int i) => AssetDatabase.LoadAssetAtPath<GameObject>(PathFor(i));
    static void CheckAssets()
    {
        for (int i = 0; i < CampusPixels.PrefabCount; i++)
            if (!Asset(i) || !Asset(i).GetComponent<SpriteRenderer>().sprite)
                throw new InvalidOperationException("Rebuild XMUM Campus Sprites & Prefabs first.");
    }

    static GameObject Place(int i, float x, float y, Transform parent = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Asset(i));
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        Undo.RegisterCreatedObjectUndo(go, Group);
        return go;
    }

    [MenuItem(Menu + "2. Build EnvirnmentTest Showcase Gallery")]
    public static void BuildGallery()
    {
        CheckAssets();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Gallery);
        foreach (var go in scene.GetRootGameObjects())
            if (CampusPixels.Names.Any(n => go.name == "XMUM_" + n))
                Undo.DestroyObjectImmediate(go);
        var camera = scene.GetRootGameObjects().Single(g => g.name == "Main Camera").GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 9;
        camera.transform.position = new Vector3(157, 6.5f, -10);
        if (!camera.GetComponent<CampusGallery>()) Undo.AddComponent<CampusGallery>(camera.gameObject);
        for (int x = -40; x <= 220; x += 20) Place(7, x, -5f / 3);
        for (int i = 0; i < CampusGallery.Stops.Length; i++) Place(CampusGallery.Prefabs[i], CampusGallery.Stops[i], 0);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem(Menu + "3. Apply Authentic Furong Bridge & Landmarks To Level 1")]
    public static void LevelOne() => Apply(1);
    [MenuItem(Menu + "4. Apply Retro XMUM Campus Makeover To Level 2")]
    public static void LevelTwo() => Apply(2);
    [MenuItem(Menu + "5. Apply Retro XMUM Campus Makeover To Level 3")]
    public static void LevelThree() => Apply(3);

    [MenuItem(Menu + "6. Apply Night Campus Makeover To Level 4")]
    public static void LevelFour() => Apply(4);
    [MenuItem(Menu + "7. Apply Graduation Campus Makeover To Level 5")]
    public static void LevelFive() => Apply(5);

    static void FinalCampus(bool night, GameObject[] roots, Transform art)
    {
        var sky = Pixel(night ? "XMUM_NightSky" : "XMUM_GradSky");
        var hills = night ? Pixel("XMUM_NightHills") : null;
        string[] remove = night
            ? new[] { "West Rain Shelter", "East Rain Shelter", "SHELTER", "LY5 Accommodation",
                "LY5 ACCOMMODATION", "B1 Building", "A5 Building", "B1", "A5", "Street Lamp",
                "Lamp Glow", "Puddle", "Umbrella Stall", "Stall Sign", "Wet Floor Sign",
                "Campus Bus", "Bus Name", "Finish Banner", "Banner Text" }
            : new[] { "A1 Building", "A2 Building", "A3 Building", "A1", "A2", "A3",
                "LY5 Accommodation", "Bridge Deck and Supports" };

        // The clones hold parallax tiles and checkpoint signs under Prototype World.
        // Only change the visual component, including any child lettering.
        foreach (var root in roots.Where(g => g && (g.name == "XMUM Retro Level" || g.name == "XMUM Prototype")))
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var t = renderer.transform;
            bool hide = false;
            for (var a = t; a && a != root.transform; a = a.parent)
            {
                if (remove.Contains(a.name) || (night && (a.name.StartsWith("Umbrella Student") ||
                    a.name.StartsWith("Dry Pad ") || a.name == "Waiting Student" || a.name == "Shuttle")))
                    hide = true;
            }
            if (hide)
            {
                Undo.RecordObject(renderer, Group);
                renderer.enabled = false;
            }
            else if (renderer is SpriteRenderer sr)
            {
                bool retro = root.name == "XMUM Retro Level";
                bool isSky = (retro || t.parent.name == "Parallax Sky") &&
                    (sr.name == "Sky" || sr.name.StartsWith("Sky "));
                bool isHill = (retro || t.parent.name == "Parallax Hills") &&
                    (sr.name == "Hills" || sr.name.StartsWith("Hills "));
                if (isSky || (night && isHill))
                {
                    Undo.RecordObject(sr, Group);
                    sr.sprite = isSky ? sky : hills;
                    sr.color = Color.white;
                }
                else if (night && (sr.name.StartsWith("Tree ") || sr.name.StartsWith("Grass Verge") ||
                    sr.name.StartsWith("Foreground Planting") || sr.name.StartsWith("Cloud") ||
                    sr.name.StartsWith("Water") || (retro && sr.name == "Bus Stop")))
                {
                    Undo.RecordObject(sr, Group);
                    sr.color = new Color(.56f, .65f, .88f);
                }
                else continue;
            }
            else continue;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        void Add(int index, float x, float y, int order, float scale = 1, string label = null)
        {
            var go = Place(index, x, y, art);
            if (label != null) go.name = label;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
        }

        if (night)
        {
            Add(9, 10, .9f, -13);
            Add(3, 90, .9f, -14);
            Add(11, 188, .91f, -14, .75f);
            for (int i = 1; i <= 8; i++)
                Add(10, 22f * i, .78f, -12, label: "Night Lamp " + i);
        }
        else
        {
            Add(1, 10, .91f, -19, .75f);
            Add(0, 50, -5.6f, -39);
            foreach (float x in new[] { 86f, 112f, 136f, 152f }) Add(13, x, .78f, -13);
            Add(4, 164.5f, .91f, -19);
            Add(12, 166.5f, .78f, -12, .8f);
        }
    }

    static void Apply(int level)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        CheckAssets();
        string path = "Assets/Scenes/Level" + level + ".unity";
        var scene = SceneManager.GetActiveScene();
        if (scene.path != path)
        {
            if (level < 3)
            {
                Debug.LogWarning("Open Level" + level + " in Edit Mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
        else if (level >= 3 && scene.isDirty && !EditorUtility.DisplayDialog("Level " + level,
            "Applying the makeover will also save current scene edits.", "Apply and save", "Cancel"))
            return;
        var roots = scene.GetRootGameObjects();
        var road = roots.SelectMany(g => g.GetComponentsInChildren<PrototypeRoad>(true)).Single();
        var renderers = roots.Where(g => g.name != Group)
            .SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Group);
        try
        {
            foreach (var old in roots.Where(g => g.name == Group)) Undo.DestroyObjectImmediate(old);
            var group = new GameObject(Group);
            Undo.RegisterCreatedObjectUndo(group, Group);

            // Replace landmark visuals without deleting the original scene objects.
            void Replace(string name, int i, float? x = null, float? y = null, float scale = 1)
            {
                var previous = renderers.Single(s => s.name == name);
                Undo.RecordObject(previous, Group);
                previous.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(previous);
                var pos = previous.transform.position;
                var item = Place(i, x ?? pos.x, y ?? pos.y, group.transform);
                item.transform.localScale = Vector3.one * scale;
                var sr = item.GetComponent<SpriteRenderer>();
                sr.sortingOrder = previous.sortingOrder;
                PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
            }

            if (level >= 4) FinalCampus(level == 4, roots, group.transform);
            else if (level == 1)
            {
                Replace("Bridge Deck and Supports", 0);
                Replace("A3 Building", 4);
                Replace("LY5 Accommodation", 1, scale: .75f);
            }
            else if (level == 2)
            {
                Replace("West Rain Shelter", 5, 50, .78f, .5f);
                Replace("East Rain Shelter", 5, 128, .78f, .5f);
                Replace("B1 Building", 5, 90, .78f);
                Replace("LY5 Accommodation", 1, scale: .75f);
            }
            else
            {
                Replace("Accommodation", 1, scale: .75f);
                Place(3, road.Junction - 5, .9f, group.transform);
                Replace("D5 Building", 2, road.Limits(PrototypeRoad.Segment.Parking).y + 3, .6f);
                Replace("Exam Hall", 6, road.Finish - 3,
                    road.Elevation(PrototypeRoad.Segment.Exam, road.Finish) + .85f);
                for (float x = road.Junction + 6; x < road.HillEnd; x += 9)
                    Place(8, x, road.Elevation(PrototypeRoad.Segment.Exam, x) + .8f, group.transform);
                FinishRush(scene, road, renderers, group.transform);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (level >= 3 && !EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + path);
            Undo.CollapseUndoOperations(undo);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undo);
            throw;
        }
    }
}
