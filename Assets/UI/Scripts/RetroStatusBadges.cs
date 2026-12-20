using UnityEngine;

// The little status badges under the energy bar: rain, shelter, dizzy, collapsed and e-scooter.
// It only shows what it is told, so the levels and the UI test scene can both use it.
public sealed class RetroStatusBadges : MonoBehaviour
{
    [SerializeField] private GameObject rain;
    [SerializeField] private GameObject sheltered;
    [SerializeField] private GameObject dizzy;
    [SerializeField] private GameObject breathe;
    [SerializeField] private GameObject scooter;

    public void Show(bool isRaining, bool isSheltered, PlayerEnergy.Condition condition, bool hasScooter)
    {
        Set(rain, isRaining && !isSheltered);
        Set(sheltered, isSheltered);
        Set(dizzy, condition == PlayerEnergy.Condition.Dizzy);
        Set(breathe, condition == PlayerEnergy.Condition.Collapsed);
        Set(scooter, hasScooter);
    }

    public void Hide() => Show(false, false, PlayerEnergy.Condition.Normal, false);

    private static void Set(GameObject badge, bool visible)
    {
        if (badge.activeSelf != visible)
            badge.SetActive(visible);
    }
}
