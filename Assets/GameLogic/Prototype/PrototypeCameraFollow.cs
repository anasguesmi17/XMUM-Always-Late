using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class PrototypeCameraFollow : MonoBehaviour
{
    private const float LandscapeAspect = 16f / 9f;
    [SerializeField] private PrototypeRoad road;
    [SerializeField] private Transform player;
    [SerializeField] private TestPlayerMovement movement;
    [SerializeField] private float cameraHeight = 2.5f;
    [SerializeField, Min(0f)] private float leadDistance = 4.7f;
    [SerializeField, Min(0f)] private float movingLead = 0.65f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.24f;

    private Camera view;
    private Vector2 followVelocity;
    private float heading = 1f;

    private void Awake()
    {
        view = GetComponent<Camera>();
        UpdateViewport();
        if (player != null && road != null)
            PlaceCamera(Target());
    }

    private void LateUpdate()
    {
        UpdateViewport();
        if (player == null || road == null || Time.deltaTime <= 0f)
            return;

        Vector2 target = Target();
        PlaceCamera(Vector2.SmoothDamp(transform.position, target, ref followVelocity, smoothTime));
    }

    private void UpdateViewport()
    {
        float screenAspect = view.targetTexture == null
            ? (float)Screen.width / Mathf.Max(1, Screen.height)
            : (float)view.targetTexture.width / Mathf.Max(1, view.targetTexture.height);

        float width = Mathf.Min(1f, LandscapeAspect / screenAspect);
        float height = Mathf.Min(1f, screenAspect / LandscapeAspect);
        view.rect = new Rect((1f - width) * 0.5f, (1f - height) * 0.5f, width, height);
        view.aspect = LandscapeAspect;
    }

    private Vector2 Target()
    {
        float motion = movement != null ? movement.HorizontalMotion : 0f;
        if (Mathf.Abs(motion) > 0.1f)
            heading = Mathf.Sign(motion);

        float xOffset = (leadDistance + Mathf.Clamp01(Mathf.Abs(motion) / 5f) * movingLead) * heading;
        float x = player.position.x + xOffset;
        PrototypeRoad.Segment segment = movement != null ? movement.Segment : PrototypeRoad.Segment.Approach;
        float height = road.Elevation(segment, Mathf.Lerp(player.position.x, x, 0.4f));
        return new Vector2(x, height + cameraHeight);
    }

    private void PlaceCamera(Vector2 center)
    {
        float halfWidth = view.orthographicSize * LandscapeAspect;
        Vector2 bounds = road.WorldLimits;
        float x = bounds.y - bounds.x <= halfWidth * 2f
            ? (bounds.x + bounds.y) * 0.5f
            : Mathf.Clamp(center.x, bounds.x + halfWidth, bounds.y - halfWidth);
        transform.position = new Vector3(x, center.y, transform.position.z);
    }
}

