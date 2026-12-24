using UnityEngine;

/// <summary>
/// Level 3 Rush-Hour Oncoming Student E-Scooter Hazard.
/// Supports two distinct readable arcade variants:
///  - SteadySpeeder: holds its telegraphed lane at high speed.
///  - WeavingStudent: frantic late student who shifts 1 lane mid-screen along a smooth S-curve!
/// Automatically follows PrototypeRoad elevation on Level 3's uphill LY3 slope.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class OncomingScooterHazard : MonoBehaviour
{
    public enum Variant
    {
        SteadySpeeder,
        WeavingStudent
    }

    [Header("Sprites & Variant")]
    [SerializeField] private Variant variant = Variant.SteadySpeeder;
    [SerializeField] private Sprite[] riderFrames = new Sprite[0];

    [Header("Motion & Damage")]
    [SerializeField, Min(2f)] private float speed = 11.2f;
    [SerializeField, Min(0f)] private float energyCost = 16f;
    [SerializeField] private float startLaneOffset = -1.2f;
    [SerializeField] private float targetWeaveLaneOffset = -0.2f;

    private Rigidbody2D body;
    private SpriteRenderer visual;
    private PrototypeRoad road;
    private PrototypeRoad.Segment roadSegment = PrototypeRoad.Segment.Approach;
    private float currentLaneOffset;
    private float weaveStartWorldX;
    private float weaveEndWorldX;
    private float animClock;
    private float remainingLifetime = 8f;
    private bool hitPlayer;

    public Variant ScooterVariant => variant;

    public void Initialize(
        Variant scooterVariant,
        Sprite[] frames,
        float travelSpeed,
        float hitEnergyCost,
        float initialLaneOffset,
        float weaveDestinationLaneOffset,
        float weaveBeginX,
        PrototypeRoad route = null,
        PrototypeRoad.Segment segment = PrototypeRoad.Segment.Approach)
    {
        variant = scooterVariant;
        riderFrames = frames;
        speed = travelSpeed;
        energyCost = hitEnergyCost;
        startLaneOffset = initialLaneOffset;
        targetWeaveLaneOffset = scooterVariant == Variant.WeavingStudent ? weaveDestinationLaneOffset : initialLaneOffset;
        currentLaneOffset = initialLaneOffset;
        weaveStartWorldX = weaveBeginX;
        weaveEndWorldX = weaveBeginX - 5.5f;
        road = route;
        roadSegment = segment;

        EnsureComponents();
        float startX = transform.position.x;
        float elev = road != null ? road.Elevation(roadSegment, startX) : 0f;
        Vector2 startPos = new Vector2(startX, elev + currentLaneOffset);
        transform.position = startPos;
        body.position = startPos;
    }

    private void Awake()
    {
        EnsureComponents();
        currentLaneOffset = startLaneOffset;
    }

    private void EnsureComponents()
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.55f, 0.44f);
        col.offset = new Vector2(0f, 0.22f);

        if (visual == null)
            visual = GetComponent<SpriteRenderer>();
        if (riderFrames != null && riderFrames.Length > 0 && visual.sprite == null)
            visual.sprite = riderFrames[0];
    }

    private void FixedUpdate()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && !director.IsPlaying)
            return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        float dt = Time.fixedDeltaTime;
        remainingLifetime -= dt;
        if (remainingLifetime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        float currentX = body.position.x;
        float nextX = road != null
            ? road.AdvanceX(roadSegment, currentX, -speed * dt)
            : currentX - speed * dt;

        if (variant == Variant.WeavingStudent)
        {
            float weaveT = Mathf.InverseLerp(weaveStartWorldX, weaveEndWorldX, nextX);
            weaveT = weaveT * weaveT * (3f - 2f * weaveT); // smoothstep lane shift
            currentLaneOffset = Mathf.Lerp(startLaneOffset, targetWeaveLaneOffset, weaveT);
        }
        else
        {
            currentLaneOffset = startLaneOffset;
        }

        float elev = road != null ? road.Elevation(roadSegment, nextX) : 0f;
        body.MovePosition(new Vector2(nextX, elev + currentLaneOffset));
        if (road != null)
            transform.rotation = Quaternion.Euler(0f, 0f, road.SlopeAngle(roadSegment, nextX));
    }

    private void Update()
    {
        animClock += Time.deltaTime;
        if (riderFrames != null && riderFrames.Length > 0)
            visual.sprite = riderFrames[Mathf.FloorToInt(animClock * 12f) % riderFrames.Length];

        visual.sortingOrder = 50 - Mathf.RoundToInt(currentLaneOffset * 10f);

        Camera cam = Camera.main;
        if (cam != null)
        {
            float leftEdge = cam.transform.position.x - cam.orthographicSize * cam.aspect - 4.5f;
            if (transform.position.x < leftEdge)
                Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other)
    {
        if (hitPlayer)
            return;

        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        // If on Level 3 multi-segment road, only collide when on the same road segment
        if (road != null && player.TryGetComponent(out TestPlayerMovement tpm) && tpm.Segment != roadSegment)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        string popup = variant == Variant.WeavingStudent ? "LATE RIDER!" : "WATCH OUT!";
        bool landed = director != null
            ? director.TryHitPlayer(energyCost, popup, ObstaclePalette.Red)
            : ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);

        if (landed)
            hitPlayer = true;
    }
}
