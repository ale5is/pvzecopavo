using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using StartScene;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [NonSerialized] private ISeedBankPersistenceContext seedBankPersistenceContext;
    [NonSerialized] private IProfileSelectionPresentation profileSelectionPresentation;

    public string SavePath;
    public string lastSavePath;
    public bool isOnline;
    public bool isAndroid;
    public string VersionCode = "0.7";
    public string HostName;

    public UserSave LocalPlayerSave;
    public LvSeries CurrLvSeries;
    public StatsAndAcvSave StatsAcvSave;

    private SettingSave currentSetting;

    public static char[] keyChars =
    {
        's', 'm', 'a', 'r', 't', 'f', 'a', 'l', 'c', 'o', 'n'
    };

    public GameConf GameConf { get; private set; }
    public AudioConf AudioConf { get; private set; }


    public bool IsStartupReady { get; private set; }
    public float StartupProgress { get; private set; }
    private bool legacyStorageMigrationReady = true;
    private string legacyStorageMigrationError = string.Empty;

    public const string PlayerSaveFileName = ProfileStorageService.PlayerSaveFileName;
    private const string StatsSaveFileName = "SAAInfo.config";

    private bool TryWriteSaveFile(string path, string contents, string context)
    {
        return ProfileStorageService.TryWriteFile(path, contents, context);
    }

    public bool SaveUserProfile(UserSave save, string profileDirectory)
    {
        return ProfileStorageService.SaveUserProfile(save, profileDirectory, SavePath, keyChars);
    }

    public bool TryReadUserProfile(string profileDirectory, out UserSave save)
    {
        return ProfileStorageService.TryReadUserProfile(profileDirectory, SavePath, keyChars, out save);
    }

    public bool IsManagedProfileDirectory(string profileDirectory)
    {
        return ProfileStorageService.IsValidProfileDirectory(profileDirectory, SavePath);
    }

    public bool IsCurrentProfileDirectory(string profileDirectory)
    {
        return ProfileStorageService.IsCurrentProfileDirectory(lastSavePath, profileDirectory, SavePath);
    }

    public bool isServer =>
        isOnline &&
        Unity.Netcode.NetworkManager.Singleton != null &&
        Unity.Netcode.NetworkManager.Singleton.IsServer;

    public bool isClient =>
        isOnline &&
        Unity.Netcode.NetworkManager.Singleton != null &&
        Unity.Netcode.NetworkManager.Singleton.IsClient &&
        !Unity.Netcode.NetworkManager.Singleton.IsServer;

    private bool IsMobilePlatform =>
        Application.platform == RuntimePlatform.Android ||
        Application.platform == RuntimePlatform.IPhonePlayer;

    private bool IsWindowsPlayer =>
        Application.platform == RuntimePlatform.WindowsPlayer;

    private string SaveRootPath
    {
        get
        {
            if (IsMobilePlatform || IsWindowsPlayer)
            {
                return Path.Combine(
                    Application.persistentDataPath,
                    "saves"
                );
            }

            DirectoryInfo directory =
                Directory.GetParent(Application.dataPath);

            string root = directory != null
                ? directory.FullName
                : Application.persistentDataPath;

            return Path.Combine(root, "saves");
        }
    }

    private string GetCustomContentPath(string category)
    {
        string root;
        if (LanNetworkSmokeOptions.Current != null)
        {
            root = SavePath;
        }
        else if (IsMobilePlatform || IsWindowsPlayer)
        {
            root = Application.persistentDataPath;
        }
        else
        {
            DirectoryInfo directory = Directory.GetParent(Application.dataPath);
            root = directory != null
                ? directory.FullName
                : Application.persistentDataPath;
        }

        return Path.Combine(root, "custom", category);
    }

    private string GetLegacyWindowsInstallRoot()
    {
        DirectoryInfo directory = Directory.GetParent(Application.dataPath);
        return directory != null ? directory.FullName : string.Empty;
    }

    private void MigrateLegacyWindowsStorage()
    {
        if (!IsWindowsPlayer)
            return;

        string legacyRoot = GetLegacyWindowsInstallRoot();
        if (string.IsNullOrWhiteSpace(legacyRoot))
            return;

        LegacyWindowsStorageMigrator.MigrationResult result =
            LegacyWindowsStorageMigrator.Migrate(
                legacyRoot,
                Application.persistentDataPath,
                Debug.LogWarning,
                Debug.LogError);

        if (!result.Success)
        {
            legacyStorageMigrationReady = false;
            legacyStorageMigrationError = result.Error;
            Debug.LogError(
                "[GameManager] Legacy Windows storage migration is not ready: " +
                legacyStorageMigrationError);
        }
    }

    private string ResolveSavedProfilePath(string savedPath)
    {
        if (IsValidProfileDirectory(savedPath))
            return Path.GetFullPath(savedPath);

        if (!IsWindowsPlayer || string.IsNullOrWhiteSpace(savedPath))
            return string.Empty;

        try
        {
            string fullPath = Path.GetFullPath(savedPath);
            string parent = Path.GetDirectoryName(fullPath);
            string legacyRoot = GetLegacyWindowsInstallRoot();
            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(legacyRoot))
                return string.Empty;

            string legacySaveRoot = Path.GetFullPath(Path.Combine(legacyRoot, "saves"));
            string normalizedParent = Path.GetFullPath(parent);
            if (!string.Equals(
                normalizedParent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                legacySaveRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                System.StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            string migratedProfile = Path.Combine(SavePath, Path.GetFileName(fullPath));
            return IsValidProfileDirectory(migratedProfile)
                ? Path.GetFullPath(migratedProfile)
                : string.Empty;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not map legacy profile path: " + exception.Message);
            return string.Empty;
        }
    }

    public static string Encrypt(string data)
    {
        return ProfileStorageService.Encrypt(data, keyChars);
    }

    public static string Decrypt(string data)
    {
        return ProfileStorageService.Decrypt(data, keyChars);
    }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        BindExistingSeedBankPersistenceContext();
        BindExistingProfileSelectionPresentation();

        LanNetworkSmokeOptions lanSmokeOptions = LanNetworkSmokeOptions.Current;
        if (LanNetworkSmokeOptions.WasRequested && lanSmokeOptions == null)
        {
            legacyStorageMigrationReady = false;
            legacyStorageMigrationError = LanNetworkSmokeOptions.StartupError ??
                "LAN smoke command-line configuration was not initialized.";
            SavePath = string.Empty;
            lastSavePath = string.Empty;
            Debug.LogError("[PAVO_LAN_SMOKE] STARTUP_BLOCKED " + legacyStorageMigrationError);
        }
        else if (lanSmokeOptions != null)
        {
            try
            {
                SavePath = lanSmokeOptions.SaveDirectory;
                Directory.CreateDirectory(SavePath);
                lastSavePath = string.Empty;
            }
            catch (Exception exception)
            {
                legacyStorageMigrationReady = false;
                legacyStorageMigrationError = "Could not create the isolated LAN smoke save directory: " + exception.Message;
                Debug.LogError("[GameManager] " + legacyStorageMigrationError);
            }
        }
        else
        {
            MigrateLegacyWindowsStorage();
            SavePath = SaveRootPath;
        }

        isAndroid =
            Application.platform == RuntimePlatform.Android;

        DontDestroyOnLoad(gameObject);

        GameConf =
            Resources.Load<GameConf>("GameConf");

        AudioConf =
            Resources.Load<AudioConf>("AudioConf");

        if (GameConf == null)
            Debug.LogError("[GameManager] Resources/GameConf is missing. Gameplay prefab creation will be unavailable.");
        if (AudioConf == null)
            Debug.LogWarning("[GameManager] Resources/AudioConf is missing. Audio configuration will use component defaults.");

        IsStartupReady = false;
        StartupProgress = 0f;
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

    public void BindSeedBankPersistenceContext(ISeedBankPersistenceContext context)
    {
        seedBankPersistenceContext = context;
    }

    private void BindExistingSeedBankPersistenceContext()
    {
        BindSeedBankPersistenceContext(SeedBankPersistenceContextRegistry.Current);
    }

    public void UnbindSeedBankPersistenceContext(ISeedBankPersistenceContext context)
    {
        if (ReferenceEquals(seedBankPersistenceContext, context))
            seedBankPersistenceContext = null;
    }

    public void BindProfileSelectionPresentation(IProfileSelectionPresentation presentation)
    {
        profileSelectionPresentation = presentation;
    }

    private void BindExistingProfileSelectionPresentation()
    {
        if (ProfileSelectionPresentationRegistry.Current != null)
            BindProfileSelectionPresentation(ProfileSelectionPresentationRegistry.Current);
    }

    public void UnbindProfileSelectionPresentation(IProfileSelectionPresentation presentation)
    {
        if (ReferenceEquals(profileSelectionPresentation, presentation))
            profileSelectionPresentation = null;
    }

    public bool TrySaveSelectedCard()
    {
        if (seedBankPersistenceContext == null)
            return false;

        seedBankPersistenceContext.SaveSelectedCard();
        return true;
    }

    public bool TryLoadLastCard()
    {
        if (seedBankPersistenceContext == null)
            return false;

        seedBankPersistenceContext.LoadLastCard();
        return true;
    }

    private void Start()
    {
        StartCoroutine(InitializeStartup());
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!pauseStatus || string.IsNullOrEmpty(lastSavePath))
            return;

        SaveUserInfo();
        SaveSAInfo();
        SaveSetting();
    }

    private void OnApplicationQuit()
    {
        if (string.IsNullOrEmpty(lastSavePath))
            return;

        SaveUserInfo();
        SaveSAInfo();
        SaveSetting();
    }

    private IEnumerator InitializeStartup()
    {
        StartupProgress = 0.05f;

        if (LanNetworkSmokeOptions.WasRequested && LanNetworkSmokeOptions.Current == null)
        {
            Debug.LogError("[PAVO_LAN_SMOKE] STARTUP_FAILED " +
                (LanNetworkSmokeOptions.StartupError ?? "Invalid LAN smoke configuration."));
            StartupProgress = 1f;
            Application.Quit(1);
            yield break;
        }

        while (FrontendCatalogSceneBootstrap.IsRequired &&
               !FrontendCatalogSceneBootstrap.IsReady &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError))
        {
            yield return null;
        }

        if (FrontendCatalogSceneBootstrap.IsRequired &&
            !FrontendCatalogSceneBootstrap.IsReady)
        {
            Debug.LogError(
                "[GameManager] Startup blocked because a required additive scene did not load: " +
                FrontendCatalogSceneBootstrap.LoadError);
            StartupProgress = 1f;
            yield break;
        }

        LanNetworkSmokeOptions lanSmokeOptions = LanNetworkSmokeOptions.Current;
        if (lanSmokeOptions != null)
        {
            if (!legacyStorageMigrationReady || string.IsNullOrWhiteSpace(SavePath))
            {
                Debug.LogError(
                    "[PAVO_LAN_SMOKE] STARTUP_FAILED isolated save root is unavailable: " +
                    legacyStorageMigrationError);
                StartupProgress = 1f;
                yield break;
            }

            LocalPlayerSave = new UserSave
            {
                playerName = lanSmokeOptions.PlayerName,
                VersionCode = VersionCode,
                CmdEnable = false
            };
            CurrLvSeries = null;
            StatsAcvSave = new StatsAndAcvSave();
            lastSavePath = string.Empty;
            HostName = LocalPlayerSave.playerName;
            StartupProgress = 1f;
            IsStartupReady = true;

            Debug.Log(
                "[PAVO_LAN_SMOKE] STARTUP_READY role=" + lanSmokeOptions.Role +
                " name=" + LocalPlayerSave.playerName +
                " saveRoot=" + SavePath +
                " lastSavePath=empty persistence=ephemeral");
            yield break;
        }

        if (!legacyStorageMigrationReady)
        {
            Debug.LogError(
                "[GameManager] Startup blocked to avoid creating/using an incomplete save root. " +
                legacyStorageMigrationError);
            StartupProgress = 1f;
            yield break;
        }

        try
        {
            LoadSetting();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Startup settings load failed: " +
                exception.Message
            );
        }

        StartupProgress = 0.15f;

        bool loaded = false;
        try
        {
            loaded = TryLoadLastSave();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Last profile load failed: " +
                exception.Message
            );
        }

        StartupProgress = 0.45f;

        if (!loaded)
        {
            try
            {
                loaded = TryLoadFirstAvailableSave();
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    "[GameManager] Profile discovery failed: " +
                    exception.Message
                );
            }
        }

        StartupProgress = 0.60f;

        if (!loaded)
        {
            try
            {
                PrepareEmptySaveState();
            }
            catch (System.Exception exception)
            {
                Debug.LogError(
                    "[GameManager] Empty profile initialization failed: " +
                    exception.Message
                );

                LocalPlayerSave = null;
                CurrLvSeries = null;
                StatsAcvSave = new StatsAndAcvSave();
                lastSavePath = "";
            }

            StartupProgress = 1f;
            IsStartupReady = true;

            yield return null;

            profileSelectionPresentation?.ShowFirstAddUser();

            yield break;
        }

        yield return null;

        try
        {
            FirstLoadLvSeries();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Initial level-series selection failed: " +
                exception.Message
            );
        }

        StartupProgress = 0.75f;

        yield return null;

        try
        {
            LoadStatsAndAchievements();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Statistics/achievement initialization failed: " +
                exception.Message
            );

            StatsAcvSave = new StatsAndAcvSave();
        }

        StartupProgress = 0.95f;

        IsStartupReady = true;

        yield return null;

        SaveUserInfo();

        StatsRecorder.AddStatsNum(StatsEnum.GameOpenNum);

        yield return null;

        SaveSAInfo();

        StartupProgress = 1f;
    }

    private bool TryLoadSaveFile(
        string file,
        string directory)
    {
        if (!TryReadUserProfile(directory, out var save))
            return false;

        LoadSaveInternal(save, directory, true);
        return LocalPlayerSave != null;
    }

    private bool TryLoadLastSave()
    {
        if (!IsValidProfileDirectory(lastSavePath))
            return false;

        string file =
            Path.Combine(
                lastSavePath,
                PlayerSaveFileName
            );

        return TryLoadSaveFile(file, lastSavePath);
    }

    private bool TryLoadFirstAvailableSave()
    {
        lastSavePath = "";

        if (!Directory.Exists(SavePath))
        {
            try
            {
                Directory.CreateDirectory(SavePath);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not create save directory '" + SavePath + "': " + exception.Message);
                return false;
            }
            return false;
        }

        DirectoryInfo[] directories;

        try
        {
            directories =
                new DirectoryInfo(SavePath).GetDirectories();
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not enumerate save directories '" +
                SavePath + "': " + exception.Message);
            return false;
        }

        for (int i = 0; i < directories.Length; i++)
        {
            DirectoryInfo directory =
                directories[i];

            string file =
                Path.Combine(
                    directory.FullName,
                    PlayerSaveFileName
                );

            if (TryLoadSaveFile(file, directory.FullName))
                return true;
        }

        return false;
    }

    private void PrepareEmptySaveState()
    {
        LocalPlayerSave = null;
        CurrLvSeries = null;
        StatsAcvSave = new StatsAndAcvSave();
        lastSavePath = "";

        StatsRecorder.EnsureStatsCapacity();

        if (AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.LoadAcvSave();
        }
    }

    private void LoadStatsAndAchievements()
    {
        // A profile switch must never inherit the previous player's statistics.
        StatsAcvSave = new StatsAndAcvSave();

        if (!IsValidProfileDirectory(lastSavePath))
        {
            StatsAcvSave =
                new StatsAndAcvSave();

            StatsRecorder.EnsureStatsCapacity();

            if (AcvmentManager.Instance != null)
            {
                AcvmentManager.Instance.LoadAcvSave();
            }

            return;
        }

        string file =
            Path.Combine(
                lastSavePath,
                StatsSaveFileName
            );

        string legacyFile = Path.Combine(
            lastSavePath,
            FixedInfo.SAAInfo
        );
        string[] statsCandidates =
        {
            file,
            file + ".bak",
            legacyFile,
            legacyFile + ".bak"
        };

        for (int i = 0; i < statsCandidates.Length; i++)
        {
            string candidate = statsCandidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                if (MyTool.TryParseJson<StatsAndAcvSave>(
                    Decrypt(File.ReadAllText(candidate)),
                    out var stats) &&
                    stats != null)
                {
                    if ((stats.OtherStats == null || stats.OtherStats.Count == 0) &&
                        (stats.OverAcvNum == null || stats.OverAcvNum.Count == 0))
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring empty statistics candidate: " +
                            candidate
                        );
                        continue;
                    }

                    StatsAcvSave = stats;

                    if (i > 0)
                    {
                        Debug.LogWarning(
                            "[GameManager] Recovered statistics from an alternate save file: " +
                            candidate);
                    }

                    if (i >= 2 || i == 1)
                    {
                        TryWriteSaveFile(
                            file,
                            Encrypt(JsonUtility.ToJson(StatsAcvSave)),
                            "Migrated statistics and achievements"
                        );
                    }

                    break;
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not load statistics candidate '" +
                    candidate + "': " + exception.Message);
            }
        }

        if (StatsAcvSave == null)
        {
            StatsAcvSave =
                new StatsAndAcvSave();
        }

        StatsRecorder.EnsureStatsCapacity();

        if (AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.LoadAcvSave();
        }

        if (LocalPlayerSave != null &&
            LocalPlayerSave.UnlockedPlants != null &&
            LocalPlayerSave.UnlockedPlants.Count >= 49 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(
                Acvname.Plant49
            );
        }
    }

    private void FirstLoadLvSeries()
    {
        if (LocalPlayerSave == null)
            return;

        IMapSeriesSelectionContext mapSelection = MapSeriesSelectionRegistry.Current;
        if (mapSelection == null || mapSelection.SeriesCount == 0)
        {
            return;
        }

        int series =
            LocalPlayerSave.LastAdventureId / 10000;

        if (series > 0 && mapSelection.TrySelectSeries(series))
        {
            LoadLvInfo(series);
        }
        else if (mapSelection.TrySelectSeries(1))
        {
            LoadLvInfo(1);
        }

        if (LevelSelector.Instance != null)
        {
            LevelSelector.Instance.LoadLastLv();
        }
    }

    public void LoadSave(
        UserSave save,
        string path)
    {
        if (save == null ||
            string.IsNullOrWhiteSpace(save.playerName) ||
            !IsValidProfileDirectory(path))
        {
            Debug.LogWarning(
                "[GameManager] Refusing to load an invalid profile or a profile outside the managed save directory."
            );
            return;
        }

        LoadSaveInternal(
            save,
            Path.GetFullPath(path),
            false
        );
    }

    private void LoadSaveInternal(
        UserSave save,
        string path,
        bool startupLoad)
    {
        if (save == null)
            return;

        if (lastSavePath != path)
        {
            // Flush the outgoing profile while its original save path is still active.
            if (!startupLoad && LocalPlayerSave != null)
            {
                SaveUserInfo();
                SaveSAInfo();
            }

            lastSavePath = path;

            if (!startupLoad)
            {
                SaveSetting();
            }
        }

        LocalPlayerSave = save;

        if (ChatInput.Instance != null)
        {
            ChatInput.Instance.ResetAllCmd();
        }

        if (LocalPlayerSave.UnlockedPlants == null)
        {
            LocalPlayerSave.UnlockedPlants =
                new List<PlantType>();
        }

        if (!LocalPlayerSave.UnlockedPlants.Contains(
                PlantType.PeaShooter))
        {
            LocalPlayerSave.UnlockedPlants.Add(
                PlantType.PeaShooter
            );
        }

        if (!LocalPlayerSave.UnlockedPlants.Contains(
                PlantType.SunFlower))
        {
            LocalPlayerSave.UnlockedPlants.Add(
                PlantType.SunFlower
            );
        }

        if (LocalPlayerSave.CardSlotNum < 6)
        {
            LocalPlayerSave.CardSlotNum = 6;
        }

        if (LocalPlayerSave.LastAdventureId <= 10000)
        {
            LocalPlayerSave.LastAdventureId = 10001;
        }

        if (LocalPlayerSave.LastMiniGameId <= 11000)
        {
            LocalPlayerSave.LastMiniGameId = 11001;
        }

        if (LocalPlayerSave.LastPuzzleId <= 12000)
        {
            LocalPlayerSave.LastPuzzleId = 12001;
        }

        if (LocalPlayerSave.MoreOptions == null)
        {
            LocalPlayerSave.MoreOptions =
                new List<bool>();
        }

        while (LocalPlayerSave.MoreOptions.Count < 10)
        {
            LocalPlayerSave.MoreOptions.Add(false);
        }

        if (LocalPlayerSave.LastSelectedCard == null)
        {
            LocalPlayerSave.LastSelectedCard = new List<CardType>();
        }

        if (LocalPlayerSave.SpItems == null)
        {
            LocalPlayerSave.SpItems = new List<SpItem>();
        }

        if (LocalPlayerSave.QuickChat == null)
        {
            LocalPlayerSave.QuickChat =
                new List<string>();
        }

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ReadSave(
                LocalPlayerSave.MoneyNum
            );
        }

        if (StartSceneManager.Instance != null &&
            StartSceneManager.Instance.changeUser != null &&
            StartSceneManager.Instance.changeUser.NameText != null)
        {
            StartSceneManager.Instance.changeUser.NameText.text =
                LocalPlayerSave.playerName + "!";
        }

        if (UIManager.Instance != null &&
            UIManager.Instance.SetPanel != null)
        {
            UIManager.Instance.SetPanel.MoreOptionRead(
                LocalPlayerSave.MoreOptions,
                LocalPlayerSave.OpenQuickChat,
                LocalPlayerSave.QuickChat
            );
        }

        if (seedBankPersistenceContext != null)
        {
            seedBankPersistenceContext.LastSelectCard =
                LocalPlayerSave.LastSelectedCard;
        }

        if (StartSceneManager.Instance != null)
        {
            StartSceneManager.Instance.LoadStartScence(false);
        }

        if (!startupLoad)
        {
            SaveUserInfo();

            FirstLoadLvSeries();

            LoadStatsAndAchievements();
        }
    }

    public void SaveUserInfo()
    {
        if (LocalPlayerSave == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        if (PlayerManager.Instance != null)
        {
            LocalPlayerSave.MoneyNum =
                PlayerManager.Instance.Money;
        }

        LocalPlayerSave.VersionCode =
            VersionCode;

        if (LocalPlayerSave.MoreOptions == null)
        {
            LocalPlayerSave.MoreOptions = new List<bool>();
        }

        // Preserve saved values for managers that are not loaded in the current
        // scene (for example SeedBank/SkyManager while the user is in the menu).
        // Clearing and writing false defaults here would silently erase options
        // whenever a save occurs outside the gameplay scene.
        while (LocalPlayerSave.MoreOptions.Count < 5)
        {
            LocalPlayerSave.MoreOptions.Add(false);
        }

        IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;
        if (globalLightContext != null)
        {
            LocalPlayerSave.MoreOptions[0] =
                globalLightContext.LightingNotDark;
        }

        if (seedBankPersistenceContext != null)
        {
            LocalPlayerSave.MoreOptions[1] =
                seedBankPersistenceContext.IsCooldownDown;

            LocalPlayerSave.LastSelectedCard =
                seedBankPersistenceContext.LastSelectCard != null
                    ? new List<CardType>(seedBankPersistenceContext.LastSelectCard)
                    : new List<CardType>();
        }

        if (PlayerManager.Instance != null)
        {
            LocalPlayerSave.MoreOptions[2] =
                PlayerManager.Instance.NormalSunUp;
            LocalPlayerSave.MoreOptions[3] =
                PlayerManager.Instance.GetSunUp;
        }

        if (SkyManager.Instance != null)
        {
            LocalPlayerSave.MoreOptions[4] =
                SkyManager.Instance.SlowSunAutoCollect;
        }

        if (UIManager.Instance != null &&
            UIManager.Instance.SetPanel != null)
        {
            LocalPlayerSave.OpenQuickChat =
                UIManager.Instance.SetPanel.OpenQuickChat;

            if (LocalPlayerSave.QuickChat == null)
            {
                LocalPlayerSave.QuickChat =
                    new List<string>();
            }

            LocalPlayerSave.QuickChat.Clear();

            if (UIManager.Instance.SetPanel.TryGetQuickChatText(1, out string quickChat1))
            {
                LocalPlayerSave.QuickChat.Add(quickChat1);
            }

            if (UIManager.Instance.SetPanel.TryGetQuickChatText(2, out string quickChat2))
            {
                LocalPlayerSave.QuickChat.Add(quickChat2);
            }
        }

        if (string.IsNullOrEmpty(lastSavePath))
            return;

        string file =
            Path.Combine(
                lastSavePath,
                PlayerSaveFileName
            );

        TryWriteSaveFile(
            file,
            Encrypt(JsonUtility.ToJson(LocalPlayerSave)),
            "Player save"
        );
    }

    public void SaveSAInfo()
    {
        if (StatsAcvSave == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        string file =
            Path.Combine(
                lastSavePath,
                StatsSaveFileName
            );

        TryWriteSaveFile(
            file,
            Encrypt(JsonUtility.ToJson(StatsAcvSave)),
            "Statistics and achievements save"
        );
    }

    public void AddNewPlant(
        PlantType plantType)
    {
        if (LocalPlayerSave == null)
            return;

        if (LocalPlayerSave.UnlockedPlants == null)
            LocalPlayerSave.UnlockedPlants = new List<PlantType>();

        if (plantType == PlantType.Nope ||
            plantType == PlantType.MoonTombStone ||
            plantType == PlantType.RepeaterReverse ||
            plantType == PlantType.ExplodeNut ||
            plantType == PlantType.HugeNut ||
            LocalPlayerSave.UnlockedPlants.Contains(
                plantType))
        {
            return;
        }

        LocalPlayerSave.UnlockedPlants.Add(
            plantType
        );

        if (UIManager.Instance != null && UIManager.Instance.ChooserPresentation != null)
            UIManager.Instance.ChooserPresentation.UnlockPlantCard(plantType);

        SaveUserInfo();

        if (LocalPlayerSave.UnlockedPlants.Count >= 49 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(
                Acvname.Plant49
            );
        }
    }

    public LvSave GetLvSave(int LVid)
    {
        if (CurrLvSeries == null)
            return null;

        int series = LVid / 10000;
        int currentSeries = LevelProgressStore.GetFirstSeries(CurrLvSeries);
        if (currentSeries == 0 || series != currentSeries)
            LoadLvInfo(series);

        List<LvSave> targetSaves = LevelProgressStore.GetSaves(CurrLvSeries, LVid);
        if (targetSaves == null)
            return null;

        for (int i = 0; i < targetSaves.Count; i++)
        {
            LvSave save = targetSaves[i];
            if (save != null && save.LvId == LVid)
                return save;
        }

        return null;
    }

    public void LoadLvInfo(int SeriesId)
    {
        if (!TryGetSelectedSeriesCounts(
                out int adventure,
                out int miniGame,
                out int puzzle))
        {
            return;
        }

        if (!IsValidProfileDirectory(lastSavePath))
        {
            Debug.LogWarning(
                "[GameManager] Refusing to load level progress outside the managed profile directory."
            );
            return;
        }

        string file = Path.Combine(lastSavePath, "Wsave" + SeriesId + ".config");
        string legacyFile = Path.Combine(lastSavePath, "Wsave" + SeriesId + FixedInfo.FileExtension);
        CurrLvSeries = LevelProgressStore.Load(
            file,
            legacyFile,
            SeriesId,
            adventure,
            miniGame,
            puzzle,
            keyChars,
            out string loadedFromPath,
            out bool migratedAlternateFile);

        if (!string.IsNullOrEmpty(loadedFromPath) && !string.Equals(loadedFromPath, file, System.StringComparison.Ordinal))
            Debug.LogWarning("[GameManager] Recovered level progress from alternate save file: " + loadedFromPath);

        if (migratedAlternateFile)
            LevelProgressStore.Save(file, CurrLvSeries, keyChars, "Migrated level progress");
    }

    public bool TryGetSelectedSeriesCounts(
        out int adventureCount,
        out int miniGameCount,
        out int puzzleCount)
    {
        IMapSeriesSelectionContext mapSelection = MapSeriesSelectionRegistry.Current;
        if (mapSelection != null)
        {
            return mapSelection.TryGetSelectedSeriesCounts(
                out adventureCount,
                out miniGameCount,
                out puzzleCount);
        }

        adventureCount = 0;
        miniGameCount = 0;
        puzzleCount = 0;
        return false;
    }

    public void SaveLvInfo(bool saveCurrLv)
    {
        if (CurrLvSeries == null ||
            LV.Instance == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        List<LvSave> saves = LevelProgressStore.GetSaves(CurrLvSeries, LV.Instance.CurrLvId);

        if (saves == null ||
            saves.Count == 0)
        {
            return;
        }

        if (saveCurrLv)
        {
            int passTime = LVManager.Instance != null ? LVManager.Instance.PassTime : 0;
            LevelProgressStore.RecordLevelResult(CurrLvSeries, LV.Instance.CurrLvId, LV.Instance.IsEasy, passTime);
        }

        int firstValidIndex = saves.FindIndex(save => save != null);
        if (firstValidIndex < 0)
            return;

        int series = saves[firstValidIndex].LvId / 10000;

        string file =
            Path.Combine(
                lastSavePath,
                "Wsave" + series + ".config"
            );

        LevelProgressStore.Save(file, CurrLvSeries, keyChars);
    }

    private bool IsValidProfileDirectory(string path)
    {
        return ProfileStorageService.IsValidProfileDirectory(path, SavePath);
    }

    private void LoadSetting()
    {
        string file =
            Path.Combine(
                SavePath,
                FixedInfo.SettingInfoName
            );
        int qualityLevelCount = QualitySettings.names != null
            ? QualitySettings.names.Length
            : 0;
        if (!GameSettingsStore.TryLoad(
            file,
            QualitySettings.GetQualityLevel(),
            qualityLevelCount,
            out SettingSave setting,
            out string loadedFromPath))
        {
            if (UIManager.Instance != null && UIManager.Instance.SetPanel != null)
                UIManager.Instance.SetPanel.ApplyStartupResolution();
            return;
        }

        currentSetting = setting;
        if (!string.Equals(loadedFromPath, file, System.StringComparison.Ordinal))
            Debug.LogWarning("[GameManager] Recovered settings from backup: " + loadedFromPath);

        if (UIManager.Instance != null && UIManager.Instance.SetPanel != null)
            UIManager.Instance.SetPanel.SaveInit(setting);

        lastSavePath = ResolveSavedProfilePath(setting.lastLoadSavePath);
        if (!string.IsNullOrWhiteSpace(setting.lastLoadSavePath) && string.IsNullOrEmpty(lastSavePath))
        {
            Debug.LogWarning("[GameManager] The saved profile path is outside the managed saves directory or no longer exists. Startup will select a valid profile instead.");
        }

        // SetPanel.SaveInit already applies the saved resolution and explicit
        // fullscreen mode. Assigning Screen.fullScreen here afterwards makes
        // Unity re-create the window with its default startup dimensions.
    }

    public void SaveSetting()
    {
        if (string.IsNullOrEmpty(SavePath))
            return;

        var setPanel = UIManager.Instance != null
            ? UIManager.Instance.SetPanel
            : null;

        // Preserve values loaded from disk when a scene-local manager is not
        // alive (for example, saving from the start menu after leaving gameplay).
        SettingSave setting = currentSetting ?? new SettingSave();

        if (AudioManager.Instance != null)
        {
            setting.bgmVolume = AudioManager.Instance.BgmVolume;
            setting.soundVolume = AudioManager.Instance.SoundVolume;
        }
        else if (currentSetting == null)
        {
            setting.bgmVolume = 1f;
            setting.soundVolume = 1f;
        }

        setting.lastLoadSavePath = lastSavePath;
        setting.isFullScreen = Screen.fullScreen;

        if (setPanel != null)
        {
            setting.isF1080P = setPanel.is1080P;
            setting.resolutionWidth = setPanel.ResolutionWidth;
            setting.resolutionHeight = setPanel.ResolutionHeight;
            setting.FrameType = setPanel.FrameType;
            setting.isVsync = setPanel.isVsync;
            setting.isDisFrame = setPanel.isDisFrame;
            setting.isMaxPerformance = setPanel.IsMaxPerformance;
            setting.normalQualityLevel = setPanel.NormalQualityLevel;
        }
        else if (currentSetting == null)
        {
            setting.FrameType = 0;
            setting.isMaxPerformance = false;
            setting.normalQualityLevel = QualitySettings.GetQualityLevel();
        }

        if (SkyManager.Instance != null)
            setting.isRainFog = SkyManager.Instance.isRainFog;

        if (seedBankPersistenceContext != null)
            setting.isCardSelector = seedBankPersistenceContext.CardSelector;

        currentSetting = setting;

        GameSettingsStore.Save(
            Path.Combine(SavePath, FixedInfo.SettingInfoName),
            setting
        );
    }

    private bool IsManagedCustomContentFile(string file, string category)
    {
        if (string.IsNullOrWhiteSpace(file))
            return false;

        try
        {
            string root = Path.GetFullPath(GetCustomContentPath(category))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(file);
            string parent = Path.GetDirectoryName(fullPath);

            System.StringComparison comparison =
                Path.DirectorySeparatorChar == '\\'
                    ? System.StringComparison.OrdinalIgnoreCase
                    : System.StringComparison.Ordinal;

            return !string.IsNullOrEmpty(parent) &&
                string.Equals(
                    parent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    root,
                    comparison
                ) &&
                string.Equals(Path.GetExtension(fullPath), ".config", System.StringComparison.OrdinalIgnoreCase);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Invalid custom-content save path: " + exception.Message);
            return false;
        }
    }

    public bool SaveCustomMapFile(CustomMapSave map)
    {
        if (map == null || !IsManagedCustomContentFile(map.SavePath, "maps"))
            return false;

        return TryWriteSaveFile(
            map.SavePath,
            Encrypt(JsonUtility.ToJson(map)),
            "Custom map"
        );
    }

    public bool SaveCustomLevelFile(CustomLevelSave level)
    {
        if (level == null || !IsManagedCustomContentFile(level.SavePath, "levels"))
            return false;

        return TryWriteSaveFile(
            level.SavePath,
            Encrypt(JsonUtility.ToJson(level)),
            "Custom level"
        );
    }

    private bool DeleteManagedCustomContentFile(
        string file,
        string category,
        string context)
    {
        if (!IsManagedCustomContentFile(file, category))
            return false;

        string legacyFile = Path.ChangeExtension(
            file,
            FixedInfo.FileExtension
        );
        // Remove backups first and the canonical file last. If deletion fails,
        // at least one primary copy remains available for recovery.
        string[] candidates =
        {
            file + ".bak",
            legacyFile + ".bak",
            legacyFile,
            file
        };

        try
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                    File.Delete(candidates[i]);
            }

            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not delete " + context +
                " '" + file + "': " + exception.Message
            );
            return false;
        }
    }

    public string GetCustomMapReference(CustomMapSave map)
    {
        if (map == null || string.IsNullOrWhiteSpace(map.SavePath))
            return string.Empty;

        string mapFileName = Path.GetFileName(map.SavePath);
        if (string.IsNullOrEmpty(mapFileName))
            return string.Empty;

        List<CustomLevelSave> levels = LoadCustomLevelFileInternal(false);
        if (levels == null)
            return string.Empty;

        for (int i = 0; i < levels.Count; i++)
        {
            CustomLevelSave level = levels[i];
            if (level == null ||
                level.mapTypes == null ||
                level.customMapFiles == null)
            {
                continue;
            }

            for (int slot = 0; slot < level.mapTypes.Count; slot++)
            {
                if (level.mapTypes[slot] != MapType.CustomYard)
                    continue;

                string referencedFile =
                    level.customMapFiles != null &&
                    slot < level.customMapFiles.Count
                        ? Path.GetFileName(level.customMapFiles[slot])
                        : string.Empty;

                // Legacy levels did not store the selected custom-map filename.
                // Treat an unresolved custom-map slot conservatively: until the
                // level is opened and saved with an explicit reference, any map
                // could be the one it depends on, so do not allow deletion.
                if (string.IsNullOrWhiteSpace(referencedFile) ||
                    string.Equals(
                        referencedFile,
                        mapFileName,
                        System.StringComparison.OrdinalIgnoreCase
                    ))
                {
                    return string.IsNullOrWhiteSpace(level.LvName)
                        ? "a custom level"
                        : level.LvName;
                }
            }
        }

        return string.Empty;
    }

    public bool DeleteCustomMapFile(CustomMapSave map)
    {
        if (map == null)
            return false;

        string referencingLevel = GetCustomMapReference(map);
        if (!string.IsNullOrEmpty(referencingLevel))
        {
            Debug.LogWarning(
                "[GameManager] Cannot delete custom map '" +
                map.MapName + "' because custom level '" +
                referencingLevel + "' references it."
            );
            return false;
        }

        return DeleteManagedCustomContentFile(
            map.SavePath,
            "maps",
            "custom map"
        );
    }

    public bool DeleteCustomLevelFile(CustomLevelSave level)
    {
        return level != null &&
            DeleteManagedCustomContentFile(
                level.SavePath,
                "levels",
                "custom level"
            );
    }

    public List<CustomMapSave> LoadCustomMapFile()
    {
        return LoadCustomMapFileInternal(true);
    }

    public List<CustomMapSave> LoadCustomMapFile(bool createDefault)
    {
        return LoadCustomMapFileInternal(createDefault);
    }

    private List<CustomMapSave> LoadCustomMapFileInternal(bool createDefault)
    {
        List<CustomMapSave> list =
            new List<CustomMapSave>();

        string path =
            GetCustomContentPath("maps");

        string[] files;
        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            List<string> discoveredFiles =
                new List<string>(Directory.GetFiles(path, "*.config"));
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*.config.bak")
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension)
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension + ".bak")
            );
            files = discoveredFiles.ToArray();
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[GameManager] Could not enumerate custom maps in '" + path + "': " + exception.Message);
            return list;
        }

        HashSet<string> loadedCanonicalPaths =
            new HashSet<string>();

        foreach (string file in files)
        {
            if (!File.Exists(file))
                continue;

            bool isBackupFile = file.EndsWith(
                ".bak",
                System.StringComparison.OrdinalIgnoreCase
            );
            string sourcePath = isBackupFile
                ? file.Substring(0, file.Length - ".bak".Length)
                : file;
            bool isLegacyFile = sourcePath.EndsWith(
                FixedInfo.FileExtension,
                System.StringComparison.OrdinalIgnoreCase
            );
            string canonicalPath = isLegacyFile
                ? Path.ChangeExtension(sourcePath, ".config")
                : sourcePath;

            // Prefer a valid canonical file; a corrupt current file can recover from backup or legacy data.
            if ((isBackupFile || isLegacyFile) &&
                loadedCanonicalPaths.Contains(canonicalPath))
            {
                continue;
            }

            try
            {
                if (MyTool.TryParseJson<CustomMapSave>(
                    Decrypt(File.ReadAllText(file)),
                    out var map) && map != null)
                {
                    // A JSON object with no map fields is parseable but cannot
                    // represent a usable map. Skip it so backup/legacy files
                    // remain eligible for recovery.
                    if (map.HorizontalNum <= 0 || map.VerticalNum <= 0)
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring custom map candidate with invalid dimensions: " +
                            file
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(map.MapName))
                        map.MapName = Path.GetFileNameWithoutExtension(canonicalPath);

                    if (map.tileTypes == null)
                        map.tileTypes = new List<TileType>();

                    map.SavePath = canonicalPath;
                    loadedCanonicalPaths.Add(canonicalPath);

                    if (isLegacyFile || isBackupFile)
                    {
                        SaveCustomMapFile(map);
                        Debug.Log(
                            "[GameManager] Recovered custom map from " +
                            (isLegacyFile
                                ? (isBackupFile ? "legacy backup: " : "legacy file: ")
                                : "backup file: ") +
                            Path.GetFileName(file)
                        );
                    }

                    list.Add(map);
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Skipping unreadable custom map '" + file + "': " + exception.Message);
            }
        }

        if (list.Count == 0 && createDefault)
        {
            try
            {
                CreateNewCustomMap();
                return LoadCustomMapFileInternal(false);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not create the default custom map: " + exception.Message);
            }
        }

        return list;
    }

    public void CreateNewCustomMap()
    {
        string path =
            GetCustomContentPath("maps");

        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not create the custom maps directory: " +
                exception.Message
            );
            return;
        }

        CustomMapSave map =
            new CustomMapSave
            {
                MapBrief =
                    "Un nuevo mapa personalizado",

                mapType =
                    MapType.CustomYard,

                VerticalNum = 5,
                HorizontalNum = 9,
                MapName = "newmap"
            };

        for (int i = 0; i < 45; i++)
        {
            map.tileTypes.Add(
                TileType.Grass
            );
        }

        int n = 0;
        string name = map.MapName;

        while (File.Exists(Path.Combine(path, name + ".config")) ||
            File.Exists(Path.Combine(path, name + ".config.bak")) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension)) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension + ".bak")))
        {
            n++;
            name = "newmap" + n;
        }
        map.MapName = name;

        TryWriteSaveFile(
            Path.Combine(path, name + ".config"),
            Encrypt(JsonUtility.ToJson(map)),
            "Default custom map"
        );
    }

    public List<CustomLevelSave> LoadCustomLevelFile()
    {
        return LoadCustomLevelFileInternal(true);
    }

    private List<CustomLevelSave> LoadCustomLevelFileInternal(bool createDefault)
    {
        List<CustomLevelSave> list =
            new List<CustomLevelSave>();

        string path =
            GetCustomContentPath("levels");

        string[] files;
        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            List<string> discoveredFiles =
                new List<string>(Directory.GetFiles(path, "*.config"));
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*.config.bak")
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension)
            );
            discoveredFiles.AddRange(
                Directory.GetFiles(path, "*" + FixedInfo.FileExtension + ".bak")
            );
            files = discoveredFiles.ToArray();
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[GameManager] Could not enumerate custom levels in '" + path + "': " + exception.Message);
            return list;
        }

        HashSet<string> loadedCanonicalPaths =
            new HashSet<string>();

        foreach (string file in files)
        {
            if (!File.Exists(file))
                continue;

            bool isBackupFile = file.EndsWith(
                ".bak",
                System.StringComparison.OrdinalIgnoreCase
            );
            string sourcePath = isBackupFile
                ? file.Substring(0, file.Length - ".bak".Length)
                : file;
            bool isLegacyFile = sourcePath.EndsWith(
                FixedInfo.FileExtension,
                System.StringComparison.OrdinalIgnoreCase
            );
            string canonicalPath = isLegacyFile
                ? Path.ChangeExtension(sourcePath, ".config")
                : sourcePath;

            // Prefer a valid canonical file; a corrupt current file can recover from backup or legacy data.
            if ((isBackupFile || isLegacyFile) &&
                loadedCanonicalPaths.Contains(canonicalPath))
            {
                continue;
            }

            try
            {
                if (MyTool.TryParseJson<CustomLevelSave>(
                    Decrypt(File.ReadAllText(file)),
                    out var level) && level != null)
                {
                    // Do not let an empty JSON object mask a recoverable backup.
                    if (string.IsNullOrWhiteSpace(level.LvName) &&
                        (level.mapTypes == null || level.mapTypes.Count == 0))
                    {
                        Debug.LogWarning(
                            "[GameManager] Ignoring empty custom level candidate: " +
                            file
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(level.LvName))
                        level.LvName = Path.GetFileNameWithoutExtension(canonicalPath);

                    if (level.mapTypes == null)
                        level.mapTypes = new List<MapType>();

                    level.SavePath = canonicalPath;
                    loadedCanonicalPaths.Add(canonicalPath);

                    if (isLegacyFile || isBackupFile)
                    {
                        SaveCustomLevelFile(level);
                        Debug.Log(
                            "[GameManager] Recovered custom level from " +
                            (isLegacyFile
                                ? (isBackupFile ? "legacy backup: " : "legacy file: ")
                                : "backup file: ") +
                            Path.GetFileName(file)
                        );
                    }

                    list.Add(level);
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Skipping unreadable custom level '" + file + "': " + exception.Message);
            }
        }

        if (list.Count == 0 && createDefault)
        {
            try
            {
                CreateNewCustomLv();
                return LoadCustomLevelFileInternal(false);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not create the default custom level: " + exception.Message);
            }
        }

        return list;
    }

    public void CreateNewCustomLv()
    {
        string path =
            GetCustomContentPath("levels");

        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                "[GameManager] Could not create the custom levels directory: " +
                exception.Message
            );
            return;
        }

        CustomLevelSave level =
            new CustomLevelSave
            {
                LvBrief =
                    "Un nuevo nivel personalizado",

                lVType =
                    LVType.Normal,

                series =
                    MapSeries.Yard,

                mapTypes =
                    new List<MapType>
                    {
                        MapType.FrontYard
                    },

                customMapFiles = new List<string>
                {
                    string.Empty
                },

                LvName = "newlv"
            };

        int n = 0;
        string name = level.LvName;

        while (File.Exists(Path.Combine(path, name + ".config")) ||
            File.Exists(Path.Combine(path, name + ".config.bak")) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension)) ||
            File.Exists(Path.Combine(path, name + FixedInfo.FileExtension + ".bak")))
        {
            n++;
            name = "newlv" + n;
        }
        level.LvName = name;

        TryWriteSaveFile(
            Path.Combine(path, name + ".config"),
            Encrypt(JsonUtility.ToJson(level)),
            "Default custom level"
        );
    }
}
