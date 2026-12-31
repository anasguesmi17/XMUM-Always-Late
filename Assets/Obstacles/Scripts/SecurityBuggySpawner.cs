using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns Level 4 Night Campus Security Patrol Buggies with a diegetic 0.85s right-edge telegraph:
///  A warm 12-PPU headlight cone (sortingOrder = 265, above NightVision's 260 darkness) sweeps onto
///  the incoming lane + flashing '!' alert before the buggy enters.
/// Enforces a strict 3-lane fairness check so all 3 lanes are NEVER blocked simultaneously.
/// </summary>
[DisallowMultipleComponent]
public sealed class SecurityBuggySpawner : MonoBehaviour
{
    [Header("Activation & Demo Mode")]
    [SerializeField] private bool spawnerEnabled;
    [SerializeField] private bool localCorridorDemoMode;
    [SerializeField] private bool singleDemoTriggerPerVisit = true;
    [SerializeField] private float demoTriggerRadius = 6.5f;
    [SerializeField] private float demoSpawnRightOffset = 9.5f;

    [Header("Sprites")]
    [SerializeField] private Sprite[] buggyFrames = new Sprite[0];
    [SerializeField] private Sprite headlightBeamSprite;
    [SerializeField] private Sprite warningBadgeSprite;

    [Header("Night Patrol Tuning")]
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(5.4f, 8.0f);
    [SerializeField, Min(0.35f)] private float telegraphSeconds = 1.0f;
    [SerializeField, Min(2f)] private float buggySpeed = 5.6f;
    [SerializeField, Min(0f)] private float energyCost = 12f;

    private static readonly float[] DiscreteLaneFractions = { 0.14f, 0.50f, 0.86f };
    private float nextSpawnTimer = 3.4f;
    private int lastLaneIndex = -1;
    private bool demoTriggeredThisVisit;

    public bool SpawnerEnabled => spawnerEnabled;

    public void SetSpawnerEnabled(bool active)
    {
        spawnerEnabled = active;
    }

    private void Start()
    {
        SyncFromProfile();
        nextSpawnTimer = Random.Range(2.4f, Mathf.Max(2.8f, spawnIntervalRange.x * 0.85f));
    }

    private void SyncFromProfile()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director == null)
            return;

        if (warningBadgeSprite == null)
            warningBadgeSprite = director.AlertBadgeSprite;

        if (director.Profile != null && !localCorridorDemoMode)
        {
            spawnerEnabled = director.Profile.enableSecurityBuggy;
            spawnIntervalRange = director.Profile.buggyIntervalRange;
            telegraphSeconds = director.Profile.buggyTelegraphSeconds;
            buggySpeed = director.Profile.buggySpeed;
            energyCost = director.Profile.buggyEnergyCost;
        }
    }

    private void Update()
    {
        if (!spawnerEnabled || buggyFrames == null || buggyFrames.Length == 0)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && (!director.IsPlaying || (!localCorridorDemoMode && director.IsNearFinish)))
            return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        if (!localCorridorDemoMode && director != null && player != null &&
            director.IsPastRandomSpawnerCutoff(player.transform.position.x))
            return;

        if (localCorridorDemoMode && player != null)
        {
            float dist = Mathf.Abs(player.transform.position.x - transform.position.x);
            if (dist > demoTriggerRadius)
            {
                if (dist > demoTriggerRadius + 4f)
                    demoTriggeredThisVisit = false; // Resets only if you walk away and revisit Station 8!
                return;
            }

            if (singleDemoTriggerPerVisit)
            {
                if (!demoTriggeredThisVisit)
                {
                    demoTriggeredThisVisit = true;
                    TriggerBuggyPatrol(false);
                }
                return;
            }
        }

        nextSpawnTimer -= Time.deltaTime;
        if (nextSpawnTimer <= 0f)
        {
            nextSpawnTimer = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
            TriggerBuggyPatrol(false);
        }
    }

    public void TriggerBuggyPatrol(bool forceSpawn = true)
    {
        if (buggyFrames == null || buggyFrames.Length == 0)
            return;
        StartCoroutine(SpawnTelegraphedBuggyRoutine(forceSpawn));
    }

    private IEnumerator SpawnTelegraphedBuggyRoutine(bool forceSpawn)
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (!forceSpawn && !localCorridorDemoMode && director != null && (director.NearJunction || director.SetPieceActive))
            yield break;

        Vector2 lanes = director != null ? director.LaneBounds : new Vector2(-2.85f, 0.25f);
        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        PrototypeRoad road = director != null ? director.Road : null;
        PrototypeRoad.Segment segment = PrototypeRoad.Segment.Approach;
        if (player != null && player.TryGetComponent(out TestPlayerMovement tpm))
            segment = tpm.Segment;

        if (road != null && segment == PrototypeRoad.Segment.Parking)
            yield break;

        Camera cam = Camera.main;
        float rightEdgeX = ComputeRightEdgeWorldX(cam);
        float minHazardWindowX = player != null ? player.transform.position.x - 1.5f : rightEdgeX - 18f;
        float maxHazardWindowX = rightEdgeX + buggySpeed * (telegraphSeconds + 1.1f);

        if (!TryChooseFairLane(director, player, lanes, segment, minHazardWindowX, maxHazardWindowX, forceSpawn, out int chosenLaneIdx))
            yield break; // Two lanes are already occupied nearby — skip this cycle so a free lane always exists!

        lastLaneIndex = chosenLaneIdx;
        float chosenLaneOffset = Mathf.Lerp(lanes.x, lanes.y, DiscreteLaneFractions[chosenLaneIdx]);

        ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxScooterBell, ObstacleFeedbackBridge.SfxWarning);

        var telegraphRoot = new GameObject("Security Buggy Headlight Telegraph");
        telegraphRoot.transform.SetParent(transform, true);

        SpriteRenderer beamSr = null;
        if (headlightBeamSprite != null)
        {
            var beamGo = new GameObject("HeadlightWarningCone");
            beamGo.transform.SetParent(telegraphRoot.transform, false);
            beamGo.transform.localPosition = new Vector3(0.35f, 0.42f, 0f);
            beamSr = beamGo.AddComponent<SpriteRenderer>();
            beamSr.sprite = headlightBeamSprite;
            beamSr.sortingOrder = SecurityBuggyHazard.HeadlightSortingOrder; // 265 > NightVision 260!
        }

        SpriteRenderer badgeSr = null;
        if (warningBadgeSprite != null)
        {
            var badgeGo = new GameObject("Exclamation");
            badgeGo.transform.SetParent(telegraphRoot.transform, false);
            badgeGo.transform.localPosition = new Vector3(-0.95f, 0.48f, 0f);
            badgeSr = badgeGo.AddComponent<SpriteRenderer>();
            badgeSr.sprite = warningBadgeSprite;
            badgeSr.sortingOrder = 295;
        }

        float elapsed = 0f;
        while (elapsed < telegraphSeconds)
        {
            float edgeX = ComputeRightEdgeWorldX(cam);
            float elev = road != null ? road.Elevation(segment, edgeX) : 0f;
            telegraphRoot.transform.position = new Vector3(edgeX, elev + chosenLaneOffset, 0f);

            float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, telegraphSeconds));
            if (beamSr != null)
            {
                // Headlight cone sweeps onto the lane from the right screen edge as the buggy approaches
                float lengthScale = Mathf.Lerp(0.45f, 1.28f, progress);
                float pulse = 0.65f + 0.30f * Mathf.Sin(elapsed * 18f);
                beamSr.transform.localScale = new Vector3(lengthScale, Mathf.Lerp(0.75f, 1.05f, progress), 1f);
                beamSr.color = new Color(1f, 0.96f, 0.80f, Mathf.Clamp(pulse, 0.45f, 0.92f));
            }

            if (badgeSr != null)
                badgeSr.enabled = Mathf.FloorToInt(elapsed * 14f) % 2 == 0;

            bool playing = (director == null || director.IsPlaying) &&
                           (GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.GameState.Playing);
            if (playing)
                elapsed += Time.deltaTime;

            yield return null;
        }

        float spawnX = ComputeRightEdgeWorldX(cam) + 1.45f;
        Destroy(telegraphRoot);

        var buggyObj = new GameObject("Campus Security Buggy");
        buggyObj.transform.SetParent(transform, true);
        buggyObj.transform.position = new Vector3(spawnX, chosenLaneOffset, 0f);

        var buggy = buggyObj.AddComponent<SecurityBuggyHazard>();
        buggy.Initialize(
            buggyFrames,
            headlightBeamSprite,
            buggySpeed,
            energyCost,
            chosenLaneIdx,
            chosenLaneOffset,
            road,
            segment);
    }

    private bool TryChooseFairLane(
        ObstacleDirector director,
        ObjectivePlayer player,
        Vector2 lanes,
        PrototypeRoad.Segment segment,
        float minX,
        float maxX,
        bool forceOnPlayerLane,
        out int selectedLane)
    {
        if (forceOnPlayerLane && player != null)
        {
            float elev = director != null ? director.GetRoadElevation(segment, player.transform.position.x) : 0f;
            selectedLane = OffsetToLaneIndex(player.transform.position.y - elev, lanes);
            return true;
        }

        bool[] blocked = new bool[DiscreteLaneFractions.Length];

        void MarkOffsetIfInWindow(Vector3 worldPos)
        {
            if (worldPos.x < minX || worldPos.x > maxX)
                return;
            float elev = director != null ? director.GetRoadElevation(segment, worldPos.x) : 0f;
            int idx = OffsetToLaneIndex(worldPos.y - elev, lanes);
            blocked[idx] = true;
        }

        foreach (SecurityBuggyHazard activeBuggy in SecurityBuggyHazard.Active)
        {
            if (activeBuggy != null)
                blocked[Mathf.Clamp(activeBuggy.LaneIndex, 0, blocked.Length - 1)] = true;
        }

        foreach (OncomingScooterHazard scooter in FindObjectsOfType<OncomingScooterHazard>())
            if (scooter != null && scooter.isActiveAndEnabled)
                MarkOffsetIfInWindow(scooter.transform.position);

        foreach (LizardHazard lizard in FindObjectsOfType<LizardHazard>())
            if (lizard != null && lizard.isActiveAndEnabled)
                MarkOffsetIfInWindow(lizard.transform.position);

        foreach (BushSnakeHazard snake in FindObjectsOfType<BushSnakeHazard>())
            if (snake != null && snake.isActiveAndEnabled)
                MarkOffsetIfInWindow(snake.transform.position);

        foreach (FurongGooseFamilyHazard goose in FindObjectsOfType<FurongGooseFamilyHazard>())
            if (goose != null && goose.isActiveAndEnabled)
                MarkOffsetIfInWindow(goose.transform.position);

        foreach (MonkeyHazard monkey in FindObjectsOfType<MonkeyHazard>())
            if (monkey != null && monkey.isActiveAndEnabled)
                MarkOffsetIfInWindow(monkey.transform.position);

        int blockedCount = 0;
        for (int i = 0; i < blocked.Length; i++)
            if (blocked[i])
                blockedCount++;

        // Fairness guarantee: if 2+ lanes are already busy in the arrival window, never block the last open lane!
        if (blockedCount >= DiscreteLaneFractions.Length - 1)
        {
            selectedLane = 1;
            return false;
        }

        int preferred = Random.Range(0, DiscreteLaneFractions.Length);
        if (preferred == lastLaneIndex)
            preferred = (preferred + 1) % DiscreteLaneFractions.Length;

        if (!localCorridorDemoMode && director != null && director.SmartAttacks && player != null && Random.value < 0.65f)
        {
            float elev = director.GetRoadElevation(segment, player.transform.position.x);
            preferred = OffsetToLaneIndex(player.transform.position.y - elev, lanes);
        }

        // Pick preferred lane if unblocked (leaves at least 1 other free lane since blockedCount <= 1); otherwise pick an unblocked lane
        for (int step = 0; step < DiscreteLaneFractions.Length; step++)
        {
            int candidate = (preferred + step) % DiscreteLaneFractions.Length;
            if (!blocked[candidate])
            {
                selectedLane = candidate;
                return true;
            }
        }

        selectedLane = 1;
        return false;
    }

    private static int OffsetToLaneIndex(float laneOffset, Vector2 lanes)
    {
        float t = Mathf.InverseLerp(lanes.x, lanes.y, laneOffset);
        return Mathf.Clamp(Mathf.FloorToInt(t * DiscreteLaneFractions.Length), 0, DiscreteLaneFractions.Length - 1);
    }

    private float ComputeRightEdgeWorldX(Camera cam)
    {
        // Always spawn at the player's actual right camera edge when a live camera exists (so [B] & Station 8 always appear right on screen!)
        if (cam != null)
            return cam.transform.position.x + cam.orthographicSize * cam.aspect;

        if (localCorridorDemoMode)
            return transform.position.x + demoSpawnRightOffset;

        return transform.position.x + 12f;
    }
}
