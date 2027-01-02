using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Shared building blocks for every retro UI screen: pixel fonts, the chunky box sprite,
// and helpers that create text, panels and buttons in one line.
public sealed class RetroUIKit
{
    public const string UiRoot = "Assets/UI/";
    public const string FontsFolder = UiRoot + "Fonts/";
    public const string SpritesFolder = UiRoot + "Sprites/";
    public const string PrefabsFolder = UiRoot + "Prefabs/";
    private const string BoxSpritePath = SpritesFolder + "Retro Box.png";

    // Each texel of the box sprite becomes 4x4 canvas units: big chunky pixels.
    public const float PixelScale = 0.25f;

    public TMP_FontAsset TitleFont;     // Press Start 2P: titles and buttons
    public TMP_FontAsset BodyFont;      // VT323: readable body text
    public Material TitleOutlined;      // Press Start 2P with dark outline + drop shadow
    public Material BodyShadowed;       // VT323 with drop shadow
    public Sprite Box;

    public static RetroUIKit Load(bool rebuild = false)
    {
        EnsureFolder(SpritesFolder);
        EnsureFolder(PrefabsFolder);

        var kit = new RetroUIKit
        {
            TitleFont = EnsureFont("PressStart2P-Regular.ttf", "PressStart2P SDF", rebuild),
            BodyFont = EnsureFont("VT323-Regular.ttf", "VT323 SDF", rebuild),
            Box = EnsureBoxSprite(rebuild)
        };
        kit.TitleOutlined = EnsureStyledMaterial(kit.TitleFont, "PressStart2P SDF - Retro Outline", 0.18f, 0.7f, rebuild);
        kit.BodyShadowed = EnsureStyledMaterial(kit.BodyFont, "VT323 SDF - Retro Shadow", 0f, 0.6f, rebuild);
        return kit;
    }

    // ---------- Asset generation ----------

    private static TMP_FontAsset EnsureFont(string fileName, string assetName, bool rebuild)
    {
        string path = FontsFolder + assetName + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null && !rebuild)
            return existing;

        if (existing != null)
            AssetDatabase.DeleteAsset(path);

        var font = AssetDatabase.LoadAssetAtPath<Font>(FontsFolder + fileName);
        if (font == null)
            throw new FileNotFoundException("Missing font file " + FontsFolder + fileName);

        // Every printable ASCII character, baked once so the font never changes at runtime.
        var characters = new StringBuilder();
        for (char c = ' '; c <= '~'; c++)
            characters.Append(c);

        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        asset.name = assetName;
        if (!asset.TryAddCharacters(characters.ToString(), out string missing) && !string.IsNullOrEmpty(missing))
            Debug.LogWarning($"{assetName} has no glyphs for: {missing}");

        AssetDatabase.CreateAsset(asset, path);
        asset.atlasTexture.name = assetName + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        asset.material.name = assetName + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    }

    private static Material EnsureStyledMaterial(TMP_FontAsset font, string name, float outline, float shadow,
        bool rebuild)
    {
        string path = FontsFolder + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null && !rebuild)
            return existing;

        if (existing != null)
            AssetDatabase.DeleteAsset(path);

        var material = new Material(font.material) { name = name };
        material.SetColor("_OutlineColor", RetroPalette.Ink);
        material.SetFloat("_OutlineWidth", outline);
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", RetroPalette.Ink);
        material.SetFloat("_UnderlayOffsetX", shadow);
        material.SetFloat("_UnderlayOffsetY", -shadow);
        material.SetFloat("_UnderlayDilate", outline > 0f ? 0.3f : 0f);
        material.SetFloat("_UnderlaySoftness", 0f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // A 12x12 pixel box: dark outline, notched corners, white middle (tinted per use)
    // and a darker bevel along the bottom. Sliced, so it stretches to any size.
    private static Sprite EnsureBoxSprite(bool rebuild)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(BoxSpritePath);
        if (existing != null && !rebuild)
            return existing;

        const int size = 12;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var bevel = new Color(0.78f, 0.78f, 0.82f, 1f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool edgeX = x == 0 || x == size - 1;
            bool edgeY = y == 0 || y == size - 1;
            bool innerCorner = (x == 1 || x == size - 2) && (y == 1 || y == size - 2);
            Color color = edgeX && edgeY ? Color.clear
                : edgeX || edgeY || innerCorner ? RetroPalette.Ink
                : y <= 2 ? bevel
                : Color.white;
            texture.SetPixel(x, y, color);
        }

        File.WriteAllBytes(BoxSpritePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(BoxSpritePath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(BoxSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.spriteBorder = new Vector4(3, 3, 3, 3);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(BoxSpritePath);
    }

    private static void EnsureFolder(string folder)
    {
        string trimmed = folder.TrimEnd('/');
        if (AssetDatabase.IsValidFolder(trimmed))
            return;

        string parent = Path.GetDirectoryName(trimmed)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent))
            EnsureFolder(parent + "/");
        AssetDatabase.CreateFolder(parent, Path.GetFileName(trimmed));
    }

    // ---------- Object helpers ----------

    public static T Get<T>(GameObject target) where T : Component =>
        target.TryGetComponent(out T found) ? found : target.AddComponent<T>();

    // Empties a prefab before it is rebuilt; the root and its components stay, so links to them keep working.
    public static void Clear(GameObject root)
    {
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
    }

    public static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public Image Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color,
        float shadow = 12f, float pixelScale = PixelScale)
    {
        RectTransform rect = Place(Node(name, parent), new Vector2(0.5f, 0.5f), position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Box;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = pixelScale;
        image.color = color;
        image.raycastTarget = false;
        if (shadow > 0f)
            AddShadow(image.gameObject, shadow);
        return image;
    }

    public static Shadow AddShadow(GameObject target, float distance)
    {
        Shadow shadow = target.AddComponent<Shadow>();
        shadow.effectColor = RetroPalette.Ink;
        shadow.effectDistance = new Vector2(distance, -distance);
        return shadow;
    }

    public TextMeshProUGUI Title(Transform parent, string name, string text, float size, Color color,
        Vector2 position, Vector2 box, bool outlined = false,
        TextAlignmentOptions align = TextAlignmentOptions.Center) =>
        MakeText(parent, name, text, TitleFont, outlined ? TitleOutlined : null, size, color, position, box, align);

    public TextMeshProUGUI Body(Transform parent, string name, string text, float size, Color color,
        Vector2 position, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center,
        bool shadowed = false) =>
        MakeText(parent, name, text, BodyFont, shadowed ? BodyShadowed : null, size, color, position, box, align);

    private static TextMeshProUGUI MakeText(Transform parent, string name, string text, TMP_FontAsset font,
        Material material, float size, Color color, Vector2 position, Vector2 box, TextAlignmentOptions align)
    {
        RectTransform rect = Place(Node(name, parent), new Vector2(0.5f, 0.5f), position, box);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        if (material != null)
            label.fontSharedMaterial = material;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    public RetroButton MakeButton(Transform parent, string name, string text, Vector2 position, Vector2 size,
        float fontSize = 28f)
    {
        RectTransform root = Place(Node(name, parent), new Vector2(0.5f, 0.5f), position, size);
        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        RectTransform face = Stretch(Node("Face", root));
        Image background = face.gameObject.AddComponent<Image>();
        background.sprite = Box;
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = PixelScale;
        background.color = RetroPalette.Cream;
        button.targetGraphic = background;
        Shadow shadow = AddShadow(face.gameObject, 8f);

        TextMeshProUGUI label = Title(face, "Label", text, fontSize, RetroPalette.Ink, new Vector2(0f, 2f),
            new Vector2(size.x - 40f, size.y));
        TextMeshProUGUI cursor = Title(face, "Cursor", ">", fontSize, RetroPalette.Ink, Vector2.zero,
            new Vector2(40f, size.y), false, TextAlignmentOptions.Center);
        Place(cursor.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(40f, size.y));

        RetroButton retro = root.gameObject.AddComponent<RetroButton>();
        retro.Configure(face, background, shadow, label, cursor, RetroPalette.Cream, RetroPalette.Yellow,
            RetroPalette.Orange, new Vector2(8f, -8f));
        cursor.gameObject.SetActive(false);
        return retro;
    }
}
