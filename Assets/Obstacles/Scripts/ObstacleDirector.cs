using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Scene-level coordinator in Assets/Obstacles/ (replacing Assets/UI/Scripts/Gameplay/RetroLevelDirector).
/// Manages active ObstacleLevelProfile gating, shared world-space retro popups, '!' alert badges,
/// red hit flashes, monkey lecture-note time theft (-2s), and 3-second green snake venom DoT.
/// </summary>
[DisallowMultipleComponent]
public sealed class ObstacleDirector : MonoBehaviour
{
    public static ObstacleDirector Instance { get; private set; }

    [Header("Core References")]
    [SerializeField] private ObstacleLevelProfile profile;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ObjectivePlayer player;
    [SerializeField] private PrototypeRoad road;
    [SerializeField] private TMP_FontAsset pixelFont;

    [Header("Route Bounds")]
    [SerializeField] private Vector2 laneBounds = new Vector2(-2.85f, 0.25f);
    [SerializeField] private float safeFinishBuffer = 6f;
    [SerializeField] private float fallbackFinishX = 185f;

    [Header("Shared Telegraph & Spawner Art")]
    [SerializeField] private Sprite alertBadgeSprite;
    [SerializeField] private Sprite laneArrowSprite;
    [SerializeField] private Sprite shadowSprite;
    [SerializeField] private Sprite dustPuffSprite;
    [SerializeField] private Sprite notePageSprite;
    [SerializeField] private Sprite waterDropSprite;

    [Header("Optional Managed Subsystems")]
    [SerializeField] private FallingDurianSpawner durianSpawner;
    [SerializeField] private OncomingScooterSpawner scooterSpawner;
    [SerializeField] private SecurityBuggySpawner buggySpawner;
    [SerializeField] private RetroWeatherController weatherController;

    private PlayerEnergy playerEnergy;
    private SpriteRenderer playerSprite;
    private Coroutine hitFlashRoutine;
    private Coroutine venomRoutine;

    public ObstacleLevelProfile Profile => profile;
    public GameManager Manager => gameManager != null ? gameManager : GameManager.Instance;
    public ObjectivePlayer Player => ResolvePlayer();
    public PlayerEnergy Energy => ResolveEnergy();
    public PrototypeRoad Road => road;
    public Vector2 LaneBounds => profile != null ? profile.defaultLaneBounds : laneBounds;
    public Sprite AlertBadgeSprite => alertBadgeSprite;
    public Sprite LaneArrowSprite => laneArrowSprite;
    public Sprite ShadowSprite => shadowSprite;
    public Sprite DustPuffSprite => dustPuffSprite;
    public Sprite NotePageSprite => notePageSprite;
    public Sprite WaterDropSprite => waterDropSprite;

    public bool IsPlaying
    {
        get
        {
            GameManager gm = Manager;
            return gm == null || gm.CurrentState == GameManager.GameState.Playing;
        }
    }

    /// <summary>True while a Level 3 set piece (rolling durians, Monkey King) runs; the random spawners wait.</summary>
    public bool SetPieceActive { get; set; }

    public bool SmartAttacks => profile != null && profile.smartAttacks;

    /// <summary>How fast the student is running along the road right now (smart attacks aim with this).</summary>
    public float PlayerRunSpeed
    {
        get
        {
            ObjectivePlayer p = Player;
            return p != null && p.TryGetComponent(out Rigidbody2D playerBody) ? playerBody.velocity.x : 0f;
        }
    }

    public float FinishX => road != null ? road.Finish : fallbackFinishX;

    public bool IsNearFinish
    {
        get
        {
            ObjectivePlayer p = Player;
            return p != null && p.transform.position.x >= FinishX - safeFinishBuffer;
        }
    }

    public bool IsPastRandomSpawnerCutoff(float worldX)
    {
        return profile != null && profile.randomSpawnerCutoffX > 0f && worldX >= profile.randomSpawnerCutoffX;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
            Destroy(Instance.gameObject);

        Instance = this;
        if (gameManager == null)
            gameManager = GameManager.Instance != null ? GameManager.Instance : FindObjectOfType<GameManager>();
        if (road == null)
            road = FindObjectOfType<PrototypeRoad>();
        if (buggySpawner == null)
            buggySpawner = GetComponent<SecurityBuggySpawner>();
        ResolvePlayer();
        ApplyProfileGates();
    }

    private void Start()
    {
        if (gameManager == null)
            gameManager = GameManager.Instance != null ? GameManager.Instance : FindObjectOfType<GameManager>();
        ResolvePlayer();
        ApplyProfileGates();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetProfile(ObstacleLevelProfile newProfile)
    {
        profile = newProfile;
        if (profile != null)
            laneBounds = profile.defaultLaneBounds;
        ApplyProfileGates();
    }

    public void ApplyProfileGates()
    {
        if (profile == null)
            return;

        laneBounds = profile.defaultLaneBounds;

        if (durianSpawner != null)
            durianSpawner.SetSpawnerEnabled(profile.enableFallingDurians);

        if (scooterSpawner != null)
            scooterSpawner.SetSpawnerEnabled(profile.enableOncomingScooters);

        if (buggySpawner != null)
            buggySpawner.SetSpawnerEnabled(profile.enableSecurityBuggy);

        if (weatherController != null)
            weatherController.SetRainActive(profile.enableTropicalRain);

        foreach (MonkeyHazard monkey in FindObjectsOfType<MonkeyHazard>(true))
            if (!monkey.IgnoreProfileGate)
                monkey.gameObject.SetActive(profile.enableMonkeys);

        foreach (LizardHazard lizard in FindObjectsOfType<LizardHazard>(true))
            if (!lizard.IgnoreProfileGate)
                lizard.gameObject.SetActive(profile.enableLizards);

        foreach (FurongGooseFamilyHazard goose in FindObjectsOfType<FurongGooseFamilyHazard>(true))
            if (!goose.IgnoreProfileGate)
                goose.gameObject.SetActive(profile.enableFurongGeese);

        foreach (BushSnakeHazard snake in FindObjectsOfType<BushSnakeHazard>(true))
            if (!snake.IgnoreProfileGate)
                snake.gameObject.SetActive(profile.enableBushSnakes);

        foreach (SlipperyPuddle puddle in FindObjectsOfType<SlipperyPuddle>(true))
            if (!puddle.IgnoreProfileGate)
                puddle.gameObject.SetActive(profile.enableSlipperyPuddles);
    }

    public float GetRoadElevation(PrototypeRoad.Segment segment, float worldX)
    {
        return road != null ? road.Elevation(segment, worldX) : 0f;
    }

    /// <summary>Height above the road centre line, so lanes compare correctly on the uphill road too.</summary>
    public float LaneOffset(PrototypeRoad.Segment segment, Vector2 worldPos) =>
        worldPos.y - GetRoadElevation(segment, worldPos.x);

    /// <summary>Where someone ends up after running along the road in the same lane (follows the slope).</summary>
    public Vector2 AlongRoad(PrototypeRoad.Segment segment, Vector2 worldPos, float distanceX)
    {
        float x = worldPos.x + distanceX;
        return new Vector2(x, GetRoadElevation(segment, x) + LaneOffset(segment, worldPos));
    }

    /// <summary>At the Level 3 fork, stepping down picks the D5 road, so nothing should force a dodge there.</summary>
    public bool NearJunction
    {
        get
        {
            ObjectivePlayer p = Player;
            return road != null && p != null &&
                (road.AtJunction(p.transform.position.x) || road.AtJunction(p.transform.position.x + 8f));
        }
    }

    public Vector2 ClampToRoad(Vector2 worldPos, PrototypeRoad.Segment segment = PrototypeRoad.Segment.Approach)
    {
        Vector2 lanes = LaneBounds;
        float elev = GetRoadElevation(segment, worldPos.x);
        float laneOffset = Mathf.Clamp(worldPos.y - elev, lanes.x, lanes.y);
        return new Vector2(worldPos.x, elev + laneOffset);
    }

    /// <summary>
    /// Applies a hazard hit with retro SFX, floating pixel popup, and red sprite hit-flash.
    /// </summary>
    public bool TryHitPlayer(
        float energyCost,
        string popupText,
        Color popupColor,
        string preferredSfx = ObstacleFeedbackBridge.SfxWarning)
    {
        ObjectivePlayer target = Player;
        if (target == null || !ObstacleFeedbackBridge.TryApplyPlayerHit(target, energyCost))
            return false;

        ObstacleFeedbackBridge.PlaySfx(preferredSfx, ObstacleFeedbackBridge.SfxWarning);
        if (!string.IsNullOrEmpty(popupText))
            SpawnPopup(target.transform.position + Vector3.up * 2.15f, popupText, popupColor, 0.95f, 3.8f);

        TriggerHitFlash();
        return true;
    }

    /// <summary>
    /// Deducts seconds from CountdownTimer when a monkey snatches lecture notes ("NOTES STOLEN! -2s").
    /// </summary>
    public void StealCountdownTime(float seconds)
    {
        if (seconds > 0f)
            ChangeCountdown(-seconds);
    }

    /// <summary>Gives seconds back, e.g. for the exam notes in Level 3.</summary>
    public void AddCountdownTime(float seconds)
    {
        if (seconds > 0f)
            ChangeCountdown(seconds);
    }

    private void ChangeCountdown(float seconds)
    {
        GameManager gm = Manager;
        CountdownTimer timer = gm != null ? gm.Timer : null;
        if (timer == null)
            return;

        bool wasRunning = timer.IsTimerRunning;
        float nextRemaining = Mathf.Max(1f, timer.RemainingTime + seconds);
        timer.ResetTimer(nextRemaining);
        if (wasRunning && IsPlaying)
            timer.StartTimer();
    }

    /// <summary>
    /// Applies 3-second green VENOM! energy drain over time after a BushSnakeHazard lunge strike.
    /// </summary>
    public void ApplyVenom(float totalEnergyDrain, float durationSeconds)
    {
        PlayerEnergy energy = Energy;
        if (energy == null || totalEnergyDrain <= 0f || durationSeconds <= 0f)
            return;

        if (venomRoutine != null)
            StopCoroutine(venomRoutine);
        venomRoutine = StartCoroutine(RunVenomDoT(energy, totalEnergyDrain, durationSeconds));
    }

    public GameObject SpawnAlertBadge(Transform anchor, Vector3 localOffset, float durationSeconds)
    {
        if (anchor == null)
            return null;

        if (alertBadgeSprite == null)
        {
            SpawnPopup(anchor.position + localOffset, "!", ObstaclePalette.Yellow, durationSeconds, 4.6f, anchor);
            return null;
        }

        var badge = new GameObject("Telegraph Alert (!)");
        badge.transform.SetParent(anchor, false);
        badge.transform.localPosition = localOffset;
        var renderer = badge.AddComponent<SpriteRenderer>();
        renderer.sprite = alertBadgeSprite;
        renderer.sortingOrder = 295;
        StartCoroutine(AnimateAlertBadge(badge.transform, renderer, durationSeconds));
        return badge;
    }

    public void SpawnBurstParticles(Sprite particleSprite, Vector3 worldOrigin, int count, Color tint, float speed = 2.4f, float lifetime = 0.38f)
    {
        if (particleSprite == null || count <= 0)
            return;

        for (int i = 0; i < count; i++)
        {
            float angle = Mathf.Lerp(25f, 155f, count == 1 ? 0.5f : (float)i / (count - 1)) * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * Random.Range(0.75f, 1.25f));
            StartCoroutine(AnimateParticle(particleSprite, worldOrigin, velocity, tint, lifetime));
        }
    }

    public TextMeshPro SpawnPopup(
        Vector3 worldPosition,
        string message,
        Color color,
        float durationSeconds = 0.9f,
        float fontSize = 3.8f,
        Transform followTarget = null)
    {
        var popupObj = new GameObject("Obstacle Popup (" + message + ")");
        popupObj.transform.position = worldPosition;

        var label = popupObj.AddComponent<TextMeshPro>();
        if (pixelFont != null)
            label.font = pixelFont;
        label.text = message;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.outlineWidth = 0.24f;
        label.outlineColor = ObstaclePalette.Ink;
        label.rectTransform.sizeDelta = new Vector2(9f, 1.5f);

        MeshRenderer meshRenderer = label.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
            meshRenderer.sortingOrder = 310;

        Vector3 followOffset = followTarget != null ? worldPosition - followTarget.position : Vector3.zero;
        StartCoroutine(AnimatePopup(label, durationSeconds, followTarget, followOffset));
        return label;
    }

    private ObjectivePlayer ResolvePlayer()
    {
        if (player == null)
            player = FindObjectOfType<ObjectivePlayer>();

        if (player != null)
        {
            if (playerEnergy == null)
                playerEnergy = player.GetComponent<PlayerEnergy>();
            if (playerSprite == null)
                playerSprite = player.GetComponentInChildren<SpriteRenderer>();
        }

        return player;
    }

    private PlayerEnergy ResolveEnergy()
    {
        if (playerEnergy == null)
            ResolvePlayer();
        return playerEnergy;
    }

    private void TriggerHitFlash()
    {
        ResolvePlayer();
        if (playerSprite == null)
            return;

        if (hitFlashRoutine != null)
            StopCoroutine(hitFlashRoutine);
        hitFlashRoutine = StartCoroutine(RunHitFlash());
    }

    private IEnumerator RunHitFlash()
    {
        for (int i = 0; i < 6 && playerSprite != null; i++)
        {
            playerSprite.color = i % 2 == 0 ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white;
            yield return new WaitForSeconds(0.08f);
        }

        if (playerSprite != null && venomRoutine == null)
            playerSprite.color = Color.white;
        hitFlashRoutine = null;
    }

    private IEnumerator RunVenomDoT(PlayerEnergy energy, float totalDrain, float duration)
    {
        float elapsed = 0f;
        float drainPerSecond = totalDrain / duration;
        while (elapsed < duration && energy != null)
        {
            if (IsPlaying)
            {
                energy.Drain(drainPerSecond * Time.deltaTime);
                if (playerSprite != null && hitFlashRoutine == null)
                {
                    float pulse = Mathf.PingPong(elapsed * 5f, 1f);
                    playerSprite.color = Color.Lerp(Color.white, ObstaclePalette.VenomGreen, pulse * 0.75f);
                }

                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        if (playerSprite != null)
            playerSprite.color = Color.white;
        venomRoutine = null;
    }

    private IEnumerator AnimateAlertBadge(Transform badge, SpriteRenderer renderer, float duration)
    {
        Vector3 baseLocal = badge != null ? badge.localPosition : Vector3.zero;
        float elapsed = 0f;
        while (elapsed < duration && badge != null)
        {
            if (IsPlaying)
            {
                elapsed += Time.deltaTime;
                float hop = Mathf.Sin(Mathf.Clamp01(elapsed / 0.14f) * Mathf.PI) * 0.18f;
                badge.localPosition = baseLocal + Vector3.up * hop;
                if (renderer != null)
                    renderer.enabled = Mathf.FloorToInt(elapsed * 18f) % 4 != 3;
            }

            yield return null;
        }

        if (badge != null)
            Destroy(badge.gameObject);
    }

    private IEnumerator AnimateParticle(Sprite sprite, Vector3 start, Vector2 velocity, Color tint, float lifetime)
    {
        var go = new GameObject("Hazard FX Pixel");
        go.transform.position = start;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = tint;
        sr.sortingOrder = 160;

        float elapsed = 0f;
        Vector3 pos = start;
        while (elapsed < lifetime && go != null)
        {
            if (IsPlaying)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                velocity.y -= 7.5f * dt;
                pos += (Vector3)(velocity * dt);
                go.transform.position = pos;
                Color c = tint;
                c.a = tint.a * (1f - elapsed / lifetime);
                sr.color = c;
            }

            yield return null;
        }

        if (go != null)
            Destroy(go);
    }

    private IEnumerator AnimatePopup(TextMeshPro label, float duration, Transform follow, Vector3 followOffset)
    {
        Vector3 start = label != null ? label.transform.position : Vector3.zero;
        Color baseColor = label != null ? label.color : Color.white;
        float elapsed = 0f;

        while (elapsed < duration && label != null)
        {
            float t = elapsed / Mathf.Max(0.05f, duration);
            Vector3 anchor = follow != null ? follow.position + followOffset : start;
            label.transform.position = anchor + Vector3.up * (t * 0.85f);
            float scale = t < 0.16f ? Mathf.Lerp(0.55f, 1.12f, t / 0.16f) : 1f;
            label.transform.localScale = Vector3.one * scale;
            label.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - t * t);

            if (IsPlaying)
                elapsed += Time.deltaTime;
            yield return null;
        }

        if (label != null)
            Destroy(label.gameObject);
    }
}
