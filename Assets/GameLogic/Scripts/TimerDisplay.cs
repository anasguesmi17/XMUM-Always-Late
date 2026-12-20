
using UnityEngine;
using TMPro;

public class TimerDisplay : MonoBehaviour
{
    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private TMP_Text timerText;

    private void Update()
    {
        if (countdownTimer == null || timerText == null)
            return;

        timerText.text = countdownTimer.GetFormattedTime();

        timerText.color = countdownTimer.RemainingTime <= 15f
            ? Color.red
            : Color.white;
    }
}
