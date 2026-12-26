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



























    public void QuitBattleGame(
        bool StartScenceAnim = true)
    {
        if (GameManager.Instance != null && GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.LoadLv(
                new LoadLVBag { LoadType = 2 }
            );
        }

        ResetScence();

        if (LevelSelector.Instance != null)
            LevelSelector.Instance.LoadLastLv();
        if (PvPSelector.Instance != null)
            PvPSelector.Instance.ResetPvPInfo();
        if (CreatePanel.Instance != null)
            CreatePanel.Instance.LvRest();
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBgAudio(BgmType.Nor);
        if (CameraControl.Instance != null)
            CameraControl.Instance.SetPosition(Vector2.down * 30f);
        if (StartSceneManager.Instance != null)
            StartSceneManager.Instance.LoadStartScence(StartScenceAnim);
    }

    public void ReStartGame()
    {
        StatsRecorder.AddStatsNum(StatsEnum.ReStartNum);

        if (GameManager.Instance != null && GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.LoadLv(
                new LoadLVBag { LoadType = 1 }
            );
        }

        ResetScence();
        if (LevelSelector.Instance != null)
            LevelSelector.Instance.StartCurrGame();
    }

    private void StopLevelCoroutines()
    {
        // Stop every coroutine owned by LVManager, including delayed WaitTimeDo
        // callbacks that are not stored in one of the named coroutine fields.
        // Otherwise an old setup/wave callback can fire after a restart and
        // observe the new levelReady state as if it belonged to the old level.
        StopAllCoroutines();

        StartGameCoroutine = null;
        StartSubLevelCoroutine = null;
        RestSpawnCoroutine = null;
        AutoNextWaveCoroutine = null;

        isWaitSpawn = false;
        waitingGoNextWave = false;
        CanHandNextWave = false;
    }

    private void ResetScence()
    {
        ResetLv();

        PassTime = 0;
        CurrSubLv = 0;

        levelReady = false;
        levelStarting = false;
        startLvSucceeded = false;

        IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;
        if (globalLightContext != null && globalLightContext.HasLight)
            globalLightContext.Intensity = 1f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.ChangeMapReset();
        if (seedBankContext != null)
            seedBankContext.IsCardClickEnabled = true;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.StopLVStartEF();
            UIManager.Instance.OverPanelPresentation?.Hide();
            if (UIManager.Instance.LogPanel != null)
                UIManager.Instance.LogPanel.Close();
            UIManager.Instance.SetBattleRootActive(false);
            UIManager.Instance.SetLastStandButtonActive(false);
        }

        if (PlantManager.Instance != null)
            PlantManager.Instance.LvReset();
        if (ZombieManager.Instance != null)
            ZombieManager.Instance.LvReset();
        if (SkyManager.Instance != null)
            SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null)
            MapManager.Instance.ResetScence();

        if (PoolManager.Instance != null)
            PoolManager.Instance.ClearPool();

        if (Timetable.Instance != null)
            Timetable.Instance.LvReset();
        if (EffectPanel.Instance != null)
            EffectPanel.Instance.LvReset();

        ClearRuntimeObjects();

        StopLevelCoroutines();

        if (GameManager.Instance != null)
            GameManager.Instance.SaveSAInfo();

        if (LvItemManager.Instance != null)
            LvItemManager.Instance.LvReset();
        if (BigTitle.Instance != null)
            BigTitle.Instance.LvReset();
    }

    private void ClearRuntimeObjects()
    {
        Transform runtimeRoot = RuntimeObjectsRoot;
        for (int i = runtimeRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = runtimeRoot.GetChild(i);
            if (child != null)
                Destroy(child.gameObject);
        }
    }

    private void ResetLv()
    {
        currLVWave = 0;
        BIGwaveNum = 0;
        AllWeight = 0;
        IsRestTime = false;
        isBigWave = false;
        LastStandNoCd = false;
        LvStartAction = null;
        runStartRequested = false;
        CurrLVState = LVState.Start;

        if (PlayerManager.Instance != null)
            PlayerManager.Instance.ClearMoney();
        if (CobCannonTarget.Instance != null)
            CobCannonTarget.Instance.StopAim();
        if (Shovel.Instance != null)
            Shovel.Instance.CancelShovel();

        if (seedBankContext != null)
        {
            seedBankContext.ClearCardSlot();
            seedBankContext.StartMoveBack(false);
        }

        SetChoosers(
            false,
            false
        );

        if (NextWaveBtn.Instance != null)
            NextWaveBtn.Instance.CloseBtn();
        if (SkipRestBtn.Instance != null)
            SkipRestBtn.Instance.CloseBtn();
        if (AcvmentManager.Instance != null)
            AcvmentManager.Instance.LVResetThis();
        if (UIManager.Instance != null && UIManager.Instance.SetPanel != null)
            UIManager.Instance.SetPanel.LvReset();
        if (SkyManager.Instance != null)
            SkyManager.Instance.StopTime();
        if (PlayerManager.Instance != null)
            PlayerManager.Instance.LvReset();
    }

    private void SetChoosers(
        bool seedChooser,
        bool zombieChooser,
        bool start = false)
    {
        if (SeedChooser.Instance != null)
        {
            SeedChooser.Instance.StopAllCoroutines();
            SeedChooser.Instance.ResetThis();

            SeedChooser.Instance.gameObject.SetActive(
                seedChooser
            );

            if (seedChooser && start)
                SeedChooser.Instance.StartMove();
        }

        if (ZombieChooser.Instance != null)
        {
            ZombieChooser.Instance.StopAllCoroutines();
            ZombieChooser.Instance.ResetThis();

            ZombieChooser.Instance.gameObject.SetActive(
                zombieChooser
            );

            if (zombieChooser && start)
                ZombieChooser.Instance.StartMove();
        }
    }

    public void ZombieGameOver(Vector2 overPos)
    {
        if (LvDontFail || GameManager.Instance == null)
            return;

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.GameOver(
                new GameOver
                {
                    pos = overPos
                }
            );
        }

        StatsRecorder.AddStatsNum(StatsEnum.FailNum);

        StopAllCoroutines();

        if (CameraControl.Instance != null &&
            MapManager.Instance != null &&
            MapManager.Instance.mapList != null)
        {
            CameraControl.Instance.GoOtherYard(
                MapManager.Instance.mapList.IndexOf(
                    MapManager.Instance.GetCurrMap(overPos)
                )
            );
        }

        if (Shovel.Instance != null) Shovel.Instance.CancelShovel();
        if (SkyManager.Instance != null) SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null) MapManager.Instance.GameOverPause();
        if (PlantManager.Instance != null) PlantManager.Instance.GameOverPause();
        if (ZombieManager.Instance != null) ZombieManager.Instance.GameOverPause();
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgAudio();
        if (seedBankContext != null) seedBankContext.CancelAllCardPlacement(true);

        if (GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            PlayEffect(GameManager.Instance.AudioConf.GameOver);
            PlayEffect(GameManager.Instance.AudioConf.EatPlant1);
        }

        UIManager.Instance?.OverPanelPresentation?.Over();
    }

    public void GameOver2()
    {
        if (LvDontFail)
            return;

        StopAllCoroutines();

        if (Shovel.Instance != null) Shovel.Instance.CancelShovel();
        if (SkyManager.Instance != null) SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null) MapManager.Instance.GameOverPause();
        if (PlantManager.Instance != null) PlantManager.Instance.GameOverPause();
        if (ZombieManager.Instance != null) ZombieManager.Instance.GameOverPause();
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgAudio();
        if (seedBankContext != null) seedBankContext.CancelAllCardPlacement(true);

        if (GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
            PlayEffect(GameManager.Instance.AudioConf.GameOver);

        OverPanelEvent();
    }

    public void PvPGameOver(
        Vector2 overPos,
        bool isRedFail)
    {
        if (LvDontFail ||
            GameManager.Instance == null ||
            PvPSelector.Instance == null)
            return;

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.GameOver(
                new GameOver
                {
                    pos = overPos,
                    isRedFail = isRedFail
                }
            );
        }

        StopAllCoroutines();

        if (CameraControl.Instance != null &&
            MapManager.Instance != null &&
            MapManager.Instance.mapList != null)
        {
            CameraControl.Instance.GoOtherYard(
                MapManager.Instance.mapList.IndexOf(
                    MapManager.Instance.GetCurrMap(overPos)
                )
            );
        }

        if (Shovel.Instance != null) Shovel.Instance.CancelShovel();
        if (SkyManager.Instance != null) SkyManager.Instance.ResetAll();
        if (MapManager.Instance != null) MapManager.Instance.GameOverPause();
        if (PlantManager.Instance != null) PlantManager.Instance.GameOverPause();
        if (ZombieManager.Instance != null) ZombieManager.Instance.GameOverPause();
        if (AudioManager.Instance != null) AudioManager.Instance.StopBgAudio();
        if (seedBankContext != null) seedBankContext.CancelAllCardPlacement(true);

        if (GameManager.Instance.AudioConf != null)
        {
            bool localTeamLost =
                PvPSelector.Instance.LocalIsRedTeam == isRedFail;

            PlayEffect(
                localTeamLost
                    ? GameManager.Instance.AudioConf.GameOver
                    : GameManager.Instance.AudioConf.GameWin
            );
        }

        ILogPanelPresentation logPanel = UIManager.Instance != null ? UIManager.Instance.LogPanel : null;
        if (logPanel == null)
            return;

        logPanel.DisplayLog(
            isRedFail
                ? "蓝方获得胜利！"
                : "红方获得胜利！",
            () =>
            {
                if (GameManager.Instance != null &&
                    !GameManager.Instance.isClient)
                    QuitBattleGame();
            }
        );

        logPanel.SetButtonText("返回主界面");

        if (GameManager.Instance.isClient)
            logPanel.SetButtonVisible(false);
    }

    public void OverPanelEvent()
    {
        ILogPanelPresentation logPanel = UIManager.Instance != null ? UIManager.Instance.LogPanel : null;
        if (GameManager.Instance == null || GameManager.Instance.isClient || logPanel == null)
            return;

        logPanel.DisplayLog(
            "游戏结束。",
            () =>
            {
                if (GameManager.Instance != null &&
                    !GameManager.Instance.isClient)
                {
                    ReStartGame();
                }
            }
        );

        logPanel.SetButtonText("重新开始");
    }

    public void GameWin(Booty booty)
    {
        CurrLVState = LVState.End;

        if (LV.Instance == null)
        {
            QuitBattleGame();
            return;
        }

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            QuitBattleGame();
            return;
        }

        OnlyBooty = null;

        if (AwardScence.Instance == null)
        {
            Debug.LogWarning(
                "LVManager: AwardScence is unavailable; returning to the start menu."
            );
            QuitBattleGame();
            return;
        }

        // ResetScence clears RuntimeObjectsRoot. Preserve the collected reward
        // in the award scene before that cleanup destroys gameplay objects.
        if (booty != null && AwardScence.Instance != null)
        {
            Transform awardRoot = AwardScence.Instance.transform;
            booty.transform.SetParent(null, true);
            if (booty.gameObject.scene != awardRoot.gameObject.scene)
            {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
                    booty.gameObject,
                    awardRoot.gameObject.scene
                );
            }
            booty.transform.SetParent(awardRoot, true);
        }
        ResetScence();

        AwardScence.Instance.JumpTo(
            booty,
            () =>
            {
                if (GameManager.Instance == null ||
                    GameManager.Instance.isClient)
                {
                    return;
                }

                if (LV.Instance == null)
                {
                    QuitBattleGame();
                    return;
                }

                if (GameManager.Instance.TryGetSelectedSeriesCounts(
                        out int adventureCount,
                        out _,
                        out _) &&
                    LevelSelector.Instance != null &&
                    LV.Instance.CurrLvId % 10000 <
                    adventureCount)
                {
                    LevelSelector.Instance.LoadLastLv();

                    StartGame(
                        null,
                        LV.Instance.CurrLvId
                    );
                }
                else
                {
                    QuitBattleGame();
                }
            }
        );
    }

    public void StartRunLv()
    {
        if (runStartRequested || GameIsStart || levelStarting)
            return;

        if (seedBankContext == null || LV.Instance == null)
        {
            Debug.LogError("LVManager: no se puede iniciar la animación de comienzo; falta SeedBank o LV.");
            return;
        }

        if (LV.Instance.CurrLVType != LVType.PvP &&
            CameraControl.Instance == null)
        {
            Debug.LogError("LVManager: CameraControl.Instance es null; se cancela el movimiento de cámara inicial.");
            return;
        }

        // The host and clients can receive repeated start clicks/messages.
        // Only one delayed camera/start transition may be scheduled per level.
        runStartRequested = true;
        seedBankContext.IsCardClickEnabled = false;

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            StartCoroutine(
                WaitTimeDo(
                    LVStartCameraBackAction,
                    1f
                )
            );
        }
        else
        {
            CameraControl.Instance.MoveBackForLVStart(
                LVStartCameraBackAction
            );
        }
    }

    public void LVStartCameraAction()
    {
        if (seedBankContext == null || LV.Instance == null)
        {
            Debug.LogError("LVManager: no se puede mostrar el banco inicial; falta SeedBank o LV.");
            return;
        }

        seedBankContext.StartMove(
            LV.Instance.CurrSeedBankType
        );

        SeedBankType type =
            LV.Instance.CurrSeedBankType;

        bool useSeedChooser =
            type == SeedBankType.SunBank ||
            type == SeedBankType.SunAndMoonBank;

        bool useZombieChooser =
            type == SeedBankType.MoonBank ||
            type == SeedBankType.SunAndMoonBank;

        SetChoosers(
            useSeedChooser,
            useZombieChooser,
            true
        );

        LoadFixedCard(
            LV.Instance.FixedCard
        );
    }



    public void LVStartCameraBackAction()
    {
        if (LV.Instance == null)
            return;

        if (LV.Instance.CurrLVType == LVType.Normal &&
            ZombieManager.Instance != null)
            ZombieManager.Instance.ClearAllZombie();

        if (
            LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(
                LVSpState.LastStand
            )
        )
        {
            LVStartEFOver();
        }
        else if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowLVStartEF();
        }
    }

    public void LVStartEFOver()
    {
        if (LV.Instance == null ||
            seedBankContext == null)
            return;

        startRunLV();

        seedBankContext.IsCardClickEnabled = true;
        CurrLVState = LVState.Fighting;

        if (AudioManager.Instance != null)
        {
            if (
                LV.Instance.CurrLVType == LVType.IZombie ||
                LV.Instance.CurrLVType == LVType.VaseBreaker
            )
            {
                AudioManager.Instance.PlayBgAudio(BgmType.Cerebrawl);
            }
            else if (SkyManager.Instance != null && SkyManager.Instance.GetIsDay())
            {
                AudioManager.Instance.PlayBgAudio(LV.Instance.DayBgm);
            }
            else
            {
                AudioManager.Instance.PlayBgAudio(LV.Instance.NightBgm);
            }
        }

        LV.Instance.StartAction?.Invoke();
        LvStartAction?.Invoke();
    }

    public void AddLVStartActionListenr(
        UnityAction action)
    {
        LvStartAction =
            (UnityAction)Delegate.Combine(
                LvStartAction,
                action
            );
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
