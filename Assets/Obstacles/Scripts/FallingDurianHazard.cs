using UnityEngine;

/// <summary>
/// Falling XMUM Campus Durian state machine:
///  ShadowTelegraph (0.75s growing dark pixel shadow on a lane)
///   -> VerticalDrop (0.22s fast vertical drop onto target spot + thud SFX + impact check "DURIAN! -12")
///   -> SingleBounceRollOff (bounces once horizontally in a small arc with spin and rolls off)
///   -> Optional LoopCooldown (for stationary durian-tree demo stations in ObstacleTest.unity).
/// </summary>
[DisallowMultipleComponent]
public sealed class FallingDurianHazard : MonoBehaviour
{
    public enum State
    {
        ShadowTelegraph,
        VerticalDrop,
        SingleBounceRollOff,
        LoopCooldown
    }

    [Header("Sprites")]
    [SerializeField] private Sprite durianSprite;
    [SerializeField] private Sprite shadowSprite;

    [Header("Durian Drop Tuning")]
    [SerializeField] private bool loopInPlace;
    [SerializeField, Min(0.5f)] private float loopIntervalSeconds = 2.6f;
    [SerializeField, Min(0.25f)] private float telegraphSeconds = 0.75f;
    [SerializeField, Min(0.1f)] private float dropDurationSeconds = 0.22f;
    [SerializeField, Min(2f)] private float dropStartHeight = 8.2f;
    [SerializeField, Min(0.2f)] private float bounceDurationSeconds = 0.68f;
    [SerializeField, Min(0f)] private float energyCost = 12f;
    [SerializeField] private Vector2 impactRadius = new Vector2(0.78f, 0.52f);

    private Transform fruitTransform;
    private SpriteRenderer fruitRenderer;
    private Transform shadowTransform;
    private SpriteRenderer shadowRenderer;

    private Vector2 targetSpot;
    private Vector2 bounceEndSpot;
    private State currentState = State.ShadowTelegraph;
    private float stateTimer;
    private bool hitAppliedThisDrop;
    private SpriteRenderer dropMarker;

    public State CurrentState => currentState;

    public void ConfigureDrop(
        Vector2 landingSpot,
        Sprite fruit,
        Sprite shadow,
        float shadowTelegraph,
        float damageCost,
        bool repeatInPlace = false)
    {
        targetSpot = landingSpot;
        transform.position = landingSpot;
        durianSprite = fruit;
        shadowSprite = shadow;
        telegraphSeconds = Mathf.Max(0.25f, shadowTelegraph);
        energyCost = damageCost;
        loopInPlace = repeatInPlace;

        EnsureVisuals();
        BeginTelegraph();
    }

    private void Awake()
    {
        targetSpot = transform.position;
        EnsureVisuals();
    }

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            if (shadowSprite == null)
                shadowSprite = director.ShadowSprite;
            if (director.Profile != null)
            {
                telegraphSeconds = director.Profile.durianShadowTelegraphSeconds;
                energyCost = director.Profile.durianEnergyCost;
            }
        }

        EnsureVisuals();
        BeginTelegraph();
    }

    private void EnsureVisuals()
    {
        Transform existingShadow = transform.Find("DurianShadow");
        if (existingShadow == null)
        {
            var go = new GameObject("DurianShadow");
            go.transform.SetParent(transform, false);
            existingShadow = go.transform;
        }
        shadowTransform = existingShadow;
        shadowRenderer = shadowTransform.GetComponent<SpriteRenderer>();
        if (shadowRenderer == null)
            shadowRenderer = shadowTransform.gameObject.AddComponent<SpriteRenderer>();
        if (shadowSprite != null)
            shadowRenderer.sprite = shadowSprite;
        shadowRenderer.sortingOrder = 12;

        Transform existingFruit = transform.Find("DurianFruit");
        if (existingFruit == null)
        {
            var go = new GameObject("DurianFruit");
            go.transform.SetParent(transform, false);
            existingFruit = go.transform;
        }
        fruitTransform = existingFruit;
        fruitRenderer = fruitTransform.GetComponent<SpriteRenderer>();
        if (fruitRenderer == null)
            fruitRenderer = fruitTransform.gameObject.AddComponent<SpriteRenderer>();
        if (durianSprite != null)
            fruitRenderer.sprite = durianSprite;
        fruitRenderer.sortingOrder = 125;
    }

    private void BeginTelegraph()
    {
        hitAppliedThisDrop = false;
        transform.position = targetSpot;
        currentState = State.ShadowTelegraph;
        stateTimer = telegraphSeconds;

        if (fruitRenderer != null)
        {
            fruitRenderer.enabled = false;
            fruitRenderer.color = Color.white;
        }
        if (fruitTransform != null)
        {
            fruitTransform.localPosition = Vector3.up * dropStartHeight;
            fruitTransform.localRotation = Quaternion.identity;
        }
        if (shadowRenderer != null)
        {
            shadowRenderer.enabled = true;
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.35f);
        }
        if (shadowTransform != null)
        {
            shadowTransform.localPosition = Vector3.zero;
            shadowTransform.localScale = Vector3.one * 0.28f;
        }
        if (ObstacleDirector.Instance != null && ObstacleDirector.Instance.SmartAttacks)
            HazardWarningRing.Show(ref dropMarker, transform, targetSpot);
    }

    private void Update()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && !director.IsPlaying)
            return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        float dt = Time.deltaTime;
        stateTimer += 0f;
        stateTimer -= dt;
        HazardWarningRing.Refresh(dropMarker, currentState == State.ShadowTelegraph || currentState == State.VerticalDrop);

        switch (currentState)
        {
            case State.ShadowTelegraph:
                UpdateTelegraph();
                break;

            case State.VerticalDrop:
                UpdateVerticalDrop();
                break;

            case State.SingleBounceRollOff:
                UpdateBounceRollOff();
                break;

            case State.LoopCooldown:
                if (stateTimer <= 0f)
                    BeginTelegraph();
                break;
        }
    }

    private void UpdateTelegraph()
    {
        float progress = 1f - Mathf.Clamp01(stateTimer / Mathf.Max(0.05f, telegraphSeconds));
        if (shadowTransform != null)
            shadowTransform.localScale = Vector3.one * Mathf.Lerp(0.26f, 1.08f, progress);

        if (shadowRenderer != null)
        {
            bool flashDanger = stateTimer <= 0.22f && Mathf.FloorToInt(stateTimer * 24f) % 2 == 0;
            shadowRenderer.color = flashDanger
                ? new Color(0.85f, 0.2f, 0.2f, 0.65f)
                : new Color(0f, 0f, 0f, Mathf.Lerp(0.28f, 0.58f, progress));
        }

        if (stateTimer <= 0f)
        {
            if (fruitRenderer != null)
                fruitRenderer.enabled = true;
            currentState = State.VerticalDrop;
            stateTimer = dropDurationSeconds;
        }
    }

    private void UpdateVerticalDrop()
    {
        float progress = 1f - Mathf.Clamp01(stateTimer / Mathf.Max(0.05f, dropDurationSeconds));
        float height = Mathf.Lerp(dropStartHeight, 0f, progress * progress);
        if (fruitTransform != null)
            fruitTransform.localPosition = Vector3.up * height;

        if (stateTimer <= 0f)
            OnDurianImpact();
    }

    private void OnDurianImpact()
    {
        if (fruitTransform != null)
            fruitTransform.localPosition = Vector3.zero;

        ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxPop);

        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            director.SpawnBurstParticles(director.DustPuffSprite, targetSpot, 4, ObstaclePalette.DurianShell, 2.2f, 0.32f);
        }

        CheckLandingDamage(director);

        float rollDir = Random.value < 0.5f ? -1f : 1f;
        bounceEndSpot = new Vector2(rollDir * 1.45f, -0.38f);
        currentState = State.SingleBounceRollOff;
        stateTimer = bounceDurationSeconds;
    }

    private void CheckLandingDamage(ObstacleDirector director)
    {
        if (hitAppliedThisDrop)
            return;

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        if (player == null)
            return;

        Vector2 offset = (Vector2)player.transform.position - targetSpot;
        if (Mathf.Abs(offset.x) <= impactRadius.x && Mathf.Abs(offset.y) <= impactRadius.y)
        {
            hitAppliedThisDrop = true;
            string label = $"DURIAN! -{Mathf.RoundToInt(energyCost)}";
            if (director != null)
                director.TryHitPlayer(energyCost, label, ObstaclePalette.Yellow);
            else
                ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);
        }
    }

    private void UpdateBounceRollOff()
    {
        float t = 1f - Mathf.Clamp01(stateTimer / Mathf.Max(0.05f, bounceDurationSeconds));
        Vector2 localGround = Vector2.Lerp(Vector2.zero, bounceEndSpot, t);
        float hop = Mathf.Sin(Mathf.Clamp01(t / 0.65f) * Mathf.PI) * 0.62f * (t < 0.65f ? 1f : 0f);

        if (fruitTransform != null)
        {
            fruitTransform.localPosition = new Vector3(localGround.x, localGround.y + hop, 0f);
            fruitTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(bounceEndSpot.x) * t * 280f);
        }

        if (shadowTransform != null)
        {
            shadowTransform.localPosition = new Vector3(localGround.x, localGround.y, 0f);
            shadowTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 0.5f, t);
        }

        if (fruitRenderer != null && t > 0.65f)
        {
            float alpha = 1f - (t - 0.65f) / 0.35f;
            fruitRenderer.color = new Color(1f, 1f, 1f, alpha);
            if (shadowRenderer != null)
                shadowRenderer.color = new Color(0f, 0f, 0f, 0.4f * alpha);
        }

        if (stateTimer <= 0f)
        {
            if (loopInPlace)
            {
                if (fruitRenderer != null)
                    fruitRenderer.enabled = false;
                if (shadowRenderer != null)
                    shadowRenderer.enabled = false;
                currentState = State.LoopCooldown;
                stateTimer = loopIntervalSeconds;
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
