using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Brings the main menu campus to life: the camera pans slowly along the main entrance, the layers move
// at different speeds (and lean a little towards the mouse), and the time of day goes round from
// morning to sunset to night. NextTime() jumps to the next one (click the alarm clock).
public sealed class RetroMenuScene : MonoBehaviour
{
    [Serializable]
    public sealed class Layer
    {
        public RectTransform root;
        public RawImage back, front;        // front fades in over back when the time changes
        public Texture[] times = new Texture[0];   // morning, sunset, night
        public float depth = 1f;            // 0 = infinitely far away, 1 = as close as the road
    }

    [SerializeField] private Layer[] layers = new Layer[0];
    [SerializeField] private Graphic[] actors = new Graphic[0];          // people, animals, trees: tinted to match
    [SerializeField] private CanvasGroup[] nightOnly = new CanvasGroup[0];
    [SerializeField] private RectTransform sun, moon;
    [SerializeField] private TMP_Text clock, clockNote;
    [SerializeField] private float panDistance = 280f, panSeconds = 70f, mouseLean = 24f;
    [SerializeField, Min(10f)] private float secondsPerTime = 40f;
    [SerializeField] private float pixel = 3f;

    private static readonly Color[] Tints = { Color.white, new Color(1f, 0.82f, 0.74f), new Color(0.52f, 0.56f, 0.8f) };
    private static readonly string[] Times = { "07:57", "18:57", "23:57" };
    private static readonly string[] Notes = { "CLASS STARTS 8:00!", "DINNER AT D6 7:00!", "HOMEWORK DUE 12:00!" };
    private static readonly float[] SunHeights = { 640f, 470f, 120f };
    private static readonly float[] MoonHeights = { 120f, 120f, 660f };

    private int current, target;
    private float blend = 1f, waiting, pan;
    private Vector2 lean;

    public int TimeOfDay => target;

    public void Configure(Layer[] sceneLayers, Graphic[] tinted, CanvasGroup[] night, RectTransform sunDisc,
        RectTransform moonDisc, TMP_Text clockText, TMP_Text noteText)
    {
        layers = sceneLayers;
        actors = tinted;
        nightOnly = night;
        sun = sunDisc;
        moon = moonDisc;
        clock = clockText;
        clockNote = noteText;
    }

    private void Start() => Apply();

    public void NextTime()
    {
        if (blend < 1f)
            return;
        target = (current + 1) % Times.Length;
        blend = 0f;
        waiting = 0f;
        foreach (Layer layer in layers)
            layer.front.texture = layer.times[target];
        clock.text = Times[target];
        clockNote.text = Notes[target];
    }

    private void Update()
    {
        float delta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        waiting += delta;
        if (waiting >= secondsPerTime)
            NextTime();

        if (blend < 1f)
        {
            blend = Mathf.Min(1f, blend + delta / 2.5f);
            Apply();
            if (blend >= 1f)
            {
                current = target;
                foreach (Layer layer in layers)
                    layer.back.texture = layer.times[current];
                Apply();
            }
        }

        pan += delta;
        Vector2 mouse = new Vector2(Input.mousePosition.x / Mathf.Max(1, Screen.width) * 2f - 1f,
            Input.mousePosition.y / Mathf.Max(1, Screen.height) * 2f - 1f);
        mouse = new Vector2(Mathf.Clamp(mouse.x, -1f, 1f), Mathf.Clamp(mouse.y, -1f, 1f));
        lean = Vector2.Lerp(lean, mouse * mouseLean, delta * 3f);
        float camera = Mathf.Sin(pan / panSeconds * Mathf.PI * 2f) * panDistance + lean.x;
        foreach (Layer layer in layers)
        {
            Vector2 position = layer.root.anchoredPosition;
            position.x = -Mathf.Round(camera * layer.depth / pixel) * pixel;
            layer.root.anchoredPosition = position;
        }
    }

    private void Apply()
    {
        float smooth = Mathf.SmoothStep(0f, 1f, blend);
        foreach (Layer layer in layers)
        {
            layer.front.color = new Color(1f, 1f, 1f, blend < 1f ? smooth : 0f);
            layer.front.enabled = blend < 1f;
        }

        Color tint = Color.Lerp(Tints[current], Tints[target], smooth);
        foreach (Graphic actor in actors)
            actor.color = tint;
        float night = Mathf.Lerp(current == 2 ? 1f : 0f, target == 2 ? 1f : 0f, smooth);
        foreach (CanvasGroup group in nightOnly)
            group.alpha = night;
        SetHeight(sun, Mathf.Lerp(SunHeights[current], SunHeights[target], smooth));
        SetHeight(moon, Mathf.Lerp(MoonHeights[current], MoonHeights[target], smooth));
    }

    private void SetHeight(RectTransform disc, float y) =>
        disc.anchoredPosition = new Vector2(disc.anchoredPosition.x, Mathf.Round(y / pixel) * pixel);
}
