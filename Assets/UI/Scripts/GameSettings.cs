using System;
using UnityEngine;

// Player options saved between sessions. The audio manager reads the volumes from here.
public static class GameSettings
{
    private const string MusicKey = "xmum.musicVolume";
    private const string SfxKey = "xmum.sfxVolume";

    public static event Action Changed;

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        set => Save(MusicKey, value);
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 0.8f);
        set => Save(SfxKey, value);
    }

    private static void Save(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
