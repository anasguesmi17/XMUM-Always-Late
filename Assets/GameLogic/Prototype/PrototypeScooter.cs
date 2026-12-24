using UnityEngine;

public sealed class PrototypeScooter : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private ObjectivePlayer player;
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private GameObject prompt;
    [SerializeField, Min(0.1f)] private float interactionRange = 2.8f;
    [SerializeField, Min(0f)] private float automaticMountRange = 0.7f;
    [SerializeField, Min(0.1f)] private float maximumHeightDifference = 1.65f;

    // The hill passes right above the parking, so only someone on the D5 road itself can reach the scooter.
    private bool OnHill => player.TryGetComponent(out TestPlayerMovement movement) &&
        movement.Segment == PrototypeRoad.Segment.Exam;

    public bool CanMount => manager != null && player != null && energy != null && !OnHill &&
        manager.CurrentState == GameManager.GameState.Playing && !manager.HasScooter &&
        energy.CurrentCondition != PlayerEnergy.Condition.Collapsed &&
        Mathf.Abs(player.transform.position.x - transform.position.x) <= interactionRange &&
        Mathf.Abs(player.transform.position.y - transform.position.y) <= maximumHeightDifference;

    private void Update()
    {
        bool canMount = CanMount;
        if (prompt != null)
            prompt.SetActive(canMount);

        if (canMount && (Input.GetKeyDown(KeyCode.E) ||
            Mathf.Abs(player.transform.position.x - transform.position.x) <= automaticMountRange))
            TryMount();
    }

    public bool TryMount()
    {
        if (!CanMount || !manager.TryCollectScooter())
            return false;

        gameObject.SetActive(false);
        return true;
    }
}

