using System.Collections;
using System.Collections.Generic;
using SocketSave;
using UnityEngine;

public partial class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState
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

    public bool GetIsDay()
    {
        return GetIsDay(Time);
    }

    public bool GetIsDay(int time)
    {
        return SkyWeatherPolicy.IsDay(time);
    }
}
