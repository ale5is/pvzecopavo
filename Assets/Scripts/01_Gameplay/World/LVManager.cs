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

    public void StartGame(
        LoadLVBag loadBag,
        int LVId)
    {
        if (levelStarting)
            return;

        if (InGame)
            return;

        if (GameManager.Instance == null)
        {
            Debug.LogError(
                "LVManager: GameManager.Instance es null."
            );
            return;
        }

        if (GameManager.Instance.isClient &&
            !LoadLVBagValidator.TryValidate(loadBag, out string validationError))
        {
            Debug.LogError(
                "LVManager: LoadLVBag rechazado antes de modificar la interfaz o el estado: " +
                validationError
            );
            return;
        }

        levelStarting = true;
        levelReady = false;
        startLvSucceeded = false;

        StopLevelCoroutines();

        if (AudioManager.Instance != null)
            AudioManager.Instance.StopBgAudio();

        if (CameraControl.Instance != null)
            CameraControl.Instance.InAcvment = false;

        if (PvPSelector.Instance != null)
            PvPSelector.Instance.CloseSelector();

        if (LevelSelector.Instance != null)
            LevelSelector.Instance.CloseSelector();

        if (UIManager.Instance != null)
        {
            if (UIManager.Instance.LogPanel != null)
                UIManager.Instance.LogPanel.Close();

            if (UIManager.Instance.SetPanel != null)
                UIManager.Instance.SetPanel.CloseSetPanel();

            UIManager.Instance.SetBattleRootActive(true);

            UIManager.Instance.OpenBattleUI();
        }

        if (AlmanacScence.Instance != null)
            AlmanacScence.Instance.BackMenu();

        GlobalLightContextRegistry.Current?.InitIntensity();

        StartGameCoroutine = StartCoroutine(
            StartGameRoutine(
                loadBag,
                LVId
            )
        );
    }

    private IEnumerator StartGameRoutine(
        LoadLVBag loadBag,
        int LVId)
    {
        yield return null;

        if (!GameManager.Instance)
        {
            FailLevelStart(
                "GameManager.Instance desapareció durante el arranque."
            );
            yield break;
        }

        if (!startLvSucceeded)
        {
            yield return StartCoroutine(
                StartLv(
                    loadBag,
                    LVId,
                    true
                )
            );
        }

        if (!startLvSucceeded)
        {
            FailLevelStart(
                "StartLv no pudo completar la inicialización del nivel."
            );
            yield break;
        }

        if (!TryFinalizeLevelStart())
        {
            FailLevelStart(
                "La finalización del nivel falló después de crear el mundo."
            );
            yield break;
        }

        levelReady = true;
        levelStarting = false;
        StartGameCoroutine = null;

        if (currLVState == LVState.Fighting)
            StartPendingLevelActions();
    }

    private bool TryFinalizeLevelStart()
    {
        try
        {
            if (PlayerManager.Instance != null)
                PlayerManager.Instance.ResetSunNum();

            if (GoOtherMap.Instance != null)
                GoOtherMap.Instance.LoadInit();

            if (PlantManager.Instance != null)
                PlantManager.Instance.LoadLvStartPlant();

            if (Timetable.Instance != null &&
                CameraControl.Instance != null &&
                LV.Instance != null)
            {
                Timetable.Instance.gameObject.SetActive(
                    LV.Instance.CurrLVType != LVType.IZombie &&
                    LV.Instance.CurrLVType != LVType.VaseBreaker
                );

                if (Timetable.Instance.gameObject.activeInHierarchy)
                    MapFocusRegistry.RefreshFocusedMapPresentation();
            }

            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "LVManager: error al finalizar el nivel: " +
                exception.Message
            );
            return false;
        }
    }

    private IEnumerator WaitForBattleUI()
    {
        float timeout = 10f;
        float timer = 0f;

        while (timer < timeout)
        {
            bool uiReady =
                UIManager.Instance != null;

            bool seedBankReady =
                seedBankContext != null;

            bool flagReady =
                FlagMeter.Instance != null;

            if (uiReady &&
                seedBankReady &&
                flagReady)
            {
                yield break;
            }

            timer += Time.unscaledDeltaTime;

            yield return null;
        }

        Debug.LogError(
            "LVManager: BattleUI no terminó de inicializarse. " +
            "UIManager=" +
            (UIManager.Instance != null) +
            ", SeedBank=" +
            (seedBankContext != null) +
            ", FlagMeter=" +
            (FlagMeter.Instance != null)
        );
    }

    private IEnumerator StartLv(
        LoadLVBag loadBag,
        int LVId,
        bool needloadLv)
    {
        startLvSucceeded = false;

        if (GameManager.Instance == null ||
            LV.Instance == null ||
            SpectatorList.Instance == null ||
            MapManager.Instance == null ||
            CameraControl.Instance == null)
        {
            Debug.LogError(
                "LVManager: faltan GameManager, LV, SpectatorList, MapManager o CameraControl."
            );
            yield break;
        }

        yield return WaitForBattleUI();

        // BattleUI can time out or scene services can be destroyed while the
        // coroutine is waiting. Revalidate the complete startup dependency set
        // before reading player data or mutating the level state.
        if (UIManager.Instance == null ||
            FlagMeter.Instance == null ||
            seedBankContext == null ||
            GameManager.Instance == null ||
            LV.Instance == null ||
            SpectatorList.Instance == null ||
            MapManager.Instance == null ||
            CameraControl.Instance == null)
        {
            FailLevelStart(
                "El arranque del nivel se canceló porque BattleUI o un servicio de escena desapareció durante la inicialización."
            );
            yield break;
        }

        if (FlagMeter.Instance == null)
        {
            Debug.LogError(
                "LVManager: FlagMeter.Instance sigue siendo null después de esperar BattleUI."
            );
            yield break;
        }

        if (seedBankContext == null)
        {
            Debug.LogError(
                "LVManager: seedBankContext sigue siendo null después de esperar BattleUI."
            );
            yield break;
        }

        int lvSeed =
            UnityEngine.Random.Range(
                1000000,
                9999999
            );

        CurrLVState = LVState.Start;

        bool isClient =
            GameManager.Instance.isClient;

        bool isServer =
            GameManager.Instance.isServer;

        if (isClient)
        {
            if (!LoadLVBagValidator.TryValidate(loadBag, out string validationError))
            {
                Debug.LogError(
                    "LVManager: LoadLVBag dejó de ser válido antes de aplicarse: " +
                    validationError
                );
                yield break;
            }

            lvSeed = loadBag.LvSeed;

            if (needloadLv)
            {
                LV.Instance.ClientLoadLv(
                    loadBag
                );
            }

            if (SpectatorList.Instance.LocalIsSpectator)
            {
                seedBankContext.CardNum = 0;
            }
            else
            {
                if (GameManager.Instance.LocalPlayerSave == null)
                {
                    Debug.LogError(
                        "LVManager: LocalPlayerSave es null en cliente."
                    );
                    yield break;
                }

                for (
                    int i = 0;
                    i < loadBag.NameList.Count;
                    i++
                )
                {
                    if (
                        loadBag.NameList[i] !=
                        GameManager.Instance.LocalPlayerSave.playerName
                    )
                    {
                        continue;
                    }

                    seedBankContext.CardNum =
                        loadBag.CardNumList[i];

                    break;
                }
            }

            LoadBattlePlayerList(
                loadBag.NameList,
                loadBag.CardNumList
            );

            if (FlagMeter.Instance == null)
            {
                Debug.LogError(
                    "LVManager: FlagMeter.Instance desapareció durante el arranque del cliente."
                );
                yield break;
            }

            FlagMeter.Instance.SetLvlName(
                LV.Instance.LvName,
                loadBag.BoolTypes[0]
            );
        }

        List<string> players =
            SpectatorList.Instance.GetNoSpectatorPlayerList();

        if (players == null)
            players = new List<string>();

        List<int> cardNums =
            new List<int>();

        if (isServer)
        {
            if (needloadLv)
            {
                if (LevelSelector.Instance == null)
                {
                    Debug.LogError(
                        "LVManager: LevelSelector.Instance es null en servidor."
                    );
                    yield break;
                }

                LV.Instance.LoadLV(
                    LVId,
                    LevelSelector.Instance.IsEasy,
                    onlyInfo: false,
                    isRun: false
                );
            }

            if (LV.Instance.CurrLVType == LVType.PvP)
            {
                if (PvPSelector.Instance == null)
                {
                    Debug.LogError(
                        "LVManager: PvPSelector.Instance es null."
                    );
                    yield break;
                }

                CalculatePvPCardNumbers(
                    players,
                    cardNums
                );
            }
            else
            {
                CalculateNormalCardNumbers(
                    players,
                    cardNums
                );
            }

            if (SpectatorList.Instance.LocalIsSpectator)
                seedBankContext.CardNum = 0;

            LoadLVBag bag =
                CreateLoadLVBag(
                    LVId,
                    lvSeed,
                    players,
                    cardNums
                );

            if (OnlineNetworkServer.Instance != null)
            {
                OnlineNetworkServer.Instance.LoadLv(bag);
            }
        }

        if (!isClient)
        {
            if (needloadLv)
            {
                if (LevelSelector.Instance == null)
                {
                    Debug.LogError(
                        "LVManager: LevelSelector.Instance es null."
                    );
                    yield break;
                }

                LV.Instance.LoadLV(
                    LVId,
                    LevelSelector.Instance.IsEasy,
                    onlyInfo: false,
                    isRun: true
                );
            }

            if (!isServer)
            {
                if (LV.Instance.CardNum >= 0)
                {
                    seedBankContext.CardNum =
                        LV.Instance.CardNum;
                }
                else
                {
                    if (GameManager.Instance.LocalPlayerSave == null)
                    {
                        Debug.LogError(
                            "LVManager: LocalPlayerSave es null."
                        );
                        yield break;
                    }

                    int extraCards =
                        GameManager.Instance.LocalPlayerSave
                            .SpItems
                            .FindAll(
                                x => x == SpItem.StoreCardSlot
                            )
                            .Count;

                    seedBankContext.CardNum =
                        GameManager.Instance.LocalPlayerSave
                            .CardSlotNum +
                        extraCards;
                }
            }

            if (needloadLv &&
                LV.Instance.CurrLVType == LVType.Normal)
            {
                if (MapManager.Instance != null)
                    MapManager.Instance.CreateAllMower();
            }
        }

        // A non-empty level definition is not enough: MapManager may have
        // skipped a missing prefab or a prefab without MapBase. Do not mark
        // startup successful with only part of the configured world.
        if (MapManager.Instance.mapList == null ||
            LV.Instance.LoadMapTypes == null ||
            MapManager.Instance.mapList.Count != LV.Instance.LoadMapTypes.Count)
        {
            Debug.LogError(
                "LVManager: el número de mapas creados no coincide con los mapas configurados para el nivel."
            );
            yield break;
        }

        for (int mapIndex = 0;
            mapIndex < MapManager.Instance.mapList.Count;
            mapIndex++)
        {
            MapBase createdMap = MapManager.Instance.mapList[mapIndex];
            if (createdMap == null ||
                createdMap.GridList == null ||
                createdMap.GridList.Count == 0)
            {
                Debug.LogError(
                    "LVManager: se creó un mapa sin una lista de grids válida."
                );
                yield break;
            }

            for (int gridIndex = 0;
                gridIndex < createdMap.GridList.Count;
                gridIndex++)
            {
                if (createdMap.GridList[gridIndex] == null)
                {
                    Debug.LogError(
                        "LVManager: se encontró un grid nulo en un mapa recién creado."
                    );
                    yield break;
                }
            }
        }

        if (isServer)
        {
            LoadBattlePlayerList(
                players,
                cardNums
            );
        }

        yield return null;

        if (UIManager.Instance == null)
        {
            Debug.LogError(
                "LVManager: UIManager.Instance es null después de cargar el nivel."
            );
            yield break;
        }

        UIManager.Instance.SetBattleRootActive(true);

        UIManager.Instance.OpenBattleUI();

        yield return WaitForBattleUI();

        if (FlagMeter.Instance == null)
        {
            Debug.LogError(
                "LVManager: FlagMeter.Instance no existe después de OpenBattleUI()."
            );
            yield break;
        }

        if (!isClient)
        {
            SumWeight();

            FlagMeter.Instance.CreateFlag(
                AllWeight
            );

            if (LevelSelector.Instance == null)
            {
                Debug.LogError(
                    "LVManager: LevelSelector.Instance es null al configurar FlagMeter."
                );
                yield break;
            }

            FlagMeter.Instance.SetLvlName(
                LV.Instance.LvName,
                LevelSelector.Instance.IsEasy
            );
        }

        if (seedBankContext == null)
        {
            Debug.LogError("LVManager: SeedBank desapareció antes de crear los espacios de cartas.");
            yield break;
        }

        seedBankContext.SpawnCardSlot();

        if (CurrSubLv == 0 ||
            CurrSubLv > 0 &&
            LvTotalTime > 0)
        {
            Vector2 position =
                new Vector2(
                    -3.5f,
                    0f
                );

            if (LV.Instance.CurrLVType == LVType.PvP)
            {
                CameraControl.Instance.SetPosition(
                    Vector2.zero
                );

                StartCoroutine(
                    WaitTimeDo(
                        LVStartCameraAction,
                        1f
                    )
                );

                PlayChooseCardBgAudio();
            }
            else if (
                LV.Instance.CurrLVType ==
                LVType.IZombie)
            {
                LoadFixedCard(
                    LV.Instance.FixedCard
                );

                LVStartEFOver();
                LV.Instance.SpSeedBankMove();

                MapManager.Instance.CreateAllBrain();
                MapManager.Instance.LoadIZombieMap();

                CameraControl.Instance.SetPosition(
                    position
                );
            }
            else if (
                LV.Instance.CurrLVType ==
                LVType.VaseBreaker)
            {
                LoadFixedCard(
                    LV.Instance.FixedCard
                );

                LVStartEFOver();

                if (LV.Instance.FixedCard.Count > 0)
                    LV.Instance.SpSeedBankMove();

                MapManager.Instance.LoadVaseBreaker();

                CameraControl.Instance.SetPosition(
                    position
                );
            }
            else if (
                LV.Instance.CurrBankType ==
                    BankType.ConveryorBelt ||
                LV.Instance.CurrBankType ==
                    BankType.SlotMachine ||
                LV.Instance.LvSpStates != null &&
                LV.Instance.LvSpStates.Contains(
                    LVSpState.RainPlant
                )
            )
            {
                LoadFixedCard(
                    LV.Instance.FixedCard
                );

                CameraControl.Instance.SetPosition(
                    position
                );

                LV.Instance.SpSeedBankMove();

                LVStartCameraBackAction();
                PlayChooseCardBgAudio();
            }
            else
            {
                UnityEngine.Random.InitState(lvSeed);

                PlayChooseCardBgAudio();

                if (ZombieManager.Instance != null)
                    ZombieManager.Instance.ShowZombie();

                CameraControl.Instance.MoveForLVStart(
                    LVStartCameraAction
                );
            }
        }

        if (CurrSubLv > 0 &&
            LvTotalTime == 0)
        {
            LoadFixedCard(
                LV.Instance.FixedCard
            );

            LoadFixedCard(
                seedBankContext.LastSelectCard,
                false
            );

            LVStartEFOver();
            LV.Instance.SpSeedBankMove();
        }

        startLvSucceeded = true;
    }

    private void StartPendingLevelActions()
    {
        if (!levelReady)
            return;

        if (currLVState != LVState.Fighting)
            return;
    }

    private void FailLevelStart(string reason)
    {
        // Capture whether startup had entered a state that can leave a partial
        // world behind. The outer startup coroutine may report the same failure
        // after StartLv already called this method, so cleanup is idempotent.
        bool needsCleanup = levelStarting || levelReady || InGame;

        startLvSucceeded = false;
        levelReady = false;
        levelStarting = false;

        if (!string.IsNullOrEmpty(reason))
            Debug.LogError(
                "LVManager: " + reason
            );

        StartGameCoroutine = null;
        StartSubLevelCoroutine = null;

        if (needsCleanup)
            QuitBattleGame(StartScenceAnim: false);
    }

    private void LoadBattlePlayerList(
        List<string> players,
        List<int> cardNums)
    {
        IBattlePlayerRosterPresentation presentation = UIManager.Instance != null
            ? UIManager.Instance.BattlePlayerRosterPresentation
            : null;

        if (presentation == null)
        {
            Debug.LogError(
                "LVManager: no hay una presentación de roster de batalla registrada."
            );
            return;
        }

        presentation.LoadAllSeedBank(
            players,
            cardNums
        );
    }

    private void CalculatePvPCardNumbers(
        List<string> players,
        List<int> cardNums)
    {
        int cardNum = PvPSelector.Instance.CardNum;
        cardNums.AddRange(CardDistributionService.CalculatePvpCardCounts(
            players,
            PvPSelector.Instance.RedTeamNames,
            PvPSelector.Instance.BlueTeamNames,
            cardNum));

        seedBankContext.CardNum = 0;

        if (GameManager.Instance.LocalPlayerSave == null)
            return;

        for (int i = 0; i < players.Count; i++)
        {
            if (
                players[i] ==
                GameManager.Instance.LocalPlayerSave.playerName
            )
            {
                seedBankContext.CardNum =
                    cardNums[i];

                break;
            }
        }
    }

    private void CalculateNormalCardNumbers(
        List<string> players,
        List<int> cardNums)
    {
        if (GameManager.Instance.LocalPlayerSave == null)
        {
            seedBankContext.CardNum = 0;
            return;
        }

        int cardNum =
            LV.Instance.CardNum >= 0
                ? LV.Instance.CardNum
                : GameManager.Instance.LocalPlayerSave.CardSlotNum +
                  GameManager.Instance.LocalPlayerSave.SpItems
                      .FindAll(
                          x => x == SpItem.StoreCardSlot
                      )
                      .Count;

        if (!LV.Instance.BanMultyCardAdd)
            cardNum += players.Count - 1;

        if (players.Count == 0)
        {
            seedBankContext.CardNum = 0;
            return;
        }

        List<int> distributedCounts = CardDistributionService.CalculateNormalCardCounts(cardNum, players.Count);
        cardNums.AddRange(distributedCounts);

        seedBankContext.CardNum =
            distributedCounts.Count > 0
                ? distributedCounts[0]
                : 0;
    }

    private LoadLVBag CreateLoadLVBag(
        int LVId,
        int lvSeed,
        List<string> players,
        List<int> cardNums)
    {
        LoadLVBag bag = new LoadLVBag
        {
            LvId = LVId,
            LvSeed = lvSeed,
            LvName = LV.Instance.LvName,
            dayBgm = LV.Instance.DayBgm,
            nightBgm = LV.Instance.NightBgm,
            BankType = LV.Instance.CurrBankType,
            SeedBankType = LV.Instance.CurrSeedBankType,
            LoadMapTypes = LV.Instance.LoadMapTypes,
            LvSpStates = LV.Instance.LvSpStates,
            CardNumList = cardNums,
            NameList = players,
            BoolTypes = new List<bool>
            {
                LevelSelector.Instance.IsEasy,
                LV.Instance.EnableShovel,
                LV.Instance.EnablePlantGlove,
                LV.Instance.EnableZombieGlove
            }
        };

        List<ZombieType> zombieTypes =
            new List<ZombieType>();

        List<int> zombieSplits =
            new List<int>();

        for (
            int i = 0;
            i < LV.Instance.ZombieTypes.Count;
            i++
        )
        {
            List<ZombieType> types =
                LV.Instance.ZombieTypes[i];

            zombieSplits.Add(
                types.Count
            );

            zombieTypes.AddRange(
                types
            );
        }

        bag.ZTypesSplit = zombieSplits;
        bag.ZombieTypes = zombieTypes;

        return bag;
    }

    private void PlayChooseCardBgAudio()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("LVManager: no se puede reproducir el audio de selección sin GameManager.");
            return;
        }

        if (GameManager.Instance.isClient)
        {
            StartCoroutine(
                WaitTimeDo(
                    PLayChooseCard,
                    0.1f
                )
            );
        }
        else
        {
            PLayChooseCard();
        }
    }

    private void PLayChooseCard()
    {
        if (AudioManager.Instance == null ||
            SkyManager.Instance == null)
        {
            return;
        }

        AudioManager.Instance.PlayBgAudio(
            SkyManager.Instance.GetIsDay()
                ? BgmType.ChooseYourSeeds
                : BgmType.NightChooseSeeds
        );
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

    private void LoadFixedCard(
        List<CardType> cards,
        bool canAddSlot = true)
    {
        if (GameManager.Instance == null || seedBankContext == null)
        {
            Debug.LogWarning("LVManager: se omite la carga de cartas porque GameManager o SeedBank no está disponible.");
            return;
        }

        if (cards == null)
            cards = new List<CardType>();

        if (!GameManager.Instance.isOnline)
        {
            seedBankContext.AddCards(
                cards,
                true
            );

            return;
        }

        if (!GameManager.Instance.isServer)
            return;

        if (OnlineNetworkServer.Instance == null || SpectatorList.Instance == null)
        {
            Debug.LogError("LVManager: no se pueden distribuir las cartas; falta el servidor o la lista de espectadores.");
            return;
        }

        List<string> players =
            SpectatorList.Instance.GetNoSpectatorPlayerList();

        if (players == null || players.Count == 0)
            return;

        List<List<CardType>> splitCards =
            MyTool.SplitByNumberOfLists(
                cards,
                players.Count
            );

        for (
            int i = 1;
            i < splitCards.Count;
            i++
        )
        {
            OnlineNetworkServer.Instance.SendAddCard(
                new AddCardBag
                {
                    CardTypes = splitCards[i]
                },
                players[i]
            );
        }

        seedBankContext.AddCards(
            splitCards[0],
            canAddSlot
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
