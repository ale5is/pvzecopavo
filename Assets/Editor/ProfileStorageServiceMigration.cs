using System;
using System.IO;
using System.Text;
using SaveClass;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates the profile-storage boundary with real temporary files. It does not
/// mutate scenes, user saves, or the persistent project data directory.
/// </summary>
public static class ProfileStorageServiceMigration
{
    private static readonly string SummaryPath = Path.GetFullPath(Path.Combine(
        Application.dataPath, "..", "AuditReports", "UnityEditor", "ProfileStorageService-migration-summary.md"));

    public static void ValidateCurrentProject()
    {
        ValidateFacadeSource();
        ValidateFilesystemRoundTrips();
        Directory.CreateDirectory(Path.GetDirectoryName(SummaryPath));
        File.WriteAllText(SummaryPath,
            "# Profile storage service extraction\n\n" +
            "- `ProfileStorageService` owns encrypted profile serialization, managed-directory validation, atomic writes, backup recovery and legacy filename migration.\n" +
            "- `GameManager` retains its existing public profile APIs as compatibility facades and continues to own active profile selection and startup lifecycle.\n" +
            "- Existing `GameManager.Encrypt`, `Decrypt`, `PlayerSaveFileName`, and generic save-write entry points remain source-compatible.\n" +
            "- Real temporary-filesystem validation: canonical save/read, backup recovery, legacy filename recovery, path-boundary rejection and encryption round-trip: PASS.\n" +
            "- Temporary test files are removed after validation; no user profile or project save data is touched.\n",
            new UTF8Encoding(false));

        Debug.Log("ProfileStorageService integration validation: PASS (filesystem round-trips, recovery and path ownership).");
    }

    private static void ValidateFacadeSource()
    {
        string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.cs"));
        string source = File.ReadAllText(sourcePath) + File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(sourcePath), "GameManager.Profile.cs"));
        Require(source.Contains("return ProfileStorageService.TryWriteFile(path, contents, context);"),
            "GameManager generic save facade no longer delegates to ProfileStorageService.");
        Require(source.Contains("ProfileStorageService.SaveUserProfile(save, profileDirectory, SavePath, keyChars)"),
            "GameManager.SaveUserProfile no longer delegates to ProfileStorageService.");
        Require(source.Contains("ProfileStorageService.TryReadUserProfile(profileDirectory, SavePath, keyChars, out save)"),
            "GameManager.TryReadUserProfile no longer delegates to ProfileStorageService.");
        Require(source.Contains("ProfileStorageService.Encrypt(data, keyChars)"),
            "GameManager.Encrypt compatibility facade is missing.");
        Require(source.Contains("ProfileStorageService.Decrypt(data, keyChars)"),
            "GameManager.Decrypt compatibility facade is missing.");
    }

    private static void ValidateFilesystemRoundTrips()
    {
        string root = Path.Combine(Path.GetTempPath(), "PvZProfileStorageAudit-" + Guid.NewGuid().ToString("N"));
        string saveRoot = Path.Combine(root, "saves");
        string profileDirectory = Path.Combine(saveRoot, "profile");
        string outsideDirectory = Path.Combine(root, "outside");
        Directory.CreateDirectory(profileDirectory);
        Directory.CreateDirectory(outsideDirectory);

        try
        {
            UserSave primary = new UserSave { playerName = "ProfileStoragePrimary" };
            Require(ProfileStorageService.SaveUserProfile(primary, profileDirectory, saveRoot, GameManager.keyChars),
                "Canonical profile save failed.");
            Require(ProfileStorageService.TryReadUserProfile(profileDirectory, saveRoot, GameManager.keyChars, out UserSave loaded) &&
                loaded != null && loaded.playerName == primary.playerName,
                "Canonical profile read did not preserve the profile name.");

            string canonical = Path.Combine(profileDirectory, ProfileStorageService.PlayerSaveFileName);
            UserSave backup = new UserSave { playerName = "ProfileStorageBackupRecovery" };
            File.WriteAllText(canonical + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(backup), GameManager.keyChars));
            File.WriteAllText(canonical, "not-json");
            Require(ProfileStorageService.TryReadUserProfile(profileDirectory, saveRoot, GameManager.keyChars, out loaded) &&
                loaded != null && loaded.playerName == backup.playerName,
                "Backup profile recovery failed.");
            Require(File.Exists(canonical), "Backup recovery did not restore the canonical profile file.");

            UserSave legacy = new UserSave { playerName = "ProfileStorageLegacyRecovery" };
            File.Delete(canonical);
            File.WriteAllText(Path.Combine(profileDirectory, FixedInfo.PlayerInfoName),
                ProfileStorageService.Encrypt(JsonUtility.ToJson(legacy), GameManager.keyChars));
            Require(ProfileStorageService.TryReadUserProfile(profileDirectory, saveRoot, GameManager.keyChars, out loaded) &&
                loaded != null && loaded.playerName == legacy.playerName,
                "Legacy profile filename recovery failed.");
            Require(File.Exists(canonical), "Legacy recovery did not migrate to the canonical filename.");

            Require(ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot),
                "Managed profile directory was rejected.");
            Require(!ProfileStorageService.IsValidProfileDirectory(outsideDirectory, saveRoot),
                "Profile storage accepted a directory outside the managed save root.");
            Require(!ProfileStorageService.SaveUserProfile(new UserSave(), outsideDirectory, saveRoot, GameManager.keyChars),
                "Profile storage wrote a profile outside the managed save root.");
            Require(ProfileStorageService.IsCurrentProfileDirectory(profileDirectory, profileDirectory, saveRoot),
                "Current profile path comparison failed.");

            string legacyRoot = Path.Combine(root, "legacy-install");
            string legacySaveRoot = Path.Combine(legacyRoot, "saves");
            string legacyProfile = Path.Combine(legacySaveRoot, "legacy-player");
            string migratedProfile = Path.Combine(saveRoot, "legacy-player");
            Directory.CreateDirectory(legacyProfile);
            Directory.CreateDirectory(migratedProfile);
            Require(ProfileStorageService.ResolveSavedProfilePath(profileDirectory, false, legacyRoot, saveRoot) ==
                Path.GetFullPath(profileDirectory), "Existing managed profile path was not preserved.");
            Require(ProfileStorageService.ResolveSavedProfilePath(Path.Combine(legacyProfile, ""), true, legacyRoot, saveRoot) ==
                Path.GetFullPath(migratedProfile), "Legacy Windows profile path did not map to the migrated save root.");
            Require(ProfileStorageService.ResolveSavedProfilePath(Path.Combine(root, "outside", "legacy-player"), true, legacyRoot, saveRoot) ==
                string.Empty, "Legacy Windows profile resolver accepted a path outside the legacy saves root.");
            Require(ProfileStorageService.ResolveSavedProfilePath(Path.Combine(legacyProfile, ""), false, legacyRoot, saveRoot) ==
                string.Empty, "Non-Windows profile resolver accepted a legacy install path.");

            const string encryptionProbe = "Pavo profile storage round-trip ✓";
            Require(ProfileStorageService.Decrypt(
                ProfileStorageService.Encrypt(encryptionProbe, GameManager.keyChars), GameManager.keyChars) == encryptionProbe,
                "Profile encryption/decryption round-trip failed.");
            Require(!File.Exists(canonical + ".tmp") && !File.Exists(canonical + ".bak"),
                "Profile recovery left temporary or backup files behind.");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
