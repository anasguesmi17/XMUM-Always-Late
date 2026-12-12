using UnityEngine;
using UnityEngine.UI;

// Scrolls a repeating pixel-art strip sideways forever. Several strips at different speeds
// give the classic parallax effect (far mountains slow, road fast).
[RequireComponent(typeof(RawImage))]
public sealed class RetroScroller : MonoBehaviour
{
    [SerializeField] private float pixelsPerSecond = 20f;
    [SerializeField] private float pixelScale = 5f;

    private RawImage image;
    private RectTransform rect;
    private float offset;

    public void Configure(float artPixelsPerSecond, float canvasUnitsPerPixel)
    {
        pixelsPerSecond = artPixelsPerSecond;
        pixelScale = canvasUnitsPerPixel;
    }

    private void Awake()
    {
        image = GetComponent<RawImage>();
        rect = (RectTransform)transform;
    }

    private void Update()
    {
        Texture texture = image.texture;
        if (texture == null)
            return;

        // Move in whole art pixels so the strip stays crisp.
        offset += pixelsPerSecond * Time.unscaledDeltaTime;
        float snapped = Mathf.Floor(offset);
        float repeats = rect.rect.width / (texture.width * pixelScale);
        image.uvRect = new Rect(snapped / texture.width % 1f, 0f, repeats, 1f);
    }
}
