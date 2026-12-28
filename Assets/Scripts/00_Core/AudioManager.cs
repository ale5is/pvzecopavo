using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public partial class AudioManager : MonoBehaviour, ISkyWeatherAudioCommands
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

    [System.NonSerialized]
    private AudioService audioService;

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
        audioService = new AudioService(this, audioSource);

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
        audioService?.Dispose();
        audioService = null;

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
