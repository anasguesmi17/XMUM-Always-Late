using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Member 2 - main movement controller for the XMUM student.
///
/// * On a level with a <see cref="PrototypeRoad"/> it moves along the 3-lane road with
///   PrototypeRoad.Step(), so lane clamping, the Level 3 uphill road and the
///   E / Down "D5 Parking" detour behave exactly like TestPlayerMovement.
/// * Without a road (PlayerTest.unity) it uses free 2D movement inside <see cref="freeBounds"/>.
/// * LeftShift = sprint burst (extra energy drain), Space = breathe (faster recovery),
///   Dizzy = slower, Collapsed = locked until PlayerEnergy lets the student stand up.
/// * Riding starts when GameManager.HasScooter becomes true (see ScooterController / PrototypeScooter).
///
/// If the old TestPlayerMovement is on the same object (it is, in every level), it is switched off
/// and kept in sync through <see cref="LegacyMovementBridge"/>, so the HUD, obstacles, traffic and
/// camera that still look for TestPlayerMovement keep working without editing their files.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerEnergy))]
public sealed class PlayerController : MonoBehaviour
{
    [Header("References (filled automatically when empty)")]
    [SerializeField] private GameManager manager;
    [SerializeField] private PrototypeRoad road;
    [SerializeField] private PlayerAnimationController animationController;
    [SerializeField] private PlayerCameraController cameraController;

    [Header("Speed (world units per second)")]
    [SerializeField, Min(0f)] private float walkSpeed = 5.5f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.45f;
    [SerializeField, Min(0f)] private float scooterSpeed = 13f;
    [SerializeField, Range(0f, 1f)] private float laneSpeed = 0.52f;
    [Tooltip("Seconds to reach full lane-change speed, so the student glides between lanes. 0 = instant.")]
    [SerializeField, Range(0f, 0.3f)] private float laneEaseTime = 0.12f;
    [SerializeField, Range(0.1f, 1f)] private float uphillOnFootMultiplier = 0.8f;
    [Tooltip("Use speed / scooterSpeed / laneSpeed from the level's TestPlayerMovement so level balance is unchanged.")]
    [SerializeField] private bool useLevelTuning = true;

    [Header("Stamina")]
    [SerializeField, Min(0f)] private float sprintEnergyDrain = 6f;
    [SerializeField, Min(0f)] private float breathingBonusRecovery = 6f;

    [Header("Hit feedback")]
    [SerializeField, Min(0f)] private float invulnerabilityTime = 0.85f;
    [SerializeField, Min(0f)] private float recoveryProtection = 1.6f;
    [SerializeField, Range(0f, 1f)] private float hitShake = 0.45f;

    [Header("Free movement (scenes without a PrototypeRoad)")]
    [SerializeField] private Rect freeBounds = new Rect(-12f, -2.85f, 30f, 3.1f);

    [Header("Keys")]
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode breatheKey = KeyCode.Space;
    [SerializeField] private KeyCode detourKey = KeyCode.E;

    private struct SpeedModifier
    {
        public float multiplier;
        public float until;
    }

    private readonly List<SpeedModifier> modifiers = new List<SpeedModifier>();
    private Rigidbody2D body;
    private PlayerEnergy energy;
    private SpriteRenderer visual;
    private LegacyMovementBridge legacy;
    private PrototypeRoad.Segment segment;
    private Vector2 input;
    private bool parkingRequested;
    private bool sprinting;
    private bool breathingKey;
    private float easedLaneInput;
    private bool wasCollapsed;
    private float protectedUntil;
    private float lastLegacyProtection;

    /// <summary>Raised after a hazard hit is accepted (argument = energy cost).</summary>
    public event Action<float> HazardHit;

    public PrototypeRoad.Segment Segment => segment;
    public bool ParkingRequested => parkingRequested;
    public float HorizontalMotion => body != null ? body.velocity.x : 0f;
    public Vector2 MoveInput => input;
    public bool IsPlaying => Manager != null && Manager.CurrentState == GameManager.GameState.Playing;
    public bool IsRiding => Manager != null && Manager.HasScooter;
    public bool IsMoving => energy != null && energy.IsMoving;
    public bool IsSprinting => sprinting;
    public bool IsCollapsed => energy != null && energy.CurrentCondition == PlayerEnergy.Condition.Collapsed;
    public bool IsDizzy => energy != null && energy.CurrentCondition == PlayerEnergy.Condition.Dizzy;
    /// <summary>True while the student is visibly catching breath (Space held while standing, or while collapsed).</summary>
    public bool IsBreathing => breathingKey && (!IsMoving || IsCollapsed);
    public bool IsInvulnerable => Time.time < ProtectedUntil;
    public float SpeedMultiplier => CurrentModifier();
    public float CurrentTravelSpeed => IsRiding ? scooterSpeed : walkSpeed * (sprinting ? sprintMultiplier : 1f);
    public PrototypeRoad Road => road;
    public PlayerEnergy Energy => energy;

    private GameManager Manager => manager != null ? manager : GameManager.Instance;
    private float ProtectedUntil => Mathf.Max(protectedUntil, legacy != null ? legacy.ProtectedUntil : 0f);

    private void Reset()
    {
        animationController = GetComponent<PlayerAnimationController>();
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        energy = GetComponent<PlayerEnergy>();
        visual = GetComponent<SpriteRenderer>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        legacy = LegacyMovementBridge.TryCreate(gameObject);
        if (legacy != null)
        {
            legacy.Disable();
            if (manager == null) manager = legacy.Manager;
            if (road == null) road = legacy.Road;
            if (useLevelTuning)
            {
                walkSpeed = legacy.ReadFloat("speed", walkSpeed);
                scooterSpeed = legacy.ReadFloat("scooterSpeed", scooterSpeed);
                laneSpeed = legacy.ReadFloat("laneSpeed", laneSpeed);
            }

            lastLegacyProtection = legacy.ProtectedUntil;
        }

        if (animationController == null) animationController = GetComponent<PlayerAnimationController>();
        energy.ConditionChanged += OnConditionChanged;
    }

    private void Start()
    {
        if (manager == null) manager = GameManager.Instance;
        legacy?.EnsureManager(Manager);
        if (cameraController == null) cameraController = PlayerCameraController.ForMainCamera();
    }

    private void OnDestroy()
    {
        if (energy != null)
            energy.ConditionChanged -= OnConditionChanged;
    }

    private void OnDisable()
    {
        if (body != null) body.velocity = Vector2.zero;
        if (energy != null)
        {
            energy.IsMoving = false;
            energy.IsBreathing = false;
        }
    }

    private void Update()
    {
        bool playing = IsPlaying;
        input = playing
            ? Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f)
            : Vector2.zero;

        UpdateDetourRequest(playing);

        bool wantsToMove = input.sqrMagnitude > 0.01f;
        sprinting = playing && wantsToMove && Input.GetKey(sprintKey) && !IsRiding &&
                    energy.CurrentCondition == PlayerEnergy.Condition.Normal;
        breathingKey = playing && Input.GetKey(breatheKey) && !IsRiding;

        // PlayerEnergy speeds up recovery while collapsed when IsBreathing is true.
        energy.IsBreathing = breathingKey;
        if (breathingKey && !wantsToMove && !IsCollapsed)
            energy.Restore(breathingBonusRecovery * Time.deltaTime);
        if (sprinting)
            energy.Drain(sprintEnergyDrain * Time.deltaTime);

        if (!playing)
        {
            body.velocity = Vector2.zero;
            energy.IsMoving = false;
        }

        if (visual != null)
        {
            if (Mathf.Abs(input.x) > 0.01f && !IsCollapsed)
                visual.flipX = input.x < 0f;

            // Same depth rule as TestPlayerMovement: lower lanes draw in front.
            float lane = road != null ? road.LaneOffset(segment, transform.position) : transform.position.y;
            visual.sortingOrder = 50 - Mathf.RoundToInt(lane * 10f);
        }

        DetectLegacyHits();
    }

    private void FixedUpdate()
    {
        if (!IsPlaying || IsCollapsed)
        {
            easedLaneInput = 0f;
            body.velocity = Vector2.zero;
            energy.IsMoving = false;
            Mirror();
            return;
        }

        float speed = CurrentTravelSpeed * CurrentModifier();
        if (IsDizzy)
            speed *= Manager != null && Manager.Settings != null ? Manager.Settings.dizzyMovementMultiplier : 0.55f;
        if (road != null && !IsRiding && segment == PrototypeRoad.Segment.Exam && body.position.x < road.HillEnd)
            speed *= uphillOnFootMultiplier;

        // Only the lane change is eased. Forward speed and the top lane speed stay the same.
        easedLaneInput = laneEaseTime <= 0f ? input.y
            : Mathf.MoveTowards(easedLaneInput, input.y, Time.fixedDeltaTime / laneEaseTime);
        var travel = new Vector2(input.x, easedLaneInput);

        float distance = speed * Time.fixedDeltaTime;
        Vector2 next;
        if (road != null)
        {
            next = road.Step(body.position, ref segment, travel, distance, laneSpeed, parkingRequested);
            if (segment != PrototypeRoad.Segment.Approach)
                parkingRequested = false;
        }
        else
        {
            next = body.position + new Vector2(travel.x, travel.y * laneSpeed) * distance;
            next.x = Mathf.Clamp(next.x, freeBounds.xMin, freeBounds.xMax);
            next.y = Mathf.Clamp(next.y, freeBounds.yMin, freeBounds.yMax);
        }

        body.velocity = (next - body.position) / Time.fixedDeltaTime;
        energy.IsMoving = body.velocity.sqrMagnitude > 0.01f;
        Mirror();
    }

    // ---------------------------------------------------------------- public API for other members

    /// <summary>
    /// Called by animals, traffic and other hazards. Drains energy, starts the invulnerability
    /// window, flashes the sprite and shakes the camera. Returns false while protected.
    /// </summary>
    public bool TryTakeHazardHit(float energyCost)
    {
        if (legacy != null)
        {
            // Share one invulnerability window with hazards that still call TestPlayerMovement directly.
            if (!legacy.TryTakeHazardHit(energyCost))
                return false;

            lastLegacyProtection = legacy.ProtectedUntil;
            protectedUntil = Time.time + invulnerabilityTime;
            OnHit(energyCost);
            return true;
        }

        if (!IsPlaying || IsCollapsed || IsInvulnerable || energyCost <= 0f)
            return false;

        energy.Drain(energyCost);
        protectedUntil = Time.time + invulnerabilityTime;
        OnHit(energyCost);
        return true;
    }

    /// <summary>
    /// Temporarily multiplies travel speed (e.g. 0.65 for 1.2 s on a slippery puddle).
    /// Several slows do not stack: the strongest active one wins.
    /// </summary>
    public void ApplyTemporarySlow(float multiplier, float seconds)
    {
        if (seconds <= 0f)
            return;

        modifiers.Add(new SpeedModifier { multiplier = Mathf.Clamp(multiplier, 0.05f, 3f), until = Time.time + seconds });
    }

    /// <summary>Same as <see cref="ApplyTemporarySlow"/>; kept for the name used in the team plan.</summary>
    public void ApplySpeedModifier(float multiplier, float seconds) => ApplyTemporarySlow(multiplier, seconds);

    /// <summary>Selects the D5 Parking detour while standing at the Level 3 junction.</summary>
    public bool RequestParking()
    {
        if (road == null || segment != PrototypeRoad.Segment.Approach || !road.AtJunction(body.position.x) ||
            !IsPlaying || IsRiding)
            return false;

        parkingRequested = true;
        Mirror();
        return true;
    }

    /// <summary>
    /// Testing helper: puts the student at a point on the road and segment
    /// (used by Tools > XMUM Player > Play Level 3 at D5 Scooter).
    /// </summary>
    public void PlaceOnRoad(Vector2 position, PrototypeRoad.Segment onSegment)
    {
        segment = onSegment;
        parkingRequested = onSegment == PrototypeRoad.Segment.Parking;
        body.position = position;
        transform.position = position;
        Mirror();
    }

    /// <summary>Mounts the e-scooter through the GameManager so GameManager.HasScooter becomes true.</summary>
    public bool TryMountScooter()
    {
        if (!IsPlaying || IsCollapsed || IsRiding || Manager == null)
            return false;

        if (!Manager.TryCollectScooter())
            return false;

        sprinting = false;
        if (animationController != null)
            animationController.PlayMountPuff();
        return true;
    }

    // ---------------------------------------------------------------- internals

    private void UpdateDetourRequest(bool playing)
    {
        if (road == null || !playing || segment != PrototypeRoad.Segment.Approach)
            return;

        if (!road.AtJunction(body.position.x))
            parkingRequested = false;
        else if (input.y < -0.35f || Input.GetKeyDown(detourKey))
            RequestParking();
        else if (input.y > 0.35f)
            parkingRequested = false;
    }

    private float CurrentModifier()
    {
        float result = 1f;
        float now = Time.time;
        for (int i = modifiers.Count - 1; i >= 0; i--)
        {
            if (modifiers[i].until <= now)
                modifiers.RemoveAt(i);
            else
                result = Mathf.Min(result, modifiers[i].multiplier);
        }

        return result;
    }

    private void OnConditionChanged(PlayerEnergy.Condition condition)
    {
        bool collapsed = condition == PlayerEnergy.Condition.Collapsed;
        if (wasCollapsed && !collapsed)
            protectedUntil = Time.time + recoveryProtection;
        if (collapsed)
            sprinting = false;
        wasCollapsed = collapsed;
    }

    /// <summary>Hazards that call TestPlayerMovement.TryTakeHazardHit directly still get the hit feedback.</summary>
    private void DetectLegacyHits()
    {
        if (legacy == null)
            return;

        float value = legacy.ProtectedUntil;
        if (value <= lastLegacyProtection + 0.01f)
            return;

        lastLegacyProtection = value;
        // A hit gives 0.85 s; standing up after a collapse gives 1.6 s and is not a hit.
        if (value - Time.time <= invulnerabilityTime + 0.05f)
            OnHit(0f);
    }

    private void OnHit(float energyCost)
    {
        if (animationController != null)
            animationController.PlayHit(Mathf.Max(invulnerabilityTime, ProtectedUntil - Time.time));
        if (cameraController == null)
            cameraController = PlayerCameraController.ForMainCamera();
        if (cameraController != null)
            cameraController.AddTrauma(hitShake);
        HazardHit?.Invoke(energyCost);
    }

    private void Mirror()
    {
        legacy?.Mirror(segment, parkingRequested);
    }

    private void OnDrawGizmosSelected()
    {
        if (road != null)
            return;

        Gizmos.color = new Color(0.25f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireCube(freeBounds.center, freeBounds.size);
    }
}
