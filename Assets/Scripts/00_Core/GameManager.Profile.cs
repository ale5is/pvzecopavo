using System;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using StartScene;
using UnityEngine;

public partial class GameManager
{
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
        return ProfileStorageService.ResolveSavedProfilePath(
            savedPath,
            IsWindowsPlayer,
            GetLegacyWindowsInstallRoot(),
            SavePath);
    }

    public static string Encrypt(string data)
    {
        return ProfileStorageService.Encrypt(data, keyChars);
    }

    public static string Decrypt(string data)
    {
        return ProfileStorageService.Decrypt(data, keyChars);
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

        StatsAndAchievementStore.Save(lastSavePath, SavePath, StatsAcvSave, keyChars);
    }

    private bool IsValidProfileDirectory(string path)
    {
        return ProfileStorageService.IsValidProfileDirectory(path, SavePath);
    }
}
