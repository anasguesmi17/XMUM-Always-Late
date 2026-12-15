using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public sealed class AnimalPatrol : MonoBehaviour
{
    public enum PatrolAxis { Vertical, Horizontal }

    [SerializeField] private PatrolAxis axis = PatrolAxis.Vertical;
    [Tooltip("Fastest speed in world units per second, reached at the centre.")]
    [SerializeField, Min(0f)] private float maxSpeed = 1.2f;
    [Tooltip("Distance from the starting position to either end of the patrol.")]
    [SerializeField, Min(0f)] private float patrolRadius = 0.62f;

    [Header("Optional bursts (seconds)")]
    [Tooltip("Set to zero for continuous patrol. Otherwise move for this long after each wait.")]
    [SerializeField, Min(0f)] private float burstDuration = 0f;
    [SerializeField, Min(0f)] private float waitDuration = 0f;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Vector2 centre;
    private float phase;
    private int cycleTick;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        centre = body.position;
    }

    private void FixedUpdate()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || manager.CurrentState != GameManager.GameState.Playing)
            return;

        if (patrolRadius <= 0f || maxSpeed <= 0f)
            return;

        // Freeze the patrol phase while waiting so the next burst starts here.
        if (IsWaiting())
            return;

        // Sine moves from the centre to each end, slowing down before turning.
        float step = maxSpeed / patrolRadius * Time.fixedDeltaTime;
        phase = Mathf.Repeat(phase + step, 2f * Mathf.PI);
        float offset = patrolRadius * Mathf.Sin(phase);
        Vector2 direction = axis == PatrolAxis.Vertical ? Vector2.up : Vector2.right;
        body.MovePosition(centre + direction * offset);

        // The side-view artwork faces right. Only mirror it when travelling left.
        if (axis == PatrolAxis.Horizontal)
            sprite.flipX = Mathf.Cos(phase) < 0f;
    }

    private bool IsWaiting()
    {
        // The monkey and snake use continuous movement.
        if (burstDuration <= 0f || waitDuration <= 0f)
            return false;

        // Count whole physics steps to keep each wait and burst repeatable.
        int waitTicks = Mathf.Max(1, Mathf.RoundToInt(waitDuration / Time.fixedDeltaTime));
        int burstTicks = Mathf.Max(1, Mathf.RoundToInt(burstDuration / Time.fixedDeltaTime));
        bool waiting = cycleTick < waitTicks;
        cycleTick = (cycleTick + 1) % (waitTicks + burstTicks);
        return waiting;
    }

    private void LateUpdate()
    {
        // Match the player's drawing order on the flat test road.
        sprite.sortingOrder = 50 - Mathf.RoundToInt(transform.position.y * 10f);
    }
}
