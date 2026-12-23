using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 2 Tropical Sepang Pixel Rainstorm System:
///  - Renders camera-tracked 12-PPU diagonal pixel rain streaks across two depth layers
///  - Renders animated 2-frame ground & roof-eave pixel rain splashes
///  - Clips rain streaks & ground splashes underneath every RetroShelterZone (and PrototypeShelter!)
///  - Triggers occasional distant tropical thunder flashes
///  - Drives PlayerEnergy.IsRaining = true cleanly while active.
/// </summary>
[DisallowMultipleComponent]
public sealed class RetroWeatherController : MonoBehaviour
{
    private struct RainStreakParticle
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 RelativeOffset; // Offset relative to camera center
        public float Speed;
        public bool Foreground;
    }

    private struct RainSplashParticle
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 WorldPos;
        public float Age;
        public float Duration;
    }

    [Header("Weather State")]
    [SerializeField] private bool rainActive = true;
    [SerializeField] private bool allowKeyboardToggleInTestScene;
    [SerializeField] private KeyCode testToggleKey = KeyCode.R;

    [Header("12-PPU Pixel Weather Sprites")]
    [SerializeField] private Sprite rainStreakSprite;
    [SerializeField] private Sprite[] splashFrames = new Sprite[0];
    [SerializeField] private Sprite whitePixelSprite;

    [Header("Rainstorm & Thunder Tuning")]
    [SerializeField, Range(24, 160)] private int streakCount = 84;
    [SerializeField, Range(8, 48)] private int maxGroundSplashes = 22;
    [SerializeField] private Vector2 windVelocity = new Vector2(-5.4f, -17.5f);
    [SerializeField] private Vector2 thunderIntervalRange = new Vector2(7.5f, 13.5f);
    [SerializeField, Range(0f, 0.45f)] private float stormDarkenAlpha = 0.16f;

    private readonly List<RainStreakParticle> streaks = new List<RainStreakParticle>(128);
    private readonly List<RainSplashParticle> splashes = new List<RainSplashParticle>(32);
    private readonly List<Rect> legacyPrototypeShelterRects = new List<Rect>(8);

    private Transform poolRoot;
    private SpriteRenderer atmosphereOverlay;
    private Camera targetCamera;
    private PlayerEnergy trackedEnergy;
    private float nextThunderTimer = 6.5f;
    private float thunderFlashIntensity;
    private float splashRespawnClock;

    public bool IsRainActive => rainActive;

    private void Awake()
    {
        targetCamera = Camera.main;
        EnsureVisualPool();
    }

    private void Start()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (director != null && director.Profile != null && !allowKeyboardToggleInTestScene)
        {
            rainActive = director.Profile.enableTropicalRain;
            streakCount = director.Profile.rainStreakCount;
            thunderIntervalRange = director.Profile.thunderIntervalRange;
        }

        CacheLegacyPrototypeShelters();
        DisableLegacyPrototypeRainIfPresent();
        EnsureVisualPool();
        SyncRainStateToPlayer();
        nextThunderTimer = Random.Range(thunderIntervalRange.x * 0.6f, thunderIntervalRange.y);
    }

    private void OnDisable()
    {
        if (trackedEnergy != null)
            trackedEnergy.IsRaining = false;
    }

    public void SetRainActive(bool active)
    {
        rainActive = active;
        EnsureVisualPool();
        if (poolRoot != null)
            poolRoot.gameObject.SetActive(rainActive);

        SyncRainStateToPlayer();
    }

    public void ToggleRain()
    {
        SetRainActive(!rainActive);
        ObstacleDirector director = ObstacleDirector.Instance;
        ObjectivePlayer p = director != null ? director.Player : FindObjectOfType<ObjectivePlayer>();
        if (director != null && p != null)
        {
            director.SpawnPopup(
                p.transform.position + Vector3.up * 2.3f,
                rainActive ? "SEPANG RAINSTORM: ON" : "SUNNY CLEAR SKY: ON",
                rainActive ? ObstaclePalette.RainLight : ObstaclePalette.Yellow,
                0.95f,
                3.5f);
        }
    }

    private void CacheLegacyPrototypeShelters()
    {
        legacyPrototypeShelterRects.Clear();
        foreach (PrototypeShelter legacy in FindObjectsOfType<PrototypeShelter>(true))
        {
            if (legacy == null || legacy.GetComponent<RetroShelterZone>() != null)
                continue;

            Vector3 p = legacy.transform.position;
            float width = 4.2f;
            if (legacy.TryGetComponent(out BoxCollider2D box))
                width = Mathf.Max(width, box.size.x + 0.6f);

            legacyPrototypeShelterRects.Add(Rect.MinMaxRect(p.x - width * 0.5f, p.y - 1.4f, p.x + width * 0.5f, p.y + 2.15f));
        }
    }

    private void DisableLegacyPrototypeRainIfPresent()
    {
        if (!rainActive)
            return;

        foreach (PrototypeRain oldRain in FindObjectsOfType<PrototypeRain>(true))
        {
            if (oldRain != null && oldRain.gameObject.activeSelf)
                oldRain.enabled = false;
        }

        // Disable unclipped sheet rain if present so shelter roof rain-clipping stays clean!
        foreach (MonoBehaviour mb in FindObjectsOfType<MonoBehaviour>(true))
        {
            if (mb != null && mb.GetType().Name == "RetroRain")
                mb.gameObject.SetActive(false);
        }
    }

    private void EnsureVisualPool()
    {
        if (poolRoot == null)
        {
            Transform existing = transform.Find("RainParticlePool");
            if (existing == null)
            {
                var go = new GameObject("RainParticlePool");
                go.transform.SetParent(transform, false);
                existing = go.transform;
            }
            poolRoot = existing;
        }

        if (atmosphereOverlay == null && whitePixelSprite != null)
        {
            Transform existingOverlay = poolRoot.Find("StormAtmosphereOverlay");
            if (existingOverlay == null)
            {
                var go = new GameObject("StormAtmosphereOverlay");
                go.transform.SetParent(poolRoot, false);
                existingOverlay = go.transform;
            }
            atmosphereOverlay = existingOverlay.GetComponent<SpriteRenderer>();
            if (atmosphereOverlay == null)
                atmosphereOverlay = existingOverlay.gameObject.AddComponent<SpriteRenderer>();
            atmosphereOverlay.sprite = whitePixelSprite;
            atmosphereOverlay.sortingOrder = 245;
        }

        if (rainStreakSprite != null && streaks.Count < streakCount)
        {
            float halfW = 16f;
            float halfH = 9.5f;
            float tiltAngle = Mathf.Atan2(windVelocity.y, windVelocity.x) * Mathf.Rad2Deg + 90f;

            while (streaks.Count < streakCount)
            {
                int idx = streaks.Count;
                bool fg = idx % 3 != 0;
                var go = new GameObject("RainStreak_" + idx);
                go.transform.SetParent(poolRoot, false);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, tiltAngle);
                go.transform.localScale = fg ? Vector3.one : Vector3.one * 0.8f;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = rainStreakSprite;
                sr.color = fg ? ObstaclePalette.RainLight : ObstaclePalette.RainMid;
                sr.sortingOrder = fg ? 242 : -12;

                streaks.Add(new RainStreakParticle
                {
                    Transform = go.transform,
                    Renderer = sr,
                    RelativeOffset = new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH)),
                    Speed = fg ? Random.Range(0.95f, 1.22f) : Random.Range(0.72f, 0.92f),
                    Foreground = fg
                });
            }
        }

        if (splashFrames != null && splashFrames.Length > 0 && splashes.Count < maxGroundSplashes)
        {
            while (splashes.Count < maxGroundSplashes)
            {
                int idx = splashes.Count;
                var go = new GameObject("RainSplash_" + idx);
                go.transform.SetParent(poolRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = splashFrames[0];
                sr.color = ObstaclePalette.RainLight;
                sr.sortingOrder = 48;
                sr.enabled = false;

                splashes.Add(new RainSplashParticle
                {
                    Transform = go.transform,
                    Renderer = sr,
                    WorldPos = Vector2.zero,
                    Age = 99f,
                    Duration = 0.22f
                });
            }
        }

        poolRoot.gameObject.SetActive(rainActive);
    }

    private void SyncRainStateToPlayer()
    {
        ObstacleDirector director = ObstacleDirector.Instance;
        if (trackedEnergy == null)
        {
            trackedEnergy = director != null && director.Energy != null
                ? director.Energy
                : FindObjectOfType<PlayerEnergy>();
        }

        if (trackedEnergy != null)
            trackedEnergy.IsRaining = rainActive;
    }

    private void Update()
    {
        if (allowKeyboardToggleInTestScene && Input.GetKeyDown(testToggleKey))
            ToggleRain();

        SyncRainStateToPlayer();
        if (!rainActive)
            return;

        if (targetCamera == null)
            targetCamera = Camera.main;

        bool playing = GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.GameState.Playing;
        float dt = playing ? Time.deltaTime : 0f;

        Vector2 camCenter = targetCamera != null ? (Vector2)targetCamera.transform.position : (Vector2)transform.position;
        float halfH = targetCamera != null ? targetCamera.orthographicSize + 1.8f : 9.5f;
        float halfW = targetCamera != null ? targetCamera.orthographicSize * targetCamera.aspect + 2.5f : 16f;

        UpdateThunderAndOverlay(camCenter, halfW, halfH, dt);
        UpdateRainStreaks(camCenter, halfW, halfH, dt);
        UpdateGroundSplashes(camCenter, halfW, dt);
    }

    private void UpdateThunderAndOverlay(Vector2 camCenter, float halfW, float halfH, float dt)
    {
        if (dt > 0f)
        {
            nextThunderTimer -= dt;
            if (nextThunderTimer <= 0f)
            {
                nextThunderTimer = Random.Range(thunderIntervalRange.x, thunderIntervalRange.y);
                thunderFlashIntensity = 1f;
            }

            if (thunderFlashIntensity > 0f)
                thunderFlashIntensity = Mathf.MoveTowards(thunderFlashIntensity, 0f, dt * 3.4f);
        }

        if (atmosphereOverlay == null)
            return;

        atmosphereOverlay.transform.position = new Vector3(camCenter.x, camCenter.y, 0f);
        float pixelUnit = atmosphereOverlay.sprite != null ? atmosphereOverlay.sprite.bounds.size.x : 1f;
        atmosphereOverlay.transform.localScale = new Vector3(
            (halfW * 2.4f) / Mathf.Max(0.01f, pixelUnit),
            (halfH * 2.4f) / Mathf.Max(0.01f, pixelUnit),
            1f);

        if (thunderFlashIntensity > 0.05f)
        {
            atmosphereOverlay.color = new Color(0.92f, 0.96f, 1f, thunderFlashIntensity * 0.28f);
        }
        else
        {
            atmosphereOverlay.color = new Color(0.09f, 0.13f, 0.22f, stormDarkenAlpha);
        }
    }

    private void UpdateRainStreaks(Vector2 camCenter, float halfW, float halfH, float dt)
    {
        for (int i = 0; i < streaks.Count; i++)
        {
            RainStreakParticle s = streaks[i];
            s.RelativeOffset += windVelocity * (s.Speed * dt);

            if (s.RelativeOffset.x < -halfW)
                s.RelativeOffset.x += halfW * 2f;
            else if (s.RelativeOffset.x > halfW)
                s.RelativeOffset.x -= halfW * 2f;

            if (s.RelativeOffset.y < -halfH)
            {
                s.RelativeOffset.y += halfH * 2f;
                s.RelativeOffset.x = Random.Range(-halfW, halfW);
            }

            Vector2 worldPos = camCenter + s.RelativeOffset;
            bool clippedUnderShelter = IsClippedByShelterRoof(worldPos, out float roofY);
            if (clippedUnderShelter)
            {
                // Visually hide streak underneath covered bus stop / walkway roof & spawn occasional roof splash!
                s.Renderer.enabled = false;
                if (dt > 0f && Random.value < 0.06f)
                    SpawnSplashAt(new Vector2(worldPos.x, roofY + 0.05f));
            }
            else
            {
                s.Renderer.enabled = true;
                s.Transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            }

            streaks[i] = s;
        }
    }

    private void UpdateGroundSplashes(Vector2 camCenter, float halfW, float dt)
    {
        if (splashFrames == null || splashFrames.Length == 0)
            return;

        if (dt > 0f)
        {
            splashRespawnClock -= dt;
            if (splashRespawnClock <= 0f)
            {
                splashRespawnClock = 0.035f;
                ObstacleDirector dir = ObstacleDirector.Instance;
                Vector2 lanes = dir != null ? dir.LaneBounds : new Vector2(-2.85f, 0.25f);
                float worldX = camCenter.x + Random.Range(-halfW * 0.9f, halfW * 0.9f);
                float elev = dir != null ? dir.GetRoadElevation(PrototypeRoad.Segment.Approach, worldX) : 0f;
                float worldY = elev + Random.Range(lanes.x - 0.6f, lanes.y + 0.4f);
                Vector2 candidate = new Vector2(worldX, worldY);

                if (!IsClippedByShelterRoof(candidate, out _))
                    SpawnSplashAt(candidate);
            }
        }

        for (int i = 0; i < splashes.Count; i++)
        {
            RainSplashParticle sp = splashes[i];
            if (sp.Age < sp.Duration)
            {
                sp.Age += dt;
                if (sp.Age >= sp.Duration)
                {
                    sp.Renderer.enabled = false;
                }
                else
                {
                    sp.Renderer.enabled = true;
                    int frameIdx = Mathf.Clamp(
                        Mathf.FloorToInt((sp.Age / sp.Duration) * splashFrames.Length),
                        0,
                        splashFrames.Length - 1);
                    sp.Renderer.sprite = splashFrames[frameIdx];
                }
            }

            splashes[i] = sp;
        }
    }

    private void SpawnSplashAt(Vector2 worldPos)
    {
        for (int i = 0; i < splashes.Count; i++)
        {
            RainSplashParticle sp = splashes[i];
            if (sp.Age < sp.Duration)
                continue;

            sp.WorldPos = worldPos;
            sp.Age = 0f;
            sp.Duration = Random.Range(0.16f, 0.25f);
            sp.Transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            sp.Renderer.enabled = true;
            sp.Renderer.sprite = splashFrames[0];
            splashes[i] = sp;
            return;
        }
    }

    private bool IsClippedByShelterRoof(Vector2 worldPos, out float roofY)
    {
        IReadOnlyList<RetroShelterZone> zones = RetroShelterZone.Shelters;
        for (int i = 0; i < zones.Count; i++)
        {
            RetroShelterZone zone = zones[i];
            if (zone != null && zone.ClipsRainPoint(worldPos))
            {
                roofY = zone.RoofWorldY;
                return true;
            }
        }

        for (int i = 0; i < legacyPrototypeShelterRects.Count; i++)
        {
            Rect r = legacyPrototypeShelterRects[i];
            if (worldPos.x >= r.xMin && worldPos.x <= r.xMax && worldPos.y <= r.yMax && worldPos.y >= r.yMin)
            {
                roofY = r.yMax;
                return true;
            }
        }

        roofY = 0f;
        return false;
    }
}
