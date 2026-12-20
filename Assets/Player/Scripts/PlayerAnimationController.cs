using UnityEngine;

/// <summary>
/// Member 2 - frame-by-frame retro sprite animation for the XMUM student.
/// Reads the state from PlayerController / PlayerEnergy every frame and picks a clip:
/// Idle, Run, Sprint (lean), Breathing (sweat + breath puffs), Dizzy (spinning stars),
/// Collapsed, and Riding E-Scooter (wind lines). Hits flash red, then blink during invulnerability.
///
/// No Animator Controller is needed: each clip is a sprite array with its own frame rate,
/// all editable in the Inspector (Tools > XMUM Player fills them in automatically).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class PlayerAnimationController : MonoBehaviour
{
    [System.Serializable]
    public sealed class Clip
    {
        public Sprite[] frames = new Sprite[0];
        [Min(0.1f)] public float framesPerSecond = 8f;

        public Sprite Frame(float time) =>
            frames == null || frames.Length == 0 ? null : frames[Mathf.FloorToInt(time * framesPerSecond) % frames.Length];
    }

    public enum State { Idle, Run, Sprint, Breathing, Dizzy, Collapsed, Riding }

    [Header("Clips")]
    [SerializeField] private Clip idle = new Clip { framesPerSecond = 2f };
    [SerializeField] private Clip run = new Clip { framesPerSecond = 10f };
    [SerializeField] private Clip sprint = new Clip { framesPerSecond = 14f };
    [SerializeField] private Clip breathing = new Clip { framesPerSecond = 3f };
    [SerializeField] private Clip dizzy = new Clip { framesPerSecond = 3f };
    [SerializeField] private Clip collapsed = new Clip { framesPerSecond = 1.5f };
    [SerializeField] private Clip riding = new Clip { framesPerSecond = 8f };

    [Header("Overlay effects (child sprite renderers)")]
    [SerializeField] private SpriteRenderer starsRenderer;
    [SerializeField] private Clip stars = new Clip { framesPerSecond = 8f };
    [SerializeField] private SpriteRenderer sweatRenderer;
    [SerializeField] private Clip sweat = new Clip { framesPerSecond = 4f };
    [SerializeField] private SpriteRenderer breathRenderer;
    [SerializeField] private Clip breath = new Clip { framesPerSecond = 5f };
    [SerializeField] private SpriteRenderer windRenderer;
    [SerializeField] private Clip wind = new Clip { framesPerSecond = 10f };

    [Header("Hit flash")]
    [SerializeField] private Color hitColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField, Min(0f)] private float solidFlashTime = 0.12f;
    [SerializeField, Min(0.02f)] private float blinkInterval = 0.08f;

    private SpriteRenderer body;
    private PlayerController controller;
    private PlayerEnergy energy;
    private State state;
    private float stateTime;
    private float hitStart = -10f;
    private float hitEnd = -10f;
    private float puffUntil;

    public State CurrentState => state;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        controller = GetComponent<PlayerController>();
        energy = GetComponent<PlayerEnergy>();
    }

    /// <summary>Red flash, then blinking until the invulnerability window ends.</summary>
    public void PlayHit(float duration)
    {
        hitStart = Time.time;
        hitEnd = Time.time + Mathf.Max(duration, solidFlashTime);
    }

    /// <summary>Short burst of wind lines when the student jumps on the scooter.</summary>
    public void PlayMountPuff() => puffUntil = Time.time + 0.6f;

    private void LateUpdate()
    {
        State next = PickState();
        if (next != state)
        {
            state = next;
            stateTime = 0f;
        }
        else
        {
            stateTime += Time.deltaTime;
        }

        Sprite frame = ClipFor(state).Frame(stateTime);
        if (frame != null)
            body.sprite = frame;

        UpdateOverlays();
        UpdateHitFlash();
    }

    private State PickState()
    {
        if (controller == null || energy == null)
            return State.Idle;
        if (controller.IsCollapsed)
            return State.Collapsed;
        if (controller.IsRiding)
            return State.Riding;
        if (controller.IsBreathing)
            return State.Breathing;
        if (controller.IsMoving)
            return controller.IsSprinting ? State.Sprint : State.Run;
        return controller.IsDizzy ? State.Dizzy : State.Idle;
    }

    private Clip ClipFor(State value)
    {
        switch (value)
        {
            case State.Run: return run;
            case State.Sprint: return sprint;
            case State.Breathing: return breathing;
            case State.Dizzy: return dizzy;
            case State.Collapsed: return collapsed;
            case State.Riding: return riding;
            default: return idle;
        }
    }

    private void UpdateOverlays()
    {
        float facing = body.flipX ? -1f : 1f;
        bool isDizzy = controller != null && controller.IsDizzy && state != State.Collapsed;
        bool tired = state == State.Breathing || state == State.Collapsed ||
                     (energy != null && energy.Fraction < 0.3f && state != State.Riding);
        bool windy = state == State.Riding && (controller.IsMoving || Time.time < puffUntil);

        // Positions are in world units above the feet pivot (sprite is 23 px tall at 12 PPU = 1.92 units).
        float headY = state == State.Collapsed ? 1.0f : state == State.Breathing ? 1.45f : 1.75f;
        float headX = state == State.Breathing ? 0.55f : state == State.Collapsed ? -0.05f : 0.05f;

        Show(starsRenderer, stars, isDizzy, new Vector3(headX * facing, headY + 0.42f, 0f), facing);
        Show(sweatRenderer, sweat, tired, new Vector3((headX - 0.45f) * facing, headY + 0.05f, 0f), facing);
        Show(breathRenderer, breath, state == State.Breathing || state == State.Collapsed,
            new Vector3((headX + 0.62f) * facing, headY - 0.3f, 0f), facing);
        Show(windRenderer, wind, windy, new Vector3(-1.35f * facing, 0.95f, 0f), facing);
    }

    private void Show(SpriteRenderer target, Clip clip, bool visible, Vector3 localPosition, float facing)
    {
        if (target == null)
            return;

        target.enabled = visible;
        if (!visible)
            return;

        target.transform.localPosition = localPosition;
        target.flipX = facing < 0f;
        target.sortingLayerID = body.sortingLayerID;
        target.sortingOrder = body.sortingOrder + 1;
        Sprite frame = clip.Frame(Time.time);
        if (frame != null)
            target.sprite = frame;
    }

    private void UpdateHitFlash()
    {
        float now = Time.time;
        if (now >= hitEnd)
        {
            body.color = Color.white;
            return;
        }

        if (now - hitStart < solidFlashTime)
        {
            body.color = hitColor;
            return;
        }

        bool visible = Mathf.FloorToInt((now - hitStart) / blinkInterval) % 2 == 0;
        body.color = visible ? Color.white : new Color(1f, 1f, 1f, 0.25f);
    }
}
