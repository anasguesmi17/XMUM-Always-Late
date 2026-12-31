using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Member 2 - night darkness for Level 4 (The 11:59 Deadline).
///
/// Covers the camera with a low-resolution midnight-blue overlay (12 pixels per unit, like the rest of
/// the game) and leaves soft, dithered circles of light around the student and around every active
/// object whose name starts with "Night Lamp".
///
/// The overlay uses sortingOrder 260, so these still shine above the darkness: the security buggy's
/// headlights (265), "!" warnings (290-300) and pop-ups (310). The HUD is a screen-space canvas,
/// so it always stays bright.
///
/// PlayerRuntimeInstaller adds it when a scene called "Level4" loads - no scene edit needed.
/// In PlayerTest press N to preview it.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)] // after the camera follow and shake have moved the camera this frame
public sealed class NightVision : MonoBehaviour
{
    public const int OverlaySortingOrder = 260;
    public const string LampPrefix = "Night Lamp";
    private const int PixelsPerUnit = 12;

    [Header("Light")]
    [SerializeField, Min(0.5f)] private float playerLightRadius = 3.6f;
    [SerializeField, Min(0.5f)] private float lampLightRadius = 4.4f;
    [Tooltip("Part of each circle that is fully clear before the light starts to fade.")]
    [SerializeField, Range(0f, 0.95f)] private float clearCore = 0.6f;
    [Tooltip("Number of brightness steps in the soft edge.")]
    [SerializeField, Range(1, 8)] private int edgeSteps = 4;

    [Header("Darkness")]
    [SerializeField] private Color nightColor = new Color32(0x0B, 0x10, 0x2E, 0xFF);
    [SerializeField, Range(0f, 1f)] private float darkness = 0.88f;

    [Header("Positions")]
    [Tooltip("Centre of the student's light, above the feet.")]
    [SerializeField] private Vector2 playerLightOffset = new Vector2(0f, 0.95f);
    [Tooltip("Centre of a lamp's pool of light, from the bottom of the lamp. Negative = down onto the road.")]
    [SerializeField] private float lampPoolHeight = -1f;
    [Tooltip("Small extra light around the bulb at the top of the lamp.")]
    [SerializeField, Min(0f)] private float bulbLightRadius = 1.6f;
    [SerializeField, Min(0.1f)] private float lampRefreshSeconds = 1f;

    // 4x4 ordered dithering: gives the light a pixel-art edge instead of a smooth blur.
    private static readonly float[] Bayer =
    {
        0f / 16f, 8f / 16f, 2f / 16f, 10f / 16f,
        12f / 16f, 4f / 16f, 14f / 16f, 6f / 16f,
        3f / 16f, 11f / 16f, 1f / 16f, 9f / 16f,
        15f / 16f, 7f / 16f, 13f / 16f, 5f / 16f
    };

    private readonly List<Transform> lamps = new List<Transform>();
    private Transform player;
    private Camera view;
    private SpriteRenderer overlay;
    private Texture2D texture;
    private Sprite sprite;
    private Color32[] pixels;
    private float nextLampRefresh;

    public int LampCount => lamps.Count;

    /// <summary>Adds the darkness to the player's scene. Safe to call twice.</summary>
    public static NightVision Install(GameObject player)
    {
        if (!player.TryGetComponent(out NightVision night))
            night = player.AddComponent<NightVision>();
        night.enabled = true;
        return night;
    }

    private void Awake() => player = transform;

    private void OnEnable()
    {
        nextLampRefresh = 0f;
        if (overlay != null) overlay.enabled = true;
    }

    private void OnDisable()
    {
        if (overlay != null) overlay.enabled = false;
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
    }

    private void LateUpdate()
    {
        if (view == null) view = Camera.main;
        if (view == null || !view.orthographic) return;

        if (Time.unscaledTime >= nextLampRefresh)
        {
            nextLampRefresh = Time.unscaledTime + lampRefreshSeconds;
            FindLamps();
        }

        EnsureOverlay();
        Paint();
    }

    private void FindLamps()
    {
        lamps.Clear();
        foreach (Transform candidate in FindObjectsOfType<Transform>())
        {
            // Skip parts inside a lamp ("Night Lamp Glow"), so each lamp gives one light.
            if (candidate.name.StartsWith(LampPrefix) &&
                (candidate.parent == null || !candidate.parent.name.StartsWith(LampPrefix)))
                lamps.Add(candidate);
        }
    }

    private void EnsureOverlay()
    {
        // One extra unit on every side covers the camera shake.
        int width = Even((view.orthographicSize * view.aspect + 1f) * 2f * PixelsPerUnit);
        int height = Even((view.orthographicSize + 1f) * 2f * PixelsPerUnit);
        if (texture != null && texture.width == width && texture.height == height) return;

        if (sprite != null) Destroy(sprite);
        if (texture != null) Destroy(texture);
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Night Overlay",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        pixels = new Color32[width * height];
        sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), PixelsPerUnit,
            0, SpriteMeshType.FullRect);

        if (overlay == null)
        {
            overlay = new GameObject("Night Vision Overlay").AddComponent<SpriteRenderer>();
            overlay.sortingOrder = OverlaySortingOrder;
        }

        overlay.sprite = sprite;
    }

    private static int Even(float value) => Mathf.CeilToInt(value * 0.5f) * 2;

    private void Paint()
    {
        // Snap to the pixel grid, so the dithering stays still while the camera scrolls.
        Vector3 camera = view.transform.position;
        int centreX = Mathf.RoundToInt(camera.x * PixelsPerUnit);
        int centreY = Mathf.RoundToInt(camera.y * PixelsPerUnit);
        overlay.transform.position = new Vector3(centreX / (float)PixelsPerUnit, centreY / (float)PixelsPerUnit, 0f);
        int left = centreX - texture.width / 2;
        int bottom = centreY - texture.height / 2;

        Color32 dark = nightColor;
        dark.a = (byte)Mathf.RoundToInt(darkness * 255f);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = dark;

        Punch((Vector2)player.position + playerLightOffset, playerLightRadius, left, bottom, dark.a);
        foreach (Transform lamp in lamps)
        {
            if (lamp != null && lamp.gameObject.activeInHierarchy)
                LightLamp(lamp, left, bottom, dark.a);
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    private void LightLamp(Transform lamp, int left, int bottom, byte fullAlpha)
    {
        // Lamps are tall and stand beside the road: light the road at their foot, wherever the
        // sprite's pivot is, plus the bulb itself.
        Vector2 foot = lamp.position;
        if (lamp.TryGetComponent(out SpriteRenderer renderer) && renderer.sprite != null)
        {
            Bounds bounds = renderer.bounds;
            foot = new Vector2(bounds.center.x, bounds.min.y);
            Punch(new Vector2(bounds.center.x, bounds.max.y - 0.4f), bulbLightRadius, left, bottom, fullAlpha);
        }

        Punch(foot + Vector2.up * lampPoolHeight, lampLightRadius, left, bottom, fullAlpha);
    }

    /// <summary>Lowers the darkness inside one circle. Overlapping lights keep the brighter value.</summary>
    private void Punch(Vector2 centre, float radius, int left, int bottom, byte fullAlpha)
    {
        float cx = centre.x * PixelsPerUnit - left;
        float cy = centre.y * PixelsPerUnit - bottom;
        float r = radius * PixelsPerUnit;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), x1 = Mathf.Min(texture.width - 1, Mathf.CeilToInt(cx + r));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r)), y1 = Mathf.Min(texture.height - 1, Mathf.CeilToInt(cy + r));

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float distance = Mathf.Sqrt(dx * dx + dy * dy) / r;
                if (distance >= 1f) continue;

                float fade = Mathf.Clamp01((distance - clearCore) / (1f - clearCore)) * edgeSteps;
                float threshold = Bayer[((y + bottom) & 3) * 4 + ((x + left) & 3)];
                float step = Mathf.Min(edgeSteps, Mathf.Floor(fade + threshold)) / edgeSteps;
                byte alpha = (byte)(fullAlpha * step);
                int index = y * texture.width + x;
                if (alpha < pixels[index].a) pixels[index].a = alpha;
            }
        }
    }
}
