using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class GameLogicTestHud : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private int levelNumber;
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private PrototypeRoad road;
    [SerializeField] private TestPlayerMovement movement;
    [SerializeField] private Image progress;
    [SerializeField] private TMP_Text progressLabel;
    [SerializeField] private TMP_Text objective;
    [SerializeField] private TMP_Text scooter;
    [SerializeField] private TMP_Text feedback;
    [SerializeField] private GameObject feedbackToast;
    [SerializeField] private TMP_Text energyLabel;
    [SerializeField] private Image energyFill;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject lossPanel;
    [SerializeField] private GameObject nextButton;

    private int displayedProgress = -1;
    private float feedbackUntil;

    private void OnEnable()
    {
        if (manager != null)
            manager.ProgressChanged += ShowFeedback;
    }

    private void OnDisable()
    {
        if (manager != null)
            manager.ProgressChanged -= ShowFeedback;
    }

    private void ShowFeedback()
    {
        feedback.text = manager.Feedback;
        feedbackUntil = Time.time + 3f;
    }

    private void Update()
    {
        if (manager == null || energy == null)
            return;

        var state = manager.CurrentState;
        pauseButton.SetActive(state == GameManager.GameState.Playing);
        pausePanel.SetActive(state == GameManager.GameState.Paused);
        victoryPanel.SetActive(state == GameManager.GameState.Won);
        lossPanel.SetActive(state == GameManager.GameState.Lost);
        nextButton.SetActive(manager.CanAdvance);

        LevelSettings.Objective activeObjective = manager.CurrentObjective;
        bool showScooter = levelNumber == 0 || levelNumber == 3;
        bool atJunction = showScooter && road != null && movement != null &&
            road.AtJunction(energy.transform.position.x) &&
            movement.Segment == PrototypeRoad.Segment.Approach && !manager.HasScooter;
        bool atParking = movement != null && movement.Segment == PrototypeRoad.Segment.Parking;
        objective.text = atParking && manager.HasScooter ? "Return left to the junction, then ride uphill"
            : activeObjective?.description ?? "Route complete";
        if (showScooter)
            scooter.text = atJunction ? movement.ParkingRequested
            ? "D5 selected  |  Go right to the scooter"
            : "Right: LY3  |  E or Down: select D5"
            : manager.HasScooter ? "Riding scooter" : "On foot   |   D5 scooter optional";
        else
            scooter.text = levelNumber == 2
                ? energy.IsSheltered ? "Sheltered" : energy.IsRaining ? "Rain  |  Find shelter to recover faster" : ""
                : "Reach the checkpoints in order";

        if (road != null && movement != null && progress != null && progressLabel != null)
        {
            float fraction = state == GameManager.GameState.Won ? 1f : road.Progress(movement.Segment, energy.transform.position.x);
            progress.fillAmount = fraction;
            int percent = Mathf.FloorToInt(fraction * 100f);
            if (percent != displayedProgress)
            {
                displayedProgress = percent;
                progressLabel.text = levelNumber > 0 ? $"Level {levelNumber}  |  {percent}%" : $"Route  {percent}%";
            }
        }
        scooter.color = manager.HasScooter || energy.IsSheltered ? new Color32(116, 237, 182, 255) : new Color32(251, 199, 112, 255);
        if (feedbackToast != null)
            feedbackToast.SetActive(state == GameManager.GameState.Playing && Time.time < feedbackUntil);
        energyFill.fillAmount = energy.Fraction;
        energyFill.color = energy.CurrentCondition == PlayerEnergy.Condition.Normal
            ? new Color32(116, 237, 182, 255)
            : new Color32(255, 165, 99, 255);
        energyLabel.text = energy.CurrentCondition == PlayerEnergy.Condition.Collapsed
            ? "Hold Space to breathe"
            : $"{Mathf.CeilToInt(energy.Current)} energy";
    }
}

