using UnityEngine;

[CreateAssetMenu(menuName = "XMUM/Testing/Prototype Traffic Settings")]
public sealed class PrototypeTrafficSettings : ScriptableObject
{
    [Header("Animals")]
    [Min(0.25f)] public float patrolPeriod = 1.35f;
    [Min(0f)] public float collisionMultiplier = 1.4f;

    [Header("Oncoming scooters")]
    [Min(1f)] public float scooterSpeed = 11.5f;
    [Min(1f)] public float spawnInterval = 2.45f;
    [Min(1f)] public float spawnLead = 19f;
    [Min(1f)] public float minimumSpawnLead = 14.5f;
    [Min(0f)] public float scooterCollisionCost = 34f;
    [Min(1)] public int maximumScooters = 2;
}

