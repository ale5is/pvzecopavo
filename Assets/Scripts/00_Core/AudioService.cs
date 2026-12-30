using System.Collections;
using UnityEngine;

/// <summary>
/// Owns background-music playback and its fade coroutine. AudioManager remains
/// the scene-facing MonoBehaviour facade and supplies the current volume value.
/// </summary>
public sealed class AudioService
{
    private readonly MonoBehaviour coroutineHost;
    private readonly AudioSource bgmSource;
    private Coroutine fadeCoroutine;

    public AudioService(MonoBehaviour coroutineHost, AudioSource bgmSource)
    {
        this.coroutineHost = coroutineHost;
        this.bgmSource = bgmSource;
    }

    public void SetBgmSpeed(float speed)
    {
        if (bgmSource == null)
            return;

        bgmSource.pitch = Mathf.Clamp(speed, 0.1f, 3f);
    }

    public void PlayBgAudio(AudioClip music)
    {
        if (bgmSource == null)
            return;

        if (music == null)
        {
            bgmSource.UnPause();
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = music;
        bgmSource.Play();
    }

    public void ResumeBgAudio()
    {
        if (bgmSource == null)
            return;

        bgmSource.UnPause();
    }

    public void FadeBgAndPlayNew(AudioClip music, bool faster, float targetVolume)
    {
        if (bgmSource == null || bgmSource.clip == music)
            return;

        if (fadeCoroutine != null && coroutineHost != null)
            coroutineHost.StopCoroutine(fadeCoroutine);

        if (coroutineHost != null)
            fadeCoroutine = coroutineHost.StartCoroutine(FadeBg(music, faster, targetVolume));
    }

    private IEnumerator FadeBg(AudioClip clip, bool faster, float targetVolume)
    {
        if (bgmSource == null)
            yield break;

        while (bgmSource.volume > 0f)
        {
            yield return new WaitForSeconds(0.2f);

            bgmSource.volume = Mathf.MoveTowards(
                bgmSource.volume,
                0f,
                faster ? 0.06f : 0.02f
            );
        }

        bgmSource.volume = targetVolume;
        bgmSource.Stop();

        if (clip != null)
        {
            bgmSource.clip = clip;
            bgmSource.Play();
        }

        fadeCoroutine = null;
    }

    public void StopBgAudio(float targetVolume)
    {
        if (bgmSource == null)
            return;

        if (fadeCoroutine != null)
        {
            if (coroutineHost != null)
                coroutineHost.StopCoroutine(fadeCoroutine);

            fadeCoroutine = null;
            bgmSource.volume = targetVolume;
        }

        bgmSource.Pause();
    }

    public void Dispose()
    {
        if (fadeCoroutine == null)
            return;

        if (coroutineHost != null)
            coroutineHost.StopCoroutine(fadeCoroutine);

        fadeCoroutine = null;
    }
}
