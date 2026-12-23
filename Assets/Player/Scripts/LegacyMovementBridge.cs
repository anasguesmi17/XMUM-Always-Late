using System.Reflection;
using UnityEngine;

/// <summary>
/// Keeps the old TestPlayerMovement (Member 4's prototype, Assets/GameLogic) in sync while
/// PlayerController drives the student. RetroGameUI, PrototypeCameraFollow, PrototypeTraffic,
/// PrototypeRoadHazard and AnimalObstacle all read TestPlayerMovement, so the component stays on
/// the player but switched off, and its lane segment / detour flag are copied across every frame.
///
/// Reflection is used only because those fields are private in a file outside Assets/Player.
/// Once the team points those scripts at PlayerController, this class can be deleted.
/// </summary>
public sealed class LegacyMovementBridge
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo SegmentField = typeof(TestPlayerMovement).GetField("segment", Flags);
    private static readonly FieldInfo ParkingField = typeof(TestPlayerMovement).GetField("parkingRequested", Flags);
    private static readonly FieldInfo ProtectionField = typeof(TestPlayerMovement).GetField("hazardProtectionUntil", Flags);
    private static readonly FieldInfo RoadField = typeof(TestPlayerMovement).GetField("road", Flags);
    private static readonly FieldInfo ManagerField = typeof(TestPlayerMovement).GetField("manager", Flags);

    private readonly TestPlayerMovement legacy;

    private LegacyMovementBridge(TestPlayerMovement legacy) => this.legacy = legacy;

    public static LegacyMovementBridge TryCreate(GameObject owner)
    {
        return owner.TryGetComponent(out TestPlayerMovement movement) ? new LegacyMovementBridge(movement) : null;
    }

    public PrototypeRoad Road => RoadField?.GetValue(legacy) as PrototypeRoad;
    public GameManager Manager => ManagerField?.GetValue(legacy) as GameManager;
    public float ProtectedUntil => ProtectionField != null ? (float)ProtectionField.GetValue(legacy) : 0f;

    /// <summary>Stops its Update/FixedUpdate. Its Awake already ran, so its hit method still works.</summary>
    public void Disable() => legacy.enabled = false;

    public bool TryTakeHazardHit(float cost) => legacy.TryTakeHazardHit(cost);

    /// <summary>TestPlayerMovement caches GameManager.Instance in Awake, which can run before the manager exists.</summary>
    public void EnsureManager(GameManager manager)
    {
        if (manager != null && Manager == null)
            ManagerField?.SetValue(legacy, manager);
    }

    public void Mirror(PrototypeRoad.Segment segment, bool parkingRequested)
    {
        SegmentField?.SetValue(legacy, segment);
        ParkingField?.SetValue(legacy, parkingRequested);
    }

    public float ReadFloat(string field, float fallback)
    {
        FieldInfo info = typeof(TestPlayerMovement).GetField(field, Flags);
        return info != null && info.FieldType == typeof(float) ? (float)info.GetValue(legacy) : fallback;
    }
}
