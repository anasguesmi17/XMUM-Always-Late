using UnityEngine;

// Blinks an element on and off (alarm clock, "low time" warnings, prompts).
[RequireComponent(typeof(CanvasGroup))]
public sealed class RetroBlink : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float visibleSeconds = 0.6f;
    [SerializeField, Min(0.05f)] private float hiddenSeconds = 0.4f;

    private CanvasGroup group;
    private float clock;

    public void Configure(float visible, float hidden)
    {
        visibleSeconds = visible;
        hiddenSeconds = hidden;
    }

    private void Awake() => group = GetComponent<CanvasGroup>();

    private void OnEnable()
    {
        clock = 0f;
        if (group != null)
            group.alpha = 1f;
    }

    private void Update()
    {
        clock = Mathf.Repeat(clock + Time.unscaledDeltaTime, visibleSeconds + hiddenSeconds);
        group.alpha = clock < visibleSeconds ? 1f : 0f;
    }

    private void OnDisable()
    {
        if (group != null)
            group.alpha = 1f;
    }
}
