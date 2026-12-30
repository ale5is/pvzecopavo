using UnityEngine;

public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands
{

    private AudioClip GetMusic(BgmType type)
    {
        AudioConf config = GameManager.Instance != null ? GameManager.Instance.AudioConf : null;
        return AudioClipCatalog.GetMusic(config, type);
    }

    public void SetVolume(float sound, float bgm)
    {
        AudioSettingsAdapter.Normalize(sound, bgm, out SoundVolume, out BgmVolume);
        AudioSettingsAdapter.ApplyVolumes(
            audioSource,
            currWindAudio,
            currWeatherAudio,
            SoundVolume,
            BgmVolume
        );
    }

    public void SetBgmSpeed(float speed)
    {
        audioService?.SetBgmSpeed(speed);
    }

    public void PlayBgAudio(BgmType type)
    {
        if (audioSource == null || GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
            return;

        audioService?.PlayBgAudio(GetMusic(type));
    }

    public void ResumeBgAudio()
    {
        audioService?.ResumeBgAudio();
    }

    public void FadeBgAndPlayNew(
        BgmType type,
        bool faster = false)
    {
        audioService?.FadeBgAndPlayNew(GetMusic(type), faster, BgmVolume);
    }

    public void StopBgAudio()
    {
        audioService?.StopBgAudio(BgmVolume);
    }
}
