using UnityEngine;

/// <summary>
/// Verge Bush-Ambush Viper state machine:
///  HiddenInBush (coiled inside a roadside tropical grass/bougainvillea tuft on the top or bottom verge
///                with blinking yellow eyes visible — zero weird semi-transparent ghost snake on asphalt!)
///   -> BushRustleTelegraph (0.40s violent bush shake + '!' warning + coiled head rearing out)
///   -> LinearStrike (fast committed linear lunge into the road lane; applies 3s green VENOM! energy DoT)
///   -> RetractIntoBush (slithers smoothly back into its verge bush for cooldown).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class BushSnakeHazard : MonoBehaviour
{
    public enum State
    {
        HiddenInBush,
        BushRustleTelegraph,
        LinearStrike,
        StrikeHold,
        RetractIntoBush
    }

    [Header("Sprites")]
    [SerializeField] private Sprite[] snakeStrikeFrames = new Sprite[0];
    [SerializeField] private Sprite vergeBushSprite;
    [SerializeField] private Sprite blinkingEyesSprite;

    [Header("Verge Ambush Tuning")]
    [SerializeField] private bool ignoreProfileGate;
    [SerializeField] private bool snapToNearestRoadVerge = true;
    [SerializeField, Min(1f)] private float ambushRangeX = 3.8f;
    [SerializeField, Min(0.15f)] private float telegraphSeconds = 0.40f;
    [SerializeField, Min(3f)] private float strikeSpeed = 9.5f;
    [SerializeField, Min(0.5f)] private float maxStrikeDistance = 2.35f;
    [SerializeField, Min(0.5f)] private float cooldownSeconds = 2.3f;
    [SerializeField, Min(0f)] private float impactEnergyCost = 12f;
    [SerializeField, Min(0f)] private float venomTotalDrain = 9f;
    [SerializeField, Min(0.5f)] private float venomDurationSeconds = 3f;
    [SerializeField] private PrototypeRoad.Segment roadSegment = PrototypeRoad.Segment.Approach;

    private Rigidbody2D body;
    private BoxCollider2D strikeCollider;
    private SpriteRenderer snakeVisual;
    private Transform bushTransform;
    private SpriteRenderer bushRenderer;
    private Transform eyesTransform;
    private SpriteRenderer eyesRenderer;

    private Vector2 bushHomeWorldPos;
    private Vector2 strikeTargetWorldPos;
    private State currentState = State.HiddenInBush;
    private float stateTimer;
    private float cooldownTimer;
    private float animClock;
    private bool anchoredAtTopVerge;
    private bool smart;                                        // aims ahead and warns with a red ring
    private SpriteRenderer strikeMarker;

    public State CurrentState => currentState;
    public bool IgnoreProfileGate => ignoreProfileGate;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        strikeCollider = GetComponent<BoxCollider2D>();
        strikeCollider.isTrigger = true;
        snakeVisual = GetComponent<SpriteRenderer>();

        bushHomeWorldPos = body.position;
        cooldownTimer = Random.Range(0.2f, 0.8f);
        EnsureBushChildren();
    }

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            smart = director.SmartAttacks;
            if (director.Profile != null)
            {
                telegraphSeconds = director.Profile.snakeTelegraphSeconds;
                strikeSpeed = director.Profile.snakeStrikeSpeed;
                impactEnergyCost = director.Profile.snakeImpactEnergyCost;
                venomTotalDrain = director.Profile.snakeVenomTotalDrain;
                venomDurationSeconds = director.Profile.snakeVenomDuration;
            }

            Vector2 lanes = director.LaneBounds;
            float elev = director.GetRoadElevation(roadSegment, bushHomeWorldPos.x);
            float midLane = (lanes.x + lanes.y) * 0.5f;
            anchoredAtTopVerge = (bushHomeWorldPos.y - elev) >= midLane;

            if (snapToNearestRoadVerge)
            {
                float vergeOffset = anchoredAtTopVerge ? lanes.y + 0.22f : lanes.x - 0.28f;
                bushHomeWorldPos = new Vector2(bushHomeWorldPos.x, elev + vergeOffset);
                body.position = bushHomeWorldPos;
            }
        }

        UpdateBushWorldPlacement(0f);
    }

    private void EnsureBushChildren()
    {
        Transform existingBush = transform.Find("VergeBush");
        if (existingBush == null)
        {
            var go = new GameObject("VergeBush");
            go.transform.SetParent(transform, false);
            existingBush = go.transform;
        }
        bushTransform = existingBush;
        bushRenderer = bushTransform.GetComponent<SpriteRenderer>();
        if (bushRenderer == null)
            bushRenderer = bushTransform.gameObject.AddComponent<SpriteRenderer>();
        if (vergeBushSprite != null)
            bushRenderer.sprite = vergeBushSprite;

        Transform existingEyes = bushTransform.Find("BlinkingEyes");
        if (existingEyes == null)
        {
            var go = new GameObject("BlinkingEyes");
            go.transform.SetParent(bushTransform, false);
            go.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            existingEyes = go.transform;
        }
        eyesTransform = existingEyes;
        eyesRenderer = eyesTransform.GetComponent<SpriteRenderer>();
        if (eyesRenderer == null)
            eyesRenderer = eyesTransform.gameObject.AddComponent<SpriteRenderer>();
        if (blinkingEyesSprite != null)
            eyesRenderer.sprite = blinkingEyesSprite;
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
        if (cooldownTimer > 0f)
            cooldownTimer -= dt;

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();

        switch (currentState)
        {
            case State.HiddenInBush:
                RunHiddenInBush(player, director);
                break;

            case State.BushRustleTelegraph:
                RunBushRustle(player, director);
                break;

            case State.LinearStrike:
                RunLinearStrike(dt);
                break;

            case State.StrikeHold:
                if (stateTimer <= 0f)
                    TransitionTo(State.RetractIntoBush, 0.9f);
                break;

            case State.RetractIntoBush:
                RunRetract(dt);
                break;
        }
    }

    private void RunHiddenInBush(ObjectivePlayer player, ObstacleDirector director)
    {
        body.MovePosition(bushHomeWorldPos);
        strikeCollider.enabled = false;
        snakeVisual.enabled = false;

        if (player == null || cooldownTimer > 0f)
            return;

        Vector2 playerPos = player.transform.position;
        if (smart)
        {
            // Wait until the running student will be passing the bush when the bite lands.
            if (playerPos.x > bushHomeWorldPos.x + 1f)
                return;                                           // already past: no bites from behind
            playerPos = director.AlongRoad(roadSegment, playerPos, director.PlayerRunSpeed * (telegraphSeconds + maxStrikeDistance / strikeSpeed));
            if (Mathf.Abs(playerPos.x - bushHomeWorldPos.x) > 1.1f)
                return;
        }

        if (Mathf.Abs(playerPos.x - bushHomeWorldPos.x) <= ambushRangeX &&
            Mathf.Abs(playerPos.y - bushHomeWorldPos.y) <= 3.6f)
        {
            // Commit linear lunge target into the lane at start of bush rustle
            Vector2 lanes = director != null ? director.LaneBounds : new Vector2(-2.85f, 0.25f);
            float elev = director != null ? director.GetRoadElevation(roadSegment, bushHomeWorldPos.x) : 0f;
            float targetY = Mathf.Clamp(playerPos.y, elev + lanes.x + 0.1f, elev + lanes.y - 0.1f);
            float dy = Mathf.Clamp(targetY - bushHomeWorldPos.y, -maxStrikeDistance, maxStrikeDistance);
            float dx = Mathf.Clamp(playerPos.x - bushHomeWorldPos.x, -1.1f, 1.1f);
            strikeTargetWorldPos = bushHomeWorldPos + new Vector2(dx, dy);

            snakeVisual.flipX = strikeTargetWorldPos.x < bushHomeWorldPos.x;
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxSelect);
            if (director != null)
            {
                director.SpawnAlertBadge(bushTransform, new Vector3(0f, 1.1f, 0f), telegraphSeconds);
                director.SpawnBurstParticles(director.DustPuffSprite, bushHomeWorldPos + Vector2.up * 0.45f, 3, ObstaclePalette.Green, 1.7f, 0.3f);
            }

            if (smart)
                HazardWarningRing.Show(ref strikeMarker, transform.parent, strikeTargetWorldPos);
            TransitionTo(State.BushRustleTelegraph, telegraphSeconds);
        }
    }

    private void RunBushRustle(ObjectivePlayer player, ObstacleDirector director)
    {
        // Coiled head peeks out while bush rustles violently
        snakeVisual.enabled = true;
        strikeCollider.enabled = false;
        Vector2 peekDir = (strikeTargetWorldPos - bushHomeWorldPos).normalized;
        body.MovePosition(bushHomeWorldPos + peekDir * 0.28f);

        if (stateTimer <= 0f)
        {
            strikeCollider.enabled = true;
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxWhoosh, ObstacleFeedbackBridge.SfxWarning);
            TransitionTo(State.LinearStrike, 0.42f);
        }
    }

    private void RunLinearStrike(float dt)
    {
        snakeVisual.enabled = true;
        strikeCollider.enabled = true;
        Vector2 next = Vector2.MoveTowards(body.position, strikeTargetWorldPos, strikeSpeed * dt);
        body.MovePosition(next);

        if ((next - strikeTargetWorldPos).sqrMagnitude <= 0.004f || stateTimer <= 0f)
            TransitionTo(State.StrikeHold, 0.22f);
    }

    private void RunRetract(float dt)
    {
        strikeCollider.enabled = false;
        Vector2 next = Vector2.MoveTowards(body.position, bushHomeWorldPos, (strikeSpeed * 0.55f) * dt);
        body.MovePosition(next);

        if ((next - bushHomeWorldPos).sqrMagnitude <= 0.004f || stateTimer <= 0f)
        {
            body.MovePosition(bushHomeWorldPos);
            snakeVisual.enabled = false;
            cooldownTimer = cooldownSeconds;
            TransitionTo(State.HiddenInBush, 0f);
        }
    }

    private void LateUpdate()
    {
        float bushRustleX = currentState == State.BushRustleTelegraph
            ? (Mathf.FloorToInt(animClock * 40f) % 2 == 0 ? 0.08f : -0.08f)
            : 0f;
        UpdateBushWorldPlacement(bushRustleX);
        HazardWarningRing.Refresh(strikeMarker, currentState == State.BushRustleTelegraph || currentState == State.LinearStrike);

        // Sort by lane, not by world height, or the uphill road would hide the snake.
        ObstacleDirector director = ObstacleDirector.Instance;
        float laneY = director != null ? director.LaneOffset(roadSegment, transform.position) : transform.position.y;
        int snakeOrder = 50 - Mathf.RoundToInt(laneY * 10f);
        snakeVisual.sortingOrder = snakeOrder;

        if (snakeStrikeFrames != null && snakeStrikeFrames.Length > 0)
        {
            int idx = currentState == State.LinearStrike || currentState == State.StrikeHold
                ? snakeStrikeFrames.Length - 1
                : Mathf.FloorToInt(animClock * 10f) % snakeStrikeFrames.Length;
            snakeVisual.sprite = snakeStrikeFrames[idx];
        }

        if (eyesRenderer != null)
        {
            // Blinking yellow viper eyes visible inside the dark verge foliage while hidden!
            bool blinkOpen = currentState == State.HiddenInBush && (Mathf.FloorToInt(animClock * 2.4f) % 6 != 0);
            eyesRenderer.enabled = blinkOpen && eyesRenderer.sprite != null;
            eyesRenderer.sortingOrder = bushRenderer != null ? bushRenderer.sortingOrder + 1 : snakeOrder + 2;
        }
    }

    private void UpdateBushWorldPlacement(float rustleOffsetX)
    {
        if (bushTransform == null)
            return;

        // Keep the verge bush pinned to bushHomeWorldPos even when the snake body lunges out!
        bushTransform.position = new Vector3(bushHomeWorldPos.x + rustleOffsetX, bushHomeWorldPos.y - 0.05f, 0f);
        if (bushRenderer != null)
        {
            if (vergeBushSprite != null && bushRenderer.sprite == null)
                bushRenderer.sprite = vergeBushSprite;
            ObstacleDirector director = ObstacleDirector.Instance;
            float homeLaneY = director != null ? director.LaneOffset(roadSegment, bushHomeWorldPos) : bushHomeWorldPos.y;
            int bushBaseOrder = 50 - Mathf.RoundToInt(homeLaneY * 10f);
            bushRenderer.sortingOrder = anchoredAtTopVerge ? bushBaseOrder - 1 : bushBaseOrder + 2;
        }
    }

    private void TransitionTo(State next, float duration)
    {
        currentState = next;
        stateTimer = duration;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryVenomStrike(other);
    private void OnTriggerStay2D(Collider2D other) => TryVenomStrike(other);

    private void TryVenomStrike(Collider2D other)
    {
        if (!strikeCollider.enabled)
            return;

        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        bool hit = director != null
            ? director.TryHitPlayer(impactEnergyCost, "VENOM!", ObstaclePalette.VenomGreen)
            : ObstacleFeedbackBridge.TryApplyPlayerHit(player, impactEnergyCost);

        if (!hit)
            return;

        if (director != null && venomTotalDrain > 0f)
            director.ApplyVenom(venomTotalDrain, venomDurationSeconds);

        strikeCollider.enabled = false;
        TransitionTo(State.RetractIntoBush, 0.85f);
    }
}
