using UnityEngine;

/// <summary>
/// The blinking red pixel ring that shows where a smart attack is going to land.
/// </summary>
public static class HazardWarningRing
{
    private const int Width = 22, Height = 9;
    private static Sprite ring;

    /// <summary>Shows the ring at a spot on the road, creating it the first time.</summary>
    public static void Show(ref SpriteRenderer marker, Transform parent, Vector2 spot)
    {
        if (marker == null)
        {
            marker = new GameObject("Landing Marker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(parent, false);
            marker.sprite = Ring();
            marker.sortingOrder = 12;
        }

        marker.transform.position = spot;
        marker.gameObject.SetActive(true);
        Blink(marker);
    }

    /// <summary>Call every frame: blinks while the attack is coming, then hides.</summary>
    public static void Refresh(SpriteRenderer marker, bool attackComing)
    {
        if (marker == null || !marker.gameObject.activeSelf)
            return;
        marker.gameObject.SetActive(attackComing);
        Blink(marker);
    }

    private static void Blink(SpriteRenderer marker) =>
        marker.color = new Color(1f, 0.2f, 0.2f, Mathf.FloorToInt(Time.time * 10f) % 2 == 0 ? 1f : 0.55f);

    // White, so it can be tinted. Drawn once and shared.
    private static Sprite Ring()
    {
        if (ring != null)
            return ring;

        var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int x = 0; x < Width; x++)
        for (int y = 0; y < Height; y++)
        {
            float dx = (x + 0.5f) / Width * 2f - 1f, dy = (y + 0.5f) / Height * 2f - 1f;
            float distance = dx * dx + dy * dy;
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, distance > 1f ? 0f : distance > 0.55f ? 1f : 0.35f));
        }

        texture.Apply();
        ring = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), 12f);
        return ring;
    }
}
