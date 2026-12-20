using UnityEngine;

// Slowly moves a UI element in one direction, then stops after a set distance
// (the sun rising behind the window). Moves in whole pixel steps for the retro look.
public sealed class RetroDrift : MonoBehaviour
{
    [SerializeField] private Vector2 velocity = new Vector2(0f, 8f);
    [SerializeField, Min(0f)] private float maxDistance = 120f;
    [SerializeField] private float snap = 8f;

    private RectTransform rect;
    private Vector2 start;
    private float clock;

    public void Configure(Vector2 unitsPerSecond, float distance, float pixelSnap)
    {
        velocity = unitsPerSecond;
        maxDistance = distance;
        snap = pixelSnap;
    }

    private void Awake()
    {
        rect = (RectTransform)transform;
        start = rect.anchoredPosition;
    }

    private void Update()
    {
        clock += Time.unscaledDeltaTime;
        Vector2 offset = Vector2.ClampMagnitude(velocity * clock, maxDistance);
        if (snap > 0f)
            offset = new Vector2(Mathf.Round(offset.x / snap) * snap, Mathf.Round(offset.y / snap) * snap);
        rect.anchoredPosition = start + offset;
    }
}
