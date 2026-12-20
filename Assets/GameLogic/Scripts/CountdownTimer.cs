using System;
using UnityEngine;

public class CountdownTimer : MonoBehaviour
{
    [SerializeField, Min(1f)] private float levelDuration = 180f;

    public float RemainingTime { get; private set; }
    public bool IsTimerRunning { get; private set; }
    public event Action Expired;

    private bool initialized;

    private void Start()
    {
        if (initialized)
            return;

        ResetTimer();
        StartTimer();
    }

    private void Update()
    {
        if (!IsTimerRunning)
            return;

        RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
        if (RemainingTime > 0f)
            return;

        StopTimer();
        Expired?.Invoke();
    }

    public void StartTimer() => IsTimerRunning = RemainingTime > 0f;
    public void StopTimer() => IsTimerRunning = false;
    public void ResetTimer() => ResetTimer(levelDuration);

    public void ResetTimer(float duration)
    {
        initialized = true;
        RemainingTime = Mathf.Max(1f, duration);
        StopTimer();
    }

    public string GetFormattedTime()
    {
        int seconds = Mathf.CeilToInt(RemainingTime);
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }
}

