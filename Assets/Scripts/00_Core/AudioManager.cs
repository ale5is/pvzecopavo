using System.Collections.Generic;
using UnityEngine;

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


















}
