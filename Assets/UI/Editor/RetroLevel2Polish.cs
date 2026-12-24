using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Level 2 clean-up: real rain shelters with a dry spot marked on the road, B1's signs uncovered,
// and trees, signs and bushes that no longer overlap. Safe to run again.
public sealed partial class RetroPixelArt
{
    private const float ShelterBase = 0.9f;                       // shelters stand on the back pavement
    private const float DryPadWidth = 5.6f;

    [MenuItem("Tools/XMUM UI/6d. Polish Level 2 Shelters And Background", priority = 19)]
    public static void PolishLevel2()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before polishing Level 2.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Sprite shelter = SaveLevelSprite("Rain Shelter", DrawRainShelter(84, 49));
        Sprite pad = SaveLevelSprite("Dry Pad", DrawDryPad(67, 19));

        var scene = EditorSceneManager.OpenScene(Level2Scene, OpenSceneMode.Single);
        Transform[] all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform decor = all.First(t => t.name == "Campus Life");

        void MoveTransform(Transform t, float x, float y, float scale)
        {
            if (t is RectTransform rect)
                rect.anchoredPosition = t.parent == null           // labels only save their anchored position
                    ? new Vector2(x, y)
                    : (Vector2)t.parent.InverseTransformPoint(new Vector3(x, y, t.position.z));
            else
                t.position = new Vector3(x, y, t.position.z);
            if (scale > 0f)
                t.localScale = new Vector3(scale, scale, 1f);
            EditorUtility.SetDirty(t);
        }

        void Place(string name, float x, float y, float scale = 0f)
        {
            Transform t = all.FirstOrDefault(o => o.name == name);
            if (t == null)
                Debug.LogWarning("Level 2 polish: could not find " + name);
            else
                MoveTransform(t, x, y, scale);
        }

        void Shelter(string picture, string zoneName, float x)
        {
            Transform t = all.First(o => o.name == picture);
            var renderer = t.GetComponent<SpriteRenderer>();
            renderer.enabled = true;
            renderer.sprite = shelter;
            renderer.color = Color.white;
            MoveTransform(t, x, ShelterBase, 1f);
            t.localScale = Vector3.one;
            SetUpZone(all.First(o => o.name == zoneName), 6.8f, 4.35f, x);
        }

        // The rain stops at the roof, and the marked part of the road is exactly where the student recovers.
        void SetUpZone(Transform zone, float roofWidth, float roofY, float x)
        {
            var box = zone.GetComponent<BoxCollider2D>();
            box.size = new Vector2(DryPadWidth, 1.6f);
            box.offset = new Vector2(0f, -0.5f - zone.position.y);
            var fields = new SerializedObject(zone.GetComponent<RetroShelterZone>());
            fields.FindProperty("roofWidth").floatValue = roofWidth;
            fields.FindProperty("roofEaveOffsetY").floatValue = roofY - zone.position.y;
            fields.FindProperty("dryFloorBottomOffsetY").floatValue = 0.2f - zone.position.y;       // rain is hidden down to y = -1.3
            fields.FindProperty("shelteredPopupText").stringValue = "DRY!";
            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(box);

            string padName = "Dry Pad " + x;
            Transform padObject = all.FirstOrDefault(o => o.name == padName);
            if (padObject == null)
                Prop(decor, padName, pad, x, -1.32f, -23);
            else
                MoveTransform(padObject, x, -1.32f, 0f);
        }

        // Half-size copies of the B1 building were standing in for the shelters.
        foreach (SpriteRenderer copy in all.Where(t => t.name == "XMUM_B1_CoveredWalkway" && t.localScale.x < 0.9f)
                     .Select(t => t.GetComponent<SpriteRenderer>()))
        {
            copy.enabled = false;
            EditorUtility.SetDirty(copy);
        }

        Shelter("West Rain Shelter", "West Rain Shelter Recovery Zone", 50f);
        Shelter("East Rain Shelter", "East Rain Shelter Recovery Zone", 128f);
        foreach (Transform sign in all.Where(t => t.name == "SHELTER"))
            MoveTransform(sign, sign.position.x < 100f ? 50f : 128f, 4.55f, 0f);
        foreach (Transform sign in all.Where(t => t.name == "SHELTER Lettering"))
            MoveTransform(sign, sign.position.x < 100f ? 50f : 128f, 5.23f, 0f);

        // B1 is a covered walkway itself: it keeps its dry spot, without a second shelter in front of its signs.
        Transform b1 = all.First(t => t.name == "B1_Clinic_Walkway_Shelter");
        foreach (Renderer extra in b1.GetComponentsInChildren<Renderer>(true))
            extra.enabled = false;
        foreach (RetroWorldSignboard sign in b1.GetComponentsInChildren<RetroWorldSignboard>(true))
            sign.gameObject.SetActive(false);
        SetUpZone(b1, 11.4f, 4.6f, 90f);

        // The cat and the monkey sit on the benches.
        Place("Sleeping Cat", 48.6f, ShelterBase + 0.92f);
        Place("Shelter Monkey Sitting", 126.8f, ShelterBase + 0.92f);

        // Things that covered a building, a sign or each other.
        Place("Tree 8.8", 2.6f, 0.89f);
        Place("Tree 181.0", 209f, 0.89f);
        Place("Notice Board", 81.4f, ShelterBase);
        Place("Notice", 81.1f, 2.7f, 0.74f);
        foreach (Transform tree in all.Where(t => t.name.StartsWith("Tree ")))
            if (tree.TryGetComponent(out SpriteRenderer leaves))
                leaves.color = RetroPalette.Hex(0xC4D2EA);                               // duller in the storm
        Transform warning = all.First(t => t.name == "Monkey Warning Sign");
        warning.GetComponent<SpriteRenderer>().sortingOrder = -12;
        foreach (Transform puddle in decor.Cast<Transform>().Where(t => t.name == "Puddle" && Mathf.Abs(t.position.x - 173f) < 0.1f))
            MoveTransform(puddle, 170.5f, puddle.position.y, 0f);
        var banner = all.First(t => t.name == "Banner Text").GetComponent<TextMeshPro>();
        banner.lineSpacing = 22f;
        banner.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
        EditorUtility.SetDirty(banner);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Level 2 shelters and background polished.");
    }

    // Covered bus shelter: red tiled roof on white columns, bench, route map, drinks machine and a bin.
    private static Color[,] DrawRainShelter(int w, int h)
    {
        var p = new Color[w, h];
        Color shade = RetroPalette.Hex(0x35507A, 0.5f), glass = RetroPalette.Hex(0x9CCFEA, 0.3f);
        Box(p, 2, 0, w - 3, 3, Stone);
        Box(p, 2, 3, w - 3, 3, RetroPalette.Hex(0xB4B4C6));
        Box(p, 6, 4, w - 7, 31, shade);                                             // dark inside, so it reads as cover
        Box(p, 8, 13, w - 9, 28, glass);
        for (int x = 12; x < w - 12; x += 17)                                       // glass shine
            for (int i = 0; i < 9; i++)
                Dot(p, x + i / 2, 16 + i, RetroPalette.Hex(0xDCEBF7, 0.5f));

        Box(p, 12, 9, 37, 11, Wood);                                                // bench
        Box(p, 12, 11, 37, 11, RetroPalette.Hex(0xC98A4B));
        foreach (int x in new[] { 14, 34 })
            Box(p, x, 4, x + 1, 8, Ink);

        Box(p, 46, 13, 56, 26, Ink);                                                // route map
        Box(p, 47, 14, 55, 25, RetroPalette.Cream);
        Box(p, 47, 23, 55, 25, RetroPalette.Hex(0x2F6BB0));
        for (int i = 0; i < 6; i++)
            Dot(p, 48 + i, 16 + (i / 2) * 2 % 5, RetroPalette.Red);
        Dot(p, 48, 16, Ink);
        Dot(p, 54, 21, Ink);

        Box(p, 60, 4, 71, 25, Ink);                                                 // drinks machine
        Box(p, 61, 5, 70, 24, RetroPalette.Red);
        Box(p, 62, 12, 67, 22, RetroPalette.Hex(0xDCEBF7));
        Color[] cans = { RetroPalette.Green, RetroPalette.Orange, RetroPalette.Hex(0x3FA7D6), RetroPalette.Yellow };
        for (int row = 0; row < 3; row++)
        for (int can = 0; can < 3; can++)
            Box(p, 62 + can * 2, 13 + row * 3, 62 + can * 2, 14 + row * 3, cans[(row + can) % 4]);
        Box(p, 62, 6, 68, 8, Ink);
        Dot(p, 69, 18, RetroPalette.Yellow);

        Box(p, 41, 4, 45, 10, Ink);                                                 // bin
        Box(p, 42, 5, 44, 9, RetroPalette.Hex(0x4A8F5F));

        foreach (int x in new[] { 5, w - 9 })                                       // columns
        {
            Box(p, x, 4, x + 3, 31, White);
            Box(p, x + 3, 4, x + 3, 31, WhiteShade);
        }

        Box(p, 3, 32, w - 4, 34, White);                                            // beam and lamp strip
        Box(p, 3, 32, w - 4, 32, WhiteShade);
        Box(p, 18, 31, w - 19, 31, RetroPalette.Yellow);
        RoofRows(p, 35, 12, i => 1 + i, i => w - 2 - i);
        Box(p, 14, 47, w - 15, 47, RoofDark);
        Outline(p);
        return p;
    }

    // Dry asphalt under the roof, with painted corner marks.
    private static Color[,] DrawDryPad(int w, int h)
    {
        var p = new Color[w, h];
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            bool corner = (x < 9 || x >= w - 9) && (y < 1 || y >= h - 1) || (x < 1 || x >= w - 1) && (y < 5 || y >= h - 5);
            p[x, y] = corner ? RetroPalette.Yellow
                : RetroPalette.Hex(Noise(x / 2, y / 2) % 9 == 0 ? 0x74748C : 0x6A6A82, 0.75f);
        }

        return p;
    }
}
