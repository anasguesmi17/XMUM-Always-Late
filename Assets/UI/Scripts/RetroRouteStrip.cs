using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The route strip on the HUD: LY5 --*-- BRIDGE ---- A3 ---- A1.
// It only draws what it is told, so the levels and the UI test scene can both use it.
public sealed class RetroRouteStrip : MonoBehaviour
{
    public readonly struct Landmark
    {
        public readonly string Name;
        public readonly float Position; // 0 = start of the route, 1 = classroom

        public Landmark(string name, float position)
        {
            Name = name;
            Position = position;
        }
    }

    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform student;
    [SerializeField] private TMP_Text percent;
    [SerializeField] private RectTransform[] stops = Array.Empty<RectTransform>();
    [SerializeField] private Image[] nodes = Array.Empty<Image>();
    [SerializeField] private TMP_Text[] labels = Array.Empty<TMP_Text>();

    private static readonly Color Ahead = RetroPalette.Hex(0x8A8AA8);

    private readonly List<Landmark> route = new List<Landmark>();
    private float shown = -1f;

    public void SetRoute(IEnumerable<Landmark> landmarks)
    {
        route.Clear();
        route.AddRange(landmarks);
        route.Sort((a, b) => a.Position.CompareTo(b.Position));
        if (route.Count > stops.Length)
            route.RemoveRange(stops.Length, route.Count - stops.Length);

        for (int i = 0; i < stops.Length; i++)
        {
            bool used = i < route.Count;
            stops[i].gameObject.SetActive(used);
            if (!used)
                continue;

            MoveTo(stops[i], route[i].Position);
            labels[i].text = route[i].Name;
        }

        shown = -1f;
    }

    public void SetProgress(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        if (!Mathf.Approximately(fraction, shown))
        {
            shown = fraction;
            fill.anchorMax = new Vector2(fraction, 1f);
            MoveTo(student, fraction);
            percent.text = Mathf.FloorToInt(fraction * 100f) + "%";
        }

        // Passed landmarks are green, the next one blinks yellow, the rest are grey.
        bool nextFound = false;
        bool blink = Mathf.Repeat(Time.unscaledTime, 0.7f) < 0.4f;
        for (int i = 0; i < route.Count; i++)
        {
            bool passed = fraction >= route[i].Position - 0.005f;
            bool next = !passed && !nextFound;
            nextFound |= next;
            nodes[i].color = passed ? RetroPalette.Green : next && blink ? RetroPalette.Yellow : Ahead;
            labels[i].color = passed ? RetroPalette.Green : next ? RetroPalette.Yellow : RetroPalette.Cream;
        }
    }

    private void MoveTo(RectTransform item, float fraction)
    {
        Vector2 position = item.anchoredPosition;
        position.x = track.anchoredPosition.x + (Mathf.Clamp01(fraction) - 0.5f) * track.rect.width;
        item.anchoredPosition = position;
    }
}
