using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState
{
    private int onlineSunId;

    public static SkyManager Instance;

    [Header("Runtime hierarchy")]
    [Tooltip("Shared parent for sky suns and other transient world objects spawned during a level.")]
    [SerializeField] private Transform runtimeObjectsRoot;
    public Transform RuntimeObjectsRoot => runtimeObjectsRoot != null ? runtimeObjectsRoot : transform;

    private readonly List<Sun> sunList = new List<Sun>();

    public int clickedSunNum;

    private Coroutine TimeCoroutine;
    private Coroutine RainChangeCoroutine;
    private Coroutine SnowChangeCoroutine;
    private Coroutine HailChangeCoroutine;

    private GameManager gameManager => GameManager.Instance;
    private LVManager lvManager => LVManager.Instance;
    private LV lv => LV.Instance;
    private ISkyWeatherAudioCommands WeatherAudio => AudioManager.Instance;
    private IWeatherPresentation WeatherPresentation => WeatherPresentationRegistry.Current;

    private MapManager mapManager => MapManager.Instance;
    private LvItemManager lvItemManager => LvItemManager.Instance;
    private ISkyManagerNetworkCommands NetworkCommands => OnlineNetworkServer.Instance;
    private IPlantWeatherEffects PlantWeatherEffects => PlantWeatherEffectsRegistry.Current;

    private ISkySpectatorState SpectatorState => SpectatorList.Instance;
    private IPvpTeamResolver PvpTeams => SkyManagerGameplayPortsRegistry.Current;

    public Lightning lightning => WorldLightingPresentationRegistry.Current?.Lightning;

    private GameObject NormalLightning => WeatherWorldPresentationRegistry.Current?.NormalLightning;

    private SpriteRenderer ScrollFog => WeatherWorldPresentationRegistry.Current?.ScrollFog;

    private ParticleSystem RainParticle => WeatherWorldPresentationRegistry.Current?.RainParticle;

    private ParticleSystem SnowParticle => WeatherWorldPresentationRegistry.Current?.SnowParticle;

    private ParticleSystem HailParticle => WeatherWorldPresentationRegistry.Current?.HailParticle;

    public bool DayLightCycle;

    private ParticleSystem.EmissionModule RainEmissionModule;
    private ParticleSystem.EmissionModule SnowEmissionModule;
    private ParticleSystem.EmissionModule HailEmissionModule;

    private bool isThunder;
    private bool canLightning;
    private int LightningTime;

    public int WindTime;
    public int CurrWindTime;

    private bool windTowardRight;

    private int rainScale;
    private int snowScale;
    private int windScale;
    private int hailScale;

    [SerializeField]
    private int time;

    public bool SunAutoCollect;
    public bool SlowSunAutoCollect;
    public bool isRainFog;

    public int Time
    {
        get
        {
            return time;
        }
        set
        {
            int num = value;
            bool isClient = gameManager != null && gameManager.isClient;

            if (!DayLightCycle && !isClient)
            {
                num = time;
            }

            StatsRecorder.AddStatsNum(StatsEnum.GameTime);

            if (lvManager != null && lvManager.GameIsStart && lv != null)
            {
                if (GetIsDay(time) && !GetIsDay(num))
                {
                    WeatherAudio?.FadeBgAndPlayNew(lv.NightBgm);
                }
                else if (!GetIsDay(time) && GetIsDay(num))
                {
                    WeatherAudio?.FadeBgAndPlayNew(lv.DayBgm);
                }
            }

            time = num;

            if (Time > 1439)
            {
                time = 0;
            }

            WeatherPresentation?.UpdateTime(Time);

            RefreshGlobalEffects();

            if (!isClient && lv != null && lvManager != null)
            {
                if (lv.LoadWeathers != null)
                {
                    while (lv.LoadWeathers.Count > 0 &&
                        lv.LoadWeathers[0] == null)
                    {
                        lv.LoadWeathers.RemoveAt(0);
                    }

                    if (lv.LoadWeathers.Count > 0 &&
                        lv.LoadWeathers[0].appearTime != 0 &&
                        lv.LoadWeathers[0].appearTime == lvManager.PassTime)
                    {
                        PlayWeather(lv.LoadWeathers[0]);
                        MyTool.MoveFirstToLast(lv.LoadWeathers);
                        WeatherPresentation?.UpdateWeatherReport();
                    }
                }

                if (DayLightCycle &&
                    lv.TimeAction != null &&
                    lv.TimeAction.ContainsKey(Time))
                {
                    lv.TimeAction[Time]?.Invoke();
                }
            }

            clickedSunNum = 0;

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].BaseTimeChange(time);
                }
            }

            GlobalLightContextRegistry.Current?.TimeChange();

            UpdateWind();

            Lightning lightningPresentation = lightning;
            if (IsThunder && !isClient &&
                mapManager != null && mapManager.mapList != null &&
                mapManager.mapList.Count > 0 && lvItemManager != null && lightningPresentation != null)
            {
                if (canLightning &&
                    (Random.Range(0, 15) > 13 || LightningTime > 5))
                {
                    LightningTime = 0;

                    lightningPresentation.gameObject.SetActive(true);

                    Grid grid = mapManager.GetRandomGrid();

                    PlantBase plantBase = null;

                    List<Clematis> list = new List<Clematis>();

                    List<Grid> aroundGrid =
                        mapManager.GetAroundGrid(grid, 2);

                    for (int j = 0; j < aroundGrid.Count; j++)
                    {
                        if (aroundGrid[j].CurrPlantBase != null)
                        {
                            if (aroundGrid[j].CurrPlantBase is Clematis)
                            {
                                list.Add(
                                    (Clematis)aroundGrid[j].CurrPlantBase
                                );
                            }
                            else if (
                                aroundGrid[j].CurrPlantBase.CarryPlant
                                is Clematis)
                            {
                                list.Add(
                                    (Clematis)aroundGrid[j]
                                        .CurrPlantBase
                                        .CarryPlant
                                );
                            }
                        }
                    }

                    if (list.Count > 0)
                    {
                        plantBase =
                            list[
                                Random.Range(
                                    0,
                                    list.Count
                                )
                            ];

                        grid = plantBase.currGrid;
                    }
                    else
                    {
                        List<Umbrellaleaf> list2 =
                            new List<Umbrellaleaf>();

                        List<Grid> aroundGrid2 =
                            mapManager.GetAroundGrid(grid, 1);

                        for (int k = 0; k < aroundGrid2.Count; k++)
                        {
                            if (aroundGrid2[k].CurrPlantBase != null)
                            {
                                if (
                                    aroundGrid2[k].CurrPlantBase
                                    is Umbrellaleaf)
                                {
                                    list2.Add(
                                        (Umbrellaleaf)
                                        aroundGrid2[k].CurrPlantBase
                                    );
                                }
                                else if (
                                    aroundGrid2[k]
                                        .CurrPlantBase
                                        .CarryPlant
                                        is Umbrellaleaf)
                                {
                                    list2.Add(
                                        (Umbrellaleaf)
                                        aroundGrid2[k]
                                            .CurrPlantBase
                                            .CarryPlant
                                    );
                                }
                            }
                        }

                        if (list2.Count > 0)
                        {
                            plantBase =
                                list2[
                                    Random.Range(
                                        0,
                                        list2.Count
                                    )
                                ];

                            grid = plantBase.currGrid;
                        }
                    }

                    lightningPresentation.LightGrid(grid, plantBase);

                    StartCoroutine(WaitLightning());

                    if (gameManager.isServer)
                    {
                        LightingSpawn lightingSpawn =
                            new LightingSpawn();

                        lightingSpawn.Pos = grid.Position;

                        NetworkCommands?.SpawnLightning(
                            lightingSpawn
                        );
                    }
                }
                else
                {
                    LightningTime++;
                }
            }

            if (HailScale > 3 &&
                Random.Range(0, 15) < HailScale)
            {
                int count = mapManager.mapList.Count;

                for (int l = 0; l < count; l++)
                {
                    lvItemManager.SpawnFallHail(
                        mapManager.GetRandomGrid(),
                        Random.Range(
                            5,
                            6 + HailScale
                        ) / 10f
                    );
                }
            }
        }
    }

    public bool TryGetCurrentTemperature(out float temperature)
    {
        MapBase currentMap = MapFocusRegistry.FocusedMap;
        if (currentMap == null && mapManager != null)
            currentMap = mapManager.GetCurrMap(Vector3.zero);

        if (currentMap == null)
        {
            temperature = 0f;
            return false;
        }

        temperature = currentMap.CurrTempt;
        return true;
    }

    public int OnlineSunId
    {
        get
        {
            onlineSunId++;
            return onlineSunId;
        }
        private set
        {
            onlineSunId = value;
        }
    }

    public int RainScale
    {
        get
        {
            return rainScale;
        }
        private set
        {
            rainScale = value;

            WeatherPresentation?.UpdateWeather();

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].BaseTimeChange(Time);
                }
            }
        }
    }

    public bool IsThunder
    {
        get
        {
            return isThunder;
        }
        set
        {
            if (gameManager != null && lvManager != null && lvManager.InGame && isThunder != value)
            {
                isThunder = value;

                canLightning = true;

                GlobalLightContextRegistry.Current?.ThunderChange();

                WeatherPresentation?.UpdateWeather();

                if (gameManager != null && gameManager.isServer && NetworkCommands != null)
                {
                    WeatherChange weatherChange =
                        new WeatherChange();

                    weatherChange.type =
                        WeatherType.Rain;

                    weatherChange.WeSc =
                        RainScale;

                    weatherChange.isTud =
                        IsThunder;

                    NetworkCommands.SendWeatherCmd(
                        weatherChange
                    );
                }
            }
        }
    }

    public int SnowScale
    {
        get
        {
            return snowScale;
        }
        private set
        {
            snowScale = value;

            WeatherPresentation?.UpdateWeather();

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].BaseTimeChange(Time);
                }
            }
        }
    }

    public int WindScale
    {
        get
        {
            int num = windScale + RainScale / 4;

            if (num > 5)
            {
                num = 5;
            }

            return num;
        }
        private set
        {
            int clampedScale = Mathf.Clamp(value, 0, 5);
            if (windScale != clampedScale)
            {
                windScale = clampedScale;

                WindScaleReSet();

                if (gameManager != null &&
                    gameManager.isServer &&
                    NetworkCommands != null)
                {
                    WeatherChange weatherChange =
                        new WeatherChange();

                    weatherChange.type =
                        WeatherType.Wind;

                    weatherChange.WeSc =
                        windScale;

                    weatherChange.isTud =
                        WindTowardRight;

                    NetworkCommands.SendWeatherCmd(
                        weatherChange
                    );
                }
            }
        }
    }

    public bool WindTowardRight
    {
        get
        {
            return windTowardRight;
        }
        private set
        {
            windTowardRight = value;
        }
    }

    public int HailScale
    {
        get
        {
            return hailScale;
        }
        private set
        {
            hailScale = value;

            WeatherPresentation?.UpdateWeather();

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].BaseTimeChange(Time);
                }
            }
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Instance = this;
        WeatherStateRegistry.Register(this);
        MapFocusRegistry.RegisterWorldState(this);
        WeatherWorldPresentationRegistry.Changed += HandleWeatherWorldPresentationChanged;
        BindWeatherParticleModules();
    }

    private void OnDisable()
    {
        WeatherWorldPresentationRegistry.Changed -= HandleWeatherWorldPresentationChanged;
        WeatherStateRegistry.Unregister(this);
        MapFocusRegistry.UnregisterWorldState(this);
        if (Instance == this)
            Instance = null;
    }

    private void HandleWeatherWorldPresentationChanged()
    {
        BindWeatherParticleModules();
        if (WeatherWorldPresentationRegistry.Current != null &&
            WeatherWorldPresentationRegistry.Current.IsReady)
        {
            RefreshPerformanceWeatherParticles();
        }
    }

    private void BindWeatherParticleModules()
    {
        if (RainParticle != null)
            RainEmissionModule = RainParticle.emission;
        if (SnowParticle != null)
            SnowEmissionModule = SnowParticle.emission;
        if (HailParticle != null)
            HailEmissionModule = HailParticle.emission;
    }

    public void UpdateWeatherReport()
    {
        WeatherPresentation?.UpdateWeatherReport();
    }

    public void RefreshGlobalEffects()
    {
        GlobalEffectStateRegistry.RefreshFromWeather(this);
    }

    public void OnFocusedMapChanged()
    {
        RefreshGlobalEffects();
        clickedSunNum = 0;
    }

    private void Start()
    {
        DayLightCycle = true;
        canLightning = true;
        SunAutoCollect = false;

        BindWeatherParticleModules();

        if (RainParticle != null)
        {
            RainEmissionModule = RainParticle.emission;
            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(0f);
        }

        if (SnowParticle != null)
        {
            SnowEmissionModule = SnowParticle.emission;
            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(0f);
        }

        if (HailParticle != null)
        {
            HailEmissionModule = HailParticle.emission;
            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(0f);
        }

        WeatherAudio?.DisableWeatherAudio();

        PerformanceMode.RefreshScene();
    }

    public void RefreshPerformanceWeatherParticles()
    {
        BindWeatherParticleModules();

        if (RainParticle != null)
        {
            int rainRate = HailScale > 0
                ? HailScale * 20
                : RainScale * 30;
            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(rainRate);
        }

        if (SnowParticle != null)
        {
            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    Mathf.Max(0, (SnowScale - 1) * 30)
                );
        }

        if (HailParticle != null)
        {
            int hailRate = HailScale > 0
                ? HailScale * 30 + 100
                : 0;
            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(hailRate);
        }
    }

    public void StartTime()
    {
        if (TimeCoroutine != null)
        {
            StopCoroutine(TimeCoroutine);
        }

        TimeCoroutine =
            StartCoroutine(TimeAdd());
    }

    public void StopTime()
    {
        if (TimeCoroutine != null)
        {
            StopCoroutine(TimeCoroutine);
            TimeCoroutine = null;
        }
    }

    private IEnumerator TimeAdd()
    {
        WaitForSeconds wait =
            new WaitForSeconds(1f);

        while (true)
        {
            yield return wait;

            if (lv == null || gameManager == null || lvManager == null)
                yield break;

            if (lv.CurrLVType != LVType.IZombie &&
                lv.CurrLVType != LVType.VaseBreaker)
            {
                if (!gameManager.isClient)
                    Time++;

                if (gameManager.isServer && NetworkCommands != null)
                {
                    TimeCmd timeCmd = new TimeCmd();
                    timeCmd.time = Time;
                    NetworkCommands.SendTimeCmd(timeCmd);
                }
            }

            lvManager.PassTime++;
            lvManager.LvTotalTime--;
        }
    }

    public void SetWindScale(int scale)
    {
        WindScale = scale;
    }

    private void UpdateWind()
    {
        if (WindScale <= 0)
        {
            return;
        }

        if (WindTime == 0)
        {
            WindTime = Random.Range(20, 40);
            CurrWindTime += WindTime;
        }

        if (CurrWindTime > 0)
        {
            CurrWindTime--;

            if (CurrWindTime == 0)
            {
                CurrWindTime = -WindTime;
                SetWindToward(false);
            }
        }
        else if (CurrWindTime < 0)
        {
            CurrWindTime++;

            if (CurrWindTime == 0)
            {
                WindTime = 0;
                SetWindToward(true);
            }
        }
    }

    private void SetWindToward(
        bool isRight,
        bool synClient = false)
    {
        if (gameManager == null)
            return;

        if (synClient || !gameManager.isClient)
        {
            windTowardRight = isRight;

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].WindDirectionReset();
                }
            }

            if (gameManager.isServer && NetworkCommands != null)
            {
                WeatherChange weatherChange =
                    new WeatherChange();

                weatherChange.type =
                    WeatherType.Wind;

                weatherChange.WeSc =
                    windScale;

                weatherChange.isTud =
                    WindTowardRight;

                NetworkCommands.SendWeatherCmd(
                    weatherChange
                );
            }
        }
    }

    private void WindScaleReSet()
    {
        WeatherPresentation?.UpdateWeather();

        if (mapManager != null && mapManager.mapList != null)
        {
            for (int i = 0; i < mapManager.mapList.Count; i++)
            {
                if (mapManager.mapList[i] != null)
                    mapManager.mapList[i].WindScaleReset();
            }
        }

        WeatherAudio?.SetWindVolume(
            WindScale > 0,
            true,
            WindScale
        );
    }

    public void AffectWind(
        bool facingLeft,
        int intensity)
    {
        if (gameManager.isClient ||
            WindScale == 0)
        {
            return;
        }

        intensity =
            (int)(
                intensity *
                (2f -
                 WindScale * 0.2f)
            );

        if (facingLeft)
        {
            int num =
                CurrWindTime -
                intensity;

            if (num < 0 &&
                CurrWindTime > 0)
            {
                CurrWindTime =
                    num -
                    WindTime;

                SetWindToward(false);
            }
            else
            {
                CurrWindTime = num;
            }
        }
        else
        {
            int num =
                CurrWindTime +
                intensity;

            if (num >= 0 &&
                CurrWindTime < 0)
            {
                CurrWindTime = num;

                SetWindToward(true);

                WindTime = 0;
            }
            else
            {
                CurrWindTime = num;
            }
        }

        if (CurrWindTime > 50)
        {
            CurrWindTime = 50;
        }
        else if (CurrWindTime < -50)
        {
            CurrWindTime = -50;
        }
    }

    private IEnumerator WaitLightning()
    {
        int last = -10;

        canLightning = false;

        int waitTime =
            45 -
            mapManager.mapList.Count * 10;

        WaitForSeconds wait =
            new WaitForSeconds(1f);

        for (int i = 0;
            i < waitTime;
            i++)
        {
            yield return wait;

            if (Random.Range(0, 7) > 5 &&
                i - last > 3)
            {
                last = i;

                if (Random.Range(0, 2) == 0)
                {
                    WeatherAudio?.PlayEFAudio(
                        gameManager.AudioConf.Thunder3,
                        transform.position,
                        isAll: true
                    );
                }
                else
                {
                    WeatherAudio?.PlayEFAudio(
                        gameManager.AudioConf.Thunder4,
                        transform.position,
                        isAll: true
                    );
                }

                StartCoroutine(
                    NormalLightningLight()
                );
            }
        }

        canLightning = true;
    }

    private IEnumerator NormalLightningLight()
    {
        GameObject lightning = NormalLightning;
        if (lightning == null)
            yield break;

        lightning.SetActive(true);

        yield return new WaitForSeconds(0.8f);

        if (lightning == null) yield break;
        lightning.SetActive(false);

        yield return new WaitForSeconds(0.6f);

        if (lightning == null) yield break;
        lightning.SetActive(true);

        yield return new WaitForSeconds(0.6f);

        if (lightning != null) lightning.SetActive(false);
    }

    public int GetWeatherTempt()
    {
        if (RainScale > 0)
        {
            return -RainScale;
        }

        if (SnowScale > 0)
        {
            return -SnowScale - 10;
        }

        if (HailScale > 0)
        {
            return -HailScale / 2;
        }

        return 0;
    }

    public void SetRainScale(
        int scale,
        bool isDirect,
        bool synClient = false)
    {
        scale = Mathf.Clamp(scale, 0, 10);

        if (gameManager == null || lvManager == null)
            return;

        if (RainParticle == null || WeatherAudio == null)
        {
            Debug.LogWarning("[SkyManager] Rain cannot be changed because its particle or audio reference is missing.");
            return;
        }

        BindWeatherParticleModules();

        if (scale == RainScale ||
            (!synClient &&
             gameManager.isClient) ||
            !lvManager.InGame)
        {
            return;
        }

        if (scale > 0)
        {
            if (SnowScale > 0)
            {
                SetSnowScale(
                    0,
                    isDirect: false
                );
            }

            if (HailScale > 0)
            {
                SetHailScale(
                    0,
                    isDirect: false
                );
            }
        }

        RainScale = scale;

        if (RainScale == 0 &&
            isDirect)
        {
            RainParticle.gameObject
                .SetActive(false);
        }
        else
        {
            RainParticle.gameObject
                .SetActive(true);
        }

        WeatherAudio.SetRainVolume(
            scale > 0,
            !isDirect,
            RainScale
        );

        if (isDirect)
        {
            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    scale * 30
                );

            if (!isRainFog)
            {
                if (scale > 6)
                {
                    if (ScrollFog != null && ScrollFog.material != null)
                    {
                        ScrollFog.enabled = true;
                        ScrollFog.material.SetFloat(
                        "_FogIntensity",
                        (scale - 6) *
                        0.05f -
                        0.1f
                        );
                    }
                }
                else if (ScrollFog != null)
                {
                    ScrollFog.enabled = false;
                }
            }
        }
        else
        {
            if (RainChangeCoroutine != null)
            {
                StopCoroutine(
                    RainChangeCoroutine
                );
            }

            RainChangeCoroutine =
                StartCoroutine(
                    ChangeRain(scale)
                );
        }

        WindScaleReSet();

        GlobalLightContextRegistry.Current?.RainScaleChange(!isDirect);

        if (gameManager.isServer && NetworkCommands != null)
        {
            WeatherChange weatherChange =
                new WeatherChange();

            weatherChange.type =
                WeatherType.Rain;

            weatherChange.WeSc =
                RainScale;

            weatherChange.isTud =
                IsThunder;

            weatherChange.isNoFade =
                isDirect;

            NetworkCommands.SendWeatherCmd(
                weatherChange
            );
        }
    }

    private IEnumerator ChangeRain(int scale)
    {
        int direction = 1;

        float target =
            scale * 30f;

        if (target <
            RainEmissionModule
                .rateOverTime
                .constant)
        {
            direction = -1;
        }

        if (ScrollFog != null && ScrollFog.material != null)
        {
            if (scale > 6 && !isRainFog)
            {
                if (!ScrollFog.enabled)
                    ScrollFog.material.SetFloat("_FogIntensity", -0.2f);
                ScrollFog.enabled = true;
            }
            else
            {
                ScrollFog.enabled = false;
            }
        }

        WaitForSeconds wait =
            new WaitForSeconds(0.05f);

        while (
            RainEmissionModule
                .rateOverTime
                .constant != target)
        {
            yield return wait;

            float current =
                RainEmissionModule
                    .rateOverTime
                    .constant;

            float next =
                current + direction;

            if (direction > 0 &&
                next > target)
            {
                next = target;
            }
            else if (
                direction < 0 &&
                next < target)
            {
                next = target;
            }

            RainEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    next
                );
        }

        if (!isRainFog && ScrollFog != null && ScrollFog.material != null)
        {
            float fog = ScrollFog.material.GetFloat("_FogIntensity");

            float goal =
                (scale - 6) *
                0.05f -
                0.1f;

            WaitForSeconds fogWait =
                new WaitForSeconds(0.1f);

            while (Mathf.Abs(fog - goal) > 0.001f)
            {
                yield return fogWait;

                fog =
                    Mathf.MoveTowards(
                        fog,
                        goal,
                        0.01f
                    );

                ScrollFog.material.SetFloat(
                    "_FogIntensity",
                    fog
                );
            }
        }

        RainChangeCoroutine = null;
    }

    public void SetSnowScale(
        int scale,
        bool isDirect,
        bool synClient = false)
    {
        scale = Mathf.Clamp(scale, 0, 10);

        if (gameManager == null ||
            (!synClient && gameManager.isClient))
        {
            return;
        }

        if (SnowParticle == null)
        {
            Debug.LogWarning("[SkyManager] Snow cannot be changed because its particle reference is missing.");
            return;
        }

        BindWeatherParticleModules();

        SnowScale = scale;

        if (SnowScale > 0)
        {
            if (RainScale > 0)
            {
                SetRainScale(
                    0,
                    isDirect: false
                );
            }

            if (HailScale > 0)
            {
                SetHailScale(
                    0,
                    isDirect: false
                );
            }
        }

        GlobalLightContextRegistry.Current?.SnowScaleChange(!isDirect);

        if (SnowScale == 0 &&
            isDirect)
        {
            SnowParticle.gameObject
                .SetActive(false);
        }
        else
        {
            SnowParticle.gameObject
                .SetActive(true);
        }

        if (isDirect)
        {
            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    Mathf.Max(0, (scale - 1) * 30)
                );

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].SnowInit();
                }
            }
        }
        else
        {
            if (SnowChangeCoroutine != null)
            {
                StopCoroutine(
                    SnowChangeCoroutine
                );
            }

            SnowChangeCoroutine =
                StartCoroutine(
                    ChangeSnow(
                        Mathf.Max(0, (snowScale - 1) * 30)
                    )
                );
        }

        if (gameManager.isServer && NetworkCommands != null)
        {
            WeatherChange weatherChange =
                new WeatherChange();

            weatherChange.type =
                WeatherType.Snow;

            weatherChange.WeSc =
                SnowScale;

            weatherChange.isTud =
                IsThunder;

            weatherChange.isNoFade =
                isDirect;

            NetworkCommands.SendWeatherCmd(
                weatherChange
            );
        }
    }

    private IEnumerator ChangeSnow(int scale)
    {
        int direction = 1;

        float target = scale;

        if (target <
            SnowEmissionModule
                .rateOverTime
                .constant)
        {
            direction = -1;
        }

        WaitForSeconds wait =
            new WaitForSeconds(0.05f);

        while (
            SnowEmissionModule
                .rateOverTime
                .constant != target)
        {
            yield return wait;

            float current =
                SnowEmissionModule
                    .rateOverTime
                    .constant;

            float next =
                current + direction;

            if (direction > 0 &&
                next > target)
            {
                next = target;
            }
            else if (
                direction < 0 &&
                next < target)
            {
                next = target;
            }

            SnowEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    next
                );
        }

        SnowChangeCoroutine = null;
    }

    public void SetHailScale(
        int scale,
        bool isDirect,
        bool synClient = false)
    {
        scale = Mathf.Clamp(scale, 0, 10);

        if (gameManager == null ||
            (!synClient && gameManager.isClient))
        {
            return;
        }

        if (HailParticle == null || RainParticle == null || WeatherAudio == null)
        {
            Debug.LogWarning("[SkyManager] Hail cannot be changed because its particle or audio references are missing.");
            return;
        }

        BindWeatherParticleModules();

        HailScale = scale;

        if (HailScale > 0)
        {
            if (SnowScale > 0)
            {
                SetSnowScale(
                    0,
                    isDirect: false
                );
            }

            if (RainScale > 0)
            {
                SetRainScale(
                    0,
                    isDirect: false
                );
            }
        }

        float num =
            HailScale * 30 + 100;

        if (scale == 0)
        {
            num = 0f;
        }

        if (HailScale == 0 &&
            isDirect)
        {
            HailParticle.gameObject
                .SetActive(false);
        }
        else
        {
            HailParticle.gameObject
                .SetActive(true);
        }

        WeatherAudio.SetHailVolume(
            scale > 0,
            !isDirect,
            HailScale
        );

        ParticleSystem.MainModule main =
            HailParticle.main;

        main.startSize =
            new ParticleSystem.MinMaxCurve(
                0.1f,
                0.1f +
                0.03f *
                HailScale
            );

        RainEmissionModule.rateOverTime =
            new ParticleSystem.MinMaxCurve(
                scale * 20
            );

        PlantWeatherEffects?.AllCheckWeather();

        if (isDirect)
        {
            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    num
                );

            if (mapManager != null && mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] != null)
                        mapManager.mapList[i].SnowInit();
                }
            }
        }
        else
        {
            if (HailChangeCoroutine != null)
            {
                StopCoroutine(
                    HailChangeCoroutine
                );
            }

            HailChangeCoroutine =
                StartCoroutine(
                    ChangeHail(num)
                );
        }

        GlobalLightContextRegistry.Current?.HailScaleChange(!isDirect);

        if (gameManager.isServer && NetworkCommands != null)
        {
            WeatherChange weatherChange =
                new WeatherChange();

            weatherChange.type =
                WeatherType.Hail;

            weatherChange.WeSc =
                HailScale;

            weatherChange.isNoFade =
                isDirect;

            NetworkCommands.SendWeatherCmd(
                weatherChange
            );
        }
    }

    private IEnumerator ChangeHail(float scale)
    {
        int direction = 5;

        if (scale <
            HailEmissionModule
                .rateOverTime
                .constant)
        {
            direction = -5;
        }

        WaitForSeconds wait =
            new WaitForSeconds(0.05f);

        while (
            HailEmissionModule
                .rateOverTime
                .constant != scale)
        {
            yield return wait;

            float current =
                HailEmissionModule
                    .rateOverTime
                    .constant;

            float next =
                current + direction;

            if (direction > 0 &&
                next > scale)
            {
                next = scale;
            }
            else if (
                direction < 0 &&
                next < scale)
            {
                next = scale;
            }

            HailEmissionModule.rateOverTime =
                new ParticleSystem.MinMaxCurve(
                    next
                );
        }

        HailChangeCoroutine = null;
    }

    public void DirectSetTime(
        int time,
        bool synClient = false)
    {
        if (gameManager == null || mapManager == null)
            return;

        if (!gameManager.isClient ||
            synClient)
        {
            bool dayLightCycle =
                DayLightCycle;

            DayLightCycle = true;

            int num = time;

            if (time < 0)
            {
                num = -time;
            }

            if (time >= 1440)
            {
                num = time % 1440;
            }

            Time = num;

            if (mapManager.mapList != null)
            {
                for (int i = 0; i < mapManager.mapList.Count; i++)
                {
                    if (mapManager.mapList[i] == null)
                        continue;

                    mapManager.mapList[i].TimeInitMap(Time);
                    mapManager.mapList[i].BaseTimeChange(Time);
                }
            }

            GlobalLightContextRegistry.Current?.InitIntensity();

            DayLightCycle =
                dayLightCycle;

            if (gameManager.isServer && NetworkCommands != null)
            {
                TimeCmd timeCmd =
                    new TimeCmd();

                timeCmd.time =
                    10000 + num;

                NetworkCommands.SendTimeCmd(
                    timeCmd
                );
            }
        }
    }

    public void ClientLightningThis(
        Grid grid)
    {
        Lightning lightningPresentation = lightning;
        if (lightningPresentation == null)
            return;

        lightningPresentation.gameObject
            .SetActive(true);

        lightningPresentation.LightGrid(
            grid,
            null
        );
    }

    public void ClientSynWeather(
        WeatherChange bag)
    {
        if (bag.type ==
            WeatherType.Rain)
        {
            SetRainScale(
                bag.WeSc,
                bag.isNoFade,
                synClient: true
            );
        }
        else if (
            bag.type ==
            WeatherType.Snow)
        {
            SetSnowScale(
                bag.WeSc,
                bag.isNoFade,
                synClient: true
            );
        }
        else if (
            bag.type ==
            WeatherType.Hail)
        {
            SetHailScale(
                bag.WeSc,
                bag.isNoFade,
                synClient: true
            );
        }
        else if (
            bag.type ==
            WeatherType.Wind)
        {
            WindScale = bag.WeSc;

            SetWindToward(
                bag.isTud,
                synClient: true
            );
        }

        IsThunder = bag.isTud;
    }

    public void ClearAllWeather(
        bool isDirect,
        bool synClient = false)
    {
        IsThunder = false;

        SetRainScale(
            0,
            isDirect,
            synClient
        );

        SetSnowScale(
            0,
            isDirect,
            synClient
        );

        SetHailScale(
            0,
            isDirect,
            synClient
        );

        WindScale = 0;
    }

    public void PlayWeather(
        FutureWeather weather)
    {
        if (weather == null || gameManager == null)
            return;

        if (!gameManager.isClient)
        {
            bool isDirect =
                weather.appearTime <= 0;

            switch (weather.type)
            {
                case WeatherType.Clear:
                    ClearAllWeather(
                        isDirect
                    );
                    break;

                case WeatherType.Rain:
                    SetRainScale(
                        weather.scale,
                        isDirect
                    );
                    break;

                case WeatherType.Thunder:
                    IsThunder = true;

                    SetRainScale(
                        10,
                        isDirect
                    );
                    break;

                case WeatherType.Snow:
                    SetSnowScale(
                        weather.scale,
                        isDirect
                    );
                    break;

                case WeatherType.Wind:
                    WindScale =
                        weather.scale;
                    break;

                case WeatherType.Hail:
                    SetHailScale(
                        weather.scale,
                        isDirect
                    );
                    break;
            }
        }
    }

    public int GetShadowNum(
        Grid grid)
    {
        if (grid == null)
        {
            return 0;
        }

        int num = 1;

        if (!GetIsDay())
        {
            num += 2;
        }

        if (RainScale > 6)
        {
            num++;
        }

        if (grid.isShadow)
        {
            num += 2;
        }

        return num;
    }

    public void ResetAll()
    {
        List<Sun> sunsToDestroy = new List<Sun>(sunList);
        sunList.Clear();
        for (int i = 0; i < sunsToDestroy.Count; i++)
        {
            if (sunsToDestroy[i] != null)
                sunsToDestroy[i].DestroySun();
        }

        if (NormalLightning != null)
            NormalLightning.SetActive(false);

        canLightning = true;

        sunList.Clear();

        ClearAllWeather(
            isDirect: true,
            synClient: true
        );

        StopAllCoroutines();

        TimeCoroutine = null;
        RainChangeCoroutine = null;
        SnowChangeCoroutine = null;
        HailChangeCoroutine = null;

        GlobalLightContextRegistry.Current?.ResetAll();
    }

    public void RemoveSun(Sun sun)
    {
        if (sunList != null && sun != null)
            sunList.Remove(sun);
    }

    public Sun GetARandomSun(
        MapBase map)
    {
        Sun result = null;

        int validCount = 0;

        for (int i = 0;
            i < sunList.Count;
            i++)
        {
            Sun sun = sunList[i];
            if (sun == null)
                continue;

            if (!sun.CanGet)
            {
                continue;
            }

            if (mapManager == null || mapManager.GetCurrMap(
                    sun.transform.position) != map)
            {
                continue;
            }

            validCount++;

            if (Random.Range(
                    0,
                    validCount) == 0)
            {
                result = sun;
            }
        }

        return result;
    }

    public void CollectAllSun()
    {
        if (gameManager == null || gameManager.isClient || sunList == null)
            return;

        List<Sun> activeSuns = new List<Sun>(sunList);
        for (int i = 0; i < activeSuns.Count; i++)
        {
            if (activeSuns[i] != null)
                activeSuns[i].CollectSun();
        }
    }

    public void OnlineCollectSun(
        ClickedSun sun,
        string requestingPlayerName = null)
    {
        if (sun == null || sunList == null)
            return;

        for (int i = 0;
            i < sunList.Count;
            i++)
        {
            Sun target = sunList[i];
            if (target != null &&
                target.OnlineSunId == sun.OnlineSunId)
            {
                // The server must not let an opposing team consume a plant
                // sun. The client-side guard is only presentation; this is
                // the authoritative check for untrusted collection requests.
                if (gameManager != null &&
                    gameManager.isServer &&
                    lv != null &&
                    lv.CurrLVType == LVType.PvP &&
                    (string.IsNullOrWhiteSpace(requestingPlayerName) ||
                     string.IsNullOrWhiteSpace(target.OwnerPlayer) ||
                     PvpTeams == null || !PvpTeams.IsReady ||
                     !PvpTeams.IsSameTeam(
                         target.OwnerPlayer,
                         requestingPlayerName)))
                {
                    return;
                }

                // A client can replay the same collection packet. Only the
                // first request may consume a sun; later packets must not
                // re-run CollectSun(synClient: true) and award resources again.
                if (target.CanGet)
                    target.OnlineSyn(sun);

                break;
            }
        }
    }

    public void ClientSpawnSun(
        SunSpawn spawn)
    {
        if (spawn == null)
            return;

        if (!spawn.isSkySun &&
            (SpectatorState == null || lv == null || PvpTeams == null || !PvpTeams.IsReady))
        {
            Debug.LogError("[SkyManager] Cannot spawn a plant sun without player and level services.");
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager no est asignado."
            );
            return;
        }

        if (gameManager == null)
        {
            Debug.LogError(
                "SkyManager: GameManager no est asignado."
            );
            return;
        }

        if (gameManager.GameConf == null)
        {
            Debug.LogError(
                "SkyManager: GameConf es NULL."
            );
            return;
        }

        if (gameManager.GameConf.Sun == null)
        {
            Debug.LogError(
                "SkyManager: GameConf.Sun es NULL."
            );
            return;
        }

        GameObject sunObject =
            PoolManager.Instance.GetObj(
                gameManager.GameConf.Sun
            );

        if (sunObject == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager.GetObj() devolvi NULL para GameConf.Sun."
            );
            return;
        }

        Sun component =
            sunObject.GetComponent<Sun>();

        if (component == null)
        {
            Debug.LogError(
                "SkyManager: el prefab GameConf.Sun no tiene componente Sun."
            );
            Object.Destroy(sunObject);
            return;
        }

        component.transform.SetParent(RuntimeObjectsRoot);

        if (spawn.isSkySun)
        {
            component.InitForSky(
                spawn.Afloat,
                spawn.Pos,
                spawn.type
            );
        }
        else
        {
            if (!SpectatorState.LocalIsSpectator &&
                lv.CurrLVType == LVType.PvP &&
                !PvpTeams.IsSameTeam(
                    gameManager.HostName
                ))
            {
                spawn.Pos =
                    new Vector2(
                        -spawn.Pos.x,
                        spawn.Pos.y
                    );
            }

            component.InitForPlant(
                spawn.Pos,
                spawn.Afloat,
                spawn.type,
                spawn.Player
            );
        }

        component.OnlineSunId =
            spawn.OnlineId;
        sunList.Add(component);
    }

    public void CreateSkySun(
        Vector2 SpawnPos,
        float DownY,
        SunType type)
    {
        if (gameManager == null)
        {
            Debug.LogError(
                "SkyManager: GameManager no est asignado."
            );
            return;
        }

        if (gameManager.isClient)
        {
            return;
        }

        if (lv == null)
        {
            Debug.LogError(
                "SkyManager: LV no est asignado."
            );
            return;
        }

        if (lv.CurrLVType != LVType.Normal)
        {
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager no est asignado."
            );
            return;
        }

        if (gameManager.GameConf == null)
        {
            Debug.LogError(
                "SkyManager: GameConf es NULL."
            );
            return;
        }

        if (gameManager.GameConf.Sun == null)
        {
            Debug.LogError(
                "SkyManager: GameConf.Sun es NULL."
            );
            return;
        }

        GameObject sunObject =
            PoolManager.Instance.GetObj(
                gameManager.GameConf.Sun
            );

        if (sunObject == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager.GetObj() devolvi NULL para GameConf.Sun."
            );
            return;
        }

        Sun component =
            sunObject.GetComponent<Sun>();

        if (component == null)
        {
            Debug.LogError(
                "SkyManager: el prefab GameConf.Sun no tiene componente Sun."
            );
            Object.Destroy(sunObject);
            return;
        }

        component.transform.SetParent(RuntimeObjectsRoot);

        component.InitForSky(
            DownY,
            SpawnPos,
            type
        );
        sunList.Add(component);

        if (gameManager.isServer)
        {
            if (NetworkCommands == null)
            {
                Debug.LogError(
                    "SkyManager: OnlineNetworkServer no est asignado."
                );
                return;
            }

            SunSpawn sunSpawn =
                new SunSpawn();

            sunSpawn.OnlineId =
                OnlineSunId;

            sunSpawn.Player = null;

            component.OnlineSunId =
                sunSpawn.OnlineId;

            sunSpawn.Pos =
                SpawnPos;

            sunSpawn.type =
                type;

            sunSpawn.isSkySun =
                true;

            sunSpawn.Afloat =
                DownY;

            NetworkCommands.SpawnSun(
                sunSpawn
            );
        }
    }

    public void CreatePlantSun(
        Vector2 pos,
        float SunNum,
        SunType type,
        string Player)
    {
        if (gameManager == null)
        {
            Debug.LogError(
                "SkyManager: GameManager no est asignado."
            );
            return;
        }

        if (gameManager.isClient)
        {
            return;
        }

        if (PoolManager.Instance == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager no est asignado."
            );
            return;
        }

        if (gameManager.GameConf == null)
        {
            Debug.LogError(
                "SkyManager: GameConf es NULL."
            );
            return;
        }

        if (gameManager.GameConf.Sun == null)
        {
            Debug.LogError(
                "SkyManager: GameConf.Sun es NULL."
            );
            return;
        }

        GameObject sunObject =
            PoolManager.Instance.GetObj(
                gameManager.GameConf.Sun
            );

        if (sunObject == null)
        {
            Debug.LogError(
                "SkyManager: PoolManager.GetObj() devolvi NULL para GameConf.Sun."
            );
            return;
        }

        Sun component =
            sunObject.GetComponent<Sun>();

        if (component == null)
        {
            Debug.LogError(
                "SkyManager: el prefab GameConf.Sun no tiene componente Sun."
            );
            Object.Destroy(sunObject);
            return;
        }

        component.transform.SetParent(RuntimeObjectsRoot);

        component.InitForPlant(
            pos,
            SunNum,
            type,
            Player
        );
        sunList.Add(component);

        if (gameManager.isServer)
        {
            if (NetworkCommands == null)
            {
                Debug.LogError(
                    "SkyManager: OnlineNetworkServer no est asignado."
                );
                return;
            }

            SunSpawn sunSpawn =
                new SunSpawn();

            sunSpawn.OnlineId =
                OnlineSunId;

            sunSpawn.Player =
                Player;

            component.OnlineSunId =
                sunSpawn.OnlineId;

            sunSpawn.Pos =
                pos;

            sunSpawn.type =
                type;

            sunSpawn.isSkySun =
                false;

            sunSpawn.Afloat =
                SunNum;

            NetworkCommands.SpawnSun(
                sunSpawn
            );
        }
    }

    public bool GetIsDay()
    {
        return GetIsDay(Time);
    }

    public bool GetIsDay(int time)
    {
        return time < 1110 &&
            time > 360;
    }
}
