using UnityEngine;

/// <summary>
/// Put on scooter root with a trigger Collider2D. Press E near it to mount,
/// and E again while riding to dismount. Player requires PlayerController.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class ScooterController : MonoBehaviour
{
    [SerializeField] private Collider2D interactionCollider;
    [SerializeField] private Transform riderMountPoint;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private Vector2 fallbackLocalOffset = new Vector2(0f, -0.15f);

    private PlayerController nearbyPlayer;
    private PlayerController rider;
    private bool mounted;

    private void Reset()
    {
        interactionCollider = GetComponent<Collider2D>();
        if (interactionCollider) interactionCollider.isTrigger = true;
    }

    private void Awake()
    {
        if (!interactionCollider) interactionCollider = GetComponent<Collider2D>();
        if (interactionCollider) interactionCollider.isTrigger = true;
    }

    private void Update()
    {
        if (mounted)
        {
            if (Input.GetKeyDown(interactKey) && rider) rider.DismountScooter();
        }
        else if (nearbyPlayer && Input.GetKeyDown(interactKey))
            nearbyPlayer.TryMountScooter(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player) nearbyPlayer = player;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player && player == nearbyPlayer) nearbyPlayer = null;
    }

    public void AttachRider(PlayerController player)
    {
        if (!player || mounted) return;
        rider = player;
        mounted = true;
        if (interactionCollider) interactionCollider.enabled = false;

        transform.SetParent(player.transform, false);
        transform.localPosition = riderMountPoint ? Vector3.zero : (Vector3)fallbackLocalOffset;
    }

    public void DetachRider()
    {
        if (!mounted) return;
        Vector3 dropPosition = rider
            ? rider.transform.position + new Vector3(0.65f, 0f, 0f)
            : transform.position;

        transform.SetParent(null, true);
        transform.position = dropPosition;
        if (interactionCollider) interactionCollider.enabled = true;
        rider = null;
        nearbyPlayer = null;
        mounted = false;
    }

    private void OnDisable()
    {
        if (mounted && rider) rider.DismountScooter();
    }
}
