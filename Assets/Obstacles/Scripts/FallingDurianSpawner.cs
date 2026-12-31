using UnityEngine;

/// <summary>
/// Periodically drops telegraphed campus durians ahead of the player during Level 2 and Level 3.
/// Controlled automatically by ObstacleDirector & ObstacleLevelProfile.enableFallingDurians.
/// </summary>
[DisallowMultipleComponent]
public sealed class FallingDurianSpawner : MonoBehaviour
{
    [SerializeField] private bool spawnerEnabled = true;
    [SerializeField] private Sprite durianSprite;
    [SerializeField] private Sprite shadowSprite;
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(5.2f, 8.2f);
    [SerializeField] private Vector2 forwardLeadRange = new Vector2(2.0f, 5.8f);
    [SerializeField, Min(0.25f)] private float shadowTelegraphSeconds = 0.75f;
    [SerializeField, Min(0f)] private float energyCost = 12f;

    private float nextDropTimer = 4.2f;

    public bool SpawnerEnabled => spawnerEnabled;

    public void SetSpawnerEnabled(bool active)
    {
        spawnerEnabled = active;
    }

    private void Start()
    {
        SyncFromProfile();
        nextDropTimer = Random.Range(spawnIntervalRange.x * 0.75f, spawnIntervalRange.y);
    }

    private void SyncFromProfile()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director == null)
            return;

        if (shadowSprite == null)
            shadowSprite = director.ShadowSprite;

        if (director.Profile != null)
        {
            spawnerEnabled = director.Profile.enableFallingDurians;
            spawnIntervalRange = director.Profile.durianIntervalRange;
            shadowTelegraphSeconds = director.Profile.durianShadowTelegraphSeconds;
            energyCost = director.Profile.durianEnergyCost;
        }
    }

    private void Update()
    {
        if (!spawnerEnabled || durianSprite == null)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && (!director.IsPlaying || director.IsNearFinish))
            return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        nextDropTimer -= Time.deltaTime;
        if (nextDropTimer <= 0f)
        {
            nextDropTimer = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
            SpawnAheadOfPlayer(director);
        }
    }

    public FallingDurianHazard SpawnAheadOfPlayer(ObstacleDirector director = null)
    {
        if (director == null)
            director = ObstacleDirector.Instance;

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        if (player == null)
            return null;

        if (director != null && director.IsPastRandomSpawnerCutoff(player.transform.position.x))
            return null;

        float velX = ObstacleFeedbackBridge.GetPlayerHorizontalVelocity(player);
        float heading = Mathf.Abs(velX) > 0.15f ? Mathf.Sign(velX) : 1f;
        float targetX = player.transform.position.x + heading * Random.Range(forwardLeadRange.x, forwardLeadRange.y);

        PrototypeRoad.Segment seg = PrototypeRoad.Segment.Approach;
        if (player.TryGetComponent(out TestPlayerMovement tpm))
            seg = tpm.Segment;

        Vector2 lanes = director != null ? director.LaneBounds : new Vector2(-2.85f, 0.25f);
        float elev = director != null ? director.GetRoadElevation(seg, targetX) : 0f;
        float playerLaneOffset = player.transform.position.y - (director != null ? director.GetRoadElevation(seg, player.transform.position.x) : 0f);
        float chosenLane = Mathf.Clamp(playerLaneOffset + Random.Range(-0.85f, 0.85f), lanes.x + 0.15f, lanes.y - 0.15f);

        if (director != null && director.SmartAttacks)
        {
            if (director.NearJunction || director.SetPieceActive)
                return null;

            // Fall where the student is heading, but never through a shelter roof.
            targetX = player.transform.position.x + velX * (shadowTelegraphSeconds + 0.22f) + Random.Range(-0.4f, 0.4f);
            elev = director.GetRoadElevation(seg, targetX);
            chosenLane = Mathf.Clamp(playerLaneOffset, lanes.x + 0.15f, lanes.y - 0.15f);
            foreach (RetroShelterZone shelter in RetroShelterZone.Shelters)
                if (shelter != null && Mathf.Abs(shelter.transform.position.x - targetX) < shelter.WorldDryZone.width * 0.5f)
                    return null;
            foreach (PrototypeShelter shelter in FindObjectsOfType<PrototypeShelter>())
                if (shelter.TryGetComponent(out BoxCollider2D zone) && Mathf.Abs(shelter.transform.position.x - targetX) < zone.size.x * 0.5f)
                    return null;
        }

        if (director != null && director.IsPastRandomSpawnerCutoff(targetX))
            return null;

        return SpawnAtWorldSpot(new Vector2(targetX, elev + chosenLane));
    }

    public FallingDurianHazard SpawnAtWorldSpot(Vector2 worldSpot)
    {
        var go = new GameObject("Falling Durian");
        go.transform.SetParent(transform, true);
        var hazard = go.AddComponent<FallingDurianHazard>();
        hazard.ConfigureDrop(worldSpot, durianSprite, shadowSprite, shadowTelegraphSeconds, energyCost, false);
        return hazard;
    }
}
