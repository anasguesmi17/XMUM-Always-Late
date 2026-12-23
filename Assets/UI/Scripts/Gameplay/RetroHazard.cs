using UnityEngine;

// Smarter campus animals that replace the simple back-and-forth patrol:
//  Monkey - wanders, spots you, crouches ("!"), POUNCES where you are heading, chases, and steals
//           a few seconds of your time (your lecture notes!) if it catches you.
//  Snake  - lies half hidden at the edge of the road, rears up when you come close and strikes
//           across the lanes. Its venom keeps draining energy for a while.
//  Lizard - monitor lizard that darts in sudden random zigzags, sometimes straight at you.
[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public sealed class RetroHazard : MonoBehaviour
{
    public enum Kind { Monkey, Snake, Lizard }

    private enum State { Roam, Alert, Attack, Chase, Retreat }

    [SerializeField] private Kind kind;
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField] private float energyCost = 18f;
    [SerializeField] private float roamRange = 3.5f;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Collider2D trigger;
    private RetroLevelDirector director;
    private Vector2 home, target, attackFrom;
    private State state;
    private float timer, speed, animClock, cooldown;

    public void Configure(Kind type, Sprite[] animation, float cost)
    {
        kind = type;
        frames = animation;
        energyCost = cost;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        trigger = GetComponent<Collider2D>();
        home = body.position;
        target = home;
        cooldown = Random.Range(0.5f, 2.5f);
    }

    private void Start()
    {
        director = RetroLevelDirector.Instance;
        if (director != null && kind == Kind.Snake)
        {
            // Snakes hide in the grass at the nearer edge of the road.
            Vector2 lanes = director.Lanes;
            home.y = home.y > (lanes.x + lanes.y) * 0.5f ? lanes.y : lanes.x;
            body.position = home;
            target = home;
        }
    }

    private Vector2 PlayerPosition => director.Player.transform.position;

    private void Update()
    {
        if (director == null || director.Player == null)
            return;

        animClock += Time.deltaTime;
        bool moving = (target - body.position).sqrMagnitude > 0.01f || state == State.Attack;
        if (frames.Length > 1)
            sprite.sprite = moving ? frames[Mathf.FloorToInt(animClock / 0.12f) % frames.Length] : frames[0];
        sprite.sortingOrder = 50 - Mathf.RoundToInt(transform.position.y * 10f) + (state == State.Attack ? 5 : 0);
    }

    private void FixedUpdate()
    {
        if (director == null || director.Player == null || !director.Playing)
            return;

        float dt = Time.fixedDeltaTime;
        timer -= dt;
        cooldown -= dt;
        Vector2 toPlayer = PlayerPosition - body.position;

        switch (kind)
        {
            case Kind.Monkey: Monkey(toPlayer, dt); break;
            case Kind.Snake: Snake(toPlayer, dt); break;
            default: Lizard(toPlayer, dt); break;
        }
    }

    // ---------- Monkey ----------

    private void Monkey(Vector2 toPlayer, float dt)
    {
        switch (state)
        {
            case State.Roam:
                Wander(1.4f, 3.2f, 0.4f, 1.6f);
                if (cooldown <= 0f && Mathf.Abs(toPlayer.x) < 7f && Mathf.Abs(toPlayer.y) < 2.5f)
                    Begin(State.Alert, 0.45f);
                break;
            case State.Alert:
                Shake(toPlayer);
                if (timer <= 0f)
                {
                    // Leap to where the player is going, not where they are.
                    Vector2 lead = PlayerPosition + new Vector2(director.Player.HorizontalMotion * 0.45f, 0f);
                    attackFrom = body.position;
                    target = ClampLane(lead);
                    Begin(State.Attack, 0.55f);
                    trigger.enabled = false;
                }
                break;
            case State.Attack:
                float k = 1f - Mathf.Clamp01(timer / 0.55f);
                Vector2 flat = Vector2.Lerp(attackFrom, target, k);
                body.MovePosition(flat + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.4f);
                trigger.enabled = k > 0.65f;
                if (timer <= 0f)
                {
                    trigger.enabled = true;
                    Begin(State.Chase, 1.5f);
                }
                break;
            case State.Chase:
                MoveTowards(ClampLane(PlayerPosition), 4.3f, dt);
                if (timer <= 0f)
                    Retreat(2.6f);
                break;
            default:
                MoveTowards(home, 3f, dt);
                if (timer <= 0f)
                    Begin(State.Roam, 0f);
                break;
        }
    }

    // ---------- Snake ----------

    private void Snake(Vector2 toPlayer, float dt)
    {
        switch (state)
        {
            case State.Roam:
                sprite.color = new Color(1f, 1f, 1f, 0.45f);                 // hidden in the grass
                trigger.enabled = false;
                body.MovePosition(home + Vector2.right * Mathf.Sin(animClock * 1.3f) * 0.25f);
                if (cooldown <= 0f && Mathf.Abs(toPlayer.x) < 2.8f)
                    Begin(State.Alert, 0.35f);
                break;
            case State.Alert:
                sprite.color = Color.white;
                trigger.enabled = true;
                Shake(toPlayer);
                if (timer <= 0f)
                {
                    target = ClampLane(new Vector2(PlayerPosition.x, PlayerPosition.y));
                    Begin(State.Attack, 0.45f);
                }
                break;
            case State.Attack:
                MoveTowards(target, 10f, dt);
                if (timer <= 0f)
                    Retreat(Random.Range(1.6f, 3f));
                break;
            default:
                MoveTowards(home, 4f, dt);
                if ((body.position - home).sqrMagnitude < 0.02f)
                    Begin(State.Roam, 0f);
                break;
        }
    }

    // ---------- Lizard ----------

    private void Lizard(Vector2 toPlayer, float dt)
    {
        if (timer <= 0f)
        {
            bool ambush = Mathf.Abs(toPlayer.x) < 6f && Random.value < 0.35f;
            target = ambush
                ? ClampLane(PlayerPosition)
                : ClampLane(new Vector2(home.x + Random.Range(-5f, 5f), Random.Range(director.Lanes.x, director.Lanes.y)));
            speed = ambush ? 7.5f : Random.Range(3f, 7f);
            timer = Random.Range(0.5f, 1.4f);
            if (ambush)
                director.Alert(transform, 0.3f);
        }

        if ((target - body.position).sqrMagnitude > 0.01f)
            MoveTowards(target, speed, dt);
    }

    // ---------- Helpers ----------

    private void Wander(float minSpeed, float maxSpeed, float minWait, float maxWait)
    {
        if (timer <= 0f)
        {
            target = ClampLane(new Vector2(home.x + Random.Range(-roamRange, roamRange),
                Random.Range(director.Lanes.x, director.Lanes.y)));
            speed = Random.Range(minSpeed, maxSpeed);
            timer = Random.Range(minWait, maxWait) + 1.2f;
        }

        MoveTowards(target, speed, Time.fixedDeltaTime);
    }

    private void Begin(State next, float seconds)
    {
        if (next == State.Alert)
            director.Alert(transform, seconds + 0.1f);
        state = next;
        timer = seconds;
    }

    private void Retreat(float rest)
    {
        state = State.Retreat;
        timer = 1.2f;
        cooldown = rest;
        target = home;
    }

    private void Shake(Vector2 toPlayer)
    {
        sprite.flipX = toPlayer.x < 0f;
        body.MovePosition(body.position + Vector2.right * (Mathf.FloorToInt(animClock * 30f) % 2 == 0 ? 0.05f : -0.05f));
    }

    private void MoveTowards(Vector2 goal, float unitsPerSecond, float dt)
    {
        Vector2 next = Vector2.MoveTowards(body.position, goal, unitsPerSecond * dt);
        if (Mathf.Abs(next.x - body.position.x) > 0.001f)
            sprite.flipX = next.x < body.position.x;
        body.MovePosition(next);
    }

    private Vector2 ClampLane(Vector2 p) => new Vector2(p.x, Mathf.Clamp(p.y, director.Lanes.x, director.Lanes.y));

    private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    private void OnTriggerStay2D(Collider2D other) => TryHit(other);

    private void TryHit(Collider2D other)
    {
        if (director == null || !trigger.enabled || other.GetComponentInParent<TestPlayerMovement>() == null)
            return;

        switch (kind)
        {
            case Kind.Monkey:
                if (director.Hit(energyCost, "NOTES STOLEN! -2s", RetroPalette.Orange))
                {
                    director.StealTime(2f);
                    Retreat(5f);
                }
                break;
            case Kind.Snake:
                if (director.Hit(energyCost, "VENOM!", RetroPalette.Green))
                {
                    director.Poison(8f, 3f);
                    Retreat(2.5f);
                }
                break;
            default:
                director.Hit(energyCost, "-" + Mathf.RoundToInt(energyCost), RetroPalette.Red);
                break;
        }
    }
}
