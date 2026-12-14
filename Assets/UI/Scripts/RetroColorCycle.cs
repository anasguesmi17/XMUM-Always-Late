using UnityEngine;
using UnityEngine.UI;

// Steps an image through a list of colours (fairy lights, blinking screens).
// "offset" starts each light at a different colour so a row of them twinkles.
[RequireComponent(typeof(Graphic))]
public sealed class RetroColorCycle : MonoBehaviour
{
    [SerializeField] private Color[] colors = { Color.white };
    [SerializeField, Min(0.05f)] private float stepSeconds = 0.4f;
    [SerializeField] private int offset;

    private Graphic graphic;

    public void Configure(Color[] palette, float seconds, int startOffset)
    {
        colors = palette;
        stepSeconds = seconds;
        offset = startOffset;
    }

    private void Awake() => graphic = GetComponent<Graphic>();

    private void Update()
    {
        if (colors.Length == 0)
            return;
        int step = Mathf.FloorToInt(Time.unscaledTime / stepSeconds) + offset;
        graphic.color = colors[step % colors.Length];
    }
}
