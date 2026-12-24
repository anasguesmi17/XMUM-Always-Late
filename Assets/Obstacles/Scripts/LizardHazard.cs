using UnityEngine;

/// <summary>
/// Startled Basking Monitor Lizard state machine:
///  BaskingIdle (motionless on warm asphalt/boardwalk with subtle slow tongue/tail flick)
///   -> StartledWiggle (0.25s body wiggle + '!' telegraph committing to opposite kerb target)
///   -> CommittedSprint (fast diagonal lane-crossing dash with pixel dust puffs)
///   -> RestingCooldown (pauses at destination kerb before startling again).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class LizardHazard : MonoBehaviour
{
    public enum State
    {
        BaskingIdle,
        StartledWiggle,
        CommittedSprint,
        RestingCooldown
    }

    [Header("Sprites")]
    [SerializeField] private Sprite[] baskAndRunFrames = new Sprite[0];
    [SerializeField] private Sprite dustPuffSprite;

    [Header("Arcade State Machine Tuning")]
    [SerializeField] private bool ignoreProfileGate;
    [SerializeField, Min(1f)] private float startleRangeX = 5.6f;
    [SerializeField, Min(0.1f)] private float telegraphSeconds = 0.25f;
    [SerializeField, Min(1f)] private float sprintSpeed = 7.4f;
    [SerializeField, Min(0f)] private float diagonalStrideX = 2.1f;
    [SerializeField, Min(0.4f)] private float restCooldownSeconds = 1.75f;
    [SerializeField, Min(0f)] private float energyCost = 12f;
    [SerializeField] private PrototypeRoad.Segment roadSegment = PrototypeRoad.Segment.Approach;

    private Rigidbody2D body;
    private SpriteRenderer visual;
    private State currentState = State.BaskingIdle;
    private Vector2 anchorPos;
    private Vector2 sprintOrigin;
    private Vector2 sprintTarget;
    private float stateTimer;
    private float animClock;
    private float dustSpawnClock;
    private bool atUpperKerb;

    public State CurrentState => currentState;
    public bool IgnoreProfileGate => ignoreProfileGate;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        GetComponent<BoxCollider2D>().isTrigger = true;
        visual = GetComponent<SpriteRenderer>();
        anchorPos = body.position;
    }

    private bool dashedAtStudent;

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            if (dustPuffSprite == null)
                dustPuffSprite = director.DustPuffSprite;
            if (director.Profile != null)
            {
                telegraphSeconds = director.Profile.lizardTelegraphSeconds;
                sprintSpeed = director.Profile.lizardSprintSpeed;
                energyCost = director.Profile.lizardEnergyCost;
            }

            Vector2 lanes = director.LaneBounds;
            float midLane = (lanes.x + lanes.y) * 0.5f;
            float elev = director.GetRoadElevation(roadSegment, anchorPos.x);
            atUpperKerb = (anchorPos.y - elev) >= midLane;
        }
    }

    private void FixedUpdate()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        GameManager gm = director != null ? director.Manager : GameManager.Instance;
        if (gm != null && gm.CurrentState != GameManager.GameState.Playing)
            return;

        float dt = Time.fixedDeltaTime;
        animClock += dt;
        stateTimer -= dt;

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();

        switch (currentState)
        {
            case State.BaskingIdle:
                RunBaskingIdle(player, director);
                break;

            case State.StartledWiggle:
                RunStartledWiggle();
                break;

            case State.CommittedSprint:
                RunCommittedSprint(director, dt);
                break;

            case State.RestingCooldown:
                if (stateTimer <= 0f)
                    currentState = State.BaskingIdle;
                break;
        }
    }

    private void RunBaskingIdle(ObjectivePlayer player, ObstacleDirector director)
    {
        if (player == null)
            return;

        Vector2 delta = (Vector2)player.transform.position - body.position;
        if (director != null)
            delta.y = director.LaneOffset(roadSegment, player.transform.position) - director.LaneOffset(roadSegment, body.position);
        bool smart = director != null && director.SmartAttacks;
        if (smart && dashedAtStudent)
        {
            // One dash per visit: whoever waited for it to pass can now walk by.
            dashedAtStudent = Mathf.Abs(delta.x) < 12f;
            return;
        }

        if (smart && !ReadyToCutOff(delta, director.PlayerRunSpeed))
            return;
        if (Mathf.Abs(delta.x) > startleRangeX || Mathf.Abs(delta.y) > 3.2f)
            return;

        dashedAtStudent = smart;
        sprintOrigin = body.position;
        Vector2 lanes = director != null ? director.LaneBounds : new Vector2(-2.85f, 0.25f);
        float targetLaneOffset = atUpperKerb ? lanes.x + 0.14f : lanes.y - 0.12f;
        atUpperKerb = !atUpperKerb;

        // Alternate diagonal direction around anchor X so the lizard stays in its patrol zone
        float targetX = Mathf.Abs(body.position.x - anchorPos.x) > diagonalStrideX * 0.6f
            ? anchorPos.x
            : anchorPos.x + (player.transform.position.x < body.position.x ? diagonalStrideX : -diagonalStrideX * 0.65f);
        if (smart)
            targetX = anchorPos.x;                                // straight across the road, so it is easy to read
        float targetElev = director != null ? director.GetRoadElevation(roadSegment, targetX) : 0f;
        sprintTarget = new Vector2(targetX, targetElev + targetLaneOffset);

        visual.flipX = sprintTarget.x < sprintOrigin.x;
        ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxSelect);
        if (director != null)
            director.SpawnAlertBadge(transform, new Vector3(0f, 0.85f, 0f), telegraphSeconds);

        currentState = State.StartledWiggle;
        stateTimer = telegraphSeconds;
    }

    // Smart attack: wait, then dash so the lizard crosses the student's lane just as they get there.
    // Stopping for a moment lets it go past. In its own lane it stays put and has to be walked around.
    private bool ReadyToCutOff(Vector2 delta, float runSpeed)
    {
        float ahead = -delta.x;
        if (ahead < 0.8f || runSpeed < 1f || Mathf.Abs(delta.y) < 0.6f)
            return false;
        return ahead / runSpeed <= telegraphSeconds + Mathf.Abs(delta.y) / sprintSpeed;
    }

    private void RunStartledWiggle()
    {
        float wiggle = (Mathf.FloorToInt(animClock * 38f) % 2 == 0 ? 1f : -1f) * 0.07f;
        body.MovePosition(sprintOrigin + new Vector2(wiggle, 0f));

        if (stateTimer <= 0f)
        {
            dustSpawnClock = 0f;
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxWhoosh, ObstacleFeedbackBridge.SfxPop);
            currentState = State.CommittedSprint;
        }
    }

    private void RunCommittedSprint(ObstacleDirector director, float dt)
    {
        Vector2 current = body.position;
        Vector2 next = Vector2.MoveTowards(current, sprintTarget, sprintSpeed * dt);
        if (Mathf.Abs(next.x - current.x) > 0.001f)
            visual.flipX = next.x < current.x;

        body.MovePosition(next);

        dustSpawnClock -= dt;
        if (dustSpawnClock <= 0f && director != null && dustPuffSprite != null)
        {
            dustSpawnClock = 0.09f;
            Vector3 tailPos = new Vector3(current.x + (visual.flipX ? 0.45f : -0.45f), current.y + 0.08f, 0f);
            director.SpawnBurstParticles(dustPuffSprite, tailPos, 1, ObstaclePalette.Cream, 1.1f, 0.24f);
        }

        if ((next - sprintTarget).sqrMagnitude <= 0.0025f)
        {
            body.MovePosition(sprintTarget);
            currentState = State.RestingCooldown;
            stateTimer = restCooldownSeconds;
        }
    }

    private void LateUpdate()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        float elev = director != null ? director.GetRoadElevation(roadSegment, transform.position.x) : 0f;
        float laneY = transform.position.y - elev;
        visual.sortingOrder = 50 - Mathf.RoundToInt(laneY * 10f);

        if (baskAndRunFrames == null || baskAndRunFrames.Length == 0)
            return;

        if (currentState == State.CommittedSprint || currentState == State.StartledWiggle)
        {
            visual.sprite = baskAndRunFrames[Mathf.FloorToInt(animClock * 18f) % baskAndRunFrames.Length];
        }
        else
        {
            // Subtle slow tongue/tail flick every couple of seconds while basking motionless
            int slowFrame = Mathf.FloorToInt(animClock * 0.9f) % 5 == 0 && baskAndRunFrames.Length > 1 ? 1 : 0;
            visual.sprite = baskAndRunFrames[slowFrame];
        }
    }

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other)
    {
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        if (dashedAtStudent && currentState == State.StartledWiggle)
            return;                                               // still only warning
        if (director != null)
            director.TryHitPlayer(energyCost, $"LIZARD! -{Mathf.RoundToInt(energyCost)}", ObstaclePalette.Red);
        else
            ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);
    }
}
