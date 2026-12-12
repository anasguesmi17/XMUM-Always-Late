using UnityEngine;
using UnityEngine.UI;

// Animates a pixel-art character: flips through its frames, and can either travel across the
// screen (wrapping round at the edges) or run on the spot while swaying back and forth.
[RequireComponent(typeof(Image))]
public sealed class RetroRunner : MonoBehaviour
{
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(0.02f)] private float frameSeconds = 0.12f;
    [SerializeField] private float speed;               // canvas units per second, negative = leftwards
    [SerializeField] private float margin = 200f;       // how far off-screen before wrapping round
    [SerializeField] private float swayDistance;        // running on the spot: drift back and forth
    [SerializeField, Min(0.1f)] private float swaySeconds = 3f;
    [SerializeField] private float snap = 5f;           // keep positions on the pixel grid

    private Image image;
    private RectTransform rect;
    private Vector2 start;
    private float clock;

    public void Configure(Sprite[] animationFrames, float frameTime, float unitsPerSecond, float wrapMargin,
        float sway, float swayTime, float pixelSnap)
    {
        frames = animationFrames;
        frameSeconds = frameTime;
        speed = unitsPerSecond;
        margin = wrapMargin;
        swayDistance = sway;
        swaySeconds = swayTime;
        snap = pixelSnap;
    }

    private void Awake()
    {
        image = GetComponent<Image>();
        rect = (RectTransform)transform;
        start = rect.anchoredPosition;
    }

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;
        clock += delta;

        if (frames.Length > 0)
            image.sprite = frames[Mathf.FloorToInt(clock / frameSeconds) % frames.Length];

        float x;
        if (Mathf.Approximately(speed, 0f))
        {
            x = start.x + Mathf.Sin(clock * Mathf.PI * 2f / swaySeconds) * swayDistance;
        }
        else
        {
            float halfWidth = ((RectTransform)rect.parent).rect.width / 2f + margin;
            x = Mathf.Repeat(start.x + speed * clock + halfWidth, halfWidth * 2f) - halfWidth;
        }

        if (snap > 0f)
            x = Mathf.Round(x / snap) * snap;
        rect.anchoredPosition = new Vector2(x, start.y);
    }
}
