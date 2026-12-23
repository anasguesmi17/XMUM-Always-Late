using UnityEngine;

/// <summary>
/// Level 2 Hydroplane Puddle Hazard:
/// Shimmering rain puddle on XMUM brick pavers. Stepping into it sprays pixel water droplets,
/// pops "SLIP!", and triggers a 1.2s momentum hydroplane slide + 35% speed drag (0.65x speed)
/// forcing smart lane changes without unfair stunlock or instant energy death.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class SlipperyPuddle : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private Sprite[] shimmerFrames = new Sprite[0];
    [SerializeField] private Sprite splashDropSprite;

    [Header("Hydroplane Tuning")]
    [SerializeField] private bool ignoreProfileGate;
    [SerializeField, Min(0.2f)] private float slideDurationSeconds = 1.2f;
    [SerializeField, Range(0.3f, 0.95f)] private float speedMultiplier = 0.65f;
    [SerializeField, Min(0.4f)] private float retriggerCooldownSeconds = 1.8f;

    private SpriteRenderer visual;
    private float animClock;
    private float cooldownUntil;

    public bool IgnoreProfileGate => ignoreProfileGate;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        visual.sortingOrder = -22; // Flat on road surface beneath student's feet
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        animClock = Random.Range(0f, 3f);
    }

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            if (splashDropSprite == null)
                splashDropSprite = director.WaterDropSprite;
            if (director.Profile != null)
            {
                slideDurationSeconds = director.Profile.puddleSlideDuration;
                speedMultiplier = director.Profile.puddleSpeedMultiplier;
            }
        }
    }

    private void Update()
    {
        animClock += Time.deltaTime;
        if (shimmerFrames != null && shimmerFrames.Length > 0)
            visual.sprite = shimmerFrames[Mathf.FloorToInt(animClock * 2.5f) % shimmerFrames.Length];
    }

    private void OnTriggerEnter2D(Collider2D other) => TryTriggerSlip(other);
    private void OnTriggerStay2D(Collider2D other) => TryTriggerSlip(other);

    private void TryTriggerSlip(Collider2D other)
    {
        if (Time.time < cooldownUntil)
            return;

        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        if (!ObstacleFeedbackBridge.TryApplyHydroplane(player, speedMultiplier, slideDurationSeconds))
            return;

        cooldownUntil = Time.time + retriggerCooldownSeconds;
        ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxPuddleSplash, ObstacleFeedbackBridge.SfxPop);

        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null)
        {
            director.SpawnPopup(player.transform.position + Vector3.up * 2.0f, "SLIP!", ObstaclePalette.RainLight, 0.85f, 3.6f, player.transform);
            Sprite drop = splashDropSprite != null ? splashDropSprite : director.WaterDropSprite;
            director.SpawnBurstParticles(drop, player.transform.position + Vector3.up * 0.12f, 6, ObstaclePalette.PuddleHighlight, 2.8f, 0.35f);
        }
    }
}
