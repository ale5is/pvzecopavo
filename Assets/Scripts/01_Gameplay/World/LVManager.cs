using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

public partial class LVManager : MonoBehaviour
{
    public static LVManager Instance;

    [Header("Runtime hierarchy")]
    [Tooltip("Shared parent used to clean up transient world objects when a level resets.")]
    [SerializeField] private Transform runtimeObjectsRoot;
    public Transform RuntimeObjectsRoot => runtimeObjectsRoot != null ? runtimeObjectsRoot : transform;

    [System.NonSerialized] private ILevelSeedBankContext seedBankContext;
    [System.NonSerialized] private ISeedBankCardChooserContext seedBankCardChooserContext;

    public bool LvSpawnisOver;
    public bool BootyIsAppeared;
    public Booty OnlyBooty;
    public bool CanHandNextWave;
    public bool LastStandNoCd;
    public bool isBigWave;
    public bool LvDontFail;
    public bool StopSpawn;
    public int PassTime;

    private LVState currLVState;
    private int AllWeight;
    private int currLVWave;
    private int BIGwaveNum;

    [SerializeField] private int CurrSubLv;
    [SerializeField] private int lvTotalTime;

    private UnityAction LvStartAction;
    private Coroutine RestSpawnCoroutine;
    private Coroutine AutoNextWaveCoroutine;
    private Coroutine StartGameCoroutine;
    private Coroutine StartSubLevelCoroutine;

    private bool isWaitSpawn;
    private bool waitingGoNextWave;

    private bool levelStarting;
    private bool levelReady;
    private bool startLvSucceeded;
    private bool runStartRequested;

    public bool InGame =>
        MapManager.Instance != null &&
        MapManager.Instance.mapList != null &&
        MapManager.Instance.mapList.Count > 0;

    public bool GameIsStart =>
        currLVState == LVState.Fighting;

    public bool IsRestTime { get; private set; }

    public LVState CurrLVState
    {
        get => currLVState;

        private set
        {
            currLVState = value;

            if (value != LVState.Start)
                return;

            LvSpawnisOver = false;
            BootyIsAppeared = false;

            if (OnlyBooty != null)
                OnlyBooty.DestroyThis();

            OnlyBooty = null;
        }
    }

    public int CurrLVWave
    {
        get => currLVWave;

        set
        {
            if (value < 0)
                value = 0;

            currLVWave = value;

            if (!levelReady)
                return;

            if (LV.Instance != null &&
                LV.Instance.Weights != null &&
                LV.Instance.Weights.Count > 0 &&
                LV.Instance.Weights[0] != null &&
                value < LV.Instance.Weights[0].Count)
            {
                AutoStartNextWave();
                return;
            }

            LvSpawnisOver = true;

            if (OnlineNetworkServer.Instance != null)
            {
                OnlineNetworkServer.Instance.BigWaveComing(
                    new WaveComing
                    {
                        WaveType = 3
                    }
                );
            }
        }
    }

    public int LvTotalTime
    {
        get => lvTotalTime;

        set
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.isClient)
            {
                return;
            }

            int previous = lvTotalTime;

            if (!StopSpawn)
                lvTotalTime = Mathf.Max(0, value);

            if (lvTotalTime == 0 &&
                FlagMeter.Instance != null)
            {
                FlagMeter.Instance.SetRestTimeText(null);
            }

            if (previous > 10 &&
                lvTotalTime < 10 &&
                SkipRestBtn.Instance != null)
            {
                SkipRestBtn.Instance.CloseBtn();
            }

            if (LV.Instance != null &&
                LV.Instance.SubLvs != null &&
                (LV.Instance.SubLvs.Count > CurrSubLv ||
                 IsRestTime))
            {
                if (previous > 0 &&
                    lvTotalTime == 0 &&
                    !waitingGoNextWave)
                {
                    if (!isWaitSpawn)
                        GoNextSubLv();

                    AllTime();

                    IsRestTime = false;
                    isWaitSpawn = false;

                    AutoStartNextWave();

                    if (GameManager.Instance != null &&
                        GameManager.Instance.AudioConf != null)
                    {
                        PlayEffect(GameManager.Instance.AudioConf.Awooga);
                    }
                }
            }

            if (FlagMeter.Instance != null)
            {
                FlagMeter.Instance.SetRestTimeText(
                    IsRestTime
                        ? "下次进攻还有" + LvTotalTime + "秒"
                        : null
                );
            }
        }
    }

    private void Awake()
    {
        Instance = this;
        BindSeedBankContext(LevelSeedBankContextRegistry.Current);
        BindSeedBankCardChooserContext(SeedBankCardChooserContextRegistry.Current);
    }

    private void OnDestroy()
    {
        if (seedBankContext != null)
            UnbindSeedBankContext(seedBankContext);
        if (seedBankCardChooserContext != null)
            UnbindSeedBankCardChooserContext(seedBankCardChooserContext);
        if (Instance == this)
            Instance = null;
    }

    public void BindSeedBankContext(ILevelSeedBankContext context)
    {
        seedBankContext = context;
    }

    public void UnbindSeedBankContext(ILevelSeedBankContext context)
    {
        if (ReferenceEquals(seedBankContext, context))
            seedBankContext = null;
    }

    public ISeedBankCardChooserContext SeedBankCardChooserContext => seedBankCardChooserContext;

    public void BindSeedBankCardChooserContext(ISeedBankCardChooserContext context)
    {
        seedBankCardChooserContext = context;
    }

    public void UnbindSeedBankCardChooserContext(ISeedBankCardChooserContext context)
    {
        if (ReferenceEquals(seedBankCardChooserContext, context))
            seedBankCardChooserContext = null;
    }

    public string LvTypeName(LVType type)
    {
        switch (type)
        {
            case LVType.Normal:
                return "普通模式";

            case LVType.PvP:
                return "玩家对战";

            case LVType.IZombie:
                return "我是僵尸";

            case LVType.VaseBreaker:
                return "砸罐子";

            default:
                return "";
        }
    }

    private void PlayEffect(AudioClip audio)
    {
        if (audio != null &&
            AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEFAudio(
                audio,
                transform.position,
                isAll: true
            );
        }
    }

    /// <summary>
    /// Validates an untrusted level-start payload without touching Unity state.
    /// Keep this check before StartGame changes menus, coroutines or battle UI,
    /// and reuse it at the application boundary before LV resets its data.
    /// </summary>
    // Compatibility facade; validation ownership lives in the pure protocol validator.
    public static bool TryValidateLoadLVBag(LoadLVBag loadBag, out string error)
    {
        return LoadLVBagValidator.TryValidate(loadBag, out error);
    }












































































    public void SpawnBooty(
        Vector3 pos,
        SynBooty syn1 = null)
    {
        if (BootyIsAppeared ||
            GameManager.Instance == null ||
            GameManager.Instance.GameConf == null ||
            GameManager.Instance.GameConf.Moneybag == null ||
            MapManager.Instance == null ||
            LV.Instance == null)
        {
            return;
        }

        GameObject bootyObject = PoolManager.AttachToRuntimeRoot(Instantiate(GameManager.Instance.GameConf.Moneybag));
        Booty booty = bootyObject != null ? bootyObject.GetComponent<Booty>() : null;
        if (booty == null)
        {
            if (bootyObject != null)
                Destroy(bootyObject);
            Debug.LogError("LVManager: Moneybag prefab is missing the Booty component.");
            return;
        }

        booty.transform.position = pos;

        if (GameManager.Instance.isClient && syn1 != null)
        {
            if (AwardScence.Instance != null)
            {
                AwardScence.Instance.LoadText(
                    syn1.info1,
                    syn1.info2,
                    syn1.info3
                );
            }
            booty.InitThis(syn1, seedBankCardChooserContext);
        }
        else
        {
            booty.InitThis(seedBankCardChooserContext);
        }

        Grid grid = MapManager.Instance.GetGridByWorldPos(booty.transform.position);
        if (grid == null)
        {
            Destroy(booty.gameObject);
            Debug.LogWarning("LVManager: booty spawn position is outside the active map; spawn was cancelled.");
            return;
        }

        if (Vector2.Distance(booty.transform.position, grid.Position) > 0.8f)
            booty.transform.position = grid.Position;

        BootyIsAppeared = true;
        OnlyBooty = booty;

        if (PlayerManager.Instance != null &&
            GameManager.Instance.LocalPlayerSave != null &&
            PlayerManager.Instance.GetSunNum(true, GameManager.Instance.LocalPlayerSave.playerName) >= 10000f &&
            !PlayerManager.Instance.SunInfinite &&
            LV.Instance.CurrLVType == LVType.Normal &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(Acvname.SunFull);
        }

        if (MapManager.Instance.mapList != null &&
            MapManager.Instance.mapList.Count >= 3 &&
            PlayerList.Instance != null &&
            PlayerList.Instance.PlayerNum >= 4 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(Acvname.UnitAsOne);
        }

        StatsRecorder.AddStatsNum(StatsEnum.WinNum);

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            string info1 = AwardScence.Instance != null && AwardScence.Instance.Title != null
                ? AwardScence.Instance.Title.text : string.Empty;
            string info2 = AwardScence.Instance != null && AwardScence.Instance.ItemName != null
                ? AwardScence.Instance.ItemName.text : string.Empty;
            string info3 = AwardScence.Instance != null && AwardScence.Instance.Content != null
                ? AwardScence.Instance.Content.text : string.Empty;

            OnlineNetworkServer.Instance.SendSynBooty(
                new SynBooty
                {
                    isSpawn = true,
                    pos = pos,
                    BootyPlant = LV.Instance.BootyPlant,
                    sprite = LV.Instance.BootySprite,
                    info1 = info1,
                    info2 = info2,
                    info3 = info3
                }
            );
        }
    }










}
