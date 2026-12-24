using UnityEngine;

// Drives UITest.unity: buttons that put the real in-game UI into every state without playing a level.
// The scene has a real GameManager and PlayerEnergy, so the HUD and screens react exactly as they do in the game.
public sealed class RetroUIShowcase : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private LevelSettings settings;
    [SerializeField] private PlayerEnergy energy;
    [SerializeField] private RetroToast toast;
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private float routeLength = 100f;

    private float targetEnergy = 1f;
    private float targetX;
    private bool timerRunning;

    private bool Playing => manager.CurrentState == GameManager.GameState.Playing;

    private void Start()
    {
        settings.isFinalLevel = false;
        toast.Show("UI SHOWCASE: CLICK ANY BUTTON", RetroPalette.Cream, RetroPalette.Ink);
    }

    private void OnDestroy() => settings.isFinalLevel = false;   // the asset is shared with the editor

    private void Update()
    {
        if (!Playing)
            return;

        // The clock only runs when asked to, so nobody loses while looking around.
        if (manager.Timer.IsTimerRunning != timerRunning)
        {
            if (timerRunning) manager.Timer.StartTimer();
            else manager.Timer.StopTimer();
        }

        bool collapsed = energy.CurrentCondition == PlayerEnergy.Condition.Collapsed;
        float difference = targetEnergy * energy.Maximum - energy.Current;
        energy.IsBreathing = collapsed && targetEnergy > 0f;     // a collapsed student only recovers by breathing
        if (!collapsed && difference > 0f)
            energy.Restore(Mathf.Min(difference, 120f * Time.deltaTime));
        else if (!collapsed && difference < 0f)
            energy.Drain(Mathf.Min(-difference, 120f * Time.deltaTime));

        Vector3 at = energy.transform.position;
        at.x = Mathf.MoveTowards(at.x, targetX, routeLength * 0.8f * Time.deltaTime);
        energy.transform.position = at;

        // The "YOU COLLAPSED!" warning is drawn over the middle of the screen, so make room for it.
        panel.alpha = Mathf.MoveTowards(panel.alpha, collapsed ? 0.15f : 1f, 4f * Time.deltaTime);
    }

    // ---------- HUD ----------

    public void SetTime(float seconds) => manager.Timer.ResetTimer(seconds);
    public void ToggleTimer() => timerRunning = !timerRunning;
    public void SetEnergy(float fraction) => targetEnergy = Mathf.Clamp01(fraction);
    public void SetRoute(float fraction) => targetX = Mathf.Clamp01(fraction) * routeLength;

    public void ToggleRain()
    {
        energy.IsRaining = !energy.IsRaining;
        if (!energy.IsRaining)
            energy.IsSheltered = false;
    }

    public void ToggleShelter() => energy.IsSheltered = !energy.IsSheltered;
    public void CollectScooter() => manager.TryCollectScooter();

    // ---------- Messages ----------

    public void ShowTip() => toast.Show("TIP: GRAB THE SCOOTER AT D5 TO GO FASTER", RetroPalette.Cream, RetroPalette.Ink);
    public void ShowWarning() => toast.Show("HURRY UP! 30 SECONDS LEFT!", RetroPalette.Red, RetroPalette.Cream, true);
    public void ShowSuccess() => toast.Show("CHECKPOINT! REACH A2", RetroPalette.Green, RetroPalette.Ink);

    public void ShowQueue()
    {
        toast.Show("MESSAGES WAIT THEIR TURN", RetroPalette.Cream, RetroPalette.Ink);
        toast.Show("THIS ONE CAME SECOND", RetroPalette.Yellow, RetroPalette.Ink);
        toast.Show("AND THIS ONE LAST", RetroPalette.Green, RetroPalette.Ink);
    }

    // ---------- Screens ----------

    public void ShowPause() => manager.PauseGame();
    public void ShowLose() => manager.LoseGame();
    public void ShowWin() => Finish(false);
    public void ShowFinal() => Finish(true);
    public void ResetAll() => manager.RestartLevel();

    private void Finish(bool finalLevel)
    {
        settings.isFinalLevel = finalLevel;
        manager.TryReachCheckpoint(manager.CurrentObjective != null ? manager.CurrentObjective.id : "");
    }

    // ---------- Sound ----------

    public void PlaySound(string clip) => RetroAudio.Play(clip);
    public void PlayTrack(string track) => RetroAudio.PlayTrack(track);
    public void StopMusic() => RetroAudio.StopMusic();
}
