using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The in-level retro interface: HUD (timer, energy, objective, route progress), pop-up messages,
// the "collapsed" warning, the pause menu, the results screens and the scene fades.
// It only reads the game's state from GameManager / PlayerEnergy and calls GameManager's own
// methods for the buttons, so the gameplay code does not need to know this UI exists.
public sealed class RetroGameUI : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private GameObject hud;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private GameObject energyRow;
    [SerializeField] private Image[] energyCells = Array.Empty<Image>();
    [SerializeField] private TMP_Text energyLabel;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject progressGroup;
    [SerializeField] private RetroRouteStrip routeStrip;
    [SerializeField] private RetroStatusBadges badges;
    [SerializeField] private TMP_Text controlsText;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject collapsedOverlay;
    [SerializeField] private RetroToast toast;

    [Header("Screens")]
    [SerializeField] private GameObject dimmer;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TMP_Text winStats;
    [SerializeField] private TMP_Text winGrade;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject finalPanel;
    [SerializeField] private TMP_Text finalStats;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private TMP_Text loseMessage;
    [SerializeField] private TMP_Text loseStats;
    [SerializeField] private RetroScreenFader fader;

    private static readonly Color EmptyCell = RetroPalette.Hex(0x2A2A44);

    private GameManager manager;
    private PlayerEnergy energy;
    private Transform player;
    private PrototypeRoad road;
    private Vector2 routeEnds;
    private float nextPlayerSearch;
    private TestPlayerMovement movement;
    private int level;
    private bool stateShown;
    private GameManager.GameState shownState;
    private bool warnedHurry;
    private bool wasRaining;
    private PlayerEnergy.Condition lastCondition;
    private bool collapsedWhenLost;
    private bool transitioning;
    private bool musicHurried;
    private Vector2 timerRest;
    private GameObject pauseSettings;
    private TMP_Text diplomaStats;

    // ---------- Setup ----------

    private void Start()
    {
        manager = GameManager.Instance;
        if (fader != null)
            fader.FadeIn();

        if (manager == null)
        {
            // No gameplay in this scene (e.g. a UI test scene): show nothing.
            hud.SetActive(false);
            return;
        }

        road = FindObjectOfType<PrototypeRoad>();
        level = LevelNumber(gameObject.scene.name);
        timerRest = timerText.rectTransform.anchoredPosition;
        FindPlayer();

        levelText.text = LevelTitle();
        controlsText.text = level == 3 || level == 0
            ? "WASD / ARROWS: MOVE     E: SCOOTER     SPACE: BREATHE     ESC: PAUSE"
            : "WASD / ARROWS: MOVE     SPACE: BREATHE     ESC: PAUSE";
        manager.ProgressChanged += OnProgress;
        AddPauseSettings();
        AddGraduation();
        ShowLevelTips();
        Refresh();
    }

    private void OnDestroy()
    {
        if (manager != null)
            manager.ProgressChanged -= OnProgress;
    }

    // The player may be the team's test player or Member 2's character, and may appear a little late,
    // so look for the parts every player has instead of one specific movement script.
    private void FindPlayer()
    {
        nextPlayerSearch = Time.unscaledTime + 0.5f;
        energy = FindObjectOfType<PlayerEnergy>();
        ObjectivePlayer marker = FindObjectOfType<ObjectivePlayer>();
        player = energy != null ? energy.transform : marker != null ? marker.transform : null;
        movement = player != null ? player.GetComponent<TestPlayerMovement>() : null;
        if (energy != null)
            lastCondition = energy.CurrentCondition;

        energyRow.SetActive(energy != null);
        progressGroup.SetActive(player != null && BuildRoute());
    }

    // Puts the level's real checkpoints on the route strip, so it stays right if they are moved.
    private bool BuildRoute()
    {
        DestinationCheckpoint[] checkpoints = FindObjectsOfType<DestinationCheckpoint>();
        if (checkpoints.Length == 0)
            return false;

        routeEnds = new Vector2(player.position.x, player.position.x + 1f);
        foreach (DestinationCheckpoint checkpoint in checkpoints)
            routeEnds.y = Mathf.Max(routeEnds.y, checkpoint.transform.position.x);

        string home = level == 4 ? "MAMAK" : "LY5";   // Level 4 is the run back to the dorm
        var landmarks = new List<RetroRouteStrip.Landmark> { new RetroRouteStrip.Landmark(home, 0f) };
        foreach (DestinationCheckpoint checkpoint in checkpoints)
        {
            Vector3 position = checkpoint.transform.position;
            float fraction = RouteFraction(position, GuessSegment(position));
            if (fraction > 0.04f) // the start is already on the strip
                landmarks.Add(new RetroRouteStrip.Landmark(
                    ShortName(checkpoint.name), fraction));
        }

        if (level == 3 && road != null)
            landmarks.Add(new RetroRouteStrip.Landmark("D5",
                road.Progress(PrototypeRoad.Segment.Approach, road.Junction)));

        routeStrip.SetRoute(landmarks);
        return true;
    }

    // The strip only has room for a word or two per stop.
    private static string ShortName(string checkpoint) =>
        Retro(checkpoint).Replace("CHECKPOINT", "").Replace("FURONG ", "").Replace(" GREAT HALL", "").Replace(" DORM", "").Trim();

    private void ShowLevelTips()
    {
        switch (level)
        {
            case 1:
                Info("RUN WITH WASD OR THE ARROW KEYS");
                Info("RUNNING USES ENERGY - STAND STILL TO RECOVER");
                Info("REACH EVERY CHECKPOINT BEFORE 00:00!");
                break;
            case 2:
                Info("LEVEL 2: WATCH THE SKY...");
                Info("WHEN IT RAINS, HIDE IN A SHELTER");
                break;
            case 3:
                Info("FINAL EXAM! DON'T BE LATE!");
                Info("TIP: GRAB THE SCOOTER AT D5 TO GO FASTER");
                break;
            case 4:
                Info("ASSIGNMENT CLOSES AT 23:59! LAPTOP IS IN LY5!");
                Info("STAY NEAR LIT STREET LAMPS & WATCH FOR HEADLIGHTS!");
                break;
            case 5:
                Info("GRADUATION CEREMONY STARTS 09:00!");
                Info("ONE LAST SPRINT TO A3 GREAT HALL!");
                break;
        }
    }

    // ---------- Every frame ----------

    private void Update()
    {
        if (manager == null)
            return;

        GameManager.GameState state = manager.CurrentState;
        if (!stateShown || state != shownState)
        {
            stateShown = true;
            shownState = state;
            ShowState(state);
        }

        if (player == null && Time.unscaledTime >= nextPlayerSearch)
            FindPlayer();

        if (state == GameManager.GameState.Playing)
            ReleasePauseButton();

        if (state == GameManager.GameState.Playing || state == GameManager.GameState.Paused)
            Refresh();
    }

    // While playing, no button may keep the keyboard focus, otherwise Space (breathe) or Enter
    // would "click" the PAUSE button. Mouse clicks on it still work.
    private void ReleasePauseButton()
    {
        EventSystem events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject != null)
            events.SetSelectedGameObject(null);
    }

    private void Refresh()
    {
        bool playing = manager.CurrentState == GameManager.GameState.Playing;
        UpdateTimer(playing);
        UpdateEnergy(playing);
        UpdateObjective();
        UpdateProgress();
        UpdateBadges(playing);
    }

    private void UpdateTimer(bool playing)
    {
        CountdownTimer timer = manager.Timer;
        if (timer == null)
            return;

        float remaining = timer.RemainingTime;
        SetText(timerText, timer.GetFormattedTime());
        if (level >= 4)
            SetText(levelText, LevelTitle());   // these two levels are about a time of day, so show it

        bool critical = remaining <= 15f;
        timerText.color = critical ? RetroPalette.Red : remaining <= 30f ? RetroPalette.Yellow : RetroPalette.Cream;

        // Under 15 seconds the timer blinks and shakes.
        float t = Time.unscaledTime;
        timerText.alpha = critical && playing && Mathf.Repeat(t, 0.5f) > 0.35f ? 0.35f : 1f;
        float shake = critical && playing ? (Mathf.FloorToInt(t * 20f) % 2 == 0 ? 3f : -3f) : 0f;
        timerText.rectTransform.anchoredPosition = timerRest + new Vector2(shake, 0f);

        // The music speeds up in the last 15 seconds.
        bool hurry = critical && playing;
        if (hurry != musicHurried)
        {
            musicHurried = hurry;
            RetroAudio.SetMusicTempo(hurry ? 1.15f : 1f);
        }

        if (playing && !warnedHurry && remaining <= 30f)
        {
            warnedHurry = true;
            Warn("HURRY UP! 30 SECONDS LEFT!", true);
        }
    }

    private void UpdateEnergy(bool playing)
    {
        if (energy == null)
        {
            collapsedOverlay.SetActive(false);
            return;
        }

        float fraction = Mathf.Clamp01(energy.Fraction);
        int filled = Mathf.CeilToInt(fraction * energyCells.Length);
        Color fill = fraction > 0.6f ? RetroPalette.Green
            : fraction > 0.3f ? RetroPalette.Yellow
            : fraction > 0.15f ? RetroPalette.Orange
            : RetroPalette.Red;
        for (int i = 0; i < energyCells.Length; i++)
            energyCells[i].color = i < filled ? fill : EmptyCell;

        PlayerEnergy.Condition condition = energy.CurrentCondition;
        string label = condition == PlayerEnergy.Condition.Collapsed ? "OUT!"
            : condition == PlayerEnergy.Condition.Dizzy ? "DIZZY"
            : fraction <= 0.6f ? "TIRED" : "OK";
        SetText(energyLabel, label);
        energyLabel.color = condition == PlayerEnergy.Condition.Normal ? RetroPalette.Cream : RetroPalette.Red;

        if (playing && condition != lastCondition && condition == PlayerEnergy.Condition.Dizzy)
            Warn("YOU FEEL DIZZY... SLOW DOWN!", false);
        if (playing && condition != lastCondition && condition == PlayerEnergy.Condition.Collapsed)
            RetroAudio.Play(RetroAudio.Collapse);
        lastCondition = condition;

        collapsedOverlay.SetActive(playing && condition == PlayerEnergy.Condition.Collapsed);

        if (playing)
        {
            if (energy.IsRaining && !wasRaining)
                Warn("RAIN! FIND A SHELTER!", false);
            wasRaining = energy.IsRaining;
        }

        // Rain sounds muffled under a shelter and quiet while paused.
        RetroAudio.SetRain(!energy.IsRaining ? 0f : !playing ? 0.2f : energy.IsSheltered ? 0.45f : 1f);
    }

    // Same route hints as the prototype HUD, so no gameplay information is lost.
    private void UpdateObjective()
    {
        LevelSettings.Objective objective = manager.CurrentObjective;
        bool scooterLevel = level == 0 || level == 3;
        bool hasPlayer = energy != null && movement != null && road != null;
        bool atJunction = scooterLevel && hasPlayer && road.AtJunction(energy.transform.position.x) &&
                          movement.Segment == PrototypeRoad.Segment.Approach && !manager.HasScooter;
        bool atParking = hasPlayer && movement.Segment == PrototypeRoad.Segment.Parking;

        string goal = atParking && manager.HasScooter
            ? road.HasRamp ? "Ride right, up the ramp to LY3" : "Return left to the junction, then ride uphill"
            : objective != null ? objective.description : "Route complete";

        string status;
        if (scooterLevel)
            status = atJunction
                ? movement.ParkingRequested ? "D5 selected | Go right to the scooter" : "Right: LY3 | E or Down: select D5"
                : manager.HasScooter ? "Riding scooter" : atParking ? "Follow the arrows to the scooter" : "On foot | D5 scooter optional";
        else if (level == 2)
            status = "Use the shelters to rest"; // rain and shelter have their own badges
        else
            status = "Reach the checkpoints in order";

        SetText(objectiveText, Retro(goal));
        SetText(statusText, Retro(status));
    }

    private void UpdateProgress()
    {
        if (!progressGroup.activeSelf)
            return;

        float fraction = manager.CurrentState == GameManager.GameState.Won ? 1f : RouteProgress();
        routeStrip.SetProgress(fraction);
    }

    private void UpdateBadges(bool playing)
    {
        if (!playing || energy == null)
            badges.Hide();
        else
            badges.Show(energy.IsRaining, energy.IsSheltered, energy.CurrentCondition, manager.HasScooter);
    }

    private float RouteProgress() =>
        player == null ? 0f
            : RouteFraction(player.position, movement != null ? movement.Segment : GuessSegment(player.position));

    private float RouteFraction(Vector3 position, PrototypeRoad.Segment segment) =>
        road != null ? road.Progress(segment, position.x)
            : Mathf.InverseLerp(routeEnds.x, routeEnds.y, position.x);

    // Level 3 splits at the junction: the exam road climbs, the parking road stays flat.
    private PrototypeRoad.Segment GuessSegment(Vector3 position)
    {
        if (road == null || position.x <= road.Junction)
            return PrototypeRoad.Segment.Approach;
        float climb = road.Elevation(PrototypeRoad.Segment.Exam, position.x);
        return position.y > climb * 0.5f ? PrototypeRoad.Segment.Exam : PrototypeRoad.Segment.Parking;
    }

    // ---------- Pop-ups ----------

    private void OnProgress()
    {
        string message = Retro(manager.Feedback);
        if (message.Contains("REQUIRED"))
            toast.Show(message, RetroPalette.Red, RetroPalette.Cream, true);
        else if (message.StartsWith("COMPLETED"))
        {
            RetroAudio.Play(RetroAudio.Coin);
            toast.Show("CHECKPOINT! " + message.Substring("COMPLETED".Length).Trim(' ', '-'), RetroPalette.Green,
                RetroPalette.Ink, true);
        }
        else if (message.Contains("COLLECTED"))
        {
            RetroAudio.Play(message.Contains("SCOOTER") ? RetroAudio.ScooterBell : RetroAudio.Coin);
            toast.Show(message + "!", RetroPalette.Green, RetroPalette.Ink, true);
        }
        else
            Info(message);
    }

    private void Info(string message) => toast.Show(message, RetroPalette.Cream, RetroPalette.Ink);

    private void Warn(string message, bool danger)
    {
        if (danger)
            RetroAudio.Play(RetroAudio.Warning);
        toast.Show(message, danger ? RetroPalette.Red : RetroPalette.Yellow,
            danger ? RetroPalette.Cream : RetroPalette.Ink, danger);
    }

    // ---------- Screens ----------

    // Adds SETTINGS to the saved three-button pause menu, so the prefab and the level scenes stay as they are.
    private void AddPauseSettings()
    {
        var kit = new RetroRuntimeKit(transform);
        var menu = (RectTransform)pausePanel.transform;
        menu.sizeDelta = new Vector2(menu.sizeDelta.x, 590f);
        PlaceInMenu(menu, "Header", 237f);
        PlaceInMenu(menu, "RESUME Button", 140f);
        RetroButton open = kit.Button(menu, "SETTINGS", new Vector2(0f, 54f), new Vector2(460f, 72f), 28f, OpenSettings);
        open.transform.SetSiblingIndex(menu.Find("RESUME Button").GetSiblingIndex() + 1);
        PlaceInMenu(menu, "RESTART Button", -32f);
        PlaceInMenu(menu, "MAIN MENU Button", -118f);
        PlaceInMenu(menu, "Hint", -222f);

        Image panel = kit.Screen(transform, "Pause Settings", "SETTINGS", RetroPalette.Orange, Vector2.zero,
            new Vector2(1120f, 600f));
        panel.transform.SetSiblingIndex(pausePanel.transform.GetSiblingIndex() + 1);   // under the screen fade
        RetroStepper music = kit.Stepper(panel.transform, "MUSIC", 130f);
        RetroStepper sfx = kit.Stepper(panel.transform, "SOUND FX", 36f);
        var settings = panel.gameObject.AddComponent<RetroSettingsPanel>();
        RetroButton fullscreen = kit.Button(panel.transform, "FULLSCREEN", new Vector2(0f, -72f), new Vector2(560f, 72f), 24f,
            settings.ToggleFullscreen);
        kit.Button(panel.transform, "BACK", new Vector2(0f, -206f), new Vector2(320f, 72f), 28f, CloseSettings);
        settings.Configure(music, sfx, fullscreen);
        panel.gameObject.AddComponent<RetroPanelFocus>().Configure(music);
        pauseSettings = panel.gameObject;
    }

    // The ending: a diploma with the final results next to the full credits. Replaces the old victory box.
    private void AddGraduation()
    {
        finalPanel.transform.Find("Victory Panel").gameObject.SetActive(false);
        var kit = new RetroRuntimeKit(transform);
        RectTransform stage = RetroRuntimeKit.Stretch(
            RetroRuntimeKit.Node(finalPanel.transform, "Graduation", Vector2.zero, Vector2.zero));
        kit.Title(stage, "Heading", "YOU GRADUATED ON TIME!", 54f, RetroPalette.Yellow, new Vector2(0f, 420f),
            new Vector2(1700f, 90f), TextAlignmentOptions.Center, true);

        Color ink = RetroPalette.Ink, crimson = RetroPalette.Hex(0x8E1B2E);
        Transform paper = RetroRuntimeKit.Picture(stage, "XMUM Diploma", RetroPixelIcons.Diploma(), new Vector2(-400f, 30f), 6f).transform;
        kit.Title(paper, "Degree", "XMUM DIPLOMA", 44f, crimson, new Vector2(0f, 190f), new Vector2(860f, 60f));
        kit.Title(paper, "University", "XIAMEN UNIVERSITY MALAYSIA\nB.ENG SOFTWARE ENGINEERING", 23f, ink, new Vector2(0f, 120f), new Vector2(860f, 80f));
        kit.Body(paper, "Awarded", "THIS DIPLOMA IS AWARDED TO", 36f, ink, new Vector2(0f, 48f), new Vector2(860f, 44f));
        kit.Title(paper, "Name", "THE ALWAYS LATE STUDENT", 30f, crimson, new Vector2(0f, 2f), new Vector2(860f, 50f));
        kit.Body(paper, "Reason", "WHO OUTRAN 5 DEADLINES, 1 THUNDERSTORM\nAND THE MONKEY KING (TWICE)", 34f, ink, new Vector2(0f, -62f), new Vector2(860f, 80f));
        diplomaStats = kit.Body(paper, "Results", "", 36f, crimson, new Vector2(-70f, -142f), new Vector2(700f, 44f));
        kit.Body(paper, "Signed", "SIGNED: THE ALARM CLOCK, 07:57", 28f, ink, new Vector2(-70f, -186f), new Vector2(700f, 36f));

        Image credits = kit.Panel(stage, "Credits", new Vector2(510f, 30f), new Vector2(720f, 636f), RetroPalette.Slate);
        Image header = kit.Panel(credits.transform, "Header", new Vector2(0f, 262f), new Vector2(660f, 72f), RetroPalette.Orange, 6f);
        kit.Title(header.transform, "Heading", "MADE BY", 32f, ink, new Vector2(0f, 2f), new Vector2(640f, 72f));
        string[,] team =
        {
            { "ENVIRONMENT & MAP", "MOHAMED AZIZ MEJRI" }, { "PLAYER & MOVEMENT", "NURDAULET IMANBEK" },
            { "OBSTACLES & WEATHER", "MOHAMED TAIEB NOURI" }, { "GAME LOGIC & PROGRESSION", "ANAS GUESMI" },
            { "UI, INTRO & AUDIO", "MOHAMED CHEDLY BELKHIR" }
        };
        for (int i = 0; i < team.GetLength(0); i++)
        {
            float y = 190f - i * 84f;
            kit.Body(credits.transform, "Role " + (i + 1), team[i, 0], 30f, RetroPalette.Orange, new Vector2(0f, y), new Vector2(680f, 34f));
            kit.Title(credits.transform, "Member " + (i + 1), team[i, 1], 22f, RetroPalette.Cream, new Vector2(0f, y - 34f), new Vector2(680f, 34f));
        }

        kit.Body(credits.transform, "Course", "SWE305 GAME DESIGN & DEVELOPMENT\nTHANK YOU FOR PLAYING!", 30f, RetroPalette.Yellow,
            new Vector2(0f, -268f), new Vector2(680f, 70f));

        RetroButton home = kit.Button(stage, "MAIN MENU", new Vector2(-200f, -400f), new Vector2(360f, 76f), 24f, MainMenu);
        kit.Button(stage, "PLAY AGAIN", new Vector2(200f, -400f), new Vector2(360f, 76f), 24f, Restart);
        stage.gameObject.AddComponent<RetroPanelFocus>().Configure(home.GetComponent<Selectable>());
    }

    private static void PlaceInMenu(Transform menu, string child, float y)
    {
        if (menu.Find(child) is RectTransform rect)
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    private void OpenSettings()
    {
        if (manager.CurrentState != GameManager.GameState.Paused || transitioning)
            return;

        // GameManager resumes the game on Esc. Here Esc only means "back", so it must not listen for now.
        manager.enabled = false;
        pausePanel.SetActive(false);
        pauseSettings.SetActive(true);
        RetroAudio.DuckMusic(false);   // hear the music at the volume being chosen
    }

    private void CloseSettings()
    {
        manager.enabled = true;
        pauseSettings.SetActive(false);
        pausePanel.SetActive(true);
        RetroAudio.DuckMusic(true);
    }

    // After every Update, so GameManager cannot see the same Esc press.
    private void LateUpdate()
    {
        if (pauseSettings == null || !pauseSettings.activeSelf || !Input.GetKeyDown(KeyCode.Escape))
            return;
        RetroAudio.Play(RetroAudio.Back);
        CloseSettings();
    }

    private void ShowState(GameManager.GameState state)
    {
        bool paused = state == GameManager.GameState.Paused;
        bool won = state == GameManager.GameState.Won;
        bool lost = state == GameManager.GameState.Lost;
        bool finished = won && manager.IsGameCompleted;

        if (lost && energy != null)
            collapsedWhenLost = energy.CurrentCondition == PlayerEnergy.Condition.Collapsed;

        pauseButton.SetActive(state == GameManager.GameState.Playing);
        dimmer.SetActive(paused || won || lost);
        pausePanel.SetActive(paused);
        winPanel.SetActive(won && !finished);
        finalPanel.SetActive(finished);
        hud.SetActive(!finished);   // the diploma needs the whole screen
        losePanel.SetActive(lost);
        if (paused || won || lost)
        {
            toast.Clear();
            collapsedOverlay.SetActive(false);
        }

        if (won || lost)
            Refresh(); // final time, energy and 100% route, without blinking

        PlayStateSound(state, finished);

        if (won)
            FillWinScreen(finished);
        if (lost)
            FillLoseScreen();
    }

    private void PlayStateSound(GameManager.GameState state, bool finished)
    {
        switch (state)
        {
            case GameManager.GameState.Paused:
                RetroAudio.Play(RetroAudio.Pause);
                RetroAudio.DuckMusic(true);
                break;
            case GameManager.GameState.Playing:
                RetroAudio.DuckMusic(false);
                break;
            case GameManager.GameState.Won:
                RetroAudio.StopMusic();
                RetroAudio.SetRain(0f);
                RetroAudio.Play(finished ? RetroAudio.Victory : RetroAudio.Win);
                break;
            case GameManager.GameState.Lost:
                RetroAudio.StopMusic();
                RetroAudio.SetRain(0f);
                RetroAudio.Play(RetroAudio.Lose);
                break;
        }
    }

    private void FillWinScreen(bool finished)
    {
        CountdownTimer timer = manager.Timer;
        float left = timer != null ? timer.RemainingTime : 0f;
        float total = manager.Settings != null ? manager.Settings.duration : 180f;
        string stats = $"TIME LEFT   {(timer != null ? timer.GetFormattedTime() : "--:--")}\n" +
                       $"ENERGY      {EnergyPercent()}";

        if (finished)
        {
            finalStats.text = stats;
            string grade = Grade(left / Mathf.Max(1f, total)).Split(' ')[0];
            diplomaStats.text = $"TIME LEFT {timer.GetFormattedTime()}    ENERGY {EnergyPercent()}    GRADE {grade}";
            return;
        }

        if (level == 4 && winPanel.transform.Find("Message") is Transform message)
            message.GetComponent<TMP_Text>().text = "ASSIGNMENT SUBMITTED BEFORE 23:59!";
        winStats.text = stats;
        winGrade.text = "GRADE: " + Grade(left / Mathf.Max(1f, total));
        nextButton.SetActive(manager.CanAdvance);
    }

    private void FillLoseScreen()
    {
        string missed = level == 4 ? "SUBMISSION PORTAL CLOSED AT 23:59!"
            : level == 5 ? "THE GRADUATION CEREMONY STARTED WITHOUT YOU!"
            : "THE LECTURE STARTED WITHOUT YOU!";
        string reason = collapsedWhenLost ? "YOU PASSED OUT ON THE WAY."
            : level == 4 ? "TOO LATE TO HAND IT IN." : "THE DOORS ARE CLOSED.";
        loseMessage.text = reason + "\n" + missed;
        loseStats.text = progressGroup.activeSelf
            ? $"YOU MADE IT {Mathf.FloorToInt(RouteProgress() * 100f)}% OF THE WAY"
            : "SO CLOSE... TRY AGAIN!";
    }

    private string EnergyPercent() =>
        energy != null ? Mathf.RoundToInt(Mathf.Clamp01(energy.Fraction) * 100f) + "%" : "--";

    private static string Grade(float timeLeftFraction) =>
        timeLeftFraction >= 0.5f ? "A+" :
        timeLeftFraction >= 0.35f ? "A" :
        timeLeftFraction >= 0.2f ? "B" :
        timeLeftFraction >= 0.1f ? "C" : "D - JUST IN TIME!";

    // ---------- Buttons ----------

    public void Pause()
    {
        if (manager != null && !transitioning)
            manager.PauseGame();
    }

    public void Resume()
    {
        if (manager != null && !transitioning)
            manager.ResumeGame();
    }

    public void Restart() => FadeThen(() => manager.RestartLevel());
    public void NextLevel() => FadeThen(() => manager.NextLevel());
    public void MainMenu() => FadeThen(() => manager.ReturnToMainMenu());

    private void FadeThen(Action action)
    {
        if (manager == null || transitioning)
            return;
        StartCoroutine(FadeThenRoutine(action));
    }

    private IEnumerator FadeThenRoutine(Action action)
    {
        transitioning = true;
        RetroAudio.Play(RetroAudio.Whoosh);
        if (fader != null)
            yield return fader.FadeOut();

        action();

        // If the new scene did not load (e.g. missing from Build Settings), come back.
        yield return new WaitForSecondsRealtime(1.5f);
        transitioning = false;
        if (fader != null)
            fader.FadeIn();
    }

    // ---------- Helpers ----------

    private static void SetText(TMP_Text text, string value)
    {
        if (text.text != value)
            text.text = value;
    }

    // Upper-case and keep to the characters the pixel fonts contain.
    private static string Retro(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        var builder = new StringBuilder(value.Length);
        foreach (char c in value.ToUpperInvariant())
            builder.Append(c >= ' ' && c <= '~' ? c : c == '\n' ? '\n' : '-');
        return builder.ToString();
    }

    private static int LevelNumber(string sceneName)
    {
        for (int i = sceneName.Length - 1; i >= 0; i--)
            if (char.IsDigit(sceneName[i]))
                return sceneName[i] - '0';
        return 0;
    }

    private static string LevelName(int number) =>
        number == 1 ? "THE MORNING LECTURE" :
        number == 2 ? "THE RAINY RUSH" :
        number == 3 ? "THE FINAL EXAM" :
        number == 4 ? "THE 11:59 DEADLINE" :
        number == 5 ? "GRADUATION DAY" : "";

    private string LevelTitle()
    {
        if (level <= 0)
            return "PRACTICE RUN";
        string title = $"LEVEL {level} - {LevelName(level)}";
        return level >= 4 ? $"{title}   {RetroCampusClock.TimeNow(level, out _)}" : title;
    }
}
