using UnityEngine;

/// <summary>
/// Ballistic Pounce Note-Thief Monkey state machine:
///  IdleHop -> Telegraph (0.35s '!' + excited chatter shake, locking onto player's CURRENT tile so sidestepping is fair)
///          -> ParabolicPounce (arc jump while ground shadow slides underneath)
///          -> ScurryWithNotes ("NOTES STOLEN! -2s" + fluttering pixel lecture page) or RecoveryReturn.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class MonkeyHazard : MonoBehaviour
{
    public enum State
    {
        IdleHop,
        Telegraph,
        ParabolicPounce,
        LandingRecovery,
        ScurryWithNotes,
        ReturnHome
    }

    [Header("Sprites")]
    [SerializeField] private Sprite idleSitSprite;
    [SerializeField] private Sprite[] hopFrames = new Sprite[0];
    [SerializeField] private Sprite pounceSprite;
    [SerializeField] private Sprite groundShadowSprite;
    [SerializeField] private Sprite stolenNoteSprite;

    [Header("Arcade State Machine Tuning")]
    [SerializeField] private bool ignoreProfileGate;
    [SerializeField, Min(1f)] private float detectRangeX = 6.4f;
    [SerializeField, Min(0.5f)] private float detectRangeY = 2.8f;
    [SerializeField, Min(0.15f)] private float telegraphSeconds = 0.35f;
    [SerializeField, Min(0.2f)] private float pounceDuration = 0.48f;
    [SerializeField, Min(0.3f)] private float pounceArcHeight = 1.45f;
    [SerializeField, Min(0.1f)] private float landingRecoverySeconds = 0.55f;
    [SerializeField, Min(0.5f)] private float cooldownSeconds = 2.4f;
    [SerializeField, Min(0f)] private float energyCost = 14f;
    [SerializeField, Min(0f)] private float stolenSeconds = 2f;
    [SerializeField] private PrototypeRoad.Segment roadSegment = PrototypeRoad.Segment.Approach;

    private Rigidbody2D body;
    private BoxCollider2D hitTrigger;
    private SpriteRenderer visual;
    private Transform shadowTransform;
    private SpriteRenderer shadowRenderer;
    private Transform noteTransform;
    private SpriteRenderer noteRenderer;

    private Vector2 homeGroundPos;
    private Vector2 pounceStartGroundPos;
    private Vector2 lockedTargetGroundPos;
    private Vector2 scurryDestination;
    private State currentState = State.IdleHop;
    private float stateTimer;
    private float cooldownTimer;
    private float animClock;
    private float currentArcLift;
    private bool stoleNotesThisCycle;
    private bool smart;
    private SpriteRenderer landingMarker;

    public State CurrentState => currentState;
    public bool IgnoreProfileGate => ignoreProfileGate;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.freezeRotation = true;
        hitTrigger = GetComponent<BoxCollider2D>();
        hitTrigger.isTrigger = true;
        visual = GetComponent<SpriteRenderer>();

        homeGroundPos = body.position;
        cooldownTimer = Random.Range(0.2f, 0.9f);
        EnsureChildVisuals();
    }

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            if (groundShadowSprite == null)
                groundShadowSprite = director.ShadowSprite;
            if (stolenNoteSprite == null)
                stolenNoteSprite = director.NotePageSprite;

            smart = director.SmartAttacks;
            if (director.Profile != null)
            {
                telegraphSeconds = director.Profile.monkeyTelegraphSeconds;
                energyCost = director.Profile.monkeyEnergyCost;
                stolenSeconds = director.Profile.monkeyStolenSeconds;
            }
        }

        if (shadowRenderer != null && groundShadowSprite != null)
            shadowRenderer.sprite = groundShadowSprite;
        if (noteRenderer != null && stolenNoteSprite != null)
            noteRenderer.sprite = stolenNoteSprite;
    }

    private void EnsureChildVisuals()
    {
        Transform existingShadow = transform.Find("GroundShadow");
        if (existingShadow == null)
        {
            var go = new GameObject("GroundShadow");
            go.transform.SetParent(transform, false);
            existingShadow = go.transform;
        }
        shadowTransform = existingShadow;
        shadowRenderer = shadowTransform.GetComponent<SpriteRenderer>();
        if (shadowRenderer == null)
            shadowRenderer = shadowTransform.gameObject.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = groundShadowSprite;
        shadowRenderer.color = new Color(0f, 0f, 0f, 0.42f);

        Transform existingNote = transform.Find("StolenLectureNote");
        if (existingNote == null)
        {
            var go = new GameObject("StolenLectureNote");
            go.transform.SetParent(transform, false);
            existingNote = go.transform;
        }
        noteTransform = existingNote;
        noteRenderer = noteTransform.GetComponent<SpriteRenderer>();
        if (noteRenderer == null)
            noteRenderer = noteTransform.gameObject.AddComponent<SpriteRenderer>();
        noteRenderer.sprite = stolenNoteSprite;
        noteTransform.gameObject.SetActive(false);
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
        Vector2 playerPos = player != null ? (Vector2)player.transform.position : homeGroundPos + Vector2.left * 99f;

        switch (currentState)
        {
            case State.IdleHop:
                RunIdleHop(player, playerPos, director);
                break;

            case State.Telegraph:
                RunTelegraph(playerPos);
                break;

            case State.ParabolicPounce:
                RunParabolicPounce();
                break;

            case State.LandingRecovery:
                if (smart && stateTimer < landingRecoverySeconds - 0.12f)
                    hitTrigger.enabled = false;                   // missed: harmless until its next attack
                currentArcLift = 0f;
                if (stateTimer <= 0f)
                    TransitionTo(State.ReturnHome, 1.4f);
                break;

            case State.ScurryWithNotes:
                RunScurryWithNotes(dt);
                break;

            case State.ReturnHome:
                RunReturnHome(dt);
                break;
        }
    }

    private void RunIdleHop(ObjectivePlayer player, Vector2 playerPos, ObstacleDirector director)
    {
        hitTrigger.enabled = !smart || cooldownTimer <= 0f;
        stoleNotesThisCycle = false;
        if (noteTransform != null)
            noteTransform.gameObject.SetActive(false);

        // Playful little idle hops around anchor
        float idleOffset = Mathf.Sin(animClock * 2.6f) * 0.32f;
        currentArcLift = Mathf.Max(0f, Mathf.Sin(animClock * 5.2f)) * 0.12f;
        Vector2 ground = homeGroundPos + new Vector2(idleOffset, 0f);
        body.MovePosition(ground + Vector2.up * currentArcLift);
        visual.flipX = player != null ? playerPos.x < ground.x : Mathf.Cos(animClock * 2.6f) < 0f;

        if (player == null || cooldownTimer > 0f)
            return;

        Vector2 delta = playerPos - ground;
        if (Mathf.Abs(delta.x) <= detectRangeX && Mathf.Abs(delta.y) <= detectRangeY)
        {
            // Lock onto player's CURRENT tile at telegraph start so skilled sidestepping dodges cleanly!
            pounceStartGroundPos = ground;
            if (smart)
            {
                // Aim where the student will be if they keep running. Stopping or changing lane dodges it.
                if (delta.x > 1f)
                    return;                                       // already past: no attacks from behind
                playerPos.x += director.PlayerRunSpeed * (telegraphSeconds + pounceDuration);
            }

            lockedTargetGroundPos = director != null
                ? director.ClampToRoad(playerPos, roadSegment)
                : playerPos;

            visual.flipX = lockedTargetGroundPos.x < pounceStartGroundPos.x;
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxSelect);
            if (director != null)
                director.SpawnAlertBadge(transform, new Vector3(0f, 1.35f, 0f), telegraphSeconds);

            if (smart)
                ShowLandingMarker();
            if (smart)
                hitTrigger.enabled = false;                       // only the landing itself hurts
            TransitionTo(State.Telegraph, telegraphSeconds);
        }
    }

    // Blinking red spot on the road where the monkey is going to land.
    private void ShowLandingMarker()
    {
        if (landingMarker == null)
        {
            landingMarker = new GameObject("Landing Marker").AddComponent<SpriteRenderer>();
            landingMarker.transform.SetParent(transform.parent, false);
            landingMarker.sprite = LandingRing();
            landingMarker.sortingOrder = 12;
        }

        landingMarker.transform.position = lockedTargetGroundPos;
        landingMarker.gameObject.SetActive(true);
    }

    // Small pixel ring (white, tinted red), drawn once and shared by every monkey.
    private static Sprite landingRing;

    private static Sprite LandingRing()
    {
        if (landingRing != null)
            return landingRing;

        const int width = 22, height = 9;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            float dx = (x + 0.5f) / width * 2f - 1f, dy = (y + 0.5f) / height * 2f - 1f;
            float distance = dx * dx + dy * dy;
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, distance > 1f ? 0f : distance > 0.55f ? 1f : 0.35f));
        }

        texture.Apply();
        landingRing = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 12f);
        return landingRing;
    }

    private void RunTelegraph(Vector2 playerPos)
    {
        // Excited jump-chatter wind-up shake on spot while locked target stays committed
        float chatterX = (Mathf.FloorToInt(animClock * 34f) % 2 == 0 ? 1f : -1f) * 0.06f;
        currentArcLift = Mathf.Abs(Mathf.Sin(animClock * 22f)) * 0.16f;
        body.MovePosition(pounceStartGroundPos + new Vector2(chatterX, currentArcLift));
        visual.flipX = lockedTargetGroundPos.x < pounceStartGroundPos.x;

        if (stateTimer <= 0f)
        {
            ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxWhoosh, ObstacleFeedbackBridge.SfxPop);
            hitTrigger.enabled = false; // airborne mid-arc leaps over adjacent lanes cleanly until descent
            TransitionTo(State.ParabolicPounce, pounceDuration);
        }
    }

    private void RunParabolicPounce()
    {
        float t = 1f - Mathf.Clamp01(stateTimer / Mathf.Max(0.05f, pounceDuration));
        Vector2 groundPos = Vector2.Lerp(pounceStartGroundPos, lockedTargetGroundPos, t);
        currentArcLift = Mathf.Sin(t * Mathf.PI) * pounceArcHeight;

        // Re-enable hitbox during descent/landing window
        hitTrigger.enabled = t >= (smart ? 0.8f : 0.58f);
        body.MovePosition(groundPos + Vector2.up * currentArcLift);

        if (stateTimer <= 0f)
        {
            currentArcLift = 0f;
            hitTrigger.enabled = true;
            body.MovePosition(lockedTargetGroundPos);
            if (ObstacleDirector.Instance != null)
                ObstacleDirector.Instance.SpawnBurstParticles(
                    ObstacleDirector.Instance.DustPuffSprite,
                    lockedTargetGroundPos,
                    3,
                    ObstaclePalette.Cream,
                    1.6f,
                    0.28f);
            TransitionTo(State.LandingRecovery, landingRecoverySeconds);
        }
    }

    private void RunScurryWithNotes(float dt)
    {
        currentArcLift = Mathf.Abs(Mathf.Sin(animClock * 18f)) * 0.14f;
        Vector2 currentGround = body.position - Vector2.up * currentArcLift;
        Vector2 nextGround = Vector2.MoveTowards(currentGround, scurryDestination, 5.4f * dt);
        visual.flipX = scurryDestination.x < currentGround.x;
        body.MovePosition(nextGround + Vector2.up * currentArcLift);

        if (stateTimer <= 0f || (nextGround - scurryDestination).sqrMagnitude < 0.04f)
        {
            if (noteTransform != null)
                noteTransform.gameObject.SetActive(false);
            TransitionTo(State.ReturnHome, 1.8f);
        }
    }

    private void RunReturnHome(float dt)
    {
        currentArcLift = Mathf.Abs(Mathf.Sin(animClock * 12f)) * 0.08f;
        Vector2 currentGround = body.position - Vector2.up * currentArcLift;
        Vector2 nextGround = Vector2.MoveTowards(currentGround, homeGroundPos, 3.4f * dt);
        if (Mathf.Abs(homeGroundPos.x - currentGround.x) > 0.02f)
            visual.flipX = homeGroundPos.x < currentGround.x;
        body.MovePosition(nextGround + Vector2.up * currentArcLift);

        if ((nextGround - homeGroundPos).sqrMagnitude < 0.02f || stateTimer <= 0f)
        {
            currentArcLift = 0f;
            body.MovePosition(homeGroundPos);
            cooldownTimer = cooldownSeconds;
            TransitionTo(State.IdleHop, 0f);
        }
    }

    private void LateUpdate()
    {
        if (landingMarker != null && landingMarker.gameObject.activeSelf)
        {
            landingMarker.gameObject.SetActive(currentState == State.Telegraph || currentState == State.ParabolicPounce);
            landingMarker.color = new Color(1f, 0.2f, 0.2f, Mathf.FloorToInt(Time.time * 10f) % 2 == 0 ? 1f : 0.55f);
        }

        Vector2 groundPos = (Vector2)transform.position - Vector2.up * currentArcLift;
        int baseOrder = 50 - Mathf.RoundToInt(groundPos.y * 10f);
        visual.sortingOrder = baseOrder + (currentArcLift > 0.25f ? 6 : 0);

        UpdateAnimationFrame();

        if (shadowTransform != null && shadowRenderer != null)
        {
            shadowRenderer.enabled = shadowRenderer.sprite != null;
            shadowTransform.position = new Vector3(groundPos.x, groundPos.y + 0.04f, 0f);
            float shrink = Mathf.Lerp(1f, 0.58f, Mathf.Clamp01(currentArcLift / Mathf.Max(0.1f, pounceArcHeight)));
            shadowTransform.localScale = new Vector3(shrink, shrink, 1f);
            shadowRenderer.sortingOrder = baseOrder - 2;
        }

        if (noteTransform != null && noteTransform.gameObject.activeSelf && noteRenderer != null)
        {
            float side = visual.flipX ? -0.52f : 0.52f;
            float flutter = Mathf.Sin(Time.time * 18f) * 0.09f;
            noteTransform.localPosition = new Vector3(side, 0.85f + flutter, 0f);
            noteTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 15f) * 14f);
            noteRenderer.sortingOrder = visual.sortingOrder + 2;
        }
    }

    private void UpdateAnimationFrame()
    {
        if (currentState == State.ParabolicPounce && pounceSprite != null)
        {
            visual.sprite = pounceSprite;
            return;
        }

        if ((currentState == State.IdleHop || currentState == State.LandingRecovery) && idleSitSprite != null &&
            currentArcLift < 0.04f)
        {
            visual.sprite = idleSitSprite;
            return;
        }

        if (hopFrames != null && hopFrames.Length > 0)
        {
            float fps = currentState == State.Telegraph || currentState == State.ScurryWithNotes ? 14f : 8f;
            visual.sprite = hopFrames[Mathf.FloorToInt(animClock * fps) % hopFrames.Length];
        }
    }

    private void TransitionTo(State next, float duration)
    {
        currentState = next;
        stateTimer = duration;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryStealNotes(other);
    private void OnTriggerStay2D(Collider2D other) => TryStealNotes(other);

    private void TryStealNotes(Collider2D other)
    {
        if (stoleNotesThisCycle || !hitTrigger.enabled || currentState == State.ScurryWithNotes)
            return;

        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        string popup = stolenSeconds > 0f
            ? $"NOTES STOLEN! -{Mathf.RoundToInt(stolenSeconds)}s"
            : $"-{Mathf.RoundToInt(energyCost)}";

        bool landedHit = director != null
            ? director.TryHitPlayer(energyCost, popup, ObstaclePalette.Orange)
            : ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);

        if (!landedHit)
            return;

        stoleNotesThisCycle = true;
        if (director != null && stolenSeconds > 0f)
            director.StealCountdownTime(stolenSeconds);

        if (noteTransform != null && noteRenderer != null && noteRenderer.sprite != null)
            noteTransform.gameObject.SetActive(true);

        float awayDir = transform.position.x >= player.transform.position.x ? 1f : -1f;
        scurryDestination = homeGroundPos + new Vector2(awayDir * 2.6f, 0.35f);
        hitTrigger.enabled = false;
        cooldownTimer = cooldownSeconds + 1.2f;
        TransitionTo(State.ScurryWithNotes, 1.15f);
    }
}
