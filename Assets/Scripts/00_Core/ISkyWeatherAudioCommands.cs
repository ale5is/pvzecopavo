using UnityEngine;

/// <summary>
/// Audio commands required by SkyManager without exposing AudioManager internals.
/// Weather intensity is supplied by the weather-state owner instead of being
/// queried back from SkyManager by the audio service.
/// </summary>
public interface ISkyWeatherAudioCommands
{
    void FadeBgAndPlayNew(BgmType type, bool faster = false);
    void DisableWeatherAudio();
    void SetWindVolume(bool isStart, bool needFade, int windScale);
    void SetRainVolume(bool isStart, bool needFade, int rainScale);
    void SetHailVolume(bool isStart, bool needFade, int hailScale);
    EFAudio PlayEFAudio(AudioClip clip, Vector2 position, bool isAll = false);
}
