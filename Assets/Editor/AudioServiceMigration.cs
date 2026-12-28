using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class AudioServiceMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void ValidateCurrentProject()
    {
        string corePath = Path.Combine(Application.dataPath, "Scripts/00_Core");
        string managerSource = File.ReadAllText(Path.Combine(corePath, "AudioManager.cs"));
        string musicSource = File.ReadAllText(Path.Combine(corePath, "AudioManager.Music.cs"));
        string weatherSource = File.ReadAllText(Path.Combine(corePath, "AudioManager.Weather.cs"));
        string effectsSource = File.ReadAllText(Path.Combine(corePath, "AudioManager.Effects.cs"));
        managerSource += "\n" + musicSource + "\n" + weatherSource + "\n" + effectsSource;
        string serviceSource = File.ReadAllText(Path.Combine(corePath, "AudioService.cs"));
        string settingsSource = File.ReadAllText(Path.Combine(corePath, "AudioSettingsAdapter.cs"));
        string catalogSource = File.ReadAllText(Path.Combine(corePath, "AudioClipCatalog.cs"));

        Require(managerSource.Contains("public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands") &&
            managerSource.Contains("public AudioSource windAudio") &&
            managerSource.Contains("public AudioSource windAudio2") &&
            managerSource.Contains("public AudioSource weatherAudio") &&
            managerSource.Contains("public AudioSource weatherAudio2") &&
            managerSource.Contains("public float BgmVolume = 1f") &&
            managerSource.Contains("public float SoundVolume = 1f") &&
            managerSource.Contains("public AudioSource currWeatherAudio"),
            "AudioManager serialized/public fields and weather command interface must remain compatible.");

        Require(weatherSource.Contains("public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands") &&
            weatherSource.Contains("public void SetRainVolume(") &&
            weatherSource.Contains("public void SetHailVolume(") &&
            weatherSource.Contains("public void SetWindVolume(") &&
            weatherSource.Contains("private void SetWeatherVolume(") &&
            weatherSource.Contains("private IEnumerator CrossFadeRoutine(") &&
            weatherSource.Contains("private IEnumerator AudioFade(") &&
            weatherSource.Contains("public void DisableWeatherAudio()"),
            "Weather commands and coroutine implementation must remain in the AudioManager weather partial.");

        Require(typeof(AudioManager).GetMethod("SetRainVolume", Flags, null,
                new[] { typeof(bool), typeof(bool), typeof(int) }, null) != null &&
            typeof(AudioManager).GetMethod("SetHailVolume", Flags, null,
                new[] { typeof(bool), typeof(bool), typeof(int) }, null) != null &&
            typeof(AudioManager).GetMethod("SetWindVolume", Flags, null,
                new[] { typeof(bool), typeof(bool), typeof(int) }, null) != null &&
            typeof(AudioManager).GetMethod("DisableWeatherAudio", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(AudioManager).GetMethod("CrossFadeRoutine", Flags, null,
                new[] { typeof(AudioSource), typeof(AudioSource), typeof(bool) }, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(AudioManager).GetMethod("AudioFade", Flags, null,
                new[] { typeof(bool), typeof(AudioSource) }, null)?.ReturnType == typeof(IEnumerator),
            "The compiled AudioManager partial type must preserve all weather command and coroutine signatures.");

        Require(effectsSource.Contains("public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands") &&
            effectsSource.Contains("public void RandomPlayEFAudio(") &&
            effectsSource.Contains("public EFAudio PlayEFAudio(") &&
            effectsSource.Contains("public void RemoveEFAudio(") &&
            effectsSource.Contains("public void ChangeMapReset()"),
            "Effect audio playback, pool return and map-reset callbacks must remain in the AudioManager effects partial.");

        Require(typeof(AudioManager).GetMethod("RandomPlayEFAudio", Flags, null,
                new[] { typeof(System.Collections.Generic.List<AudioClip>), typeof(Vector2) }, null) != null &&
            typeof(AudioManager).GetMethod("PlayEFAudio", Flags, null,
                new[] { typeof(AudioClip), typeof(Vector2), typeof(bool) }, null)?.ReturnType == typeof(EFAudio) &&
            typeof(AudioManager).GetMethod("RemoveEFAudio", Flags, null,
                new[] { typeof(EFAudio), typeof(string) }, null) != null &&
            typeof(AudioManager).GetMethod("ChangeMapReset", Flags, null, Type.EmptyTypes, null) != null,
            "The compiled AudioManager partial type must preserve effect-audio and map-reset method signatures.");

        Require(managerSource.Contains("audioService = new AudioService(this, audioSource)") &&
            managerSource.Contains("audioService?.Dispose()") &&
            managerSource.Contains("AudioSettingsAdapter.Normalize(sound, bgm, out SoundVolume, out BgmVolume)") &&
            managerSource.Contains("AudioSettingsAdapter.ApplyVolumes(") &&
            managerSource.Contains("audioService?.SetBgmSpeed(speed)") &&
            managerSource.Contains("audioService?.PlayBgAudio(GetMusic(type))") &&
            managerSource.Contains("audioService?.ResumeBgAudio()") &&
            managerSource.Contains("audioService?.FadeBgAndPlayNew(GetMusic(type), faster, BgmVolume)") &&
            managerSource.Contains("audioService?.StopBgAudio(BgmVolume)"),
            "AudioManager must remain a compatible facade over the playback and settings services.");

        Require(managerSource.Contains("GameManager.Instance.AudioConf == null") &&
            managerSource.Contains("return AudioClipCatalog.GetMusic(config, type)") &&
            !managerSource.Contains("BgmFadeCoroutine") &&
            !managerSource.Contains("private IEnumerator FadeBg("),
            "AudioManager must preserve the music configuration guard and delegate fade ownership.");

        Require(musicSource.Contains("public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands") &&
            musicSource.Contains("private AudioClip GetMusic(BgmType type)") &&
            musicSource.Contains("public void SetVolume(float sound, float bgm)") &&
            musicSource.Contains("public void SetBgmSpeed(float speed)") &&
            musicSource.Contains("public void PlayBgAudio(BgmType type)") &&
            musicSource.Contains("public void ResumeBgAudio()") &&
            musicSource.Contains("public void FadeBgAndPlayNew(") &&
            musicSource.Contains("public void StopBgAudio()"),
            "BGM facade and volume routing must remain in the original AudioManager music partial.");

        Require(typeof(AudioManager).GetMethod("SetVolume", Flags, null,
                new[] { typeof(float), typeof(float) }, null) != null &&
            typeof(AudioManager).GetMethod("SetBgmSpeed", Flags, null, new[] { typeof(float) }, null) != null &&
            typeof(AudioManager).GetMethod("PlayBgAudio", Flags, null, new[] { typeof(BgmType) }, null) != null &&
            typeof(AudioManager).GetMethod("ResumeBgAudio", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(AudioManager).GetMethod("FadeBgAndPlayNew", Flags, null,
                new[] { typeof(BgmType), typeof(bool) }, null) != null &&
            typeof(AudioManager).GetMethod("StopBgAudio", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(AudioManager).GetMethod("GetMusic", Flags, null, new[] { typeof(BgmType) }, null)?.ReturnType == typeof(AudioClip),
            "The compiled AudioManager partial type must preserve BGM facade and volume method signatures.");

        Require(!typeof(AudioService).IsSubclassOf(typeof(MonoBehaviour)) &&
            typeof(AudioService).GetMethod("SetBgmSpeed", Flags, null, new[] { typeof(float) }, null) != null &&
            typeof(AudioService).GetMethod("PlayBgAudio", Flags, null, new[] { typeof(AudioClip) }, null) != null &&
            typeof(AudioService).GetMethod("ResumeBgAudio", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(AudioService).GetMethod("FadeBgAndPlayNew", Flags, null,
                new[] { typeof(AudioClip), typeof(bool), typeof(float) }, null) != null &&
            typeof(AudioService).GetMethod("StopBgAudio", Flags, null, new[] { typeof(float) }, null) != null &&
            typeof(AudioService).GetMethod("Dispose", Flags, null, Type.EmptyTypes, null) != null,
            "AudioService public playback API or non-MonoBehaviour ownership changed.");

        Require(typeof(AudioService).GetMethod("FadeBg", Flags, null,
            new[] { typeof(AudioClip), typeof(bool), typeof(float) }, null)?.ReturnType == typeof(IEnumerator),
            "AudioService fade coroutine signature changed.");

        Require(serviceSource.Contains("yield return new WaitForSeconds(0.2f)") &&
            serviceSource.Contains("faster ? 0.06f : 0.02f") &&
            serviceSource.Contains("bgmSource.volume = targetVolume") &&
            serviceSource.Contains("bgmSource.UnPause()") &&
            serviceSource.Contains("bgmSource.Pause()") &&
            serviceSource.Contains("bgmSource.Stop()") &&
            serviceSource.Contains("bgmSource.clip = clip") &&
            serviceSource.Contains("coroutineHost.StopCoroutine(fadeCoroutine)"),
            "AudioService must preserve BGM fade steps, source state transitions and coroutine cancellation.");

        Require(typeof(AudioSettingsAdapter).IsAbstract && typeof(AudioSettingsAdapter).IsSealed &&
            typeof(AudioSettingsAdapter).GetMethod("Normalize", BindingFlags.Public | BindingFlags.Static) != null &&
            typeof(AudioSettingsAdapter).GetMethod("ApplyVolumes", BindingFlags.Public | BindingFlags.Static) != null &&
            settingsSource.Contains("Mathf.Clamp01(sound)") &&
            settingsSource.Contains("Mathf.Clamp01(bgm)") &&
            settingsSource.Contains("windSource.volume = soundVolume") &&
            settingsSource.Contains("weatherSource.volume = soundVolume") &&
            settingsSource.Contains("bgmSource.volume = bgmVolume"),
            "AudioSettingsAdapter must preserve clamping and active-source volume application.");

        Require(catalogSource.Contains("public static AudioClip GetMusic(AudioConf config, BgmType type)"),
            "AudioClipCatalog remains the single music lookup source.");

        Debug.Log("[AudioServiceMigration] PASS: AudioManager music/weather/effects partials, BGM fade service, serialized settings and AudioClipCatalog contract remain compatible.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
