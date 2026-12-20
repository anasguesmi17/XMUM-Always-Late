using UnityEngine;

// Fades a UI element out after a delay (e.g. the controls reminder once the player has read it).
public sealed class RetroFadeAfter : MonoBehaviour
{
    [SerializeField, Min(0f)] private float delay = 12f;
    [SerializeField, Min(0.05f)] private float fadeSeconds = 1f;

    private CanvasGroup group;
    private float clock;

    public void Configure(float seconds, float fade)
    {
        delay = seconds;
        fadeSeconds = fade;
    }

    private void OnEnable()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = false;
        clock = 0f;
    }

    private void Update()
    {
        clock += Time.unscaledDeltaTime;
        group.alpha = 1f - Mathf.Clamp01((clock - delay) / fadeSeconds);
    }
}
