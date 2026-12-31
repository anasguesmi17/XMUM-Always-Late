using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 4 Night Hazard: XMUM Campus Security Patrol Buggy.
/// Drives steadily right-to-left along one telegraphed lane while projecting a bright warm
/// pixel headlight cone at sortingOrder = 265 so it shines clearly above Member 2's NightVision (260).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class SecurityBuggyHazard : MonoBehaviour
{
    public const int HeadlightSortingOrder = 265;
    private static readonly List<SecurityBuggyHazard> ActiveBuggies = new List<SecurityBuggyHazard>();

    [Header("Visuals")]
    [SerializeField] private Sprite[] buggyFrames = new Sprite[0];
    [SerializeField] private Sprite headlightBeamSprite;

    [Header("Patrol Motion & Hit")]
    [SerializeField, Min(2f)] private float speed = 5.6f;
    [SerializeField, Min(0f)] private float energyCost = 12f;
    [SerializeField] private float laneOffset = -1.3f;
    [SerializeField] private int laneIndex = 1;
    [SerializeField] private bool loopInShowcaseCorridor;
    [SerializeField] private Vector2 showcaseCorridorX = new Vector2(119f, 137f);

    private Rigidbody2D body;
    private SpriteRenderer visual;
    private SpriteRenderer beamRenderer;
    private PrototypeRoad road;
    private PrototypeRoad.Segment roadSegment = PrototypeRoad.Segment.Approach;
    private float animClock;
    private float remainingLifetime = 12f;
    private bool hitPlayer;

    public static IReadOnlyList<SecurityBuggyHazard> Active => ActiveBuggies;
    public int LaneIndex => laneIndex;
    public float LaneOffset => laneOffset;

    public void Initialize(
        Sprite[] frames,
        Sprite beamSprite,
        float patrolSpeed,
        float hitEnergyCost,
        int assignedLaneIndex,
        float assignedLaneOffset,
        PrototypeRoad route = null,
        PrototypeRoad.Segment segment = PrototypeRoad.Segment.Approach)
    {
        buggyFrames = frames;
        headlightBeamSprite = beamSprite;
        speed = patrolSpeed;
        energyCost = hitEnergyCost;
        laneIndex = assignedLaneIndex;
        laneOffset = assignedLaneOffset;
        road = route;
        roadSegment = segment;

        EnsureComponents();
        float startX = transform.position.x;
        float elev = road != null ? road.Elevation(roadSegment, startX) : 0f;
        Vector2 startPos = new Vector2(startX, elev + laneOffset);
        transform.position = startPos;
        body.position = startPos;
    }

    private void Awake()
    {
        EnsureComponents();
    }

    private void OnEnable()
    {
        if (!ActiveBuggies.Contains(this))
            ActiveBuggies.Add(this);
    }

    private void OnDisable()
    {
        ActiveBuggies.Remove(this);
    }

    private void EnsureComponents()
    {
        if (body == null)
            body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.15f, 0.54f);
        col.offset = new Vector2(0f, 0.28f);

        if (visual == null)
            visual = GetComponent<SpriteRenderer>();
        if (buggyFrames != null && buggyFrames.Length > 0 && visual.sprite == null)
            visual.sprite = buggyFrames[0];

        EnsureHeadlightChild();
    }

    private void EnsureHeadlightChild()
    {
        if (headlightBeamSprite == null)
            return;

        if (beamRenderer == null)
        {
            Transform existing = transform.Find("HeadlightBeam");
            if (existing != null)
                beamRenderer = existing.GetComponent<SpriteRenderer>();
        }

        if (beamRenderer == null)
        {
            var beamObj = new GameObject("HeadlightBeam");
            beamObj.transform.SetParent(transform, false);
            beamRenderer = beamObj.AddComponent<SpriteRenderer>();
        }

        // Pivot of Buggy_HeadlightBeam is RightCenter, so anchoring at front-left bumper projects cone leftward!
        beamRenderer.transform.localPosition = new Vector3(-1.18f, 0.52f, 0f);
        beamRenderer.transform.localScale = new Vector3(0.95f, 0.90f, 1f);
        beamRenderer.sprite = headlightBeamSprite;
        beamRenderer.sortingOrder = HeadlightSortingOrder;
    }

    private void FixedUpdate()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && !director.IsPlaying)
            return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        float dt = Time.fixedDeltaTime;
        if (!loopInShowcaseCorridor)
        {
            remainingLifetime -= dt;
            if (remainingLifetime <= 0f)
            {
                Destroy(gameObject);
                return;
            }
        }

        float currentX = body.position.x;
        float nextX = road != null
            ? road.AdvanceX(roadSegment, currentX, -speed * dt)
            : currentX - speed * dt;

        if (loopInShowcaseCorridor && nextX < showcaseCorridorX.x)
        {
            nextX = showcaseCorridorX.y;
            hitPlayer = false;
        }

        float elev = road != null ? road.Elevation(roadSegment, nextX) : 0f;
        body.MovePosition(new Vector2(nextX, elev + laneOffset));
        if (road != null)
            transform.rotation = Quaternion.Euler(0f, 0f, road.SlopeAngle(roadSegment, nextX));
    }

    private void Update()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        bool playing = (director == null || director.IsPlaying) &&
                       (GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.GameState.Playing);

        if (playing)
            animClock += Time.deltaTime;

        if (buggyFrames != null && buggyFrames.Length > 0)
            visual.sprite = buggyFrames[Mathf.FloorToInt(animClock * 9f) % buggyFrames.Length];

        visual.sortingOrder = 52 - Mathf.RoundToInt(laneOffset * 10f);

        if (beamRenderer != null)
        {
            beamRenderer.sortingOrder = HeadlightSortingOrder;
            float shimmer = 0.88f + Mathf.Sin(animClock * 16f) * 0.08f;
            beamRenderer.color = new Color(1f, 0.97f, 0.84f, shimmer);
        }

        if (!loopInShowcaseCorridor)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                float leftEdge = cam.transform.position.x - cam.orthographicSize * cam.aspect - 6.5f;
                if (transform.position.x < leftEdge)
                    Destroy(gameObject);
            }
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

        if (road != null && player.TryGetComponent(out TestPlayerMovement tpm) && tpm.Segment != roadSegment)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        string popup = $"SECURITY BUGGY! -{Mathf.RoundToInt(energyCost)}";
        bool landed = director != null
            ? director.TryHitPlayer(energyCost, popup, ObstaclePalette.Yellow)
            : ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);

        if (landed)
            hitPlayer = true;
    }
}
