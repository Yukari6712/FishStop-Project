using System;
using UnityEngine;

public static class GameSettings
{
    public const float MouseMin = 0.2f;
    public const float MouseMax = 3f;

    const string MusicKey = "settings.music";
    const string SfxKey = "settings.sfx";
    const string MouseKey = "settings.mouse";

    static bool loaded;
    static float music = 0.8f;
    static float sfx = 0.8f;
    static float mouse = 1f;

    public static event Action OnChanged;

    public static float MusicVolume
    {
        get { Load(); return music; }
        set { Load(); music = Mathf.Clamp01(value); Save(MusicKey, music); }
    }

    public static float SfxVolume
    {
        get { Load(); return sfx; }
        set { Load(); sfx = Mathf.Clamp01(value); Save(SfxKey, sfx); }
    }

    public static float MouseSensitivity
    {
        get { Load(); return mouse; }
        set { Load(); mouse = Mathf.Clamp(value, MouseMin, MouseMax); Save(MouseKey, mouse); }
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        music = PlayerPrefs.GetFloat(MusicKey, music);
        sfx = PlayerPrefs.GetFloat(SfxKey, sfx);
        mouse = PlayerPrefs.GetFloat(MouseKey, mouse);
    }

    static void Save(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }
}
