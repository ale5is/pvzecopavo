using System.Collections;
using UnityEngine;

public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands
{

    public void SetRainVolume(bool isStart, bool needFade, int rainScale)
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
            return;

        AudioClip newClip = AudioClipCatalog.GetRain(GameManager.Instance.AudioConf, rainScale);

        SetWeatherVolume(
            isStart,
            needFade,
            newClip
        );
    }

    public void SetHailVolume(bool isStart, bool needFade, int hailScale)
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
            return;

        AudioClip newClip = AudioClipCatalog.GetHail(GameManager.Instance.AudioConf, hailScale);

        SetWeatherVolume(
            isStart,
            needFade,
            newClip
        );
    }

    private void SetWeatherVolume(
        bool isStart,
        bool needFade,
        AudioClip newClip)
    {
        if (currWeatherAudio == null)
            currWeatherAudio = weatherAudio;
        if (currWeatherAudio == null || (isStart && newClip == null))
            return;

        if (WeatherCoroutine != null)
        {
            StopCoroutine(WeatherCoroutine);
            WeatherCoroutine = null;
        }

        // A cancelled cross-fade can leave its previous source playing.
        // Keep only the currently selected source alive before starting
        // another transition or stopping the weather layer.
        if (WeatherMixCoroutine != null)
        {
            StopCoroutine(WeatherMixCoroutine);
            WeatherMixCoroutine = null;
        }

        AudioSource secondaryWeatherAudio =
            currWeatherAudio == weatherAudio ? weatherAudio2 : weatherAudio;
        if (secondaryWeatherAudio != null &&
            secondaryWeatherAudio != currWeatherAudio)
        {
            secondaryWeatherAudio.volume = 0f;
            secondaryWeatherAudio.Stop();
            secondaryWeatherAudio.enabled = false;
        }

        if (isStart != currWeatherAudio.enabled)
        {
            if (isStart)
                currWeatherAudio.clip = newClip;

            if (needFade)
            {
                WeatherCoroutine =
                    StartCoroutine(
                        AudioFade(
                            isStart,
                            currWeatherAudio
                        )
                    );

                return;
            }

            if (isStart)
            {
                currWeatherAudio.enabled = true;
                currWeatherAudio.volume = SoundVolume;
                return;
            }

            if (weatherAudio != null)
            {
                weatherAudio.volume = 0f;
                weatherAudio.enabled = false;
            }

            if (weatherAudio2 != null)
            {
                weatherAudio2.volume = 0f;
                weatherAudio2.enabled = false;
            }
        }
        else if (
            currWeatherAudio.enabled &&
            isStart &&
            newClip != currWeatherAudio.clip)
        {
            AudioSource nextAudio =
                currWeatherAudio == weatherAudio
                    ? weatherAudio2
                    : weatherAudio;

            // A second source is optional; keep weather changes functional
            // when a scene/prefab only configures one weather AudioSource.
            if (nextAudio == null)
            {
                currWeatherAudio.clip = newClip;
                return;
            }

            nextAudio.clip = newClip;

            AudioSource oldAudio =
                currWeatherAudio;

            currWeatherAudio = nextAudio;

            nextAudio.enabled = true;

            WeatherMixCoroutine =
                StartCoroutine(
                    CrossFadeRoutine(
                        oldAudio,
                        nextAudio,
                        isWind: false
                    )
                );
        }
    }

    public void SetWindVolume(
        bool isStart,
        bool needFade,
        int windScale)
    {
        if (currWindAudio == null)
            currWindAudio = windAudio;
        if (currWindAudio == null || GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
            return;

        if (WindCoroutine != null)
        {
            StopCoroutine(WindCoroutine);
            WindCoroutine = null;
        }

        // Prevent an interrupted wind cross-fade from leaving the old
        // source audible after the active layer has changed.
        if (WindMixCoroutine != null)
        {
            StopCoroutine(WindMixCoroutine);
            WindMixCoroutine = null;
        }

        AudioSource secondaryWindAudio =
            currWindAudio == windAudio ? windAudio2 : windAudio;
        if (secondaryWindAudio != null &&
            secondaryWindAudio != currWindAudio)
        {
            secondaryWindAudio.volume = 0f;
            secondaryWindAudio.Stop();
            secondaryWindAudio.enabled = false;
        }

        AudioClip audioClip = AudioClipCatalog.GetWind(GameManager.Instance.AudioConf, windScale);
        if (isStart && audioClip == null)
            return;

        if (isStart != currWindAudio.enabled)
        {
            if (isStart)
                currWindAudio.clip = audioClip;

            if (needFade)
            {
                WindCoroutine =
                    StartCoroutine(
                        AudioFade(
                            isStart,
                            currWindAudio
                        )
                    );

                return;
            }

            if (isStart)
            {
                currWindAudio.enabled = true;
                currWindAudio.volume = SoundVolume;
                return;
            }

            if (windAudio != null)
            {
                windAudio.volume = 0f;
                windAudio.enabled = false;
            }
            if (windAudio2 != null)
            {
                windAudio2.volume = 0f;
                windAudio2.enabled = false;
            }
        }
        else if (
            currWindAudio.enabled &&
            isStart &&
            audioClip != currWindAudio.clip)
        {
            AudioSource nextAudio =
                currWindAudio == windAudio
                    ? windAudio2
                    : windAudio;

            if (nextAudio == null)
            {
                // A single configured source cannot cross-fade, but should
                // still switch its clip instead of leaving stale wind audio.
                currWindAudio.clip = audioClip;
                return;
            }

            nextAudio.clip = audioClip;

            AudioSource oldAudio =
                currWindAudio;

            currWindAudio = nextAudio;

            nextAudio.enabled = true;

            WindMixCoroutine =
                StartCoroutine(
                    CrossFadeRoutine(
                        oldAudio,
                        nextAudio,
                        isWind: true
                    )
                );
        }
    }

    private IEnumerator CrossFadeRoutine(
        AudioSource oldAudio,
        AudioSource nextAudio,
        bool isWind)
    {
        if (oldAudio == null || nextAudio == null)
            yield break;
        float fadeDuration = 2f;
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;

            float t =
                timer / fadeDuration;

            if (nextAudio != null)
            {
                nextAudio.volume =
                    Mathf.Lerp(
                        0f,
                        SoundVolume,
                        t
                    );
            }

            yield return null;
        }

        timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;

            float t =
                timer / fadeDuration;

            if (oldAudio != null)
            {
                oldAudio.volume =
                    Mathf.Lerp(
                        SoundVolume,
                        0f,
                        t
                    );
            }

            yield return null;
        }

        if (nextAudio != null)
            nextAudio.volume = SoundVolume;

        if (oldAudio != null)
        {
            oldAudio.volume = 0f;
            oldAudio.Stop();
            oldAudio.enabled = false;
        }

        if (isWind)
            WindMixCoroutine = null;
        else
            WeatherMixCoroutine = null;
    }

    private IEnumerator AudioFade(
        bool isStart,
        AudioSource currSource)
    {
        if (currSource == null)
            yield break;
        if (isStart)
        {
            currSource.enabled = true;
            currSource.volume = 0f;

            while (currSource != null &&
                currSource.volume < SoundVolume)
            {
                yield return new WaitForSeconds(0.2f);
                if (currSource != null)
                    currSource.volume = Mathf.MoveTowards(
                        currSource.volume,
                        SoundVolume,
                        0.02f
                    );
            }

            if (currSource != null)
                currSource.volume = SoundVolume;
        }
        else
        {
            while (currSource != null && currSource.volume > 0f)
            {
                yield return new WaitForSeconds(0.2f);
                if (currSource != null)
                    currSource.volume = Mathf.MoveTowards(
                        currSource.volume,
                        0f,
                        0.02f
                    );
            }

            if (currSource != null)
            {
                currSource.volume = 0f;
                currSource.Stop();
                currSource.enabled = false;
            }
        }

        if (currSource == currWindAudio)
            WindCoroutine = null;
        if (currSource == currWeatherAudio)
            WeatherCoroutine = null;
    }

    public void DisableWeatherAudio()
    {
        if (weatherAudio != null)
            weatherAudio.enabled = false;
    }
}
