using System.Collections.Generic;
using UnityEngine;

public sealed class PrototypeTraffic : MonoBehaviour
{
    private static readonly float[] TrafficLanes = { -1.24f, 0.04f, -0.60f };
    [SerializeField] private PrototypeTrafficSettings settings;
    [SerializeField] private PrototypeRoad road;
    [SerializeField] private GameManager manager;
    [SerializeField] private TestPlayerMovement player;
    [SerializeField] private Sprite rider;

    private readonly List<PrototypeOncomingScooter> active = new List<PrototypeOncomingScooter>();
    private float nextSpawn;
    private int laneIndex;

    private void Start() => nextSpawn = settings != null ? settings.spawnInterval : 0f;

    private void FixedUpdate()
    {
        if (settings == null || road == null || manager == null || rider == null || player == null ||
            manager.CurrentState != GameManager.GameState.Playing)
            return;

        active.RemoveAll(scooter => scooter == null);
        nextSpawn -= Time.fixedDeltaTime;
        if (nextSpawn > 0f || active.Count >= settings.maximumScooters || Mathf.Abs(player.HorizontalMotion) < 0.1f)
            return;

        if (SpawnAhead())
            nextSpawn = settings.spawnInterval;
    }

    private bool SpawnAhead()
    {
        PrototypeRoad.Segment segment = player.Segment;
        float direction = Mathf.Sign(player.HorizontalMotion);
        Vector2 bounds = road.Limits(segment);
        float playerX = player.transform.position.x;
        float x = Mathf.Clamp(road.AdvanceX(segment, playerX, direction * settings.spawnLead), bounds.x, bounds.y);
        if ((x - playerX) * direction < settings.minimumSpawnLead)
            return false;

        float lane = TrafficLanes[laneIndex++ % TrafficLanes.Length];
        var instance = new GameObject("Oncoming scooter");
        instance.transform.SetParent(transform, false);
        instance.transform.position = new Vector2(x, road.Elevation(segment, x) + lane);
        var scooter = instance.AddComponent<PrototypeOncomingScooter>();
        scooter.Initialize(road, segment, lane, -direction, settings, rider, player);
        active.Add(scooter);
        return true;
    }
}

