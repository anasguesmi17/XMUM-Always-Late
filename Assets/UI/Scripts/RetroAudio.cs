using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the game's music and sound effects. It creates itself when the game starts and survives
// scene changes, so no scene needs an audio object. Clips live in Assets/UI/Resources/XMUM Audio
// (made by Tools > XMUM UI > Generate Retro Sounds). Volumes come from the Settings screen.
public sealed class RetroAudio : MonoBehaviour
{
    public const string ResourceFolder = "XMUM Audio/";

    // Sound effect names.
    public const string Select = "Select", Press = "Press", Back = "Back", Pop = "Pop", Coin = "Coin",
        Warning = "Warning", Alarm = "Alarm", Type = "Type", Pause = "Pause", Win = "Win", Lose = "Lose",
        Victory = "Victory", Collapse = "Collapse", Whoosh = "Whoosh", RainAmbience = "Rain Ambience",
        ScooterBell = "Scooter Bell", GooseHonk = "Goose Honk", PuddleSplash = "Puddle Splash";

    public const string MenuMusic = "Music Menu", LevelMusic = "Music Level",
        ExamMusic = "Music Exam", NightMusic = "Music Night", GraduationMusic = "Music Graduation";

    private static RetroAudio instance;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource music;
    private AudioSource effects;
    private AudioSource rain;
    private float rainLevel;
    private float duck = 1f;
    private float lastSelect;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() => Ensure();

    private static RetroAudio Ensure()
    {
        if (instance == null)
        {
            var root = new GameObject("XMUM Retro Audio");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<RetroAudio>();
        }

        return instance;
    }

    // ---------- Public API ----------

    public static void Play(string effect)
    {
        RetroAudio audio = Ensure();
        AudioClip clip = audio.Clip(effect);
        if (clip != null)
            audio.effects.PlayOneShot(clip, GameSettings.SfxVolume);
    }

    // Lowers the music while paused or while a results screen is showing.
    public static void DuckMusic(bool ducked)
    {
        RetroAudio audio = Ensure();
        audio.duck = ducked ? 0.3f : 1f;
        audio.ApplyVolume();
    }

    // Speeds the music up when time is running out.
    public static void SetMusicTempo(float pitch) => Ensure().music.pitch = pitch;

    // Starts a music track by name (the levels do this by themselves; the UI showcase has buttons for it).
    public static void PlayTrack(string track) => Ensure().PlayMusic(track, restart: true);

    public static void StopMusic() => Ensure().music.Stop();

    // Background rain, 0 = silent, 1 = standing in it. It fades smoothly between levels.
    public static void SetRain(float level) => Ensure().rainLevel = Mathf.Clamp01(level);

    // ---------- Lifetime ----------

    private void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.playOnAwake = false;
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        rain = gameObject.AddComponent<AudioSource>();
        rain.loop = true;
        rain.playOnAwake = false;
        rain.volume = 0f;

        RetroButton.AnySelected += OnButtonSelected;
        RetroButton.AnyPressed += OnButtonPressed;
        GameSettings.Changed += ApplyVolume;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyVolume();
    }

    private void OnDestroy()
    {
        RetroButton.AnySelected -= OnButtonSelected;
        RetroButton.AnyPressed -= OnButtonPressed;
        GameSettings.Changed -= ApplyVolume;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if (rainLevel <= 0f && !rain.isPlaying)
            return;

        if (!rain.isPlaying)
        {
            rain.clip = Clip(RainAmbience);
            if (rain.clip == null)
            {
                rainLevel = 0f;
                return;
            }

            rain.Play();
        }

        rain.volume = Mathf.MoveTowards(rain.volume, rainLevel * GameSettings.SfxVolume, Time.unscaledDeltaTime * 1.5f);
        if (rainLevel <= 0f && rain.volume <= 0f)
            rain.Stop();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        duck = 1f;
        rainLevel = 0f;
        music.pitch = 1f;
        ApplyVolume();

        if (scene.name == "MainMenu")
            PlayMusic(MenuMusic);
        else if (scene.name.StartsWith("Level"))
            PlayMusic(TrackFor(scene.name), restart: true);
        else
            music.Stop(); // the introduction has its own alarm sound
    }

    private static string TrackFor(string level) =>
        level == "Level3" ? ExamMusic :
        level == "Level4" ? NightMusic :
        level == "Level5" ? GraduationMusic : LevelMusic;

    private void PlayMusic(string name, bool restart = false)
    {
        AudioClip clip = Clip(name);
        if (clip == null)
            return;
        if (music.clip == clip && music.isPlaying && !restart)
            return;

        music.clip = clip;
        music.Play();
    }

    private void ApplyVolume()
    {
        if (music != null)
            music.volume = GameSettings.MusicVolume * 0.6f * duck;
    }

    // Button sounds for every retro button in the game.
    private void OnButtonSelected(RetroButton button)
    {
        // Avoid a burst of blips when a panel opens and selects its first button.
        if (Time.unscaledTime - lastSelect < 0.05f)
            return;
        lastSelect = Time.unscaledTime;
        Play(Select);
    }

    private void OnButtonPressed(RetroButton button) => Play(Press);

    private AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(ResourceFolder + name);
            if (clip == null)
                Debug.LogWarning($"Retro audio: missing clip '{name}'. Run Tools > XMUM UI > Generate Retro Sounds.");
            clips[name] = clip;
        }

        return clip;
    }
}
