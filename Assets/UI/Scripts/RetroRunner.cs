using UnityEngine;
using UnityEngine.UI;

// Moves a sprite across the screen and wraps around, flipping between animation frames.
// Used on the main menu for the late student running with a monkey chasing him.
[RequireComponent(typeof(Image))]
public sealed class RetroRunner : MonoBehaviour
{
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(0.02f)] private float frameSeconds = 0.14f;
    [SerializeField] private float speed = 300f;
    [SerializeField] private float margin = 200f;
    [SerializeField] private float hopHeight;

    private Image image;
    private RectTransform rect;
    private float baseY;
    private float clock;

    public void Configure(Sprite[] animationFrames, float frameTime, float unitsPerSecond, float hop)
    {
        frames = animationFrames;
        frameSeconds = frameTime;
        speed = unitsPerSecond;
        hopHeight = hop;
    }

    private void Awake()
    {
        image = GetComponent<Image>();
        rect = (RectTransform)transform;
        baseY = rect.anchoredPosition.y;
    }

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;
        clock += delta;
        int frame = Mathf.FloorToInt(clock / frameSeconds);

        if (frames.Length > 0)
            image.sprite = frames[frame % frames.Length];

        float halfWidth = ((RectTransform)rect.parent).rect.width / 2f + margin;
        float x = rect.anchoredPosition.x + speed * delta;
        if (x > halfWidth)
            x -= halfWidth * 2f;

        float y = baseY + (hopHeight > 0f && frame % 2 == 0 ? hopHeight : 0f);
        rect.anchoredPosition = new Vector2(x, y);
    }
}
