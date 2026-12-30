using UnityEngine;

/// <summary>
/// Member 2 - small 12-PPU dust puffs behind the student's shoes while sprinting (LeftShift).
/// Uses a small fixed pool, so nothing is created or destroyed while the game runs.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerSprintDust : MonoBehaviour
{
    [SerializeField, Min(0.02f)] private float spawnInterval = 0.12f;
    [SerializeField, Min(0.05f)] private float lifetime = 0.36f;
    [SerializeField] private Vector2 drift = new Vector2(-0.7f, 0.35f);

    private const int PoolSize = 5;
    private readonly SpriteRenderer[] puffs = new SpriteRenderer[PoolSize];
    private readonly float[] born = new float[PoolSize];
    private readonly float[] facing = new float[PoolSize];
    private Sprite[] frames;
    private PlayerController controller;
    private SpriteRenderer body;
    private Transform pool;
    private float nextSpawn;
    private int next;

    private void Start()
    {
        controller = GetComponent<PlayerController>();
        body = GetComponent<SpriteRenderer>();
        PlayerArtLibrary library = PlayerArtLibrary.Load();
        frames = library != null ? library.dustFrames : null;
        if (frames == null || frames.Length == 0 || controller == null)
        {
            enabled = false;
            return;
        }

        // Not a child of the student: a puff has to stay behind on the road.
        pool = new GameObject("Sprint Dust").transform;
        for (int i = 0; i < PoolSize; i++)
        {
            puffs[i] = new GameObject("Puff").AddComponent<SpriteRenderer>();
            puffs[i].transform.SetParent(pool, false);
            puffs[i].enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (pool != null) Destroy(pool.gameObject);
    }

    private void LateUpdate()
    {
        if (controller.IsSprinting && controller.IsMoving && Time.time >= nextSpawn)
        {
            nextSpawn = Time.time + spawnInterval;
            Spawn();
        }

        for (int i = 0; i < PoolSize; i++)
        {
            if (!puffs[i].enabled) continue;
            float age = (Time.time - born[i]) / lifetime;
            if (age >= 1f)
            {
                puffs[i].enabled = false;
                continue;
            }

            puffs[i].sprite = frames[Mathf.Min(frames.Length - 1, (int)(age * frames.Length))];
            puffs[i].transform.position += new Vector3(drift.x * facing[i], drift.y, 0f) * Time.deltaTime;
        }
    }

    private void Spawn()
    {
        SpriteRenderer puff = puffs[next];
        born[next] = Time.time;
        facing[next] = body.flipX ? -1f : 1f;
        puff.transform.position = transform.position + new Vector3(-0.5f * facing[next], 0.2f, 0f);
        puff.flipX = body.flipX;
        puff.sprite = frames[0];
        puff.sortingLayerID = body.sortingLayerID;
        puff.sortingOrder = body.sortingOrder - 1;
        puff.enabled = true;
        next = (next + 1) % PoolSize;
    }
}
