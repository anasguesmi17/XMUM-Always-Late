using UnityEngine;

// A student on a rental e-scooter racing the wrong way down the campus road.
public sealed class RetroRider : MonoBehaviour
{
    private RetroLevelDirector director;
    private Sprite[] frames;
    private SpriteRenderer sprite;
    private Rigidbody2D body;
    private float speed, cost, clock;
    private bool hit;

    public void Configure(RetroLevelDirector owner, Sprite[] animation, float unitsPerSecond, float energyCost)
    {
        director = owner;
        frames = animation;
        speed = unitsPerSecond;
        cost = energyCost;

        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = frames[0];
        body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var trigger = gameObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.6f, 0.45f);
        trigger.offset = new Vector2(0f, 0.2f);
    }

    private void FixedUpdate()
    {
        if (director == null || !director.Playing)
            return;
        body.MovePosition(body.position + Vector2.left * speed * Time.fixedDeltaTime);
    }

    private void Update()
    {
        if (director == null)
            return;
        clock += Time.deltaTime;
        sprite.sprite = frames[Mathf.FloorToInt(clock / 0.1f) % frames.Length];
        sprite.sortingOrder = 50 - Mathf.RoundToInt(transform.position.y * 10f);

        Camera view = Camera.main;
        if (view != null && transform.position.x < view.transform.position.x - view.orthographicSize * view.aspect - 3f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other)
    {
        if (hit || other.GetComponentInParent<TestPlayerMovement>() == null)
            return;
        if (director.Hit(cost, "WATCH OUT!", RetroPalette.Red))
            hit = true;
    }
}
