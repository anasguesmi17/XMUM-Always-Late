using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class LevelCollectible : MonoBehaviour
{
    [SerializeField] private string collectibleId;
    [SerializeField] private string displayName;
    [SerializeField, Min(0f)] private float energyRestored;
    [SerializeField] private GameManager gameManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player == null)
            return;

        GameManager manager = gameManager != null ? gameManager : GameManager.Instance;
        if (manager == null || !manager.TryCollect(collectibleId,
                string.IsNullOrWhiteSpace(displayName) ? collectibleId : displayName))
            return;

        if (player.TryGetComponent(out PlayerEnergy energy))
            energy.Restore(energyRestored);

        gameObject.SetActive(false);
    }
}

