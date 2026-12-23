using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerEnergy), typeof(SpriteRenderer))]
public sealed class TestPlayerMovement : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private PrototypeRoad road;
    [SerializeField, Min(0f)] private float speed = 5.5f;
    [SerializeField, Min(0f)] private float scooterSpeed = 13f;
    [SerializeField, Range(0f, 1f)] private float laneSpeed = 0.52f;
    [SerializeField] private Sprite standing;
    [SerializeField] private Sprite strideA;
    [SerializeField] private Sprite strideB;
    [SerializeField] private Sprite riding;
    [SerializeField] private Sprite collapsed;

    private Rigidbody2D body;
    private PlayerEnergy energy;
    private SpriteRenderer visual;
    private Vector2 direction;
    private float strideClock;
    private bool parkingRequested;
    private float hazardProtectionUntil;

    public bool ParkingRequested => parkingRequested || (road != null && road.ParkingPending);

    private PrototypeRoad.Segment segment;
    public PrototypeRoad.Segment Segment => segment;
    public float HorizontalMotion => body != null ? body.velocity.x : 0f;

    public bool IsRiding => manager != null && manager.HasScooter;
    public float CurrentTravelSpeed => IsRiding ? scooterSpeed : speed;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        energy = GetComponent<PlayerEnergy>();
        energy.ConditionChanged += OnConditionChanged;
        visual = GetComponent<SpriteRenderer>();
        if (manager == null)
            manager = GameManager.Instance;
    }

    private void OnDestroy()
    {
        if (energy != null)
            energy.ConditionChanged -= OnConditionChanged;
    }

    private bool wasCollapsed;

    private void OnConditionChanged(PlayerEnergy.Condition condition)
    {
        bool collapsed = condition == PlayerEnergy.Condition.Collapsed;
        if (wasCollapsed && !collapsed)
            hazardProtectionUntil = Time.time + 1.6f;
        wasCollapsed = collapsed;
    }

    public bool TryTakeHazardHit(float cost)
    {
        if (manager == null || manager.CurrentState != GameManager.GameState.Playing ||
            energy.CurrentCondition == PlayerEnergy.Condition.Collapsed ||
            Time.time < hazardProtectionUntil || cost <= 0f)
            return false;

        energy.Drain(cost);
        hazardProtectionUntil = Time.time + 0.85f;
        return true;
    }

    private void Update()
    {
        bool playing = manager != null && manager.CurrentState == GameManager.GameState.Playing;
        direction = playing ? new Vector2(
            Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
        if (road != null && playing && segment == PrototypeRoad.Segment.Approach)
        {
            if (!road.AtJunction(body.position.x))
                parkingRequested = false;
            else if (direction.y < -0.35f || Input.GetKeyDown(KeyCode.E))
                RequestParking();
            else if (direction.y > 0.35f)
                parkingRequested = false;
        }

        energy.IsBreathing = playing && Input.GetKey(KeyCode.Space);
        if (!playing)
        {
            body.velocity = Vector2.zero;
            energy.IsMoving = false;
        }

        if (direction.x != 0f)
            visual.flipX = direction.x < 0f;

        UpdateSprite();
    }

    public bool RequestParking()
    {
        if (road == null || segment != PrototypeRoad.Segment.Approach || !road.AtJunction(body.position.x) ||
            manager == null || manager.CurrentState != GameManager.GameState.Playing || IsRiding)
            return false;

        parkingRequested = true;
        return true;
    }

    private void FixedUpdate()
    {
        if (energy.CurrentCondition == PlayerEnergy.Condition.Collapsed)
        {
            body.velocity = Vector2.zero;
            energy.IsMoving = false;
            return;
        }

        float restriction = manager != null && manager.Settings != null ? manager.Settings.dizzyMovementMultiplier : 0.55f;
        float stamina = energy.CurrentCondition == PlayerEnergy.Condition.Dizzy ? restriction : 1f;
        float distance = CurrentTravelSpeed * stamina * energy.UphillSpeedMultiplier * Time.fixedDeltaTime;
        Vector2 next = road != null
            ? road.Step(body.position, ref segment, direction, distance, laneSpeed, parkingRequested)
            : body.position + direction * distance;

        if (segment != PrototypeRoad.Segment.Approach)
            parkingRequested = false;

        body.velocity = (next - body.position) / Time.fixedDeltaTime;
        energy.IsMoving = body.velocity.sqrMagnitude > 0.01f;
    }

    private void UpdateSprite()
    {
        float lane = road != null ? road.LaneOffset(segment, transform.position) : transform.position.y;
        visual.sortingOrder = 50 - Mathf.RoundToInt(lane * 10f);
        if (energy.CurrentCondition == PlayerEnergy.Condition.Collapsed)
            visual.sprite = collapsed;
        else if (IsRiding)
            visual.sprite = riding;
        else if (!energy.IsMoving)
            visual.sprite = standing;
        else
        {
            strideClock += Time.deltaTime * 8f;
            visual.sprite = Mathf.FloorToInt(strideClock) % 2 == 0 ? strideA : strideB;
        }
    }
}

