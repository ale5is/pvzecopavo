using UnityEngine;

/// <summary>
/// Normalizes persisted audio settings and applies them to the active sources.
/// Serialized volume fields remain owned by AudioManager for scene compatibility.
/// </summary>
public static class AudioSettingsAdapter
{
    public static void Normalize(
        float sound,
        float bgm,
        out float soundVolume,
        out float bgmVolume)
    {
        soundVolume = Mathf.Clamp01(sound);
        bgmVolume = Mathf.Clamp01(bgm);
    }

    public static void ApplyVolumes(
        AudioSource bgmSource,
        AudioSource windSource,
        AudioSource weatherSource,
        float soundVolume,
        float bgmVolume)
    {
        if (windSource != null)
            windSource.volume = soundVolume;

        if (weatherSource != null)
            weatherSource.volume = soundVolume;

        if (bgmSource != null)
            bgmSource.volume = bgmVolume;
    }
}
