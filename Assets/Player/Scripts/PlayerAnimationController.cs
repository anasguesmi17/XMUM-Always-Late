using UnityEngine;

/// <summary>
/// Optional Animator parameters: IsMoving, IsSprinting, IsRiding, IsBreathing,
/// IsDizzy, IsCollapsed (bool); MoveX and MoveY (float).
/// Missing parameters are safely ignored.
/// </summary>
[RequireComponent(typeof(Animator))]
public sealed class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private readonly System.Collections.Generic.Dictionary<string, AnimatorControllerParameterType> parameters
        = new System.Collections.Generic.Dictionary<string, AnimatorControllerParameterType>();

    private void Reset() { animator = GetComponent<Animator>(); }

    private void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        if (!animator) return;
        foreach (var p in animator.parameters) parameters[p.name] = p.type;
    }

    public void SetMovement(bool moving, bool sprinting, bool riding, bool breathing,
        Vector2 direction, PlayerEnergy.Condition condition)
    {
        if (!animator) return;
        SetBool("IsMoving", moving);
        SetBool("IsSprinting", sprinting);
        SetBool("IsRiding", riding);
        SetBool("IsBreathing", breathing);
        SetBool("IsDizzy", condition == PlayerEnergy.Condition.Dizzy);
        SetBool("IsCollapsed", condition == PlayerEnergy.Condition.Collapsed);
        SetFloat("MoveX", direction.x);
        SetFloat("MoveY", direction.y);
    }

    private void SetBool(string name, bool value)
    {
        if (parameters.TryGetValue(name, out var type) && type == AnimatorControllerParameterType.Bool)
            animator.SetBool(name, value);
    }

    private void SetFloat(string name, float value)
    {
        if (parameters.TryGetValue(name, out var type) && type == AnimatorControllerParameterType.Float)
            animator.SetFloat(name, value);
    }
}
