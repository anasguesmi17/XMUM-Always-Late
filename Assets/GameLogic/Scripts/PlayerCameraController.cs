using UnityEngine;

/// <summary>
/// Smooth orthographic 2D camera follow. Assign target and optional level bounds.
/// Do not add this if the project already uses a Cinemachine follow camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class PlayerCameraController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);
    [Min(0f)] [SerializeField] private float smoothTime = 0.18f;
    [SerializeField] private bool followX = true;
    [SerializeField] private bool followY = true;
    [SerializeField] private BoxCollider2D levelBounds;

    private Camera cam;
    private Vector3 velocity;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
    }

    public void SetTarget(Transform newTarget) { target = newTarget; }

    private void LateUpdate()
    {
        if (!target) return;

        Vector3 desired = target.position + offset;
        Vector3 current = transform.position;
        if (!followX) desired.x = current.x;
        if (!followY) desired.y = current.y;

        Vector3 result = Vector3.SmoothDamp(current, desired, ref velocity, smoothTime);
        result.z = offset.z;

        if (levelBounds)
        {
            Bounds b = levelBounds.bounds;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float minX = b.min.x + halfW, maxX = b.max.x - halfW;
            float minY = b.min.y + halfH, maxY = b.max.y - halfH;
            result.x = minX > maxX ? b.center.x : Mathf.Clamp(result.x, minX, maxX);
            result.y = minY > maxY ? b.center.y : Mathf.Clamp(result.y, minY, maxY);
        }

        transform.position = result;
    }
}
