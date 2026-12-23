using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class RetroCampusLevelInstaller
{
    const float RoadBottom = -4.18f, RoadTop = 1.74f;
    const string LevelSprites = "Assets/UI/Sprites/Level/";
    const string Scenery = "Assets/GameLogic/Prototype/Scenery/";

    static T Required<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset) throw new InvalidOperationException("Missing campus asset: " + path);
        return asset;
    }

    static Sprite Pixel(string name)
    {
        string folder = name.StartsWith("XMUM_") ? Root + "Sprites/" : LevelSprites;
        var sprite = Required<Sprite>(folder + name + ".png");
        if (sprite.pixelsPerUnit != 12 || sprite.texture.filterMode != FilterMode.Point)
            throw new InvalidOperationException("Expected point-filtered 12 PPU artwork: " + name);
        return sprite;
    }

    static void FinishRush(Scene scene, PrototypeRoad road, SpriteRenderer[] renderers, Transform art)
    {
        var roots = scene.GetRootGameObjects();
        IEnumerable<T> All<T>() where T : Component =>
            roots.SelectMany(root => root.GetComponentsInChildren<T>(true));

        var lanes = new SerializedObject(road);
        lanes.FindProperty("lanes").vector2Value = new Vector2(-2.85f, .25f);
        lanes.ApplyModifiedProperties();
        foreach (var checkpoint in All<DestinationCheckpoint>())
        foreach (var box in checkpoint.GetComponents<BoxCollider2D>())
        {
            Undo.RecordObject(box, Group);
            box.size = new Vector2(box.size.x, 4.6f);
            box.offset = new Vector2(box.offset.x, -.75f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        }

        var replacements = new Dictionary<string, string> {
            ["Sky"] = "XMUM_GoldenSky", ["Hills"] = "XMUM_GoldenHills",
            ["Hill Embankment"] = "XMUM_HillEmbankment", ["Bay"] = "XMUM_ParkingBay",
            ["Lamp"] = "Street Lamp", ["Shelter"] = "Bus Stop", ["Scooter"] = "Parked E-Scooter"
        };
        int trees = 0;
        foreach (var sr in renderers)
        {
            if (!sr.sprite) continue;
            string path = AssetDatabase.GetAssetPath(sr.sprite);
            if (!path.StartsWith(Scenery)) continue;
            string key = Path.GetFileNameWithoutExtension(path);
            string target = replacements.TryGetValue(key, out var mapped) ? mapped : key;
            if (key == "Tree" && trees++ % 2 == 1) target = "Palm";
            var next = Pixel(target);
            var t = sr.transform;
            Undo.RecordObject(sr, Group);
            Undo.RecordObject(t, Group);
            var size = sr.sprite.bounds.size;
            var scale = t.localScale;
            var pos = t.position;
            // Keep collision shapes and the scooter mount prompt at their original scale.
            bool gameplay = sr.GetComponent<Collider2D>() || sr.GetComponent<PrototypeScooter>();
            if (sr.drawMode == SpriteDrawMode.Simple && !gameplay)
            {
                scale.x *= size.x / next.bounds.size.x;
                scale.y *= size.y / next.bounds.size.y;
                if (key == "Road") scale.y = t.parent ? 1 / t.parent.lossyScale.y : 1;
                t.localScale = scale;
            }
            else if (key == "Road")
                sr.size = new Vector2(sr.size.x, next.bounds.size.y / t.lossyScale.y);
            if (key == "Road") pos.y = RoadBottom;
            if (key == "Shrub" && sr.sortingOrder >= 100) pos.y = -5.45f;
            t.position = pos;
            sr.sprite = next;
            if (key == "Sky" || key == "Hills") sr.color = Color.white;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
        }

        foreach (var traffic in All<PrototypeTraffic>())
        {
            var data = new SerializedObject(traffic);
            data.FindProperty("rider").objectReferenceValue = Pixel("E-Scooter Rider 1");
            data.ApplyModifiedProperties();
        }

        var font = Required<TMP_FontAsset>("Assets/UI/Fonts/PressStart2P SDF.asset");
        foreach (var sign in All<TextMeshPro>())
        {
            if (!sign.name.EndsWith(" Lettering") && sign.name != "Prompt Text") continue;
            Undo.RecordObject(sign, Group);
            Undo.RecordObject(sign.GetComponent<MeshRenderer>(), Group);
            sign.font = font;
            sign.enableWordWrapping = false;
            sign.fontSizeMax = sign.fontSize;
            sign.fontSizeMin = .5f;
            sign.enableAutoSizing = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(sign);
        }

        var surface = All<MeshFilter>().Single(f => f.name == "Grade-aligned Road Surface");
        BuildRamp(surface, road, Pixel("Road"));
        MorningProps(art, road);
    }

    static void BuildRamp(MeshFilter surface, PrototypeRoad road, Sprite pavement)
    {
        const string meshPath = Root + "XMUM_UphillRoad.asset";
        const string materialPath = Root + "XMUM_UphillRoad.mat";
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        float width = pavement.rect.width / pavement.pixelsPerUnit;
        // Split tiles at the crest without stretching their last pixels.
        for (float x = road.Junction; x < road.WorldLimits.y;)
        {
            float end = Mathf.Min(x + width, x < road.HillEnd ? road.HillEnd : road.WorldLimits.y);
            float y0 = road.Elevation(PrototypeRoad.Segment.Exam, x);
            float y1 = road.Elevation(PrototypeRoad.Segment.Exam, end);
            int i = vertices.Count;
            vertices.Add(new Vector3(x, y0 + RoadBottom));
            vertices.Add(new Vector3(x, y0 + RoadTop));
            vertices.Add(new Vector3(end, y1 + RoadTop));
            vertices.Add(new Vector3(end, y1 + RoadBottom));
            float u = (end - x) / width;
            uv.AddRange(new[] { Vector2.zero, Vector2.up, new Vector2(u, 1), new Vector2(u, 0) });
            triangles.AddRange(new[] { i, i+1, i+2, i, i+2, i+3 });
            x = end;
        }

        // Never edit the shared prototype mesh or material in place.
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (!mesh)
        {
            mesh = new Mesh { name = "XMUM Uphill Road" };
            AssetDatabase.CreateAsset(mesh, meshPath);
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.colors = Enumerable.Repeat(Color.white, vertices.Count).ToArray();
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = pavement.texture;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(material);
        var renderer = surface.GetComponent<MeshRenderer>();
        Undo.RecordObject(surface, Group);
        Undo.RecordObject(renderer, Group);
        surface.sharedMesh = mesh;
        renderer.sharedMaterial = material;
        renderer.sortingOrder = -39;
        PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    static void MorningProps(Transform parent, PrototypeRoad road)
    {
        var lit = Required<Material>(AssetDatabase.GUIDToAssetPath(MaterialId));
        SpriteRenderer Prop(string name, float x, float y, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel(name);
            sr.sharedMaterial = lit;
            sr.sortingOrder = order;
            Undo.RegisterCreatedObjectUndo(go, Group);
            return sr;
        }

        var flags = new[] { Pixel("Flag 1"), Pixel("Flag 2"), Pixel("Flag 3") };
        int student = 0;
        foreach (float x in new[] { 22f, 42f, 72f, 94f, road.HillEnd + 9, road.HillEnd + 35 })
        {
            float y = road.Elevation(PrototypeRoad.Segment.Exam, x) + .66f;
            Prop("Bench", x - 3, y, -13);
            Prop("Street Lamp", x + 4, y, -14);
            Prop("Flag 1", x - 5, y, -17).gameObject.AddComponent<RetroWorldMover>()
                .Configure(flags, .18f, 0, Vector2.zero, false, 0, false);
            string walk = "Student " + (student++ % 4 + 1) + " Walk ";
            Prop(walk + "1", x, y, -10).gameObject.AddComponent<RetroWorldMover>()
                .Configure(new[] { Pixel(walk + "1"), Pixel(walk + "2") },
                    .2f, 1.35f, new Vector2(x - 6, x + 6), false, .025f, false);
        }
    }
}
