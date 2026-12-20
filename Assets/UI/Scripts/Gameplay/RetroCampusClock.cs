using TMPro;
using UnityEngine;

// The campus clock: shows 07:57 when the level starts and ticks to 08:00 as the timer runs out.
[RequireComponent(typeof(TMP_Text))]
public sealed class RetroCampusClock : MonoBehaviour
{
    private TMP_Text label;

    private void Awake() => label = GetComponent<TMP_Text>();

    private void Update()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || manager.Timer == null || manager.Settings == null)
            return;

        float used = 1f - manager.Timer.RemainingTime / Mathf.Max(1f, manager.Settings.duration);
        int seconds = Mathf.Clamp(Mathf.FloorToInt(used * 180f), 0, 180);   // 3 real minutes: 7:57 -> 8:00
        int total = 7 * 3600 + 57 * 60 + seconds;
        bool blink = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
        label.text = $"{total / 3600:00}{(blink ? ":" : " ")}{total / 60 % 60:00}";
        label.color = seconds > 150 ? RetroPalette.Red : RetroPalette.Yellow;
    }
}
