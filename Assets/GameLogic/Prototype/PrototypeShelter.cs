using UnityEngine;

public sealed class PrototypeShelter : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other) => SetShelter(other, true);
    private void OnTriggerExit2D(Collider2D other) => SetShelter(other, false);

    private static void SetShelter(Collider2D other, bool sheltered)
    {
        ObjectivePlayer player = other.GetComponentInParent<ObjectivePlayer>();
        if (player != null && player.TryGetComponent(out PlayerEnergy energy))
            energy.IsSheltered = sheltered;
    }
}

