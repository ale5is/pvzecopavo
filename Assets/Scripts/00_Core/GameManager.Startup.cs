using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using StartScene;
using UnityEngine;

public partial class GameManager
{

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
            StatsRecorder.EnsureStatsCapacity();

            if (AcvmentManager.Instance != null)
                AcvmentManager.Instance.LoadAcvSave();

            return;
        }

        StatsAcvSave = StatsAndAchievementStore.Load(lastSavePath, SavePath, keyChars);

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
}
