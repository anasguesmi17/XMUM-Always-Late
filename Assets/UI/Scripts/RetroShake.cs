using UnityEngine;

// Rattles an element every few seconds, like a ringing alarm clock.
public sealed class RetroShake : MonoBehaviour
{
    [SerializeField] private float angle = 7f;
    [SerializeField] private float shakeSeconds = 0.7f;
    [SerializeField] private float pauseSeconds = 2.3f;

    private float clock;

    public void Configure(float degrees, float shakeTime, float pauseTime)
    {
        angle = degrees;
        shakeSeconds = shakeTime;
        pauseSeconds = pauseTime;
    }

    private void Update()
    {
        clock = Mathf.Repeat(clock + Time.unscaledDeltaTime, shakeSeconds + pauseSeconds);
        float z = 0f;
        if (clock < shakeSeconds)
            z = Mathf.FloorToInt(clock / 0.06f) % 2 == 0 ? angle : -angle;
        transform.localRotation = Quaternion.Euler(0f, 0f, z);
    }

    private void OnDisable() => transform.localRotation = Quaternion.identity;
}
