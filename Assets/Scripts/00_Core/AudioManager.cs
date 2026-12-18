using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands
{
    public static AudioManager Instance;

    private AudioSource audioSource;

    public AudioSource windAudio;

    public AudioSource windAudio2;

    public AudioSource weatherAudio;

    public AudioSource weatherAudio2;

    private List<EFAudio> CurrEFAudios = new List<EFAudio>();

    private Dictionary<string, int> EfAudioNum =
        new Dictionary<string, int>();

    public float BgmVolume = 1f;

    public float SoundVolume = 1f;

    private Coroutine BgmFadeCoroutine;

    private Coroutine WindCoroutine;

    private Coroutine WindMixCoroutine;

    private Coroutine WeatherCoroutine;

    private Coroutine WeatherMixCoroutine;

    private AudioSource currWindAudio;

    public AudioSource currWeatherAudio;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();

        currWindAudio = windAudio != null ? windAudio : windAudio2;
        currWeatherAudio = weatherAudio != null ? weatherAudio : weatherAudio2;

        if (windAudio != null)
            windAudio.enabled = false;

        if (windAudio2 != null)
            windAudio2.enabled = false;

        if (weatherAudio != null)
            weatherAudio.enabled = false;

        if (weatherAudio2 != null)
            weatherAudio2.enabled = false;

        if (audioSource != null)
            audioSource.pitch = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        Instance = null;
    }

    private AudioClip GetMusic(BgmType type)
    {
        if (GameManager.Instance == null || GameManager.Instance.AudioConf == null)
            return null;

        AudioClip result = null;

        switch (type)
        {
            case BgmType.Nor:
                result = GameManager.Instance.AudioConf.Nor;
                break;

            case BgmType.GrassWalk:
                result = GameManager.Instance.AudioConf.GrassWalk;
                break;

            case BgmType.MoonGrains:
                result = GameManager.Instance.AudioConf.MoonGrains;
                break;

            case BgmType.WateryGraves:
                result = GameManager.Instance.AudioConf.WateryGraves;
                break;

            case BgmType.RigorMormist:
                result = GameManager.Instance.AudioConf.RigorMormist;
                break;

            case BgmType.GrazeTheRoof:
                result = GameManager.Instance.AudioConf.GrazeTheRoof;
                break;

            case BgmType.SwampDay:
                result = GameManager.Instance.AudioConf.SwampDay;
                break;

            case BgmType.SwampNight:
                result = GameManager.Instance.AudioConf.SwampNight;
                break;

            case BgmType.BrainiacManiac:
                result = GameManager.Instance.AudioConf.BrainiacManiac;
                break;

            case BgmType.Loonboon:
                result = GameManager.Instance.AudioConf.Loonboon;
                break;

            case BgmType.UltimateBattle:
                result = GameManager.Instance.AudioConf.UltimateBattle;
                break;

            case BgmType.ZenGarden:
                result = GameManager.Instance.AudioConf.ZenGarden;
                break;

            case BgmType.Cerebrawl:
                result = GameManager.Instance.AudioConf.Cerebrawl;
                break;

            case BgmType.ChooseYourSeeds:
                result = GameManager.Instance.AudioConf.ChooseYourSeeds;
                break;

            case BgmType.NightChooseSeeds:
                result = GameManager.Instance.AudioConf.NightChooseSeeds;
                break;
        }

        return result;
    }

    public void SetVolume(float sound, float bgm)
    {
        SoundVolume = Mathf.Clamp01(sound);
        BgmVolume = Mathf.Clamp01(bgm);

        if (currWindAudio != null)
            currWindAudio.volume = SoundVolume;

        if (currWeatherAudio != null)
            currWeatherAudio.volume = SoundVolume;

        if (audioSource != null)
            audioSource.volume = BgmVolume;
    }

    public void SetBgmSpeed(float speed)
    {
        if (audioSource == null)
            return;

        audioSource.pitch =
            Mathf.Clamp(speed, 0.1f, 3f);
    }

    public void SetRainVolume(bool isStart, bool needFade, int rainScale)
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
            return;

        AudioClip newClip =
            rainScale <= 4
                ? GameManager.Instance.AudioConf.Rain1
                : rainScale > 7
                    ? GameManager.Instance.AudioConf.Rain3
                    : GameManager.Instance.AudioConf.Rain2;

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

        AudioClip newClip =
            hailScale > 6
                ? GameManager.Instance.AudioConf.BigHail
                : GameManager.Instance.AudioConf.SmallHail;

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

        AudioClip audioClip =
            windScale >= 3
                ? GameManager.Instance.AudioConf.BigWind
                : GameManager.Instance.AudioConf.SmallWind;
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

    public void RandomPlayEFAudio(
        List<AudioClip> clips,
        Vector2 pos)
    {
        if (clips == null || clips.Count == 0)
            return;

        List<UnityAction> list =
            new List<UnityAction>();

        for (int i = 0; i < clips.Count; i++)
        {
            AudioClip clip = clips[i];

            list.Add(() =>
            {
                PlayEFAudio(clip, pos);
            });
        }

        MyTool.RandomOne(list);
    }

    public EFAudio PlayEFAudio(
        AudioClip clip,
        Vector2 Pos,
        bool isAll = false)
    {
        if (clip == null || PoolManager.Instance == null ||
            GameManager.Instance == null || GameManager.Instance.AudioConf == null ||
            GameManager.Instance.AudioConf.EFAudio == null)
            return null;

        if (!isAll && (MapManager.Instance == null || CameraControl.Instance == null))
            return null;

        bool flag = false;

        if (EfAudioNum.ContainsKey(clip.name))
        {
            if (EfAudioNum[clip.name] < 5)
            {
                flag = true;
                EfAudioNum[clip.name]++;
            }
        }
        else
        {
            flag = true;
            EfAudioNum.Add(clip.name, 1);
        }

        if (!flag)
            return null;

        EFAudio eFAudio = null;

        if (isAll)
        {
            GameObject effectObject = PoolManager.Instance.GetObj(GameManager.Instance.AudioConf.EFAudio);
            eFAudio = effectObject != null ? effectObject.GetComponent<EFAudio>() : null;
            if (eFAudio == null)
            {
                if (effectObject != null) Object.Destroy(effectObject);
                if (EfAudioNum.ContainsKey(clip.name))
                {
                    EfAudioNum[clip.name]--;
                    if (EfAudioNum[clip.name] <= 0) EfAudioNum.Remove(clip.name);
                }
                return null;
            }

            if (!eFAudio.Init(
                clip,
                SoundVolume
            ))
            {
                EfAudioNum[clip.name]--;
                if (EfAudioNum[clip.name] <= 0)
                    EfAudioNum.Remove(clip.name);
                return null;
            }

            eFAudio.transform.SetParent(
                transform
            );
        }
        else if (
            MapManager.Instance.GetCurrMap(Pos) ==
            CameraControl.Instance.CurrMap)
        {
            GameObject effectObject = PoolManager.Instance.GetObj(GameManager.Instance.AudioConf.EFAudio);
            eFAudio = effectObject != null ? effectObject.GetComponent<EFAudio>() : null;
            if (eFAudio == null)
            {
                if (effectObject != null) Object.Destroy(effectObject);
                if (EfAudioNum.ContainsKey(clip.name))
                {
                    EfAudioNum[clip.name]--;
                    if (EfAudioNum[clip.name] <= 0) EfAudioNum.Remove(clip.name);
                }
                return null;
            }

            if (!eFAudio.Init(
                clip,
                SoundVolume
            ))
            {
                EfAudioNum[clip.name]--;
                if (EfAudioNum[clip.name] <= 0)
                    EfAudioNum.Remove(clip.name);
                return null;
            }

            eFAudio.transform.SetParent(
                transform
            );

            CurrEFAudios.Add(eFAudio);
        }
        else if (EfAudioNum.ContainsKey(clip.name))
        {
            EfAudioNum[clip.name]--;

            if (EfAudioNum[clip.name] <= 0)
                EfAudioNum.Remove(clip.name);
        }

        return eFAudio;
    }

    public void DisableWeatherAudio()
    {
        if (weatherAudio != null)
            weatherAudio.enabled = false;
    }

    public void RemoveEFAudio(
        EFAudio eFAudio,
        string name)
    {
        if (eFAudio != null && CurrEFAudios.Contains(eFAudio))
            CurrEFAudios.Remove(eFAudio);

        if (!string.IsNullOrEmpty(name) && EfAudioNum.ContainsKey(name))
        {
            EfAudioNum[name]--;

            if (EfAudioNum[name] <= 0)
                EfAudioNum.Remove(name);
        }
    }

    public void ChangeMapReset()
    {
        if (CurrEFAudios == null) return;

        List<EFAudio> activeEffects = new List<EFAudio>(CurrEFAudios);
        for (int i = 0; i < activeEffects.Count; i++)
        {
            if (activeEffects[i] != null)
                activeEffects[i].Close();
        }
        CurrEFAudios.Clear();
    }

    public void PlayBgAudio(BgmType type)
    {
        if (audioSource == null || GameManager.Instance == null ||
            GameManager.Instance.AudioConf == null)
            return;

        AudioClip music = GetMusic(type);

        if (music == null)
        {
            audioSource.UnPause();
            return;
        }

        audioSource.Stop();
        audioSource.clip = music;
        audioSource.Play();
    }

    public void ResumeBgAudio()
    {
        if (audioSource == null)
            return;

        audioSource.UnPause();
    }

    public void FadeBgAndPlayNew(
        BgmType type,
        bool faster = false)
    {
        if (audioSource == null)
            return;

        AudioClip music = GetMusic(type);

        if (audioSource.clip != music)
        {
            if (BgmFadeCoroutine != null)
                StopCoroutine(BgmFadeCoroutine);

            BgmFadeCoroutine =
                StartCoroutine(
                    FadeBg(
                        music,
                        faster
                    )
                );
        }
    }

    private IEnumerator FadeBg(
        AudioClip clip,
        bool faster)
    {
        if (audioSource == null)
            yield break;

        while (audioSource.volume > 0f)
        {
            yield return new WaitForSeconds(0.2f);

            audioSource.volume = Mathf.MoveTowards(
                audioSource.volume,
                0f,
                faster ? 0.06f : 0.02f
            );
        }

        audioSource.volume = BgmVolume;

        audioSource.Stop();

        if (clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
        }

        BgmFadeCoroutine = null;
    }

    public void StopBgAudio()
    {
        if (audioSource == null)
            return;

        if (BgmFadeCoroutine != null)
        {
            StopCoroutine(BgmFadeCoroutine);
            BgmFadeCoroutine = null;
            audioSource.volume = BgmVolume;
        }

        audioSource.Pause();
    }
}
