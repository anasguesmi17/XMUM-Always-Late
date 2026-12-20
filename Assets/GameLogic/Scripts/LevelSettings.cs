using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "XMUM/Level Settings")]
public sealed class LevelSettings : ScriptableObject
{
    [Serializable]
    public sealed class Objective
    {
        public string id;
        public string description;
        public string requiredCollectible;
    }

    [Min(1f)] public float duration = 180f;
    public string nextScenePath;
    public bool isFinalLevel;
    public Objective[] objectives = Array.Empty<Objective>();

    [Header("Energy")]
    [Min(1f)] public float maxEnergy = 100f;
    [Min(0f)] public float movementDrain = 2f;
    [Min(0f)] public float restRecovery = 3f;
    [Min(0f)] public float shelterRecovery = 8f;
    [Min(0f)] public float rainDrain = 2f;
    [Range(0f, 1f)] public float dizzyThreshold = 0.25f;
    [Range(0f, 1f)] public float dizzyMovementMultiplier = 0.55f;
    [Min(0f)] public float collapseDuration = 2f;
    [Min(0.1f)] public float breathingRecovery = 20f;
    [Range(0.01f, 1f)] public float standUpThreshold = 0.35f;

    public bool ValidateObjectives()
    {
        if (objectives == null)
            return false;

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Objective objective in objectives)
        {
            if (objective == null || string.IsNullOrWhiteSpace(objective.id) || !ids.Add(objective.id))
                return false;
        }

        return true;
    }
}

