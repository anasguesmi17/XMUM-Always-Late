using UnityEngine;

public sealed class UphillStaminaZone : MonoBehaviour
{
    [SerializeField] private PlayerEnergy player;
    [Tooltip("Optional. Separates the exam ramp from the overlapping parking branch.")]
    [SerializeField] private TestPlayerMovement prototypeMovement;
    [SerializeField] private Rect localArea = new Rect(0, -2, 44, 23);
    [SerializeField, Min(1)] private float drainMultiplier = 1.8f;
    [Tooltip("Prototype speed. Member 2 PlayerController already applies its own uphill multiplier.")]
    [SerializeField, Range(0.1f, 1)] private float footSpeed = 0.8f;

    // Sample the player root, so multiple child colliders cannot stack or retain a penalty.
    public bool ContainsPlayer => player != null && player.isActiveAndEnabled &&
        (prototypeMovement == null || prototypeMovement.Segment == PrototypeRoad.Segment.Exam) &&
        localArea.Contains((Vector2)transform.InverseTransformPoint(player.transform.position));

    public float DrainMultiplier => Mathf.Max(1, drainMultiplier);
    public float FootSpeed => footSpeed;

    private void OnEnable()
    {
        if (player != null) player.UphillZone = this;
    }

    private void OnDisable()
    {
        if (player != null && player.UphillZone == this) player.UphillZone = null;
    }
}
