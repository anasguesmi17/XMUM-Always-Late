using UnityEngine;

// Settings screen: music volume, sound-effects volume and fullscreen.
public sealed class RetroSettingsPanel : MonoBehaviour
{
    [SerializeField] private RetroStepper music;
    [SerializeField] private RetroStepper sfx;
    [SerializeField] private RetroButton fullscreenButton;

    private bool fullscreen;

    public void Configure(RetroStepper musicStepper, RetroStepper sfxStepper, RetroButton fullscreenToggle)
    {
        music = musicStepper;
        sfx = sfxStepper;
        fullscreenButton = fullscreenToggle;
    }

    private void OnEnable()
    {
        music.SetValueWithoutNotify(GameSettings.MusicVolume);
        sfx.SetValueWithoutNotify(GameSettings.SfxVolume);
        music.ValueChanged += OnMusicChanged;
        sfx.ValueChanged += OnSfxChanged;
        fullscreen = Screen.fullScreen;
        RefreshFullscreenLabel();
    }

    private void OnDisable()
    {
        music.ValueChanged -= OnMusicChanged;
        sfx.ValueChanged -= OnSfxChanged;
    }

    public void ToggleFullscreen()
    {
        fullscreen = !fullscreen;
        Screen.fullScreen = fullscreen;
        RefreshFullscreenLabel();
    }

    private static void OnMusicChanged(float value) => GameSettings.MusicVolume = value;
    private static void OnSfxChanged(float value) => GameSettings.SfxVolume = value;

    private void RefreshFullscreenLabel() =>
        fullscreenButton.SetLabel(fullscreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF");
}
