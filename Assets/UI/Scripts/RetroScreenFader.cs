using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Full-screen fade to and from black in a few hard steps (retro style).
// Blocks clicks while the screen is dark. Uses unscaled time, so it also works while paused.
[RequireComponent(typeof(Image))]
public sealed class RetroScreenFader : MonoBehaviour
{
    private static readonly float[] Steps = { 0.25f, 0.5f, 0.75f, 1f };

    [SerializeField, Min(0.01f)] private float stepSeconds = 0.07f;

    private Image image;
    private Coroutine running;

    private void Awake()
    {
        image = GetComponent<Image>();
        SetAlpha(1f);
    }

    public void FadeIn()
    {
        if (running != null)
            StopCoroutine(running);
        running = StartCoroutine(Fade(false));
    }

    // Use with "yield return fader.FadeOut();" to wait until the screen is black.
    public Coroutine FadeOut()
    {
        if (running != null)
            StopCoroutine(running);
        running = StartCoroutine(Fade(true));
        return running;
    }

    private IEnumerator Fade(bool toBlack)
    {
        for (int i = 0; i < Steps.Length; i++)
        {
            SetAlpha(toBlack ? Steps[i] : 1f - Steps[i]);
            yield return new WaitForSecondsRealtime(stepSeconds);
        }

        running = null;
    }

    private void SetAlpha(float alpha)
    {
        image.color = new Color(0f, 0f, 0f, alpha);
        image.enabled = alpha > 0f;
        image.raycastTarget = alpha > 0f;
    }
}
