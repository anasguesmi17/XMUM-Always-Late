using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public sealed class PrototypeRoadHazard : MonoBehaviour
{
    [SerializeField] private Vector2 patrol;
    [SerializeField] private PrototypeTrafficSettings settings;
    [SerializeField] private PrototypeRoad road;
    [SerializeField] private PrototypeRoad.Segment segment;
    [SerializeField, Min(0.1f)] private float phaseOffset = 0f;
    [SerializeField, Min(0f)] private float energyCost = 20f;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Vector2 origin;
    private float elapsed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        origin = body.position;
    }

    private void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime;
        float period = settings != null ? settings.patrolPeriod : 3f;
        float phase = (elapsed / period + phaseOffset) * (2f * Mathf.PI);
        Vector2 next = origin + patrol * Mathf.Sin(phase);
        if (road != null)
            next.y += road.Elevation(segment, next.x) - road.Elevation(segment, origin.x);
        body.MovePosition(next);
        if (patrol.x != 0f)
            sprite.flipX = Mathf.Cos(phase) < 0f;
    }

    private void LateUpdate()
    {
        float lane = road != null ? road.LaneOffset(segment, transform.position) : transform.position.y;
        sprite.sortingOrder = 50 - Mathf.RoundToInt(lane * 10f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player != null && player.TryGetComponent(out TestPlayerMovement movement))
            movement.TryTakeHazardHit(energyCost * (settings != null ? settings.collisionMultiplier : 1f));
    }
}

