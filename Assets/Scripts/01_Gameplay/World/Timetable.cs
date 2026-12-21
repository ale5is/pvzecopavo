using System.Linq;
using SocketSave;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Timetable : MonoBehaviour, IMapFocusPresentation
{
    public static Timetable Instance;

    private LV lv => LV.Instance;
    private GameManager gameManager => GameManager.Instance;
    private OnlineNetworkServer socketServer => OnlineNetworkServer.Instance;
    private NormalSprite normalSprite => NormalSprite.Instance;

    [Header("Wind")]
    [SerializeField] private float maxShakeAngle = 30f;
    [SerializeField] private float shakeFrequency = 5f;

    private ITimetableView view;
    private bool viewResolved;
    private WhiteBalance whiteBalance;
    private Volume boundVolume;
    private VolumeProfile boundProfile;
    private float baseAngle;

    private ITimetableView View
    {
        get
        {
            if (!viewResolved)
                ResolveView();
            return view;
        }
    }

    private float WindStrength =>
        WeatherStateRegistry.Current != null
            ? WeatherStateRegistry.Current.WindScale * 0.4f
            : 0f;

    private void Awake()
    {
        Instance = this;
        ResolveView();

        TryBindCameraVolume();
    }

    private void ResolveView()
    {
        if (viewResolved)
            return;

        viewResolved = true;
        ITimetableView[] views = GetComponents<MonoBehaviour>()
            .OfType<ITimetableView>().ToArray();
        if (views.Length != 1)
        {
            Debug.LogError("[Timetable] Expected exactly one same-object timetable view provider.", this);
            return;
        }

        view = views[0];
    }

    private void OnEnable()
    {
        Instance = this;
        MapFocusRegistry.RegisterPresentation(this);
        CameraVolumePresentationRegistry.Changed += TryBindCameraVolume;
        TryBindCameraVolume();
    }

    private void OnDisable()
    {
        MapFocusRegistry.UnregisterPresentation(this);
        CameraVolumePresentationRegistry.Changed -= TryBindCameraVolume;
    }

    private void TryBindCameraVolume()
    {
        Volume volume = CameraVolumePresentationRegistry.Current != null
            ? CameraVolumePresentationRegistry.Current.Volume
            : null;
        VolumeProfile profile = volume != null ? volume.profile : null;
        if (volume == boundVolume && profile == boundProfile && whiteBalance != null)
            return;

        boundVolume = volume;
        boundProfile = profile;
        whiteBalance = null;
        if (profile != null)
            profile.TryGet(out whiteBalance);
    }

    public void UpdateFocusedMap(MapBase map)
    {
        UpdateTempt(map);
    }

    private void Update()
    {
        IWeatherStateProvider weatherState = WeatherStateRegistry.Current;
        ITimetableView view = View;
        if (weatherState == null || view == null || !view.HasWindPointer)
            return;

        float target = weatherState.WindTowardRight ? 0f : 180f;

        if (baseAngle != target)
            baseAngle = Mathf.MoveTowards(
                baseAngle,
                target,
                Mathf.Abs(target - baseAngle) * 5f * Time.deltaTime
            );

        view.SetWindAngle(baseAngle + CalculateShake());
    }

    private float CalculateShake()
    {
        float strength = WindStrength;

        if (strength <= 0.01f)
            return 0f;

        float shake =
            (Mathf.PerlinNoise(Time.time * shakeFrequency, 0f) * 2f - 1f) *
            strength * maxShakeAngle;

        if (Mathf.Abs(shake) < strength * 0.5f)
            shake += Mathf.Sin(Time.time * 30f) * strength * 0.5f;

        return shake;
    }

    public void UpdateTime(int time)
    {
        ITimetableView view = View;
        if (view != null)
            view.SetTimeText($"{time / 60:00}:{time % 60:00}");
    }

    public void UpdateWeather()
    {
        IWeatherStateProvider weatherState = WeatherStateRegistry.Current;
        ITimetableView view = View;
        if (weatherState == null || normalSprite == null || view == null || !view.HasCurrentWeatherTargets)
            return;

        int rain = weatherState.RainScale;
        int snow = weatherState.SnowScale;
        int hail = weatherState.HailScale;

        string weatherLabel;
        Sprite weatherIcon;
        if (weatherState.IsThunder)
        {
            weatherLabel = "雷雨";
            weatherIcon = normalSprite.ThunderRain;
        }
        else if (rain > 0)
        {
            weatherLabel = rain <= 4 ? "小雨" : rain <= 7 ? "中雨" : "大雨";
            weatherIcon = rain <= 4
                ? normalSprite.SmallRain
                : normalSprite.MidRain;
        }
        else if (snow > 0)
        {
            weatherLabel = snow <= 4 ? "小雪" : snow <= 7 ? "中雪" : "大雪";
            weatherIcon = snow <= 4
                ? normalSprite.SmallSnow
                : snow <= 7
                    ? normalSprite.MidSnow
                    : normalSprite.BigSnow;
        }
        else if (hail > 0)
        {
            weatherLabel = hail <= 4 ? "轻雹" : hail <= 7 ? "中雹" : "重雹";
            weatherIcon = hail <= 4
                ? normalSprite.SmallHail
                : hail <= 7
                    ? normalSprite.MidHail
                    : normalSprite.BigHail;
        }
        else
        {
            weatherLabel = "晴朗";
            weatherIcon = normalSprite.Clear;
        }

        view.SetCurrentWeather(weatherLabel, weatherIcon, weatherState.WindScale.ToString());
    }

    public void UpdateWeatherReport()
    {
        if (lv == null || normalSprite == null)
            return;

        ITimetableView view = View;
        if (view != null)
            view.ClearWeatherReportText();

        if (lv.LoadWeathers.Count > 0)
        {
            SetReport(
                view,
                0,
                lv.LoadWeathers[0].type,
                lv.LoadWeathers[0].scale
            );

            if (lv.LoadWeathers.Count > 1)
            {
                SetReport(
                    view,
                    1,
                    lv.LoadWeathers[1].type,
                    lv.LoadWeathers[1].scale
                );
            }
            else
            {
                if (view != null)
                    view.SetWeatherReport(1, normalSprite.NoWeather, "", true);
            }
        }
        else
        {
            if (view != null)
            {
                view.SetWeatherReport(0, normalSprite.NoWeather, "", true);
                view.SetWeatherReport(1, normalSprite.NoWeather, "", true);
            }
        }

        if (gameManager == null || !gameManager.isServer || socketServer == null)
            return;

        TimetableSyn syn = new TimetableSyn();

        if (lv.LoadWeathers.Count > 0)
        {
            syn.type = lv.LoadWeathers[0].type;
            syn.WeSc = lv.LoadWeathers[0].scale;

            if (lv.LoadWeathers.Count > 1)
            {
                syn.type2 = lv.LoadWeathers[1].type;
                syn.WeSc2 = lv.LoadWeathers[1].scale;
            }
        }

        socketServer.SynTimeTable(syn);
    }

    private void SetReport(ITimetableView view, int slot, WeatherType type, int scale)
    {
        if (view == null || normalSprite == null)
            return;

        string text = "";
        Sprite icon = null;
        bool updateIcon = false;

        switch (type)
        {
            case WeatherType.Nope:
                icon = normalSprite.NoWeather;
                updateIcon = true;
                break;

            case WeatherType.Clear:
                icon = normalSprite.Clear;
                updateIcon = true;
                break;

            case WeatherType.Rain:
                icon = scale <= 4
                    ? normalSprite.SmallRain
                    : normalSprite.MidRain;
                updateIcon = true;
                break;

            case WeatherType.Thunder:
                icon = normalSprite.ThunderRain;
                updateIcon = true;
                break;

            case WeatherType.Snow:
                icon = scale <= 4
                    ? normalSprite.SmallSnow
                    : scale <= 7
                        ? normalSprite.MidSnow
                        : normalSprite.BigSnow;
                updateIcon = true;
                break;

            case WeatherType.Wind:
                text = scale.ToString();
                icon = normalSprite.Wind;
                updateIcon = true;
                break;

            case WeatherType.Hail:
                icon = scale <= 4
                    ? normalSprite.SmallHail
                    : scale <= 7
                        ? normalSprite.MidHail
                        : normalSprite.BigHail;
                updateIcon = true;
                break;
        }

        view.SetWeatherReport(slot, icon, text, updateIcon);
    }

    public void UpdateTempt(MapBase tempt)
    {
        ITimetableView view = View;
        if (tempt == null ||
            tempt != MapFocusRegistry.FocusedMap ||
            view == null || !view.HasTemperatureTargets ||
            whiteBalance == null)
            return;

        float temperature = tempt.CurrTempt;

        Color meterColor = temperature > 0f
            ? new Color(1f, 0.5f, 0f)
            : new Color(0.51f, 0.94f, 1f);
        view.SetTemperature(meterColor, Mathf.Abs(temperature) / 50f, ((int)temperature).ToString());

        float value = (int)temperature;

        if (value > 0 && value < 10)
            value = 0;
        else if (value > 10)
            value -= 10;

        whiteBalance.temperature.overrideState = true;
        whiteBalance.temperature.value = value;
    }

    public void LvReset()
    {
        if (whiteBalance == null)
            return;

        whiteBalance.temperature.overrideState = true;
        whiteBalance.temperature.value = 0f;
    }

    public void ClientSyn(TimetableSyn syn)
    {
        if (syn == null)
            return;

        ITimetableView view = View;
        SetReport(view, 0, syn.type, syn.WeSc);
        SetReport(view, 1, syn.type2, syn.WeSc2);
    }
}
