using UnityEngine;

/// <summary>
/// Member 2 - camera follow + hit shake.
///
/// * With a <see cref="target"/> it smoothly follows the player (used in PlayerTest.unity).
/// * Without a target it only adds screen shake on top of whatever already moves the camera,
///   e.g. PrototypeCameraFollow in the levels. The shake offset is removed in Update (before any
///   follow script runs in LateUpdate) and re-applied last, so the follow never drifts.
/// Offsets snap to the 12 PPU pixel grid so the retro art never looks blurry.
/// </summary>
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(Camera))]
public sealed class PlayerCameraController : MonoBehaviour
{
    [Header("Follow (optional)")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(2.5f, 1.2f, -10f);
    [SerializeField, Min(0f)] private float smoothTime = 0.18f;
    [SerializeField] private bool followY = false;
    [SerializeField] private BoxCollider2D levelBounds;

    [Header("Shake")]
    [SerializeField, Min(0f)] private float maxShakeOffset = 0.35f;
    [SerializeField, Min(0f)] private float traumaDecay = 1.8f;
    [SerializeField, Min(1f)] private float shakeFrequency = 22f;
    [SerializeField, Min(1f)] private float pixelsPerUnit = 12f;

    private Camera view;
    private Vector3 velocity;
    private Vector3 appliedShake;
    private float trauma;
    private float seed;

    public float Trauma => trauma;

    /// <summary>Finds (or adds) the shake layer on the main camera.</summary>
    public static PlayerCameraController ForMainCamera()
    {
        Camera main = Camera.main;
        if (main == null)
            return null;

        return main.TryGetComponent(out PlayerCameraController existing)
            ? existing
            : main.gameObject.AddComponent<PlayerCameraController>();
    }

    private void Awake()
    {
        view = GetComponent<Camera>();
        seed = Random.value * 100f;
    }

    public void SetTarget(Transform newTarget) => target = newTarget;

    /// <summary>0..1, stacks up to 1. Shake strength grows with trauma squared.</summary>
    public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + amount);

    private void Update()
    {
        // Take last frame's shake off before any follow script reads the position.
        transform.position -= appliedShake;
        appliedShake = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (target != null)
            Follow();

        if (trauma <= 0f)
            return;

        float strength = trauma * trauma * maxShakeOffset;
        float t = Time.time * shakeFrequency;
        Vector3 shake = new Vector3(
            (Mathf.PerlinNoise(seed, t) * 2f - 1f) * strength,
            (Mathf.PerlinNoise(seed + 17.3f, t) * 2f - 1f) * strength,
            0f);
        shake.x = Mathf.Round(shake.x * pixelsPerUnit) / pixelsPerUnit;
        shake.y = Mathf.Round(shake.y * pixelsPerUnit) / pixelsPerUnit;

        transform.position += shake;
        appliedShake = shake;
        trauma = Mathf.Max(0f, trauma - traumaDecay * Time.deltaTime);
    }

    private void Follow()
    {
        Vector3 desired = target.position + offset;
        Vector3 current = transform.position;
        if (!followY)
            desired.y = offset.y;

        Vector3 result = Vector3.SmoothDamp(current, desired, ref velocity, smoothTime);
        result.z = offset.z;

        if (levelBounds != null)
        {
            Bounds b = levelBounds.bounds;
            float halfH = view.orthographicSize;
            float halfW = halfH * view.aspect;
            float minX = b.min.x + halfW, maxX = b.max.x - halfW;
            float minY = b.min.y + halfH, maxY = b.max.y - halfH;
            result.x = minX > maxX ? b.center.x : Mathf.Clamp(result.x, minX, maxX);
            result.y = minY > maxY ? b.center.y : Mathf.Clamp(result.y, minY, maxY);
        }

        transform.position = result;
    }
}
