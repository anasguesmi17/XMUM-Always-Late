using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class AnimalObstacle : MonoBehaviour
{
    [SerializeField, Min(0f)] private float energyCost = 10f;

    // The test player may touch the animal with several colliders at once.
    private readonly HashSet<Collider2D> playerContacts = new HashSet<Collider2D>();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled)
            return;

        // A child collider belongs to the player marked on its parent.
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        // A disabled or destroyed collider may have missed its exit callback.
        playerContacts.RemoveWhere(contact => contact == null || !contact.isActiveAndEnabled);
        if (playerContacts.Add(other) && playerContacts.Count == 1)
            TryHitPlayer(player);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // A new hit is possible once every player collider has left.
        playerContacts.Remove(other);
    }

    private void OnDisable()
    {
        playerContacts.Clear();
    }

    private void TryHitPlayer(ObjectivePlayer player)
    {
        // Compatible with both TestPlayerMovement and Member 2's upgraded PlayerController.
        if (ObstacleDirector.Instance != null)
            ObstacleDirector.Instance.TryHitPlayer(energyCost, $"-{Mathf.RoundToInt(energyCost)}", ObstaclePalette.Red);
        else
            ObstacleFeedbackBridge.TryApplyPlayerHit(player, energyCost);
    }
}
