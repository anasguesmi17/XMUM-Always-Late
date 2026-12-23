using UnityEngine;

// Flips a sprite through its frames and touches nothing else, so it can sit on an object that
// another script is moving (for example the patrolling animals in Level 2).
[RequireComponent(typeof(SpriteRenderer))]
public sealed class RetroFrames : MonoBehaviour
{
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(0.02f)] private float frameSeconds = 0.16f;

    private SpriteRenderer sprite;
    private float clock;

    public void Configure(Sprite[] animation, float frameTime)
    {
        frames = animation;
        frameSeconds = frameTime;
    }

    private void Awake() => sprite = GetComponent<SpriteRenderer>();

    private void Update()
    {
        clock += Time.deltaTime;
        if (frames.Length > 0)
            sprite.sprite = frames[Mathf.FloorToInt(clock / frameSeconds) % frames.Length];
    }
}
