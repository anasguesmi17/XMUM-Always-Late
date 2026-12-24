using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Level 1 clean-up: the Furong bridge sits in a proper lake with its railing behind the lanes,
// and trees, signs and the statue no longer overlap or spill out of their frames. Safe to run again.
public sealed partial class RetroPixelArt
{
    private static readonly Color BridgeRed = RetroPalette.Hex(0xC82834), BridgeRedLight = RetroPalette.Hex(0xFF7A5A),
        BridgeRedDark = RetroPalette.Hex(0x8E1B28), Lake = RetroPalette.Hex(0x65784E), LakeDeep = RetroPalette.Hex(0x426255),
        LakeLight = RetroPalette.Hex(0xBFBF6E);

    [MenuItem("Tools/XMUM UI/6c. Polish Level 1 Bridge And Background", priority = 18)]
    public static void PolishLevel1()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play mode before polishing Level 1.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Sprite bridge = SaveLevelSprite("Furong Bridge", DrawFurongBridge(336, 108));
        Sprite lake = SaveLevelSprite("Furong Lake", DrawFurongLake(396, 102));
        SaveLevelSprite("Tree", DrawRainTree(36, 57));
        SaveLevelSprite("Founder Statue", DrawStatue());
        SaveLevelSprite("Sky", DrawLevelSky(432, 276));

        var scene = EditorSceneManager.OpenScene(Level1Scene, OpenSceneMode.Single);
        Transform[] all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform Find(string name) => all.FirstOrDefault(t => t.name == name);

        void Place(string name, float x, float y, float scale = 0f)
        {
            Transform t = Find(name);
            if (t == null)
            {
                Debug.LogWarning("Level 1 polish: could not find " + name);
                return;
            }

            if (t is RectTransform rect)
                rect.anchoredPosition = new Vector2(x, y);        // labels only save their anchored position
            else
                t.position = new Vector3(x, y, t.position.z);
            if (scale > 0f)
                t.localScale = new Vector3(scale, scale, 1f);
            EditorUtility.SetDirty(t);
        }

        // Bridge: same red arch design, with the deck covering all three lanes.
        var bridgeRenderer = Find("XMUM_FurongBridge").GetComponent<SpriteRenderer>();
        bridgeRenderer.sprite = bridge;
        bridgeRenderer.sortingOrder = -38;
        bridgeRenderer.transform.position = new Vector3(50f, -6f, 0f);
        Transform lakeObject = Find("Furong Lake");
        SpriteRenderer lakeRenderer = lakeObject != null
            ? lakeObject.GetComponent<SpriteRenderer>()
            : Prop(bridgeRenderer.transform.parent, "Furong Lake", lake, 50f, -6.5f, -39);
        lakeRenderer.sprite = lake;
        lakeRenderer.transform.position = new Vector3(50f, -6.5f, 0f);

        Find("Exam Banner").GetComponent<SpriteRenderer>().sortingOrder = -36;
        Place("Exam Banner", 56.2f, 0.52f);
        Find("Exam Banner Text").GetComponent<TextMeshPro>().sortingOrder = -35;
        Place("Exam Banner Text", 56.2f, 1.1f);
        Find("Duck 1").GetComponent<SpriteRenderer>().sortingOrder = -37;
        Find("Duck 2").GetComponent<SpriteRenderer>().sortingOrder = -37;

        // Trees that covered signs and doors, or grew out of the lake.
        Place("Tree 8.8", 2.6f, 0.89f);
        Place("Tree 43.2", 138.6f, 0.89f);
        Place("Tree 77.6", 77f, 0.89f);
        Place("Tree 169.5", 175.4f, 0.89f);

        // Text that spilled over its sign.
        Place("Notice", 94.96f, 2.7f, 0.74f);
        Place("Motto", 153f, 2.73f, 0.84f);
        Place("Statue Plaque", 142.5f, 1.63f, 0.8f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Level 1 bridge and background polished.");
    }

    // Rows are 1/12 unit; row 0 sits at y = -6. The lanes (y -2.85 to 0.25) are rows 38 to 75.
    private static Color[,] DrawFurongBridge(int w, int h)
    {
        var p = new Color[w, h];
        Color plank = RetroPalette.Hex(0x484D57), plankLight = RetroPalette.Hex(0x6B6470), plankDark = RetroPalette.Hex(0x39394A);
        Color pier = RetroPalette.Hex(0x857A7D);
        int middle = w / 2;

        for (int px = 24; px < w - 20; px += 56)                                   // piers in the water
        {
            Box(p, px, 0, px + 12, 28, Ink);
            Box(p, px + 1, 0, px + 7, 28, pier);
            Box(p, px - 3, 5, px + 15, 5, LakeLight);
        }

        for (int x = 0; x < w; x++)
        {
            for (int y = 36; y <= 76; y++)                                         // deck
                p[x, y] = x % 8 == 7 ? Ink : x % 8 == 0 ? plankLight : plank;
            if (x % 8 == 4)
                for (int y = 0; y < 9; y++)
                    p[x, 40 + (Noise(x, 3) % 26) + y] = plankDark;

            for (int y = 28; y <= 35; y++)                                         // front girder
                p[x, y] = y == 28 ? Ink : y == 35 ? BridgeRedLight : y > 31 || x % 12 < 3 ? BridgeRed : Ink;

            // Back railing: a gentle arch, highest in the middle.
            float u = (x - middle) / (float)middle;
            int top = 83 + Mathf.RoundToInt(21f * (1f - u * u));
            p[x, 77] = Ink;
            p[x, 78] = p[x, 79] = BridgeRed;
            p[x, 80] = Ink;
            if (x % 12 < 3)
                for (int y = 78; y < top; y++)
                    p[x, y] = x % 12 == 2 ? BridgeRedDark : BridgeRed;
            for (int y = 0; y < 4; y++)
                p[x, top - 1 + y] = y == 0 || y == 3 ? Ink : y == 2 ? BridgeRedLight : BridgeRed;
        }

        foreach (int x0 in new[] { 0, w - 8 })                                     // stone joints and end posts
        {
            Box(p, x0, 36, x0 + 7, 76, Stone);
            Box(p, x0, 36, x0, 76, Ink);
            Box(p, x0 + 7, 36, x0 + 7, 76, Ink);
            for (int y = 44; y < 76; y += 10)
                Box(p, x0 + 1, y, x0 + 6, y, StoneDark);
            foreach ((int from, int to) in new[] { (26, 41), (75, 91) })
            {
                Box(p, x0, from, x0 + 7, to, Ink);
                Box(p, x0 + 1, from + 1, x0 + 6, to - 1, BridgeRed);
                Box(p, x0 + 5, from + 1, x0 + 6, to - 1, BridgeRedDark);
                Box(p, x0 + 1, to - 3, x0 + 6, to - 1, RetroPalette.Cream);
            }
        }

        return p;
    }

    // Row 0 sits at y = -6.5. Furong means lotus, so the lake has lotus pads and flowers.
    private static Color[,] DrawFurongLake(int w, int h)
    {
        var p = new Color[w, h];
        Color mud = RetroPalette.Hex(0x6E5434);
        int middle = w / 2;
        for (int y = 0; y < h; y++)
        {
            float half;
            if (y >= 84) half = 166f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 84) / 22f, 2f)));   // far shore
            else if (y > 34) half = 160f;                                                              // hidden by the deck
            else half = 172f + 14f * (34 - y) / 34f;                                                   // near shore
            int reach = Mathf.RoundToInt(half + (y >= 84 || y <= 34 ? Noise(y / 3, 5) % 3 : 0));
            for (int x = middle - reach; x < middle + reach; x++)
            {
                if (x < 0 || x >= w)
                    continue;
                int edge = Mathf.Min(x - (middle - reach), middle + reach - 1 - x);
                bool shore = y > 34 && y < 84 ? false : edge < 5;
                p[x, y] = shore ? edge < 2 ? GrassDeep : edge < 4 ? mud : LakeLight
                    : y % 4 == 1 && Noise(x / 9, y) % 5 == 0 ? LakeLight
                    : y % 4 == 3 && Noise(x / 11, y) % 4 == 0 ? LakeDeep : Lake;
            }
        }

        for (int x = 0; x < w; x++)                                                 // far bank under the hills
            for (int y = h - 1; y > 84; y--)
                if (p[x, y].a > 0f)
                {
                    p[x, y] = GrassDeep;
                    if (p[x, y - 1].a > 0f) p[x, y - 1] = mud;
                    break;
                }

        foreach ((int x, int y, bool flower) in new[]
                 {
                     (44, 20, true), (62, 14, false), (112, 22, false), (128, 15, true), (182, 21, true), (232, 15, false),
                     (248, 22, true), (300, 20, false), (318, 14, true), (356, 21, false),
                     (90, 92, false), (150, 95, true), (262, 93, false), (290, 91, true),
                 })
        {
            Box(p, x - 4, y, x + 4, y + 1, GrassDeep);
            Box(p, x - 3, y + 1, x + 3, y + 2, GrassLight);
            Dot(p, x + 1, y + 2, Lake);
            if (!flower)
                continue;
            Box(p, x - 2, y + 3, x + 1, y + 4, RetroPalette.Hex(0xF48FB1));
            Dot(p, x - 3, y + 4, RetroPalette.Hex(0xF48FB1));
            Dot(p, x + 2, y + 4, RetroPalette.Hex(0xF48FB1));
            Box(p, x - 1, y + 4, x, y + 5, RetroPalette.Hex(0xFFD6E4));
        }

        return p;
    }
}
