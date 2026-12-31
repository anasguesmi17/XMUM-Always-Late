using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns Level 3 Rush-Hour Oncoming Student E-Scooters with a readable 0.65s right-edge telegraph:
///  Edge-of-screen Lane Arrow + Flashing '!' Warning + Scooter Bell SFX -> Fast Pass!
/// Supports both SteadySpeeder (red/orange) and WeavingStudent (purple/yellow 1-lane mid-screen shift).
/// </summary>
[DisallowMultipleComponent]
public sealed class OncomingScooterSpawner : MonoBehaviour
{
    [Header("Activation & Demo Mode")]
    [SerializeField] private bool spawnerEnabled = true;
    [SerializeField] private bool localCorridorDemoMode;
    [SerializeField] private float demoSpawnRightOffset = 8.5f;

    [Header("Sprites")]
    [SerializeField] private Sprite[] steadyRiderFrames = new Sprite[0];
    [SerializeField] private Sprite[] weavingRiderFrames = new Sprite[0];
    [SerializeField] private Sprite warningBadgeSprite;
    [SerializeField] private Sprite laneArrowSprite;

    [Header("Rush-Hour Tuning")]
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(4.2f, 7.2f);
    [SerializeField, Min(0.25f)] private float telegraphSeconds = 0.65f;
    [SerializeField] private Vector2 scooterSpeedRange = new Vector2(9.8f, 13.2f);
    [SerializeField, Min(0f)] private float energyCost = 16f;
    [SerializeField] private bool allowWeavingVariant = true;
    [SerializeField, Range(0f, 1f)] private float weavingChance = 0.45f;

    private static readonly float[] DiscreteLaneFractions = { 0.14f, 0.50f, 0.86f };
    private float nextSpawnTimer = 3.2f;
    private int lastLaneIndex = -1;

    public bool SpawnerEnabled => spawnerEnabled;

    public void SetSpawnerEnabled(bool active)
    {
        spawnerEnabled = active;
    }

    private void Start()
    {
        SyncFromProfile();
        nextSpawnTimer = Random.Range(2.4f, spawnIntervalRange.x);
    }

    private void SyncFromProfile()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director == null)
            return;

        if (warningBadgeSprite == null)
            warningBadgeSprite = director.AlertBadgeSprite;
        if (laneArrowSprite == null)
            laneArrowSprite = director.LaneArrowSprite;

        if (director.Profile != null && !localCorridorDemoMode)
        {
            spawnerEnabled = director.Profile.enableOncomingScooters;
            allowWeavingVariant = director.Profile.allowWeavingScooters;
            spawnIntervalRange = director.Profile.scooterIntervalRange;
            telegraphSeconds = director.Profile.scooterTelegraphSeconds;
            scooterSpeedRange = director.Profile.scooterSpeedRange;
            energyCost = director.Profile.scooterEnergyCost;
            weavingChance = director.Profile.weavingScooterChance;
        }
    }

    private void Update()
    {
        if (!spawnerEnabled || steadyRiderFrames == null || steadyRiderFrames.Length == 0)
            return;

        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && (!director.IsPlaying || (!localCorridorDemoMode && director.IsNearFinish)))
            return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        ObjectivePlayer activePlayer = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        if (!localCorridorDemoMode && director != null && activePlayer != null &&
            director.IsPastRandomSpawnerCutoff(activePlayer.transform.position.x))
            return;

        if (localCorridorDemoMode)
        {
            // In ObstacleTest showcase arena, only spawn when the student visits the Scooter Station!
            ObjectivePlayer p = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
            if (p != null && Mathf.Abs(p.transform.position.x - transform.position.x) > 13f)
                return;
        }

        nextSpawnTimer -= Time.deltaTime;
        if (nextSpawnTimer <= 0f)
        {
            nextSpawnTimer = Random.Range(spawnIntervalRange.x, spawnIntervalRange.y);
            bool weave = allowWeavingVariant &&
                         weavingRiderFrames != null && weavingRiderFrames.Length > 0 &&
                         Random.value < weavingChance;
            TriggerScooterWave(weave
                ? OncomingScooterHazard.Variant.WeavingStudent
                : OncomingScooterHazard.Variant.SteadySpeeder);
        }
    }

    public void TriggerScooterWave(OncomingScooterHazard.Variant variant)
    {
        StartCoroutine(SpawnTelegraphedScooterRoutine(variant));
    }

    private IEnumerator SpawnTelegraphedScooterRoutine(OncomingScooterHazard.Variant variant)
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        Vector2 lanes = director != null ? director.LaneBounds : new Vector2(-2.85f, 0.25f);

        int startLaneIdx = Random.Range(0, DiscreteLaneFractions.Length);
        if (startLaneIdx == lastLaneIndex)
            startLaneIdx = (startLaneIdx + 1) % DiscreteLaneFractions.Length;
        bool smart = director != null && director.SmartAttacks && !localCorridorDemoMode;
        if (smart && (director.NearJunction || director.SetPieceActive))
            yield break;
        if (smart && Random.value < 0.6f)
            startLaneIdx = StudentLane(director);                 // more often than not, the student has to move
        lastLaneIndex = startLaneIdx;

        int weaveLaneIdx = startLaneIdx;
        if (variant == OncomingScooterHazard.Variant.WeavingStudent)
        {
            if (startLaneIdx == 0)
                weaveLaneIdx = 1;
            else if (startLaneIdx == 2)
                weaveLaneIdx = 1;
            else
                weaveLaneIdx = Random.value < 0.5f ? 0 : 2;
        }

        float startLaneOffset = Mathf.Lerp(lanes.x, lanes.y, DiscreteLaneFractions[startLaneIdx]);
        float weaveLaneOffset = Mathf.Lerp(lanes.x, lanes.y, DiscreteLaneFractions[weaveLaneIdx]);

        ObjectivePlayer player = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        PrototypeRoad road = director != null ? director.Road : null;
        PrototypeRoad.Segment segment = PrototypeRoad.Segment.Approach;
        if (player != null && player.TryGetComponent(out TestPlayerMovement tpm))
            segment = tpm.Segment;

        // Avoid spawning oncoming traffic inside D5 Parking spur
        if (road != null && segment == PrototypeRoad.Segment.Parking)
            yield break;

        Camera cam = Camera.main;
        ObstacleFeedbackBridge.PlaySfx(ObstacleFeedbackBridge.SfxScooterBell, ObstacleFeedbackBridge.SfxSelect);

        var telegraphRoot = new GameObject("Scooter Lane Telegraph");
        telegraphRoot.transform.SetParent(transform, true);

        var arrowRenderer = CreateTelegraphPart(telegraphRoot.transform, "LaneArrow", laneArrowSprite, new Vector3(0f, 0.35f, 0f), 292);
        var badgeRenderer = CreateTelegraphPart(telegraphRoot.transform, "Exclamation", warningBadgeSprite, new Vector3(-0.62f, 0.38f, 0f), 293);
        if (variant == OncomingScooterHazard.Variant.WeavingStudent && arrowRenderer != null)
            arrowRenderer.color = ObstaclePalette.Yellow;

        float elapsed = 0f;
        while (elapsed < telegraphSeconds)
        {
            float edgeX = ComputeRightEdgeWorldX(cam);
            float elev = road != null ? road.Elevation(segment, edgeX) : 0f;
            telegraphRoot.transform.position = new Vector3(edgeX - 0.95f, elev + startLaneOffset, 0f);

            bool blinkOn = Mathf.FloorToInt(elapsed * 14f) % 2 == 0;
            if (badgeRenderer != null)
                badgeRenderer.enabled = blinkOn;
            if (arrowRenderer != null)
                arrowRenderer.transform.localPosition = new Vector3(Mathf.Sin(elapsed * 22f) * 0.12f, 0.35f, 0f);

            bool playing = (director == null || director.IsPlaying) &&
                           (GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.GameState.Playing);
            if (playing)
                elapsed += Time.deltaTime;
            yield return null;
        }

        float spawnX = ComputeRightEdgeWorldX(cam) + 1.8f;
        float weaveTriggerX = spawnX - 4.8f;
        Destroy(telegraphRoot);

        Sprite[] chosenFrames = variant == OncomingScooterHazard.Variant.WeavingStudent &&
                                weavingRiderFrames != null && weavingRiderFrames.Length > 0
            ? weavingRiderFrames
            : steadyRiderFrames;

        if (chosenFrames == null || chosenFrames.Length == 0)
            yield break;

        var scooterObj = new GameObject(variant == OncomingScooterHazard.Variant.WeavingStudent
            ? "Oncoming E-Scooter (Weaving)"
            : "Oncoming E-Scooter (Steady)");
        scooterObj.transform.SetParent(transform, true);
        scooterObj.transform.position = new Vector3(spawnX, startLaneOffset, 0f);

        var scooter = scooterObj.AddComponent<OncomingScooterHazard>();
        float chosenSpeed = Random.Range(scooterSpeedRange.x, scooterSpeedRange.y);
        scooter.Initialize(
            variant,
            chosenFrames,
            chosenSpeed,
            energyCost,
            startLaneOffset,
            weaveLaneOffset,
            weaveTriggerX,
            road,
            segment);
    }

    private static int StudentLane(ObstacleDirector director)
    {
        ObjectivePlayer student = director.Player;
        if (student == null)
            return 1;

        PrototypeRoad.Segment on = student.TryGetComponent(out TestPlayerMovement movement)
            ? movement.Segment : PrototypeRoad.Segment.Approach;
        Vector2 lanes = director.LaneBounds;
        float across = Mathf.InverseLerp(lanes.x, lanes.y, director.LaneOffset(on, student.transform.position));
        return Mathf.Clamp(Mathf.FloorToInt(across * DiscreteLaneFractions.Length), 0, DiscreteLaneFractions.Length - 1);
    }

    private float ComputeRightEdgeWorldX(Camera cam)
    {
        if (localCorridorDemoMode)
            return transform.position.x + demoSpawnRightOffset;

        if (cam != null)
            return cam.transform.position.x + cam.orthographicSize * cam.aspect;

        return transform.position.x + 12f;
    }

    private static SpriteRenderer CreateTelegraphPart(Transform parent, string name, Sprite sprite, Vector3 localPos, int order)
    {
        if (sprite == null)
            return null;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }
}
