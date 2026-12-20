using UnityEngine;

/// <summary>
/// Member 2 - parked campus e-scooter the student can ride.
/// Walk next to it and press E (or walk straight into it): it calls
/// PlayerController.TryMountScooter(), which calls GameManager.Instance.TryCollectScooter(),
/// so GameManager.HasScooter becomes true, the HUD shows the scooter, and the player switches
/// to the riding sprites and scooter speed. The parked scooter then hides.
///
/// Needs a trigger Collider2D. Riding lasts for the rest of the level, because GameManager
/// keeps collected items until the level restarts.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class ScooterController : MonoBehaviour
{
    [SerializeField] private GameObject prompt;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private bool mountOnTouch = true;

    private PlayerController nearby;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (prompt != null)
            prompt.SetActive(false);
    }

    private void Update()
    {
        bool canMount = nearby != null && !nearby.IsRiding && !nearby.IsCollapsed && nearby.IsPlaying;
        if (prompt != null)
            prompt.SetActive(canMount);

        if (canMount && Input.GetKeyDown(interactKey))
            Mount();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
            return;

        nearby = player;
        if (mountOnTouch)
            Mount();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null && player == nearby)
            nearby = null;
    }

    private void Mount()
    {
        if (nearby == null || !nearby.TryMountScooter())
            return;

        if (prompt != null)
            prompt.SetActive(false);
        gameObject.SetActive(false);
    }
}
