using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Builds retro panels, texts and buttons while the game runs. It borrows the box sprite and the pixel
// fonts from a UI that is already there, so new screens match the old ones and no scene or prefab
// has to be rebuilt to get them. (RetroUIKit is the editor version, used to build the prefabs.)
public sealed class RetroRuntimeKit
{
    private const float PixelScale = 0.25f;
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private readonly Sprite box;
    private readonly float boxScale;
    private readonly TMP_FontAsset titleFont, bodyFont;
    private readonly Material titleOutlined;

    public RetroRuntimeKit(Transform existingUi)
    {
        RetroButton sample = existingUi.GetComponentInChildren<RetroButton>(true);
        Image face = sample.transform.Find("Face").GetComponent<Image>();
        box = face.sprite;
        boxScale = face.pixelsPerUnitMultiplier;
        titleFont = bodyFont = face.transform.Find("Label").GetComponent<TMP_Text>().font;
        titleOutlined = titleFont.material;
        foreach (TMP_Text text in existingUi.GetComponentsInChildren<TMP_Text>(true))
            if (text.font != titleFont)
                bodyFont = text.font;
            else if (text.fontSharedMaterial != titleFont.material)
                titleOutlined = text.fontSharedMaterial;
    }

    public static RectTransform Node(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = 5 }.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Center;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static Image Picture(Transform parent, string name, Sprite sprite, Vector2 position, float pixelSize)
    {
        Image image = Node(parent, name, position, sprite.rect.size * pixelSize).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    public Image Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color, float shadow = 12f,
        float scale = 0f)
    {
        Image image = Node(parent, name, position, size).gameObject.AddComponent<Image>();
        image.sprite = box;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = scale > 0f ? scale : boxScale > 0f ? boxScale : PixelScale;
        image.color = color;
        image.raycastTarget = false;
        if (shadow > 0f)
            AddShadow(image.gameObject, shadow);
        return image;
    }

    /// <summary>A hidden pop-up with a coloured header, like the other menus.</summary>
    public Image Screen(Transform parent, string name, string heading, Color headerColor, Vector2 position, Vector2 size)
    {
        Image panel = Panel(parent, name, position, size, RetroPalette.Slate);
        panel.gameObject.SetActive(false);
        panel.raycastTarget = true;
        panel.gameObject.AddComponent<RetroPanelPop>();
        Image header = Panel(panel.transform, "Header", new Vector2(0f, size.y / 2f - 58f), new Vector2(size.x - 70f, 78f),
            headerColor, 6f);
        Title(header.transform, "Heading", heading, 34f, RetroPalette.Ink, new Vector2(0f, 2f), new Vector2(size.x - 100f, 78f));
        return panel;
    }

    public TMP_Text Title(Transform parent, string name, string text, float size, Color color, Vector2 position,
        Vector2 area, TextAlignmentOptions align = TextAlignmentOptions.Center, bool outlined = false)
    {
        TMP_Text label = Body(parent, name, text, size, color, position, area, align);
        label.font = titleFont;
        label.lineSpacing = 45f;   // this font has no space of its own between lines
        if (outlined)
            label.fontSharedMaterial = titleOutlined;
        return label;
    }

    public TMP_Text Body(Transform parent, string name, string text, float size, Color color, Vector2 position,
        Vector2 area, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var label = Node(parent, name, position, area).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = bodyFont;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
    }

    public RetroButton Button(Transform parent, string text, Vector2 position, Vector2 size, float fontSize,
        UnityAction onClick, Color? color = null)
    {
        RectTransform root = Node(parent, text + " Button", position, size);
        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;

        Image face = Panel(root, "Face", Vector2.zero, size, RetroPalette.Cream, 0f);
        Stretch(face.rectTransform);
        face.raycastTarget = true;
        button.targetGraphic = face;
        Shadow shadow = AddShadow(face.gameObject, 8f);

        TMP_Text label = Title(face.transform, "Label", text, fontSize, RetroPalette.Ink, new Vector2(0f, 2f),
            new Vector2(size.x - 40f, size.y));
        TMP_Text cursor = Title(face.transform, "Cursor", ">", fontSize, RetroPalette.Ink,
            new Vector2(38f - size.x / 2f, 2f), new Vector2(40f, size.y));

        var retro = root.gameObject.AddComponent<RetroButton>();
        retro.Configure(face.rectTransform, face, shadow, label, cursor, color ?? RetroPalette.Cream, RetroPalette.Yellow,
            RetroPalette.Orange, new Vector2(8f, -8f));
        cursor.gameObject.SetActive(false);
        button.onClick.AddListener(onClick);
        return retro;
    }

    /// <summary>A volume bar made of ten blocks, the same as on the main Settings screen.</summary>
    public RetroStepper Stepper(Transform parent, string label, float y)
    {
        Title(parent, label + " Label", label, 26f, RetroPalette.Cream, new Vector2(-330f, y), new Vector2(300f, 60f),
            TextAlignmentOptions.Left);
        Image frame = Panel(parent, label + " Volume", new Vector2(150f, y), new Vector2(640f, 64f), RetroPalette.Cream, 6f);
        frame.raycastTarget = true;
        var stepper = frame.gameObject.AddComponent<RetroStepper>();
        stepper.transition = Selectable.Transition.None;
        stepper.targetGraphic = frame;

        var cells = new Image[10];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = Panel(frame.transform, "Block " + (i + 1), new Vector2(-222f + i * 40f, 0f), new Vector2(34f, 40f),
                RetroPalette.Yellow, 0f, 0.5f);
            cells[i].raycastTarget = true;
            cells[i].gameObject.AddComponent<RetroStepperCell>().Configure(stepper, i);
        }

        Arrow(frame.transform, stepper, "<", -1, -284f);
        Arrow(frame.transform, stepper, ">", 1, 190f);
        TMP_Text percent = Title(frame.transform, "Percent", "80%", 20f, RetroPalette.Ink, new Vector2(262f, 0f),
            new Vector2(96f, 64f));
        stepper.Configure(frame, cells, percent, RetroPalette.Orange, RetroPalette.Hex(0x8A8AA8), RetroPalette.Cream,
            RetroPalette.Yellow);
        return stepper;
    }

    private void Arrow(Transform parent, RetroStepper stepper, string text, int step, float x)
    {
        TMP_Text glyph = Title(parent, step < 0 ? "Left Arrow" : "Right Arrow", text, 26f, RetroPalette.Ink,
            new Vector2(x, 2f), new Vector2(44f, 60f));
        glyph.raycastTarget = true;
        var button = glyph.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => stepper.Step(step));
    }

    private static Shadow AddShadow(GameObject target, float distance)
    {
        var shadow = target.AddComponent<Shadow>();
        shadow.effectColor = RetroPalette.Ink;
        shadow.effectDistance = new Vector2(distance, -distance);
        return shadow;
    }
}
