using TMPro;
using UnityEngine;

/// <summary>
/// Lightweight world-space retro campus signboard caption (used on Bus-Stop Shelters & ObstacleTest stations).
/// Automatically adopts PressStart2P SDF when available via ObstacleDirector, with crisp #1B1B2F ink outline.
/// </summary>
[DisallowMultipleComponent]
public sealed class RetroWorldSignboard : MonoBehaviour
{
    [SerializeField] private string title = "STATION";
    [SerializeField] private string subtitle = "";
    [SerializeField] private Vector3 titleOffset = new Vector3(0f, 0.92f, 0f);
    [SerializeField] private Vector3 subtitleOffset = new Vector3(0f, 0.56f, 0f);
    [SerializeField] private float titleFontSize = 2.0f;
    [SerializeField] private float subtitleFontSize = 1.45f;
    [SerializeField] private Color titleColor = new Color(1f, 0.82f, 0.25f, 1f);
    [SerializeField] private Color subtitleColor = new Color(0.96f, 0.91f, 0.79f, 1f);
    [SerializeField] private int sortingOrder = -6;
    [SerializeField] private TMP_FontAsset optionalFont;

    public void Configure(string mainTitle, string subCaption, Vector3 mainOffset, float mainSize, int order)
    {
        title = mainTitle;
        subtitle = subCaption;
        titleOffset = mainOffset;
        titleFontSize = mainSize;
        sortingOrder = order;
    }

    private void Start()
    {
        TMP_FontAsset font = optionalFont;
        if (font == null)
            font = TMP_Settings.defaultFontAsset;

        if (!string.IsNullOrEmpty(title) && transform.Find("SignTitle") == null)
            CreateLabel("SignTitle", title, titleOffset, titleFontSize, titleColor, font);

        if (!string.IsNullOrEmpty(subtitle) && transform.Find("SignSubtitle") == null)
            CreateLabel("SignSubtitle", subtitle, subtitleOffset, subtitleFontSize, subtitleColor, font);
    }

    private void CreateLabel(string childName, string content, Vector3 offset, float size, Color color, TMP_FontAsset font)
    {
        var go = new GameObject(childName, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = offset;

        var tmp = go.AddComponent<TextMeshPro>();
        if (font != null)
            tmp.font = font;
        tmp.text = content;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = ObstaclePalette.Ink;
        tmp.rectTransform.sizeDelta = new Vector2(7.5f, 0.9f);

        MeshRenderer mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.sortingOrder = sortingOrder;
    }
}
