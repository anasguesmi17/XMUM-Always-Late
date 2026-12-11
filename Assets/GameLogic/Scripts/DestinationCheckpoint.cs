using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class DestinationCheckpoint : MonoBehaviour
{
    [SerializeField] private string objectiveId;
    [SerializeField] private GameManager gameManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.GetComponentInParent<ObjectivePlayer>())
            return;

        GameManager manager = gameManager != null ? gameManager : GameManager.Instance;
        if (manager != null)
            manager.TryReachCheckpoint(objectiveId);
    }
}

