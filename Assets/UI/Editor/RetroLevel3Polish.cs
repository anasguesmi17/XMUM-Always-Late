using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Level 3 clean-up: readable junction signs, the exam hall sign uncovered, a ramp from the D5 road up to the hill,
// marked rest spots, and trees and lamps that no longer overlap. Safe to run again.
public sealed partial class RetroPixelArt
{
    private const string Level3Scene = "Assets/Scenes/Level3.unity";
    private const string Level3Extras = "Level 3 Extras";

    [MenuItem("Tools/XMUM UI/6e. Polish Level 3 Signs And Background", priority = 20)]
    public static void PolishLevel3()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before polishing Level 3.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Sprite pad = SaveLevelSprite("Dry Pad", DrawDryPad(67, 19));
        Sprite posts = SaveLevelSprite("Sign Posts", DrawSignPosts(34, 32));

        var scene = EditorSceneManager.OpenScene(Level3Scene, OpenSceneMode.Single);
        foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == Level3Extras).ToArray())
            Object.DestroyImmediate(old);
        // The Monkey King replaces the last three animals.
        string[] replaced = { "LY3_Lizard", "LY3_Final_Monkey", "LY3_BushSnake" };
        foreach (Transform animal in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                     .Where(t => replaced.Contains(t.name)).ToArray())
            Object.DestroyImmediate(animal.gameObject);
        Transform[] all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform extras = new GameObject(Level3Extras).transform;

        void Move(Transform t, float x, float y)
        {
            if (t is RectTransform rect)
                rect.anchoredPosition = t.parent.InverseTransformPoint(new Vector3(x, y, 0f));   // labels only save this
            else
                t.position = new Vector3(x, y, t.position.z);
            EditorUtility.SetDirty(t);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        Transform Find(string name) => all.First(t => t.name == name);
        void MoveX(string name, float x) => Move(Find(name), x, Find(name).position.y);

        // Several flags share one name, so pick the one standing nearest to where it was put.
        void MoveNear(string name, float oldX, float newX)
        {
            Transform t = all.FirstOrDefault(o => o.name == name && Mathf.Abs(o.position.x - oldX) < 0.2f);
            if (t != null)
                Move(t, newX, t.position.y);
        }

        // Trees and flags that covered a building, a sign or each other.
        MoveX("Tree 48.0", 212f);
        MoveX("Tree 71.5", 95f);
        MoveX("Tree 19.0", 15.4f);
        MoveX("Tree 27.0", 29.2f);
        MoveX("Tree 2.0", 33.2f);
        MoveNear("Flag 1", 37f, 35.6f);
        MoveX("Tree 11.0", 39.2f);
        MoveX("Tree 29.0", 59.6f);
        MoveX("Tree 31.0", 63.4f);
        MoveX("Tree 6.4", 161.8f);
        MoveX("Tree 37.5", 187.8f);
        Move(Find("Uphill Tree 0"), 118f, 4.6f);
        Move(Find("Uphill Tree 1"), 127.8f, 8.83f);
        foreach (string hidden in new[] { "Campus Road Lamp", "Road Lamp 0", "Road Lamp 1", "Road Lamp 2", "Road Lamp 3", "Tree 15.5" })
        {
            var renderer = Find(hidden).GetComponent<SpriteRenderer>();       // small old lamps beside the big ones,
            renderer.enabled = false;                                         // and a tree growing through the uphill road
            EditorUtility.SetDirty(renderer);
        }

        // Exam hall: its own red sign is clear, the finish sign stands beside the door.
        MoveX("LY3 FINAL EXAM", 207.7f);
        Move(Find("LY3 FINAL EXAM Lettering"), 207.7f, 20.76f);

        // Junction: both directions on one pair of posts beside the guard house.
        Prop(extras, "Junction Sign Posts", posts, 108.3f, 0.9f, -6);
        Move(Find("D5  RIGHT SPUR"), 108.3f, 2.6f);
        Move(Find("D5  RIGHT SPUR Lettering"), 108.3f, 3.28f);
        Move(Find("LY3  UPHILL"), 108.3f, 3.55f);
        Move(Find("LY3  UPHILL Lettering"), 108.3f, 4.23f);
        SetText("D5  RIGHT SPUR Lettering", "D5 SCOOTER");
        SetText("Prompt Text", "E: RIDE!");

        void SetText(string name, string text)
        {
            var label = Find(name).GetComponent<TextMeshPro>();
            label.text = text;
            EditorUtility.SetDirty(label);
        }

        var prompt = new SerializedObject(all.Select(t => t.GetComponent<JunctionDetourPrompt>()).First(p => p != null));
        prompt.FindProperty("message").stringValue =
            "WHICH WAY?\nRIGHT: STRAIGHT TO LY3, STEEP HILL\nE OR DOWN: FREE E-SCOOTER AT D5";
        prompt.FindProperty("height").floatValue = 6.4f;
        prompt.ApplyModifiedPropertiesWithoutUndo();

        // The fork: the D5 road runs in front of the hill, so the hill's kerb no longer cuts across it.
        Prop(extras, "Junction Road", LoadLevelSprite("Junction Road"), 109.2f + 208f / 24f, -4.18f, -38);

        // One scooter bay on the clear part of the D5 road. The other two made way for the ramp up to the hill.
        MoveX("Parking Bay 1", 120.2f);
        foreach (string gone in new[] { "Parking Bay 2", "Parking Bay 3", "D5 PARKING", "D5 PARKING Lettering" })
        {
            Find(gone).gameObject.SetActive(false);
            EditorUtility.SetDirty(Find(gone).gameObject);
        }

        const float rampStart = 109.2f + 158f / 12f;                    // on the pixel grid of the road art
        Prop(extras, "D5 Ramp", LoadLevelSprite("D5 Ramp"), rampStart + 5f, -4.18f - 34f / 12f, -37);
        PrototypeRoad roadPath = all.Select(t => t.GetComponent<PrototypeRoad>()).First(r => r != null);
        var ramp = new SerializedObject(roadPath);
        ramp.FindProperty("rampStart").floatValue = rampStart;
        ramp.FindProperty("rampGradient").floatValue = 1f;
        ramp.ApplyModifiedPropertiesWithoutUndo();

        // The D5 hostel on its own forecourt.
        Transform hostel = Find("XMUM_D5_HostelParking");
        MoveX(hostel.name, 141.4f);
        Prop(extras, "D5 Forecourt", LoadLevelSprite("D5 Forecourt"), 126.5f + 246f / 24f, 1.05f - 20f / 12f,
            hostel.GetComponentInChildren<SpriteRenderer>().sortingOrder);

        // Reachable from every lane: choosing D5 with the Down key puts the student in the bottom one.
        var scooter = new SerializedObject(all.Select(t => t.GetComponent<PrototypeScooter>()).First(s => s != null));
        scooter.FindProperty("maximumHeightDifference").floatValue = 2.6f;
        scooter.ApplyModifiedPropertiesWithoutUndo();

        // Arrows on the road and a marker over the scooter.
        var guide = new GameObject("Scooter Guide").AddComponent<RetroScooterGuide>();
        guide.transform.SetParent(extras, false);
        guide.Configure(LoadLevelSprite("Road Chevron"), LoadLevelSprite("Scooter Marker"));

        // Final-level set pieces: exam notes, rolling durians and the Monkey King.
        var rush = new GameObject("Final Rush").AddComponent<RetroFinalRush>();
        rush.transform.SetParent(extras, false);
        rush.Configure(LoadLevelSprite("Exam Note"), LoadLevelSprite("Giant Durian"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Obstacles/Sprites/Durian_Fruit.png"),
            new[] { LoadLevelSprite("Monkey King 1"), LoadLevelSprite("Monkey King 2") }, LoadLevelSprite("Monkey King Throw"));

        // Shelters: clear of the campus building, with the rest spot marked on the road.
        MoveX("Road Shelter", 55.2f);
        Transform mainRoad = Find("Campus Road");
        foreach (Transform sign in all.Where(t => t.parent == mainRoad && t.name.StartsWith("SHELTER")))
            Move(sign, 55.2f, sign.name == "SHELTER" ? 2.96f : 3.64f);
        MoveX("Road Shelter Recovery Zone", 55.2f);
        RestSpot("Road Shelter Recovery Zone", 0f);
        RestSpot("Upper Road Shelter Recovery Zone", 19f);

        void RestSpot(string zoneName, float ground)
        {
            Transform zone = Find(zoneName);
            var box = zone.GetComponent<BoxCollider2D>();
            box.size = new Vector2(DryPadWidth, 1.6f);
            box.offset = new Vector2(0f, ground - 0.5f - zone.position.y);
            EditorUtility.SetDirty(box);
            Prop(extras, "Rest Spot", pad, zone.position.x, ground - 1.32f, -23);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Level 3 signs and background polished.");
    }

    // Hand-drawn sprites that already exist as PNG files: only makes sure they are imported like the rest.
    private static Sprite LoadLevelSprite(string name)
    {
        var texture = new Texture2D(2, 2);
        texture.LoadImage(System.IO.File.ReadAllBytes(LevelFolder + "/" + name + ".png"));
        var pixels = new Color[texture.width, texture.height];
        for (int x = 0; x < texture.width; x++)
        for (int y = 0; y < texture.height; y++)
            pixels[x, y] = texture.GetPixel(x, y);
        Object.DestroyImmediate(texture);
        return SaveLevelSprite(name, pixels);
    }

    private static Color[,] DrawSignPosts(int w, int h)
    {
        var p = new Color[w, h];
        foreach (int x in new[] { 0, w - 4 })
        {
            Box(p, x, 0, x + 3, h - 1, RetroPalette.Ink);
            Box(p, x + 1, 1, x + 2, h - 1, RetroPalette.Hex(0x7A7A96));
        }

        return p;
    }
}
