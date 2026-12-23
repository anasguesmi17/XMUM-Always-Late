using UnityEngine;

// Gently bobs an element up and down in pixel steps (used on the game title).
public sealed class RetroBob : MonoBehaviour
{
    [SerializeField] private float height = 10f;
    [SerializeField, Min(0.1f)] private float period = 1.6f;

    private RectTransform rect;
    private Vector2 rest;

    public void Configure(float bobHeight, float seconds)
    {
        height = bobHeight;
        period = seconds;
    }

    private void Awake()
    {
        rect = (RectTransform)transform;
        rest = rect.anchoredPosition;
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / period);
        rect.anchoredPosition = rest + new Vector2(0f, Mathf.Round(wave * 2f) / 2f * height);
    }

    private void OnDisable()
    {
        if (rect != null)
            rect.anchoredPosition = rest;
    }
}
