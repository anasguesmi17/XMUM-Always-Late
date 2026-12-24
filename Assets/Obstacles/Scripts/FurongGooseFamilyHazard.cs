using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Signature XMUM Furong Lake Bridge Hazard:
/// Resident white Chinese Goose leading 2 tiny yellow Goslings waddling single-file across the bridge/path!
/// Records leader breadcrumb path history so trailing goslings organically follow the exact curved crossing,
/// flapping wings & honking ("HONK!") when the late student rushes close.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class FurongGooseFamilyHazard : MonoBehaviour
{
    public enum State
    {
        CalmWaddle,
        HonkTelegraph,
        ProtectiveCrossing,
        EdgePause
    }

    [Header("Sprites")]
    [SerializeField] private Sprite[] gooseWalkFrames = new Sprite[0];
    [SerializeField] private Sprite gooseFlapSprite;
    [SerializeField] private Sprite[] goslingFrames = new Sprite[0];

    [Header("Goose Family Tuning")]
    [SerializeField] private bool ignoreProfileGate;
    [SerializeField, Range(0, 4)] private int goslingCount = 2;
    [SerializeField, Min(0.3f)] private float goslingSpacing = 0.72f;
    [SerializeField, Min(0.4f)] private float calmWaddleSpeed = 1.65f;
    [SerializeField, Min(0.6f)] private float protectiveWaddleSpeed = 2.65f;
    [SerializeField, Min(1f)] private float honkDetectRange = 4.5f;
    [SerializeField, Min(0.15f)] private float honkTelegraphSeconds = 0.32f;
    [SerializeField, Min(0f)] private float energyCost = 10f;
    [SerializeField, Min(0f)] private float gentleKnockbackX = 0.55f;
    [SerializeField] private PrototypeRoad.Segment roadSegment = PrototypeRoad.Segment.Approach;

    private readonly List<Vector2> pathBreadcrumbs = new List<Vector2>(128);
    private readonly List<Transform> goslingTransforms = new List<Transform>(4);
    private readonly List<SpriteRenderer> goslingRenderers = new List<SpriteRenderer>(4);

    private Rigidbody2D body;
    private SpriteRenderer leaderVisual;
    private State currentState = State.CalmWaddle;
    private Vector2 anchorPos;
    private Vector2 crossingGoal;
    private bool headingToLowerLane = true;
    private float stateTimer;
    private float honkCooldown;
    private float animClock;
    private bool smart;
    private const float SmartHonkRange = 7.5f, SmartStepSeconds = 0.6f, SmartGuardSeconds = 2.4f;

    public State CurrentState => currentState;
    public bool IgnoreProfileGate => ignoreProfileGate;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        GetComponent<BoxCollider2D>().isTrigger = true;
        leaderVisual = GetComponent<SpriteRenderer>();
        anchorPos = body.position;
    }

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        smart = director != null && director.SmartAttacks;
        if (smart)
        {
            honkDetectRange = SmartHonkRange;
            goslingSpacing = 0.62f;
        }

        if (director != null && director.Profile != null)
        {
            goslingCount = director.Profile.goslingCount;
            calmWaddleSpeed = director.Profile.gooseWaddleSpeed;
            protectiveWaddleSpeed = calmWaddleSpeed * 1.48f;
            energyCost = director.Profile.gooseEnergyCost;
        }

        BuildGoslingFollowers();
        ResetBreadcrumbs();
        PickNextCrossingGoal();
    }

    private void BuildGoslingFollowers()
    {
        goslingTransforms.Clear();
        goslingRenderers.Clear();

        // Reuse or build child goslings so they form a real multi-tile waddling line!
        for (int i = 0; i < goslingCount; i++)
        {
            string childName = "Gosling_" + (i + 1);
            Transform child = transform.Find(childName);
            if (child == null)
            {
                var go = new GameObject(childName);
                go.transform.SetParent(transform, false);
                child = go.transform;
            }

            SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = child.gameObject.AddComponent<SpriteRenderer>();
            if (goslingFrames != null && goslingFrames.Length > 0)
                sr.sprite = goslingFrames[i % goslingFrames.Length];

            BoxCollider2D col = child.GetComponent<BoxCollider2D>();
            if (col == null)
                col = child.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.55f, 0.36f);
            col.offset = new Vector2(0f, 0.16f);

            goslingTransforms.Add(child);
            goslingRenderers.Add(sr);
        }
    }

    private void ResetBreadcrumbs()
    {
        pathBreadcrumbs.Clear();
        Vector2 start = body.position;
        for (int i = 0; i < 48; i++)
            pathBreadcrumbs.Add(start + new Vector2(i * 0.08f, 0f));
    }

    private void PickNextCrossingGoal()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        Vector2 lanes = director != null ? director.LaneBounds : new Vector2(-2.85f, 0.25f);
        float targetLane = headingToLowerLane ? lanes.x + 0.18f : lanes.y - 0.15f;
        float swayX = anchorPos.x + (headingToLowerLane ? -0.9f : 0.9f);
        float elev = director != null ? director.GetRoadElevation(roadSegment, swayX) : 0f;
        crossingGoal = new Vector2(swayX, elev + targetLane);
        headingToLowerLane = !headingToLowerLane;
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
        if (honkCooldown > 0f)
            honkCooldown -= dt;

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();

        switch (currentState)
        {
            case State.CalmWaddle:
                StepLeader(calmWaddleSpeed, dt);
                CheckHonkProximity(player, director);
                break;

            case State.HonkTelegraph:
                // Flap wings & honk on spot before brisk protective crossing
                if (player != null)
                    leaderVisual.flipX = player.transform.position.x < body.position.x;
                if (smart && player != null)
                {
                    GuardLane(player, director, dt);
                    break;
                }

                if (stateTimer <= 0f)
                    TransitionTo(State.ProtectiveCrossing, 1.8f);
                break;

            case State.ProtectiveCrossing:
                StepLeader(protectiveWaddleSpeed, dt);
                if (stateTimer <= 0f)
                    currentState = State.CalmWaddle;
                break;

            case State.EdgePause:
                if (stateTimer <= 0f)
                {
                    PickNextCrossingGoal();
                    currentState = State.CalmWaddle;
                }
                break;
        }

        UpdateGoslingPositions();
    }

    // Smart attack: honk, step into the student's lane, then stand there with wings out.
    // Once the goose stops it never moves again until the student is past, so there is always a way around.
    private void GuardLane(ObjectivePlayer player, ObstacleDirector director, float dt)
    {
        Vector2 current = body.position;
        if (stateTimer > SmartGuardSeconds - SmartStepSeconds)
        {
            Vector2 lanes = director.LaneBounds;
            float elev = director.GetRoadElevation(roadSegment, current.x);
            float lane = Mathf.Clamp(player.transform.position.y - elev, lanes.x + 0.18f, lanes.y - 0.15f);
            Vector2 next = Vector2.MoveTowards(current, new Vector2(current.x, elev + lane), protectiveWaddleSpeed * dt);
            body.MovePosition(next);
            RecordBreadcrumb(next);
        }

        if (stateTimer <= 0f || player.transform.position.x > current.x + 1.2f)
        {
            honkCooldown = 3.2f;
            TransitionTo(State.CalmWaddle, 0f);
        }
    }

    private void StepLeader(float speed, float dt)
    {
        Vector2 current = body.position;
        Vector2 next = Vector2.MoveTowards(current, crossingGoal, speed * dt);
        if (Mathf.Abs(next.x - current.x) > 0.0005f)
            leaderVisual.flipX = next.x < current.x;

        body.MovePosition(next);
        RecordBreadcrumb(next);

        if ((next - crossingGoal).sqrMagnitude <= 0.003f)
            TransitionTo(State.EdgePause, 0.55f);
    }

    private void RecordBreadcrumb(Vector2 pos)
    {
        if (pathBreadcrumbs.Count == 0 || (pathBreadcrumbs[0] - pos).sqrMagnitude >= 0.0036f)
        {
            pathBreadcrumbs.Insert(0, pos);
            if (pathBreadcrumbs.Count > 180)
                pathBreadcrumbs.RemoveAt(pathBreadcrumbs.Count - 1);
        }
    }

    private void CheckHonkProximity(ObjectivePlayer player, ObstacleDirector director)
    {
        if (player == null || honkCooldown > 0f)
            return;

        Vector2 delta = (Vector2)player.transform.position - body.position;
        if (smart && delta.x > 0.5f)
            return;                                               // already past
        if (Mathf.Abs(delta.x) <= honkDetectRange && Mathf.Abs(delta.y) <= (smart ? 3.4f : 2.4f))
        {
            honkCooldown = 3.2f;
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxGooseHonk, ObstacleFeedbackBridge.SfxWarning);
            if (director != null)
            {
                director.SpawnAlertBadge(transform, new Vector3(0f, 1.35f, 0f), honkTelegraphSeconds);
                director.SpawnPopup(transform.position + Vector3.up * 1.65f, "HONK!", ObstaclePalette.Yellow, 0.75f, 3.5f, transform);
            }

            TransitionTo(State.HonkTelegraph, smart ? SmartGuardSeconds : honkTelegraphSeconds);
        }
    }

    private void UpdateGoslingPositions()
    {
        if (pathBreadcrumbs.Count == 0)
            return;

        for (int i = 0; i < goslingTransforms.Count; i++)
        {
            float desiredDistance = (i + 1) * goslingSpacing;
            Vector2 targetWorld = SampleBreadcrumbAtDistance(desiredDistance);
            float waddleBob = Mathf.Abs(Mathf.Sin(animClock * 11f + i * 1.4f)) * 0.06f;
            Vector2 prevWorld = goslingTransforms[i].position;
            goslingTransforms[i].position = new Vector3(targetWorld.x, targetWorld.y + waddleBob, 0f);

            if (Mathf.Abs(targetWorld.x - prevWorld.x) > 0.001f)
                goslingRenderers[i].flipX = targetWorld.x < prevWorld.x;
            else
                goslingRenderers[i].flipX = leaderVisual.flipX;
        }
    }

    private Vector2 SampleBreadcrumbAtDistance(float distanceAlongPath)
    {
        float accumulated = 0f;
        Vector2 prev = body.position;
        for (int i = 0; i < pathBreadcrumbs.Count; i++)
        {
            Vector2 point = pathBreadcrumbs[i];
            float seg = Vector2.Distance(prev, point);
            if (accumulated + seg >= distanceAlongPath && seg > 0.0001f)
            {
                float t = (distanceAlongPath - accumulated) / seg;
                return Vector2.Lerp(prev, point, t);
            }

            accumulated += seg;
            prev = point;
        }

        return pathBreadcrumbs[pathBreadcrumbs.Count - 1];
    }

    private void LateUpdate()
    {
        leaderVisual.sortingOrder = 50 - Mathf.RoundToInt(transform.position.y * 10f);

        if (currentState == State.HonkTelegraph && gooseFlapSprite != null)
        {
            leaderVisual.sprite = gooseFlapSprite;
        }
        else if (gooseWalkFrames != null && gooseWalkFrames.Length > 0)
        {
            float rate = currentState == State.ProtectiveCrossing ? 10f : 6.5f;
            leaderVisual.sprite = gooseWalkFrames[Mathf.FloorToInt(animClock * rate) % gooseWalkFrames.Length];
        }

        for (int i = 0; i < goslingRenderers.Count; i++)
        {
            SpriteRenderer sr = goslingRenderers[i];
            if (sr == null)
                continue;
            sr.sortingOrder = 50 - Mathf.RoundToInt(goslingTransforms[i].position.y * 10f);
            if (goslingFrames != null && goslingFrames.Length > 0)
                sr.sprite = goslingFrames[Mathf.FloorToInt(animClock * 10f + i) % goslingFrames.Length];
        }
    }

    private void TransitionTo(State next, float duration)
    {
        currentState = next;
        stateTimer = duration;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryBumpPlayer(other);
    private void OnTriggerStay2D(Collider2D other) => TryBumpPlayer(other);

    private void TryBumpPlayer(Collider2D other)
    {
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        bool hit = director != null
            ? director.TryHitPlayer(energyCost, "HONK! -" + Mathf.RoundToInt(energyCost), ObstaclePalette.Yellow, ObstacleFeedbackBridge.SfxGooseHonk)
            : ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);

        if (!hit)
            return;

        // Gentle protective wing bump so player isn't trapped inside the gosling line
        if (gentleKnockbackX > 0f && player.TryGetComponent(out Rigidbody2D playerBody))
        {
            float pushDir = player.transform.position.x <= transform.position.x ? -1f : 1f;
            playerBody.MovePosition(playerBody.position + new Vector2(pushDir * gentleKnockbackX, 0f));
        }
    }
}
