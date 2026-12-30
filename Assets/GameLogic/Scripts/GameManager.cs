using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CountdownTimer))]
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Paused, Won, Lost, Loading }
    public const string ScooterId = "scooter";

    [SerializeField] private CountdownTimer countdownTimer;
    [SerializeField] private LevelSettings settings;
    [SerializeField] private bool enableEscapeKey = true;

    public static GameManager Instance { get; private set; }
    public GameState CurrentState { get; private set; } = GameState.Loading;
    public CountdownTimer Timer => countdownTimer;
    public LevelSettings Settings => settings;
    public bool HasScooter => HasCollectible(ScooterId);
    public bool IsGameCompleted => CurrentState == GameState.Won && settings != null && settings.isFinalLevel;
    public bool CanAdvance => CurrentState == GameState.Won && !IsGameCompleted && settings != null &&
        !string.IsNullOrWhiteSpace(settings.nextScenePath) &&
        Application.CanStreamedLevelBeLoaded(settings.nextScenePath);
    public string Feedback { get; private set; } = "";
    public LevelSettings.Objective CurrentObjective =>
        settings != null && settings.objectives != null && objectiveIndex < settings.objectives.Length
            ? settings.objectives[objectiveIndex]
            : null;

    public event Action<GameState> StateChanged;
    public event Action ProgressChanged;

    private readonly HashSet<string> collectibles = new HashSet<string>(StringComparer.Ordinal);
    private int objectiveIndex;
    private bool ownsTimeScale;

    private void Awake()
    {
        if (countdownTimer == null)
            countdownTimer = GetComponent<CountdownTimer>();

        if (Instance != null && Instance != this)
        {
            if (countdownTimer != null && countdownTimer != Instance.Timer)
                countdownTimer.ResetTimer();

            enabled = false;
            return;
        }

        Instance = this;

        if (countdownTimer == null || (settings != null && !settings.ValidateObjectives()))
        {
            if (countdownTimer != null)
                countdownTimer.ResetTimer();

            Debug.LogError("Assign a countdown timer and give each level objective a unique ID.", this);
            return;
        }

        countdownTimer.Expired += LoseGame;
        if (settings != null)
            countdownTimer.ResetTimer(settings.duration);
        else
            countdownTimer.ResetTimer();

        SetState(GameState.Playing);
    }

    private void Update()
    {
        if (!enableEscapeKey || !Input.GetKeyDown(KeyCode.Escape))
            return;

        if (CurrentState == GameState.Playing)
            PauseGame();
        else if (CurrentState == GameState.Paused)
            ResumeGame();
    }

    public void PauseGame() => Transition(GameState.Playing, GameState.Paused);
    public void ResumeGame() => Transition(GameState.Paused, GameState.Playing);

    public void WinGame()
    {
        if (CurrentObjective == null)
            Transition(GameState.Playing, GameState.Won);
    }

    public void LoseGame() => Transition(GameState.Playing, GameState.Lost);

    public bool HasCollectible(string id) => id != null && collectibles.Contains(id);

    public bool TryCollectScooter() => TryCollect(ScooterId, "Scooter");

    public bool TryCollect(string id, string displayName)
    {
        if (CurrentState != GameState.Playing || string.IsNullOrWhiteSpace(id) || !collectibles.Add(id))
            return false;

        Report($"{displayName} collected");
        return true;
    }

    public bool TryReachCheckpoint(string id)
    {
        LevelSettings.Objective objective = CurrentObjective;
        if (CurrentState != GameState.Playing || objective == null || objective.id != id)
            return false;

        if (!string.IsNullOrEmpty(objective.requiredCollectible) && !HasCollectible(objective.requiredCollectible))
        {
            Report($"Required item: {objective.requiredCollectible}");
            return false;
        }

        objectiveIndex++;
        Report($"Completed · {objective.description}");
        if (CurrentObjective == null)
            WinGame();

        return true;
    }

    public void RestartLevel()
    {
        if (CurrentState != GameState.Loading)
            LoadScene(gameObject.scene.path, true);
    }

    public void NextLevel()
    {
        if (CanAdvance)
            LoadScene(settings.nextScenePath, false);
    }

    public void ReturnToMainMenu()
    {
        if (CurrentState != GameState.Loading)
            LoadScene(GameSceneNavigation.MainMenuPath, false);
    }

    private void LoadScene(string path, bool restarting)
    {
        if (string.IsNullOrEmpty(path))
            return;

        bool inBuild = Application.CanStreamedLevelBeLoaded(path);
        if (!inBuild)
        {
#if UNITY_EDITOR
            if (!restarting || UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) == null)
#endif
            {
                Report("Scene is unavailable");
                return;
            }
        }

        GameState previous = CurrentState;
        SetState(GameState.Loading);
        try
        {
#if UNITY_EDITOR
            if (!inBuild)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(path, LoadSceneMode.Single);
        }
        catch (Exception exception)
        {
            SetState(previous);
            Debug.LogException(exception, this);
            Report("Could not load scene");
        }
    }

    private void Transition(GameState from, GameState to)
    {
        if (CurrentState == from)
            SetState(to);
    }

    private void SetState(GameState state)
    {
        bool victory = state == GameState.Won && CurrentState == GameState.Playing;
        CurrentState = state;
        if (victory && settings != null && settings.duration > 0f)
        {
            string scene = gameObject.scene.name;
            for (int level = 1; level <= 5; level++)
                if (scene == "Level" + level)
                    GameProgress.RecordWin(level, countdownTimer.RemainingTime / settings.duration);
        }

        if (state == GameState.Playing)
            countdownTimer.StartTimer();
        else
            countdownTimer.StopTimer();

        Time.timeScale = state == GameState.Playing || state == GameState.Loading ? 1f : 0f;
        ownsTimeScale = Time.timeScale == 0f;
        StateChanged?.Invoke(state);
    }

    private void Report(string message)
    {
        Feedback = message;
        ProgressChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (countdownTimer != null)
            countdownTimer.Expired -= LoseGame;

        if (ownsTimeScale)
            Time.timeScale = 1f;

        Instance = null;
    }
}

