using UnityEngine;

public sealed class PrototypeOncomingScooter : MonoBehaviour
{
    private PrototypeRoad road;
    private PrototypeRoad.Segment segment;
    private Rigidbody2D body;
    private TestPlayerMovement player;
    private float lane;
    private float direction;
    private float speed;
    private float collisionCost;
    private float remainingLife = 6f;
    private bool hitPlayer;

    public void Initialize(PrototypeRoad route, PrototypeRoad.Segment path, float laneOffset, float heading,
        PrototypeTrafficSettings settings, Sprite rider, TestPlayerMovement target)
    {
        road = route;
        segment = path;
        player = target;
        lane = laneOffset;
        direction = heading;
        speed = settings.scooterSpeed;
        collisionCost = settings.scooterCollisionCost;
        body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var collider = gameObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(1.05f, 0.35f);
        collider.offset = new Vector2(0f, 0.17f);
        var visual = gameObject.AddComponent<SpriteRenderer>();
        visual.sprite = rider;
        visual.flipX = heading < 0f;
        visual.sortingOrder = 50 - Mathf.RoundToInt(lane * 10f);
    }

    private void FixedUpdate()
    {
        Vector2 bounds = road.Limits(segment);
        float x = road.AdvanceX(segment, body.position.x, direction * speed * Time.fixedDeltaTime);
        remainingLife -= Time.fixedDeltaTime;
        if (remainingLife <= 0f || x < bounds.x || x > bounds.y)
        {
            Destroy(gameObject);
            return;
        }

        body.MovePosition(new Vector2(x, road.Elevation(segment, x) + lane));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ObjectivePlayer candidate = other.GetComponentInParent<ObjectivePlayer>();
        if (hitPlayer || candidate == null || player.Segment != segment ||
            !candidate.TryGetComponent(out TestPlayerMovement movement))
            return;

        hitPlayer = movement.TryTakeHazardHit(collisionCost);
    }
}

