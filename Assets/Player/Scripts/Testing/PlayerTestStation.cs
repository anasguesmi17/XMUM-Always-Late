using UnityEngine;

/// <summary>
/// PlayerTest.unity only - a labelled pad that exercises one player feature when the student walks on it.
/// Hazard: TryTakeHazardHit (red flash, invulnerability, camera shake).
/// Puddle: ApplyTemporarySlow (hydroplane slow).
/// Drain: drains energy fast so Dizzy and Collapsed can be tested in seconds.
/// Rest: restores energy (like a shelter) - hold Space to see the breathing pose.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public sealed class PlayerTestStation : MonoBehaviour
{
    public enum Kind { Hazard, Puddle, Drain, Rest }

    [SerializeField] private Kind kind = Kind.Hazard;
    [SerializeField, Min(0f)] private float hazardCost = 12f;
    [SerializeField, Min(0.1f)] private float hazardRepeat = 1.2f;
    [SerializeField, Range(0.05f, 1f)] private float slowMultiplier = 0.65f;
    [SerializeField, Min(0.1f)] private float slowSeconds = 1.2f;
    [SerializeField, Min(0f)] private float energyPerSecond = 35f;

    private float nextHit;

    public Kind StationKind => kind;

    private void Reset() => GetComponent<Collider2D>().isTrigger = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
            return;

        if (kind == Kind.Puddle)
            player.ApplyTemporarySlow(slowMultiplier, slowSeconds);
        else if (kind == Kind.Hazard)
            Hit(player);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null)
            return;

        switch (kind)
        {
            case Kind.Hazard:
                if (Time.time >= nextHit) Hit(player);
                break;
            case Kind.Drain:
                player.Energy.Drain(energyPerSecond * Time.deltaTime);
                break;
            case Kind.Rest:
                player.Energy.Restore(energyPerSecond * Time.deltaTime);
                break;
        }
    }

    private void Hit(PlayerController player)
    {
        if (player.TryTakeHazardHit(hazardCost))
            nextHit = Time.time + hazardRepeat;
    }
}
