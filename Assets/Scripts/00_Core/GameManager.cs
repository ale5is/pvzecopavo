using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using UnityEngine;

public partial class GameManager : MonoBehaviour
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

    private bool TryWriteSaveFile(string path, string contents, string context)
    {
        return ProfileStorageService.TryWriteFile(path, contents, context);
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

}
