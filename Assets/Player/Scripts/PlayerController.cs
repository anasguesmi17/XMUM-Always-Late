using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerEnergy))]
public sealed class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private PlayerAnimationController animationController;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Movement")]
    [Min(0f)] [SerializeField] private float moveSpeed = 4f;
    [Min(0f)] [SerializeField] private float sprintSpeed = 6f;
    [Min(0f)] [SerializeField] private float scooterSpeed = 8f;
    [Range(0f, 1f)] [SerializeField] private float dizzySpeedMultiplier = 0.55f;
    [Min(0f)] [SerializeField] private float extraSprintEnergyDrain = 4f;
    [Min(0f)] [SerializeField] private float breathingRecoveryPerSecond = 8f;

    [Header("Keys")]
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode breatheKey = KeyCode.Space;

    private Vector2 input;
    private ScooterController scooter;
    private bool sprinting;
    private bool breathing;

    public Vector2 MoveInput => input;
    public bool IsRiding => scooter != null;
    public bool CanMove => energy == null || energy.CurrentCondition != PlayerEnergy.Condition.Collapsed;

    private void Reset()
    {
        body = GetComponent<Rigidbody2D>();
        energy = GetComponent<PlayerEnergy>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        animationController = GetComponentInChildren<PlayerAnimationController>();
    }

    private void Awake()
    {
        if (!body) body = GetComponent<Rigidbody2D>();
        if (!energy) energy = GetComponent<PlayerEnergy>();
        if (!spriteRenderer) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (!animationController) animationController = GetComponentInChildren<PlayerAnimationController>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    private void Update()
    {
        input = Vector2.ClampMagnitude(
            new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);

        bool moving = input.sqrMagnitude > 0.01f;
        breathing = Input.GetKey(breatheKey) && !moving && !IsRiding;
        sprinting = Input.GetKey(sprintKey) && moving && !IsRiding;

        if (energy != null)
        {
            energy.IsMoving = CanMove && moving;
            energy.IsBreathing = breathing;

            if (breathing && energy.CurrentCondition != PlayerEnergy.Condition.Collapsed)
                energy.Restore(breathingRecoveryPerSecond * Time.deltaTime);

            if (sprinting && energy.CurrentCondition != PlayerEnergy.Condition.Collapsed)
                energy.Drain(extraSprintEnergyDrain * Time.deltaTime);
        }

        if (spriteRenderer && Mathf.Abs(input.x) > 0.01f)
            spriteRenderer.flipX = input.x < 0f;

        if (animationController)
            animationController.SetMovement(CanMove && moving, sprinting, IsRiding, breathing,
                input, energy ? energy.CurrentCondition : PlayerEnergy.Condition.Normal);
    }

    private void FixedUpdate()
    {
        if (!body) return;
        if (!CanMove) { body.velocity = Vector2.zero; return; }

        float speed = IsRiding ? scooterSpeed : (sprinting ? sprintSpeed : moveSpeed);
        if (!IsRiding && energy &&
            energy.CurrentCondition == PlayerEnergy.Condition.Dizzy)
            speed *= dizzySpeedMultiplier;

        body.velocity = input * speed;
    }

    public bool TryMountScooter(ScooterController target)
    {
        if (!target || IsRiding || !CanMove) return false;
        scooter = target;
        sprinting = false;
        breathing = false;
        target.AttachRider(this);
        return true;
    }

    public void DismountScooter()
    {
        if (!scooter) return;
        ScooterController oldScooter = scooter;
        scooter = null;
        oldScooter.DetachRider();
    }

    private void OnDisable()
    {
        if (body) body.velocity = Vector2.zero;
        if (energy) { energy.IsMoving = false; energy.IsBreathing = false; }
    }
}
