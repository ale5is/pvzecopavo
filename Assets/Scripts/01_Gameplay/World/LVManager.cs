using System;
using System.Collections;
using System.Collections.Generic;
using SocketSave;
using StartScene;
using UnityEngine;
using UnityEngine.Events;

public class LVManager : MonoBehaviour
{
    public static LVManager Instance;

    [Header("Battle UI")]
    [SerializeField] private BattlePlayerList battlePlayerList;
    [SerializeField] private FlagMeter FlagMeterui;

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

        if (battlePlayerList == null)
        {
            Debug.LogWarning(
                "LVManager: BattlePlayerList no está asignado en el Inspector."
            );
        }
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
    public static bool TryValidateLoadLVBag(
        LoadLVBag loadBag,
        out string error)
    {
        error = null;

        if (loadBag == null)
            return FailLoadLVBagValidation("LoadLVBag es null.", out error);

        if (loadBag.LoadType != 0)
            return FailLoadLVBagValidation("LoadLVBag.LoadType no corresponde a un inicio de nivel.", out error);

        // LvId is content-defined and custom levels may use sentinel IDs;
        // do not impose a numeric range that the level catalog does not own.
        if (loadBag.LvName == null || loadBag.LvName.Length > 128)
            return FailLoadLVBagValidation("LoadLVBag.LvName es null o excede 128 caracteres.", out error);

        if (loadBag.ReconnectToken != null)
        {
            if (loadBag.ReconnectToken.Length > 64)
                return FailLoadLVBagValidation("ReconnectToken excede el tamaño permitido.", out error);

            for (int i = 0; i < loadBag.ReconnectToken.Length; i++)
            {
                char tokenChar = loadBag.ReconnectToken[i];
                if (!((tokenChar >= 'A' && tokenChar <= 'Z') ||
                      (tokenChar >= 'a' && tokenChar <= 'z') ||
                      (tokenChar >= '0' && tokenChar <= '9') ||
                      tokenChar == '-' || tokenChar == '_'))
                    return FailLoadLVBagValidation("ReconnectToken contiene caracteres no válidos.", out error);
            }
        }

        if (loadBag.NameList == null || loadBag.CardNumList == null)
            return FailLoadLVBagValidation("LoadLVBag no contiene las listas de jugadores y cartas.", out error);

        if (loadBag.NameList.Count == 0 || loadBag.NameList.Count > 3)
            return FailLoadLVBagValidation("NameList debe contener entre uno y tres jugadores.", out error);

        if (loadBag.NameList.Count != loadBag.CardNumList.Count)
            return FailLoadLVBagValidation("NameList y CardNumList tienen cantidades diferentes.", out error);

        for (int i = 0; i < loadBag.NameList.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(loadBag.NameList[i]) ||
                loadBag.NameList[i].Length > 64)
                return FailLoadLVBagValidation("NameList contiene un nombre vacío o demasiado largo.", out error);

            for (int previous = 0; previous < i; previous++)
            {
                if (string.Equals(loadBag.NameList[i], loadBag.NameList[previous], StringComparison.OrdinalIgnoreCase))
                    return FailLoadLVBagValidation("NameList contiene identidades duplicadas.", out error);
            }

            for (int character = 0; character < loadBag.NameList[i].Length; character++)
            {
                if (char.IsControl(loadBag.NameList[i][character]))
                    return FailLoadLVBagValidation("NameList contiene caracteres de control.", out error);
            }

            if (loadBag.CardNumList[i] < 0)
                return FailLoadLVBagValidation("CardNumList contiene una cantidad negativa.", out error);
        }

        if (loadBag.BoolTypes == null || loadBag.BoolTypes.Count < 4)
            return FailLoadLVBagValidation("BoolTypes debe contener las cuatro opciones de nivel.", out error);

        if (!Enum.IsDefined(typeof(BgmType), loadBag.dayBgm) ||
            !Enum.IsDefined(typeof(BgmType), loadBag.nightBgm))
            return FailLoadLVBagValidation("LoadLVBag contiene un tipo de música desconocido.", out error);

        if (!Enum.IsDefined(typeof(BankType), loadBag.BankType) ||
            !Enum.IsDefined(typeof(SeedBankType), loadBag.SeedBankType))
            return FailLoadLVBagValidation("LoadLVBag contiene un tipo de banco desconocido.", out error);

        if (loadBag.LoadMapTypes == null || loadBag.LoadMapTypes.Count == 0)
            return FailLoadLVBagValidation("LoadMapTypes debe contener al menos un mapa.", out error);

        for (int i = 0; i < loadBag.LoadMapTypes.Count; i++)
        {
            MapType mapType = loadBag.LoadMapTypes[i];
            if (!Enum.IsDefined(typeof(MapType), mapType) || mapType == MapType.Nope)
                return FailLoadLVBagValidation("LoadMapTypes contiene un mapa desconocido o vacío.", out error);
        }

        if (loadBag.LvSpStates != null)
        {
            for (int i = 0; i < loadBag.LvSpStates.Count; i++)
            {
                if (!Enum.IsDefined(typeof(LVSpState), loadBag.LvSpStates[i]))
                    return FailLoadLVBagValidation("LvSpStates contiene un estado desconocido.", out error);
            }
        }

        if (loadBag.ZTypesSplit == null || loadBag.ZombieTypes == null)
            return FailLoadLVBagValidation("LoadLVBag no contiene la distribución de zombis.", out error);

        // Empty splits are valid for PvP, IZombie and VaseBreaker payloads.
        if (loadBag.ZTypesSplit.Count != 0 &&
            loadBag.ZTypesSplit.Count != loadBag.LoadMapTypes.Count)
            return FailLoadLVBagValidation("La cantidad de grupos de zombis no coincide con la cantidad de mapas.", out error);

        int totalZombieEntries = 0;
        for (int i = 0; i < loadBag.ZTypesSplit.Count; i++)
        {
            int splitLength = loadBag.ZTypesSplit[i];
            if (splitLength < 0 || splitLength > loadBag.ZombieTypes.Count - totalZombieEntries)
                return FailLoadLVBagValidation("ZTypesSplit contiene una longitud inválida.", out error);

            totalZombieEntries += splitLength;
        }

        if (totalZombieEntries != loadBag.ZombieTypes.Count)
            return FailLoadLVBagValidation("ZTypesSplit no coincide con la cantidad de ZombieTypes.", out error);

        for (int i = 0; i < loadBag.ZombieTypes.Count; i++)
        {
            if (!Enum.IsDefined(typeof(ZombieType), loadBag.ZombieTypes[i]))
                return FailLoadLVBagValidation("ZombieTypes contiene un tipo de zombi desconocido.", out error);
        }

        return true;
    }

    private static bool FailLoadLVBagValidation(string message, out string error)
    {
        error = message;
        return false;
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
            !TryValidateLoadLVBag(loadBag, out string validationError))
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

            if (UIManager.Instance.BattleUI != null)
                UIManager.Instance.BattleUI.SetActive(true);

            UIManager.Instance.OpenBattleUI();
        }

        if (AlmanacScence.Instance != null)
            AlmanacScence.Instance.BackMenu();

        if (GobalLight.Instance != null)
            GobalLight.Instance.InitIntensity();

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
                Timetable.Instance.UpdateTempt(
                    CameraControl.Instance.CurrMap
                );

                Timetable.Instance.gameObject.SetActive(
                    LV.Instance.CurrLVType != LVType.IZombie &&
                    LV.Instance.CurrLVType != LVType.VaseBreaker
                );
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
                SeedBank.Instance != null;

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
            (SeedBank.Instance != null) +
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
            SeedBank.Instance == null ||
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

        if (SeedBank.Instance == null)
        {
            Debug.LogError(
                "LVManager: SeedBank.Instance sigue siendo null después de esperar BattleUI."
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
            if (!TryValidateLoadLVBag(loadBag, out string validationError))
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
                SeedBank.Instance.CardNum = 0;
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

                    SeedBank.Instance.CardNum =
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
                SeedBank.Instance.CardNum = 0;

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
                    SeedBank.Instance.CardNum =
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

                    SeedBank.Instance.CardNum =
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

        if (UIManager.Instance.BattleUI != null)
            UIManager.Instance.BattleUI.SetActive(true);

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

        if (SeedBank.Instance == null)
        {
            Debug.LogError("LVManager: SeedBank desapareció antes de crear los espacios de cartas.");
            yield break;
        }

        SeedBank.Instance.SpawnCardSlot();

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
                SeedBank.Instance.LastSelectCard,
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
        if (battlePlayerList == null)
        {
            Debug.LogError(
                "LVManager: BattlePlayerList no está asignado en el Inspector."
            );
            return;
        }

        GameObject battleObject =
            battlePlayerList.gameObject;

        if (!battleObject.activeSelf)
            battleObject.SetActive(true);

        battlePlayerList.LoadAllSeedBank(
            players,
            cardNums
        );
    }

    private void CalculatePvPCardNumbers(
        List<string> players,
        List<int> cardNums)
    {
        int cardNum =
            PvPSelector.Instance.CardNum;

        int redCount =
            PvPSelector.Instance.RedTeamNames.Count;

        int blueCount =
            PvPSelector.Instance.BlueTeamNames.Count;

        int redBase =
            redCount > 0
                ? cardNum / redCount
                : 0;

        int redExtra =
            redCount > 0
                ? cardNum % redCount
                : 0;

        int blueBase =
            blueCount > 0
                ? cardNum / blueCount
                : 0;

        int blueExtra =
            blueCount > 0
                ? cardNum % blueCount
                : 0;

        bool redAssigned = false;
        bool blueAssigned = false;

        foreach (string player in players)
        {
            if (
                PvPSelector.Instance.RedTeamNames
                    .Contains(player)
            )
            {
                cardNums.Add(
                    redAssigned
                        ? redBase
                        : redBase + redExtra
                );

                redAssigned = true;
            }
            else if (
                PvPSelector.Instance.BlueTeamNames
                    .Contains(player)
            )
            {
                cardNums.Add(
                    blueAssigned
                        ? blueBase
                        : blueBase + blueExtra
                );

                blueAssigned = true;
            }
            else
            {
                cardNums.Add(0);
            }
        }

        SeedBank.Instance.CardNum = 0;

        if (GameManager.Instance.LocalPlayerSave == null)
            return;

        for (int i = 0; i < players.Count; i++)
        {
            if (
                players[i] ==
                GameManager.Instance.LocalPlayerSave.playerName
            )
            {
                SeedBank.Instance.CardNum =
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
            SeedBank.Instance.CardNum = 0;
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
            SeedBank.Instance.CardNum = 0;
            return;
        }

        List<int> slots =
            new List<int>(cardNum);

        for (int i = 0; i < cardNum; i++)
            slots.Add(0);

        List<List<int>> split =
            MyTool.SplitByNumberOfLists(
                slots,
                players.Count
            );

        foreach (List<int> list in split)
            cardNums.Add(list.Count);

        SeedBank.Instance.CardNum =
            split.Count > 0
                ? split[0].Count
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
        if (StatsManager.Instance != null)
        {
            StatsManager.Instance.AddStatsNum(
                StatsEnum.ReStartNum
            );
        }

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

        if (GobalLight.Instance != null && GobalLight.Instance.gobalLight != null)
            GobalLight.Instance.gobalLight.intensity = 1f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.ChangeMapReset();
        if (SeedBank.Instance != null)
            SeedBank.Instance.isCanClick = true;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.StopLVStartEF();
            if (UIManager.Instance.OverPanel != null)
                UIManager.Instance.OverPanel.gameObject.SetActive(false);
            if (UIManager.Instance.LogPanel != null)
                UIManager.Instance.LogPanel.Close();
            if (UIManager.Instance.BattleUI != null)
                UIManager.Instance.BattleUI.SetActive(false);
            if (UIManager.Instance.LastStandBtn != null)
                UIManager.Instance.LastStandBtn.gameObject.SetActive(false);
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

        for (
            int i = transform.childCount - 1;
            i >= 0;
            i--
        )
        {
            Destroy(
                transform.GetChild(i).gameObject
            );
        }

        StopLevelCoroutines();

        if (GameManager.Instance != null)
            GameManager.Instance.SaveSAInfo();

        if (LvItemManager.Instance != null)
            LvItemManager.Instance.LvReset();
        if (BigTitle.Instance != null)
            BigTitle.Instance.LvReset();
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

        if (SeedBank.Instance != null)
        {
            SeedBank.Instance.ClearCardSlot();
            SeedBank.Instance.StartMoveBack(false);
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

        if (StatsManager.Instance != null)
        {
            StatsManager.Instance.AddStatsNum(
                StatsEnum.FailNum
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
        if (SeedBank.Instance != null) SeedBank.Instance.AllCancelPlace(true);

        if (GameManager.Instance != null &&
            GameManager.Instance.AudioConf != null)
        {
            PlayEffect(GameManager.Instance.AudioConf.GameOver);
            PlayEffect(GameManager.Instance.AudioConf.EatPlant1);
        }

        if (UIManager.Instance != null &&
            UIManager.Instance.OverPanel != null)
            UIManager.Instance.OverPanel.Over();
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
        if (SeedBank.Instance != null) SeedBank.Instance.AllCancelPlace(true);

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
        if (SeedBank.Instance != null) SeedBank.Instance.AllCancelPlace(true);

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

        if (UIManager.Instance == null ||
            UIManager.Instance.LogPanel == null)
            return;

        UIManager.Instance.LogPanel.DisplayLog(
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

        if (UIManager.Instance.LogPanel.ButtonText != null)
            UIManager.Instance.LogPanel.ButtonText.text = "返回主界面";

        if (GameManager.Instance.isClient &&
            UIManager.Instance.LogPanel.Button != null)
        {
            UIManager.Instance.LogPanel.Button.gameObject.SetActive(false);
        }
    }

    public void OverPanelEvent()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.isClient ||
            UIManager.Instance == null ||
            UIManager.Instance.LogPanel == null)
            return;

        UIManager.Instance.LogPanel.DisplayLog(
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

        if (UIManager.Instance.LogPanel.ButtonText != null)
            UIManager.Instance.LogPanel.ButtonText.text = "重新开始";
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

                StartScene.MapStoneBase selectedStone =
                    GameManager.Instance.SelectedStone;

                if (selectedStone != null &&
                    LevelSelector.Instance != null &&
                    LV.Instance.CurrLvId % 10000 <
                    selectedStone.AdventureLvNum)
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

        if (SeedBank.Instance == null || LV.Instance == null)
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
        SeedBank.Instance.isCanClick = false;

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
        if (SeedBank.Instance == null || LV.Instance == null)
        {
            Debug.LogError("LVManager: no se puede mostrar el banco inicial; falta SeedBank o LV.");
            return;
        }

        SeedBank.Instance.StartMove(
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
        if (GameManager.Instance == null || SeedBank.Instance == null)
        {
            Debug.LogWarning("LVManager: se omite la carga de cartas porque GameManager o SeedBank no está disponible.");
            return;
        }

        if (cards == null)
            cards = new List<CardType>();

        if (!GameManager.Instance.isOnline)
        {
            SeedBank.Instance.AddCards(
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

        SeedBank.Instance.AddCards(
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
            SeedBank.Instance == null)
            return;

        startRunLV();

        SeedBank.Instance.isCanClick = true;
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

    private void OnAllZombieDeadAction()
    {
        if (!levelReady)
            return;

        CurrLVWave++;

        if (ZombieManager.Instance != null)
        {
            ZombieManager.Instance.RemoveAllZombieDeadAction(
                OnAllZombieDeadAction
            );
        }

        if (AutoNextWaveCoroutine != null)
            StopCoroutine(
                AutoNextWaveCoroutine
            );

        AutoNextWaveCoroutine = null;
    }

    public void StartLastStand()
    {
        if (GameManager.Instance == null ||
            SeedBank.Instance == null ||
            UIManager.Instance == null ||
            UIManager.Instance.LastStandBtn == null)
            return;

        RunLv();

        LastStandNoCd = false;

        SeedBank.Instance.StartAllCD();

        UIManager.Instance.LastStandBtn.gameObject
            .SetActive(false);

        if (GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.BigWaveComing(
                new WaveComing
                {
                    WaveType = 6
                }
            );
        }
    }

    private void startRunLV()
    {
        if (LV.Instance == null ||
            GameManager.Instance == null ||
            SeedBank.Instance == null)
            return;

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            if (SkyManager.Instance != null)
                SkyManager.Instance.StartTime();
            return;
        }

        if (
            LV.Instance.CurrLVType == LVType.IZombie ||
            LV.Instance.CurrLVType == LVType.VaseBreaker
        )
        {
            return;
        }

        if (
            LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(
                LVSpState.LastStand
            )
        )
        {
            LastStandNoCd = true;

            SeedBank.Instance.ClearAllCD();

            if (ChatInput.Instance != null)
                ChatInput.Instance.AddMessage("开始建造你的阵型！！");

            if (!GameManager.Instance.isClient &&
                UIManager.Instance != null &&
                UIManager.Instance.LastStandBtn != null)
            {
                UIManager.Instance.LastStandBtn.gameObject.SetActive(true);
            }
        }
        else
        {
            RunLv();
        }
    }

    private void RunLv()
    {
        if (SkyManager.Instance == null ||
            GameManager.Instance == null ||
            LV.Instance == null)
        {
            Debug.LogError("LVManager: no se puede iniciar la oleada; faltan SkyManager, GameManager o LV.");
            return;
        }

        SkyManager.Instance.StartTime();

        if (GameManager.Instance.isClient)
            return;

        isWaitSpawn = true;
        waitingGoNextWave = false;

        if (CurrSubLv == 0)
        {
            float time =
                UnityEngine.Random.Range(
                    LV.Instance.SetupTime.x,
                    LV.Instance.SetupTime.y
                );

            StartCoroutine(
                WaitTimeDo(
                    () =>
                    {
                        if (!levelReady)
                            return;

                        AllTime();
                        isWaitSpawn = false;
                        AutoStartNextWave();

                        if (GameManager.Instance != null &&
                            GameManager.Instance.AudioConf != null)
                        {
                            PlayEffect(GameManager.Instance.AudioConf.Awooga);
                        }
                    },
                    time
                )
            );
        }
        else
        {
            IsRestTime = true;

            if (SkipRestBtn.Instance != null)
                SkipRestBtn.Instance.CanSkipWave();

            if (RestSpawnCoroutine != null)
                StopCoroutine(
                    RestSpawnCoroutine
                );

            RestSpawnCoroutine =
                StartCoroutine(
                    RestZombie()
                );
        }
    }

    private void AutoStartNextWave()
    {
        if (!levelReady)
            return;

        if (GameManager.Instance == null ||
            GameManager.Instance.isClient)
            return;

        StartCoroutine(
            NextWave()
        );
    }

    public void OnZombieDeadEvent()
    {
        if (!levelReady)
            return;

        CheckNextWaveBtn();
    }

    private void CheckNextWaveBtn()
    {
        if (!levelReady ||
            MapManager.Instance == null ||
            MapManager.Instance.mapList == null ||
            LV.Instance == null ||
            LV.Instance.Weights == null ||
            LV.Instance.Weights.Count == 0 ||
            LV.Instance.Weights[0] == null ||
            ZombieManager.Instance == null ||
            NextWaveBtn.Instance == null)
        {
            return;
        }

        int limit =
            MapManager.Instance.mapList.Count * 2;

        if (
            CanHandNextWave &&
            ZombieManager.Instance.GetZombieNum() <= limit &&
            CurrLVWave <
                LV.Instance.Weights[0].Count - 1 &&
            !LastStandNoCd
        )
        {
            NextWaveBtn.Instance.CanNextWave();
        }
    }

    public void NextWaveBtnEvent()
    {
        if (!levelReady)
            return;

        if (CanHandNextWave)
            OnAllZombieDeadAction();
    }

    private IEnumerator AutoNextWave(float time)
    {
        if (MapManager.Instance == null || MapManager.Instance.mapList == null)
        {
            Debug.LogError("LVManager: cannot schedule the next wave without an active map list.");
            yield break;
        }

        CanHandNextWave = false;
        int handTime = 15 + MapManager.Instance.mapList.Count * 5;
        time = Mathf.Max(0f, time);

        if (time > handTime)
        {
            yield return new WaitForSeconds(handTime);
            CanHandNextWave = true;
            CheckNextWaveBtn();
            yield return new WaitForSeconds(Mathf.Max(0f, time - handTime));
        }
        else
        {
            yield return new WaitForSeconds(time);
        }

        CanHandNextWave = false;
        if (NextWaveBtn.Instance != null)
            NextWaveBtn.Instance.CloseBtn();

        OnAllZombieDeadAction();
    }

    private void AllTime()
    {
        if (LV.Instance == null ||
            LV.Instance.Weights == null ||
            LV.Instance.Weights.Count == 0 ||
            LV.Instance.Weights[0] == null ||
            MapManager.Instance == null ||
            MapManager.Instance.mapList == null)
        {
            LvTotalTime = 0;
            return;
        }

        int waveCount = LV.Instance.Weights[0].Count;
        int mapCount = MapManager.Instance.mapList.Count;
        if (LV.Instance.Weights.Count < mapCount)
        {
            Debug.LogError("LVManager: level weights do not contain an entry for every active map.");
            LvTotalTime = 0;
            return;
        }

        for (int i = 0; i < mapCount; i++)
        {
            if (LV.Instance.Weights[i] == null || LV.Instance.Weights[i].Count < waveCount)
            {
                Debug.LogError("LVManager: a level weight row is null or shorter than the first row.");
                LvTotalTime = 0;
                return;
            }
        }

        int totalTime = CurrSubLv == 0 ? (int)LV.Instance.SetupTime.y : 0;
        totalTime += LV.Instance.BigWaveNum != null ? LV.Instance.BigWaveNum.Count * 4 : 0;
        totalTime += waveCount * 5;

        for (int i = 0; i < waveCount; i++)
        {
            List<int> weights = new List<int>();
            for (int j = 0; j < mapCount; j++)
                weights.Add(LV.Instance.Weights[j][i]);

            totalTime += GetAutoTime(weights);
        }

        LvTotalTime = totalTime;
    }

    private IEnumerator WaitTimeDo(
        UnityAction action,
        float time)
    {
        yield return new WaitForSeconds(time);
        action?.Invoke();
    }

    public void ZombieNumChange(int num)
    {
        if (!IsRestTime ||
            SkipRestBtn.Instance == null)
        {
            return;
        }

        if (num > 0)
            SkipRestBtn.Instance.CloseBtn();
        else if (LvTotalTime > 10)
            if (SkipRestBtn.Instance != null)
                SkipRestBtn.Instance.CanSkipWave();
    }

    public void SumWeight()
    {
        if (LV.Instance == null ||
            LV.Instance.Weights == null ||
            LV.Instance.Weights.Count == 0 ||
            LV.Instance.Weights[0] == null ||
            LV.Instance.BigWaveNum == null)
        {
            AllWeight = 0;
            return;
        }

        int waveCount = LV.Instance.Weights[0].Count;
        for (int i = 0; i < LV.Instance.Weights.Count; i++)
        {
            if (LV.Instance.Weights[i] == null || LV.Instance.Weights[i].Count < waveCount)
            {
                Debug.LogError("LVManager: invalid level weight row; total weight was reset.");
                AllWeight = 0;
                return;
            }
        }

        AllWeight = 0;
        int bigWave = 0;
        for (int i = 0; i < waveCount; i++)
        {
            if (bigWave < LV.Instance.BigWaveNum.Count &&
                i == LV.Instance.BigWaveNum[bigWave])
            {
                bigWave++;
                continue;
            }

            for (int j = 0; j < LV.Instance.Weights.Count; j++)
                AllWeight += Mathf.Max(0, LV.Instance.Weights[j][i]);
        }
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

        GameObject bootyObject = Instantiate(GameManager.Instance.GameConf.Moneybag);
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
            booty.InitThis(syn1);
        }
        else
        {
            booty.InitThis();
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

        if (StatsManager.Instance != null)
            StatsManager.Instance.AddStatsNum(StatsEnum.WinNum);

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

    public void SettleLv(Vector3 pos)
    {
        if (LV.Instance == null)
            return;

        if (LV.Instance.SubLvs == null ||
            LV.Instance.SubLvs.Count <= CurrSubLv)
        {
            SpawnBooty(pos);
            return;
        }

        if (GameManager.Instance == null)
            return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.BigWaveComing(
                new WaveComing
                {
                    WaveType = 4
                }
            );
        }

        waitingGoNextWave = true;

        if (GameManager.Instance.AudioConf != null)
            PlayEffect(GameManager.Instance.AudioConf.HugeWave);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.FadeBgAndPlayNew(
                BgmType.Nope,
                faster: true
            );
        }

        if (BigTitle.Instance != null)
            BigTitle.Instance.DisPlayInfo("更多的僵尸要来了！", 4, GoNextSubLv);
        else
            GoNextSubLv();
    }

    private void GoNextSubLv()
    {
        if (StartSubLevelCoroutine != null)
            return;

        if (LV.Instance == null ||
            LV.Instance.SubLvs == null ||
            CurrSubLv >= LV.Instance.SubLvs.Count)
        {
            return;
        }

        StartSubLevelCoroutine =
            StartCoroutine(
                GoNextSubLvRoutine()
            );
    }

    private IEnumerator GoNextSubLvRoutine()
    {
        levelReady = false;
        startLvSucceeded = false;

        ResetLv();

        if (LV.Instance == null ||
            LV.Instance.SubLvs == null ||
            CurrSubLv >= LV.Instance.SubLvs.Count)
        {
            StartSubLevelCoroutine = null;
            yield break;
        }

        LV.Instance.ReadSubLv(
            LV.Instance.SubLvs[CurrSubLv]
        );

        CurrSubLv++;

        yield return WaitForBattleUI();

        yield return StartCoroutine(
            StartLv(
                null,
                0,
                false
            )
        );

        if (!startLvSucceeded)
        {
            Debug.LogError(
                "LVManager: no se pudo iniciar el siguiente subnivel; se restaura el estado de menú para evitar dejar la partida bloqueada."
            );

            StartSubLevelCoroutine = null;

            if (GameManager.Instance == null ||
                !GameManager.Instance.isClient)
            {
                QuitBattleGame(StartScenceAnim: false);
            }
            else
            {
                ResetScence();
            }

            yield break;
        }

        levelReady = true;
        StartSubLevelCoroutine = null;
    }

    public void SkipRest()
    {
        if (LvTotalTime <= 5 ||
            FadeEffPanel.Instance == null ||
            SkyManager.Instance == null ||
            GameManager.Instance == null)
            return;

        if (GameManager.Instance.isServer && OnlineNetworkServer.Instance != null)
        {
            OnlineNetworkServer.Instance.BigWaveComing(
                new WaveComing
                {
                    WaveType = 5
                }
            );
        }

        FadeEffPanel.Instance.FadeOutIn(
            () =>
            {
                if (SkyManager.Instance == null)
                    return;

                SkyManager.Instance.DirectSetTime(
                    SkyManager.Instance.Time + LvTotalTime - 5
                );
                LvTotalTime = 5;
            }
        );
    }

    public void ClientShowBigWave(
        WaveComing bigWave)
    {
        if (!levelReady || bigWave == null)
            return;

        if (bigWave.WaveType == 0)
        {
            isBigWave = false;
        }
        else if (
            bigWave.WaveType == 1 ||
            bigWave.WaveType == 2
        )
        {
            isBigWave = true;

            if (UIManager.Instance != null)
            {
                if (bigWave.WaveType == 1)
                    UIManager.Instance.ShowBigWaveEF();
                else
                    UIManager.Instance.ShowFinalWaveEF();
            }

            StartCoroutine(
                WaitTimeDo(
                    () =>
                    {
                        if (GameManager.Instance != null &&
                            GameManager.Instance.AudioConf != null)
                        {
                            PlayEffect(GameManager.Instance.AudioConf.Awooga);
                        }

                        if (FlagMeter.Instance != null)
                        {
                            FlagMeter.Instance.FlagRise(
                                BIGwaveNum++
                            );
                        }
                    },
                    bigWave.WaitTime
                )
            );
        }
        else if (bigWave.WaveType == 3)
        {
            LvSpawnisOver = true;
        }
        else if (bigWave.WaveType == 5)
        {
            if (FadeEffPanel.Instance != null)
                FadeEffPanel.Instance.FadeOutIn(() => LvTotalTime = 5);
        }
        else if (bigWave.WaveType == 6)
        {
            LastStandNoCd = false;
            if (SeedBank.Instance != null)
                SeedBank.Instance.StartAllCD();
        }
    }


    // Restored original wave scheduling routines removed during audit refactoring.
    private IEnumerator RestZombie()
    {
        do
        {
            float sunNum =
                PlayerManager.Instance.GetSunNum(
                    true,
                    null
                );

            yield return new WaitForSeconds(
                20f - sunNum / 1000f
            );

            if (!IsRestTime)
                break;

            int item =
                (int)(sunNum / 500f) + 1;

            List<int> waveWeights = new List<int>();

            for (
                int i = 0;
                i < MapManager.Instance.mapList.Count;
                i++
            )
            {
                waveWeights.Add(item);
            }

            while (true)
            {
                int totalWeight = 0;

                foreach (int weight in waveWeights)
                    totalWeight += weight;

                if (totalWeight == 0)
                    break;

                int attempts = 0;

                for (
                    int i = 0;
                    i < waveWeights.Count;
                    i++
                )
                {
                    if (waveWeights[i] == 0)
                        continue;

                    int index;

                    while (true)
                    {
                        attempts++;

                        index =
                            UnityEngine.Random.Range(
                                0,
                                LV.Instance.ZombieTypes[i].Count
                            );

                        ZombieType type =
                            LV.Instance.ZombieTypes[i][index];

                        if (
                            ZombieManager.Instance
                                .GetZombieWeight(type) <=
                                waveWeights[i] ||
                            !LV.Instance.WeightLimit
                        )
                        {
                            break;
                        }

                        if (attempts > 10)
                        {
                            index = 0;
                            break;
                        }
                    }

                    if (
                        i >=
                        MapManager.Instance.mapList.Count
                    )
                    {
                        break;
                    }

                    MapBase map =
                        MapManager.Instance.mapList[i];

                    Vector3 position =
                        map.transform.position;

                    ZombieType typeToSpawn =
                        LV.Instance.ZombieTypes[i][index];

                    bool spawned = false;

                    if (
                        map.SpSpawnZombie(
                            out Vector2 pos,
                            out int spCode
                        )
                    )
                    {
                        spawned = true;

                        if (spCode == 0)
                        {
                            ZombieManager.Instance.MapSPZombie(
                                typeToSpawn,
                                pos,
                                map
                            );
                        }
                        else if (spCode == 1)
                        {
                            ZombieManager.Instance.OutGround(
                                typeToSpawn,
                                pos,
                                null,
                                needArm: false,
                                isHyp: false,
                                purple: false
                            );
                        }
                    }

                    if (
                        !spawned &&
                        ZombieManager.Instance
                            .UpdateZombieOnRandomLine(
                                typeToSpawn,
                                position
                            )
                    )
                    {
                        spawned = true;
                    }

                    if (spawned || attempts > 10)
                    {
                        int weight =
                            Mathf.Min(
                                ZombieManager.Instance
                                    .GetZombieWeight(
                                        typeToSpawn
                                    ),
                                waveWeights[i]
                            );

                        waveWeights[i] -= weight;
                    }
                    else
                    {
                        i--;
                    }
                }

                yield return new WaitForSeconds(
                    UnityEngine.Random.Range(
                        2f,
                        8f
                    )
                );
            }
        }
        while (IsRestTime);
    }

    private IEnumerator NextWave()
    {
        if (!levelReady)
            yield break;

        isBigWave = false;
        CanHandNextWave = false;

        NextWaveBtn.Instance.CloseBtn();

        List<int> waveWeights = new List<int>();

        for (
            int i = 0;
            i < MapManager.Instance.mapList.Count;
            i++
        )
        {
            waveWeights.Add(
                LV.Instance.Weights[i][CurrLVWave]
            );
        }

        bool bigWave =
            CurrLVWave ==
            LV.Instance.BigWaveNum[BIGwaveNum];

        if (GameManager.Instance.isServer)
        {
            WaveComing wave = new WaveComing();

            if (bigWave)
            {
                wave.WaveType =
                    BIGwaveNum ==
                    LV.Instance.BigWaveNum.Count - 1
                        ? 2
                        : 1;

                wave.WaitTime = 4f;
            }

            OnlineNetworkServer.Instance.BigWaveComing(
                wave
            );
        }

        if (bigWave)
        {
            if (
                BIGwaveNum ==
                LV.Instance.BigWaveNum.Count - 1
            )
            {
                UIManager.Instance.ShowFinalWaveEF();
            }
            else
            {
                UIManager.Instance.ShowBigWaveEF();
            }

            isBigWave = true;

            yield return new WaitForSeconds(4f);

            PlayEffect(
                GameManager.Instance.AudioConf.Awooga
            );

            if (FlagMeter.Instance != null)
            {
                FlagMeter.Instance.FlagRise(
                    BIGwaveNum++
                );
            }

            for (
                int i = 0;
                i < MapManager.Instance.mapList.Count;
                i++
            )
            {
                Vector3 mapPos =
                    MapManager.Instance.mapList[i]
                        .transform.position;

                for (
                    int j = 0;
                    j <
                    LV.Instance.BigWaveFixedZombie.Count;
                    j++
                )
                {
                    ZombieManager.Instance
                        .UpdateZombieOnRandomLine(
                            LV.Instance.BigWaveFixedZombie[j],
                            mapPos
                        );
                }
            }

            LV.Instance.BigWaveAction?.Invoke();

            MapManager.Instance.AllGraveOutZombie();
            MapManager.Instance.AllMapWaterOutZombie();
        }

        float spawnTime = 5f;

        while (true)
        {
            if (StopSpawn)
            {
                yield return new WaitForSeconds(1f);
                continue;
            }

            int totalWeight = 0;

            foreach (int weight in waveWeights)
                totalWeight += weight;

            if (totalWeight == 0)
                break;

            int attempts = 0;

            for (
                int i = 0;
                i < waveWeights.Count;
                i++
            )
            {
                if (waveWeights[i] == 0)
                    continue;

                int index;

                while (true)
                {
                    attempts++;

                    index =
                        UnityEngine.Random.Range(
                            0,
                            LV.Instance.ZombieTypes[i].Count
                        );

                    ZombieType type =
                        LV.Instance.ZombieTypes[i][index];

                    if (
                        (
                            ZombieManager.Instance
                                .GetZombieWeight(type) <=
                            waveWeights[i] ||
                            !LV.Instance.WeightLimit
                        ) &&
                        (
                            CurrLVWave >=
                                LV.Instance.ProphaseLimitWave ||
                            !LV.Instance.ProphaseLimitZombie
                                .Contains(type)
                        )
                    )
                    {
                        break;
                    }

                    if (attempts > 10)
                    {
                        index = 0;
                        break;
                    }
                }

                if (
                    i >=
                    MapManager.Instance.mapList.Count
                )
                {
                    break;
                }

                MapBase map =
                    MapManager.Instance.mapList[i];

                Vector3 position =
                    map.transform.position;

                bool spawned = false;

                ZombieType zombieType =
                    LV.Instance.ZombieTypes[i][index];

                if (
                    map.SpSpawnZombie(
                        out Vector2 pos,
                        out int spCode
                    )
                )
                {
                    spawned = true;

                    if (spCode == 0)
                    {
                        ZombieManager.Instance.MapSPZombie(
                            zombieType,
                            pos,
                            map
                        );
                    }
                    else if (spCode == 1)
                    {
                        ZombieManager.Instance.OutGround(
                            zombieType,
                            pos,
                            null,
                            needArm: false,
                            isHyp: false,
                            purple: false
                        );
                    }
                }

                int spawnCode =
                    CurrLVWave <
                        LV.Instance.ProphaseLimitWave &&
                    attempts <= 10
                        ? 1
                        : 0;

                if (
                    !spawned &&
                    LV.Instance.LvSpStates.Contains(
                        LVSpState.BungiMode
                    ) &&
                    !ZombieManager.Instance.CantBungiSky
                        .Contains(zombieType) &&
                    UnityEngine.Random.Range(
                        0f,
                        1f
                    ) <=
                        LV.Instance.BungiSpRate &&
                    ZombieManager.Instance
                        .UpdateBungiZombieOnRandomLine(
                            zombieType,
                            position
                        )
                )
                {
                    spawned = true;
                }

                if (
                    !spawned &&
                    ZombieManager.Instance
                        .UpdateZombieOnRandomLine(
                            zombieType,
                            position,
                            spawnCode
                        )
                )
                {
                    spawned = true;
                }

                if (spawned || attempts > 10)
                {
                    int weight =
                        Mathf.Min(
                            ZombieManager.Instance
                                .GetZombieWeight(
                                    zombieType
                                ),
                            waveWeights[i]
                        );

                    waveWeights[i] -= weight;

                    if (FlagMeter.Instance != null)
                    {
                        FlagMeter.Instance.UpdateHead(
                            weight
                        );
                    }
                }
                else
                {
                    i--;
                }
            }

            if (
                MapManager.Instance.mapList.Count == 0
            )
            {
                break;
            }

            float delay =
                UnityEngine.Random.Range(
                    0.2f,
                    1.5f
                );

            if (spawnTime >= delay)
            {
                spawnTime -= delay;

                yield return new WaitForSeconds(
                    delay
                );
            }
        }

        if (ZombieManager.Instance != null)
        {
            ZombieManager.Instance.AddAllZombieDeadAction(
                OnAllZombieDeadAction
            );
        }

        AutoNextWaveCoroutine =
            StartCoroutine(
                AutoNextWave(
                    GetAutoTime(waveWeights) +
                    spawnTime
                )
            );
    }

    private int GetAutoTime(
        List<int> waveWeights)
    {
        int totalWeight = 0;

        foreach (int weight in waveWeights)
            totalWeight += weight;

        totalWeight +=
            totalWeight / 2 +
            LV.Instance.NextWaveLossTime;

        return Mathf.Clamp(
            Mathf.Max(
                totalWeight,
                50 +
                LV.Instance.NextWaveLossTime
            ),
            10,
            85
        );
    }
}
