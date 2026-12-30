using UnityEngine;

/// <summary>
/// Member 2 - animation for the XMUM student.
///
/// The body is driven by a Unity Animator (Assets/Player/Animations/XMUM_Student.controller):
/// states Idle, Run, Sprint, Breathing, Dizzy, Collapsed and Riding, picked through the integer
/// parameter "State" (and the bools IsMoving / IsSprinting / IsRiding / IsDizzy for readability).
/// Effects are child objects with their own looping Animators: spinning dizzy stars, sweat drops,
/// breath puffs and scooter wind lines. Hits flash red, then blink during invulnerability.
///
/// If no Animator Controller is assigned, the same frames play from the sprite arrays below,
/// so the player never shows up blank.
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

    // Frame rates shared with the Animator clip builder (Tools > XMUM Player > 0. Build Animations).
    public const float IdleFps = 2f, RunFps = 10f, SprintFps = 14f, BreathingFps = 3f, DizzyFps = 3f,
        CollapsedFps = 1.5f, RidingFps = 8f, StarsFps = 8f, SweatFps = 4f, BreathFps = 5f, WindFps = 10f;

    private static readonly int StateParam = Animator.StringToHash("State");
    private static readonly int MovingParam = Animator.StringToHash("IsMoving");
    private static readonly int SprintingParam = Animator.StringToHash("IsSprinting");
    private static readonly int RidingParam = Animator.StringToHash("IsRiding");
    private static readonly int DizzyParam = Animator.StringToHash("IsDizzy");

    [Header("Animator (body)")]
    [SerializeField] private Animator animator;

    [Header("Fallback sprite clips (used only without an Animator Controller)")]
    [SerializeField] private Clip idle = new Clip { framesPerSecond = IdleFps };
    [SerializeField] private Clip run = new Clip { framesPerSecond = RunFps };
    [SerializeField] private Clip sprint = new Clip { framesPerSecond = SprintFps };
    [SerializeField] private Clip breathing = new Clip { framesPerSecond = BreathingFps };
    [SerializeField] private Clip dizzy = new Clip { framesPerSecond = DizzyFps };
    [SerializeField] private Clip collapsed = new Clip { framesPerSecond = CollapsedFps };
    [SerializeField] private Clip riding = new Clip { framesPerSecond = RidingFps };

    [Header("Overlay effects (child sprite renderers)")]
    [SerializeField] private SpriteRenderer starsRenderer;
    [SerializeField] private Clip stars = new Clip { framesPerSecond = StarsFps };
    [SerializeField] private SpriteRenderer sweatRenderer;
    [SerializeField] private Clip sweat = new Clip { framesPerSecond = SweatFps };
    [SerializeField] private SpriteRenderer breathRenderer;
    [SerializeField] private Clip breath = new Clip { framesPerSecond = BreathFps };
    [SerializeField] private SpriteRenderer windRenderer;
    [SerializeField] private Clip wind = new Clip { framesPerSecond = WindFps };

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
    public bool UsesAnimator => animator != null && animator.runtimeAnimatorController != null;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        controller = GetComponent<PlayerController>();
        energy = GetComponent<PlayerEnergy>();
        if (animator == null) animator = GetComponent<Animator>();
    }

    private void Start()
    {
        // PlayerController may be added after this component (runtime install), so look again.
        if (controller == null) controller = GetComponent<PlayerController>();
        if (!TryGetComponent(out PlayerSprintDust _)) gameObject.AddComponent<PlayerSprintDust>();
    }

    /// <summary>
    /// Sets up the Animator, the four effect children and the fallback frames from the art library.
    /// Used by the editor tools (prefab, "Upgrade Player In Current Scene") and by PlayerRuntimeInstaller.
    /// </summary>
    public void Configure(PlayerArtLibrary library)
    {
        if (body == null) body = GetComponent<SpriteRenderer>();
        starsRenderer = EffectChild("FX_DizzyStars", library != null ? library.stars : null);
        sweatRenderer = EffectChild("FX_Sweat", library != null ? library.sweat : null);
        breathRenderer = EffectChild("FX_Breath", library != null ? library.breath : null);
        windRenderer = EffectChild("FX_Wind", library != null ? library.wind : null);

        if (library == null)
            return;

        if (animator == null && !TryGetComponent(out animator))
            animator = gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = library.body;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        idle.frames = library.idle;
        run.frames = library.run;
        sprint.frames = library.sprint;
        breathing.frames = library.breathing;
        dizzy.frames = library.dizzy;
        collapsed.frames = library.collapsed;
        riding.frames = library.riding;
        stars.frames = library.starsFrames;
        sweat.frames = library.sweatFrames;
        breath.frames = library.breathFrames;
        wind.frames = library.windFrames;

        if (library.idle != null && library.idle.Length > 0)
            body.sprite = library.idle[0];
    }

    private SpriteRenderer EffectChild(string childName, RuntimeAnimatorController effectController)
    {
        Transform existing = transform.Find(childName);
        GameObject child = existing != null ? existing.gameObject : new GameObject(childName);
        child.transform.SetParent(transform, false);
        if (!child.TryGetComponent(out SpriteRenderer renderer))
            renderer = child.AddComponent<SpriteRenderer>();
        renderer.enabled = false;

        if (effectController != null)
        {
            if (!child.TryGetComponent(out Animator effectAnimator))
                effectAnimator = child.AddComponent<Animator>();
            effectAnimator.runtimeAnimatorController = effectController;
            effectAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        return renderer;
    }

    /// <summary>Red flash, then blinking until the invulnerability window ends.</summary>
    public void PlayHit(float duration)
    {
        hitStart = Time.time;
        hitEnd = Time.time + Mathf.Max(duration, solidFlashTime);
    }

    /// <summary>Short burst of wind lines when the student jumps on the scooter.</summary>
    public void PlayMountPuff() => puffUntil = Time.time + 0.6f;

    private void Update()
    {
        if (controller == null) controller = GetComponent<PlayerController>();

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

        // Parameters are set before the Animator evaluates this frame, so the sprite changes immediately.
        if (UsesAnimator)
        {
            animator.SetInteger(StateParam, (int)state);
            animator.SetBool(MovingParam, controller != null && controller.IsMoving);
            animator.SetBool(SprintingParam, state == State.Sprint);
            animator.SetBool(RidingParam, state == State.Riding);
            animator.SetBool(DizzyParam, controller != null && controller.IsDizzy);
        }
    }

    private void LateUpdate()
    {
        if (!UsesAnimator)
        {
            Sprite frame = ClipFor(state).Frame(stateTime);
            if (frame != null)
                body.sprite = frame;
        }

        // On the scooter both wheels stay on the road, so the rider leans with the Level 3 hill.
        float lean = state == State.Riding && controller != null && controller.Road != null
            ? controller.Road.SlopeAngle(controller.Segment, transform.position.x) : 0f;
        transform.rotation = Quaternion.Euler(0f, 0f, lean);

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
        bool windy = state == State.Riding && controller != null && (controller.IsMoving || Time.time < puffUntil);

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

        // Effects with their own Animator animate themselves; otherwise step the fallback frames.
        if (target.TryGetComponent(out Animator effectAnimator) && effectAnimator.runtimeAnimatorController != null)
            return;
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
