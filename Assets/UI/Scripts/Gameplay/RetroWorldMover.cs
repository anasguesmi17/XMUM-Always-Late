using UnityEngine;

// Background life: flips through frames and (optionally) walks back and forth between two points,
// turning round at each end. Used for students on the footpath, ducks, birds, flags, steam...
[RequireComponent(typeof(SpriteRenderer))]
public sealed class RetroWorldMover : MonoBehaviour
{
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(0.02f)] private float frameSeconds = 0.2f;
    [SerializeField] private float speed;
    [SerializeField] private Vector2 range;            // world x limits; equal values = stay put
    [SerializeField] private bool wrap;                // true: jump back to the start instead of turning
    [SerializeField] private float bob;                // small up-and-down in world units
    [SerializeField] private bool facesLeft;           // art drawn facing left

    private SpriteRenderer sprite;
    private float clock, baseY;
    private int direction = 1;

    public void Configure(Sprite[] animation, float frameTime, float unitsPerSecond, Vector2 xRange, bool loop,
        float bobHeight, bool artFacesLeft)
    {
        frames = animation;
        frameSeconds = frameTime;
        speed = unitsPerSecond;
        range = xRange;
        wrap = loop;
        bob = bobHeight;
        facesLeft = artFacesLeft;
    }

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseY = transform.position.y;
        clock = Random.Range(0f, 5f);
        if (speed < 0f)
        {
            direction = -1;
            speed = -speed;
        }
    }

    private void Update()
    {
        clock += Time.deltaTime;
        if (frames.Length > 0)
            sprite.sprite = frames[Mathf.FloorToInt(clock / frameSeconds) % frames.Length];

        Vector3 p = transform.position;
        if (speed > 0f && range.y > range.x)
        {
            p.x += direction * speed * Time.deltaTime;
            if (wrap)
            {
                if (direction > 0 && p.x > range.y) p.x = range.x;
                if (direction < 0 && p.x < range.x) p.x = range.y;
            }
            else if (p.x > range.y || p.x < range.x)
            {
                p.x = Mathf.Clamp(p.x, range.x, range.y);
                direction = -direction;
            }

            sprite.flipX = facesLeft ? direction > 0 : direction < 0;
        }

        p.y = baseY + (bob != 0f ? Mathf.Abs(Mathf.Sin(clock * 6f)) * bob : 0f);
        transform.position = p;
    }
}
