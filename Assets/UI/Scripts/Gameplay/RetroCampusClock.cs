using TMPro;
using UnityEngine;

// The campus clock: ticks towards the deadline as the timer runs out.
// Levels 1-3: 07:57 to 08:00. Level 4: 23:50 to 23:59. Level 5: 08:57 to 09:00.
[RequireComponent(typeof(TMP_Text))]
public sealed class RetroCampusClock : MonoBehaviour
{
    private TMP_Text label;
    private int level;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        string scene = gameObject.scene.name;
        level = scene == "Level4" ? 4 : scene == "Level5" ? 5 : 1;
    }

    private void Update()
    {
        string time = TimeNow(level, out bool urgent);
        bool blink = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
        label.text = blink ? time : time.Replace(':', ' ');
        label.color = urgent ? RetroPalette.Red : RetroPalette.Yellow;
    }

    /// <summary>The time of day in this level as "HH:MM". Urgent is true just before the deadline.</summary>
    public static string TimeNow(int level, out bool urgent)
    {
        int start = level == 4 ? 23 * 3600 + 50 * 60 : level == 5 ? 8 * 3600 + 57 * 60 : 7 * 3600 + 57 * 60;
        int length = level == 4 ? 540 : 180;
        int lastPart = level == 4 ? 60 : 30;

        GameManager manager = GameManager.Instance;
        float used = manager == null || manager.Timer == null || manager.Settings == null ? 0f
            : 1f - manager.Timer.RemainingTime / Mathf.Max(1f, manager.Settings.duration);
        int seconds = Mathf.Clamp(Mathf.RoundToInt(used * length), 0, length);
        urgent = seconds >= length - lastPart;
        int total = start + seconds;
        return $"{total / 3600:00}:{total / 60 % 60:00}";
    }
}
