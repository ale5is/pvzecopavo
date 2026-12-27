using System;
using System.IO;
using System.Text;
using SaveClass;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates statistics/achievement persistence with isolated temporary files.
/// It never reads or writes the project's user saves directory.
/// </summary>
public static class StatsAndAchievementStoreMigration
{
    private static readonly string SummaryPath = Path.GetFullPath(Path.Combine(
        Application.dataPath, "..", "AuditReports", "UnityEditor", "StatsAndAchievementStore-migration-summary.md"));

    public static void ValidateCurrentProject()
    {
        ValidateFacadeSource();
        ValidateFilesystemRecovery();

        Directory.CreateDirectory(Path.GetDirectoryName(SummaryPath));
        File.WriteAllText(SummaryPath,
            "# Statistics and achievement store extraction\n\n" +
            "- `StatsAndAchievementStore` owns encrypted statistics/achievement reads, canonical/backup/legacy recovery, empty-file rejection and canonical writes through the shared profile writer. Its v2 marker stores SHA-256 hashes of the legacy and canonical snapshots: unchanged legacy data is only a safe fallback when both hashes match, and a changed legacy main file is treated as a downgrade save.\n" +
            "- `GameManager` retains profile lifecycle, statistics-capacity initialization, achievement loading/awarding and its public `SaveSAInfo` facade.\n" +
            "- Real temporary-filesystem validation covers canonical round-trip, backup recovery, changed legacy main/backup fallback after corrupt canonical candidates with timestamp ordering, unchanged matching legacy-snapshot fallback, legacy `SAinfo.smf` migration, marker-protected cleanup when the legacy backup is locked, stale-backup resurrection prevention after newer canonical saves, hash-detected downgrade-save/upgrade recovery, empty-candidate fallback, all-empty fallback, invalid path rejection and null-save rejection: PASS.\n" +
            "- All test files are removed after validation; no user profile or project save data is touched.\n",
            new UTF8Encoding(false));

        Debug.Log("StatsAndAchievementStore integration validation: PASS (filesystem round-trips, recovery and path ownership).");
    }

    private static void ValidateFacadeSource()
    {
        string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.cs"));
        string startupPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.Startup.cs"));
        string source = File.ReadAllText(sourcePath) + File.ReadAllText(startupPath) + File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(sourcePath), "GameManager.Profile.cs"));
        Require(source.Contains("StatsAndAchievementStore.Load(lastSavePath, SavePath, keyChars)"),
            "GameManager no longer delegates statistics loading to StatsAndAchievementStore.");
        Require(source.Contains("StatsAndAchievementStore.Save(lastSavePath, SavePath, StatsAcvSave, keyChars)"),
            "GameManager.SaveSAInfo no longer delegates statistics persistence to StatsAndAchievementStore.");
        Require(source.Contains("StatsRecorder.EnsureStatsCapacity();"),
            "GameManager no longer initializes statistics capacity after loading.");
        Require(source.Contains("AcvmentManager.Instance.LoadAcvSave();"),
            "GameManager no longer applies achievement presentation after loading.");
        Require(source.Contains("AcvmentManager.Instance.GetAchievement("),
            "GameManager no longer awards the unlocked-plant achievement after loading.");
    }

    private static void ValidateFilesystemRecovery()
    {
        string root = Path.Combine(Path.GetTempPath(), "PvZStatsStoreAudit-" + Guid.NewGuid().ToString("N"));
        string saveRoot = Path.Combine(root, "saves");
        string profileDirectory = Path.Combine(saveRoot, "profile");
        string outsideDirectory = Path.Combine(root, "outside");
        Directory.CreateDirectory(profileDirectory);
        Directory.CreateDirectory(outsideDirectory);

        try
        {
            StatsAndAcvSave primary = CreateStats(3, 7);
            Require(StatsAndAchievementStore.Save(profileDirectory, saveRoot, primary, GameManager.keyChars),
                "Canonical statistics save failed.");
            StatsAndAcvSave loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 3, 7), "Canonical statistics load did not preserve values.");

            string canonical = Path.Combine(profileDirectory, StatsAndAchievementStore.StatsSaveFileName);
            string legacyFile = Path.Combine(profileDirectory, FixedInfo.SAAInfo);
            string legacyBackupPath = legacyFile + ".bak";
            string legacyBackupMarker = Path.Combine(
                profileDirectory,
                StatsAndAchievementStore.LegacyBackupMigrationMarkerFileName);
            StatsAndAcvSave backup = CreateStats(5, 11);
            File.WriteAllText(canonical + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(backup), GameManager.keyChars));
            File.WriteAllText(canonical, "not-json");
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 5, 11), "Backup statistics recovery failed.");
            Require(HasStats(ReadStats(canonical), 5, 11), "Backup recovery did not restore the canonical statistics file.");

            StatsAndAcvSave legacyFallback = CreateStats(9, 13);
            File.WriteAllText(canonical, "not-json");
            File.WriteAllText(canonical + ".bak", "not-json");
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(legacyFallback), GameManager.keyChars));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 9, 13), "Corrupt canonical and backup did not fall back to legacy statistics.");
            Require(HasStats(ReadStats(canonical), 9, 13), "Legacy fallback did not restore the canonical statistics file.");
            Require(File.Exists(legacyBackupMarker),
                "Legacy fallback did not mark its superseded backup.");
            File.Delete(legacyBackupMarker);
            if (File.Exists(legacyBackupMarker + ".bak"))
                File.Delete(legacyBackupMarker + ".bak");

            StatsAndAcvSave legacy = CreateStats(13, 17);
            File.Delete(canonical);
            File.Delete(legacyFile);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(legacy), GameManager.keyChars));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(CreateStats(99, 101)), GameManager.keyChars));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 13, 17), "Legacy statistics filename recovery failed.");
            Require(HasStats(ReadStats(canonical), 13, 17), "Legacy statistics recovery did not migrate the canonical file.");
            Require(File.Exists(legacyBackupMarker),
                "Legacy main-file migration did not mark its superseded backup.");
            Require(File.ReadAllText(legacyBackupMarker).StartsWith("v2|", StringComparison.Ordinal),
                "Legacy migration marker did not store both legacy and canonical content hashes.");
            Require(!File.Exists(legacyBackupPath),
                "Legacy main-file migration did not retire its superseded backup.");
            Require(File.Exists(legacyFile),
                "Legacy main-file migration unexpectedly removed the backward-compatible source file.");

            File.Copy(legacyBackupMarker, legacyBackupMarker + ".bak", true);
            File.Delete(legacyBackupMarker);

            File.WriteAllText(canonical, "not-json");
            File.WriteAllText(canonical + ".bak", "not-json");
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 13, 17),
                "Marker-backup recovery did not preserve the matching legacy snapshot.");
            Require(HasStats(ReadStats(canonical), 13, 17),
                "Unchanged legacy statistics did not restore the canonical snapshot.");
            Require(File.Exists(legacyBackupMarker),
                "Statistics marker was not restored after reading its backup.");

            StatsAndAcvSave changedLegacyBackup = CreateStats(15, 16);
            DateTime v2MarkerTime = File.GetLastWriteTimeUtc(legacyBackupMarker);
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(changedLegacyBackup), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyBackupPath, v2MarkerTime.AddSeconds(2));
            File.SetLastWriteTimeUtc(legacyFile, v2MarkerTime.AddSeconds(-1));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 15, 16),
                "New legacy backup created by a downgraded app was ignored by marker v2.");

            File.Copy(legacyBackupMarker, legacyBackupMarker + ".bak", true);
            DateTime validMarkerBackupTime = DateTime.UtcNow.AddSeconds(-5);
            File.SetLastWriteTimeUtc(legacyBackupMarker + ".bak", validMarkerBackupTime);
            File.WriteAllText(legacyBackupMarker, "corrupt marker");
            File.SetLastWriteTimeUtc(legacyBackupMarker, validMarkerBackupTime.AddSeconds(2));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(CreateStats(18, 20)), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyBackupPath, validMarkerBackupTime.AddSeconds(1));
            File.SetLastWriteTimeUtc(legacyFile, validMarkerBackupTime.AddSeconds(-1));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 18, 20),
                "A corrupt newer marker hid a valid older marker backup from downgrade recovery.");
            Require(File.ReadAllText(legacyBackupMarker).StartsWith("v2|", StringComparison.Ordinal),
                "Valid marker backup was not restored before replacing the corrupt primary.");

            StatsAndAcvSave newerLegacyMain = CreateStats(21, 23);
            DateTime staleBackupTime = DateTime.UtcNow.AddSeconds(-4);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(newerLegacyMain), GameManager.keyChars));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(CreateStats(18, 20)), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyFile, staleBackupTime.AddSeconds(-1));
            File.SetLastWriteTimeUtc(legacyBackupPath, staleBackupTime.AddSeconds(1));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 21, 23),
                "A stale legacy backup matching the migration baseline overrode a changed legacy main file.");

            StatsAndAcvSave changedBackupWithTimestampTie = CreateStats(24, 25);
            DateTime markerTimestampTie = File.GetLastWriteTimeUtc(legacyBackupMarker);
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(changedBackupWithTimestampTie), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyBackupPath, markerTimestampTie);
            File.SetLastWriteTimeUtc(legacyFile, markerTimestampTie.AddSeconds(-5));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 24, 25),
                "A changed legacy backup with a marker timestamp tie was ignored.");

            StatsAndAcvSave tiedLegacyMain = CreateStats(26, 27);
            StatsAndAcvSave tiedLegacyBackup = CreateStats(28, 29);
            DateTime candidateTimestampTie = DateTime.UtcNow.AddSeconds(-3);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(tiedLegacyMain), GameManager.keyChars));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(tiedLegacyBackup), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyFile, candidateTimestampTie);
            File.SetLastWriteTimeUtc(legacyBackupPath, candidateTimestampTie);
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 26, 27),
                "Legacy main did not win an equal-timestamp tie when both legacy candidates changed.");

            StatsAndAcvSave olderChangedMain = CreateStats(30, 31);
            StatsAndAcvSave newerChangedBackup = CreateStats(32, 33);
            DateTime mainCandidateTime = DateTime.UtcNow.AddSeconds(-5);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(olderChangedMain), GameManager.keyChars));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(newerChangedBackup), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyFile, mainCandidateTime);
            File.SetLastWriteTimeUtc(legacyBackupPath, mainCandidateTime.AddSeconds(3));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 32, 33),
                "A strictly newer changed legacy backup did not win when both legacy candidates changed.");

            StatsAndAcvSave validMainFallback = CreateStats(34, 35);
            DateTime corruptBackupTime = DateTime.UtcNow.AddSeconds(-2);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(validMainFallback), GameManager.keyChars));
            File.WriteAllText(legacyBackupPath, "corrupt legacy backup");
            File.SetLastWriteTimeUtc(legacyFile, corruptBackupTime.AddSeconds(-3));
            File.SetLastWriteTimeUtc(legacyBackupPath, corruptBackupTime);
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 34, 35),
                "A corrupt preferred legacy backup prevented fallback to the changed valid legacy main file.");

            StatsAndAcvSave changedBackupWithoutMain = CreateStats(36, 37);
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(changedBackupWithoutMain), GameManager.keyChars));
            File.Delete(legacyFile);
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 36, 37),
                "A changed legacy backup was not recovered when the legacy main file was missing.");

            StatsAndAcvSave changedLegacy = CreateStats(17, 19);
            StatsAndAcvSave newerCanonical = CreateStats(23, 29);
            File.Copy(legacyBackupMarker, legacyBackupMarker + ".bak", true);
            File.Delete(legacyBackupMarker);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(changedLegacy), GameManager.keyChars));
            Require(StatsAndAchievementStore.Save(
                profileDirectory, saveRoot, newerCanonical, GameManager.keyChars),
                "Canonical save with only a migration-marker backup failed.");
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(changedLegacy), GameManager.keyChars));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 17, 19),
                "Save discarded the migration baseline when only the marker backup existed.");

            StatsAndAcvSave legacyBackup = CreateStats(29, 31);
            File.Delete(canonical);
            File.Delete(legacyFile);
            File.Delete(legacyBackupMarker);
            if (File.Exists(legacyBackupMarker + ".bak"))
                File.Delete(legacyBackupMarker + ".bak");
            File.WriteAllText(canonical,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(new StatsAndAcvSave()), GameManager.keyChars));
            File.WriteAllText(canonical + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(new StatsAndAcvSave()), GameManager.keyChars));
            File.WriteAllText(legacyFile + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(legacyBackup), GameManager.keyChars));
            bool legacyBackupRemainedWhileLocked;
            using (FileStream legacyBackupLock = new FileStream(
                legacyBackupPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
                Require(HasStats(loaded, 29, 31), "Legacy statistics backup recovery failed.");
                Require(HasStats(ReadStats(canonical), 29, 31), "Legacy statistics backup did not migrate the canonical file.");
                Require(File.Exists(legacyBackupMarker),
                    "Legacy backup migration marker was not written before cleanup.");
                legacyBackupRemainedWhileLocked = File.Exists(legacyBackupPath);
            }

            // Windows blocks deletion while the stream is open; Unix may unlink
            // the file anyway. Recreate it when needed so both platforms exercise
            // the persistent marker's stale-backup suppression behavior.
            if (!legacyBackupRemainedWhileLocked)
            {
                File.WriteAllText(legacyBackupPath,
                    ProfileStorageService.Encrypt(JsonUtility.ToJson(legacyBackup), GameManager.keyChars));
            }

            StatsAndAcvSave newer = CreateStats(37, 41);
            Require(StatsAndAchievementStore.Save(profileDirectory, saveRoot, newer, GameManager.keyChars),
                "Newer statistics save after legacy migration failed.");
            File.WriteAllText(canonical, "not-json");
            File.WriteAllText(canonical + ".bak", "not-json");
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(loaded != null && loaded.OtherStats != null && loaded.OtherStats.Count == 0 &&
                loaded.OverAcvNum != null && loaded.OverAcvNum.Count == 0,
                "Marker-protected legacy statistics backup resurrected stale values after canonical corruption.");

            StatsAndAcvSave downgraded = CreateStats(43, 47);
            File.WriteAllText(canonical,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(newer), GameManager.keyChars));
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(downgraded), GameManager.keyChars));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 43, 47),
                "Statistics written by an older version were ignored after upgrading again.");
            Require(HasStats(ReadStats(canonical), 43, 47),
                "Upgrade did not migrate newer legacy statistics back to the canonical file.");

            StatsAndAcvSave oldMarkerBackup = CreateStats(53, 59);
            File.Delete(canonical);
            if (File.Exists(canonical + ".bak"))
                File.Delete(canonical + ".bak");
            File.Delete(legacyFile);
            File.Delete(legacyBackupMarker);
            if (File.Exists(legacyBackupMarker + ".bak"))
                File.Delete(legacyBackupMarker + ".bak");
            File.WriteAllText(legacyBackupMarker, "migrated");
            File.SetLastWriteTimeUtc(legacyBackupMarker, DateTime.UtcNow.AddSeconds(-2));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(oldMarkerBackup), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyBackupPath, DateTime.UtcNow);
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 53, 59),
                "Newer legacy backup written by an older version was ignored during marker upgrade.");

            StatsAndAcvSave olderLegacyMain = CreateStats(61, 67);
            StatsAndAcvSave newerLegacyBackup = CreateStats(71, 73);
            File.Delete(canonical);
            if (File.Exists(canonical + ".bak"))
                File.Delete(canonical + ".bak");
            File.Delete(legacyFile);
            File.Delete(legacyBackupPath);
            File.Delete(legacyBackupMarker);
            if (File.Exists(legacyBackupMarker + ".bak"))
                File.Delete(legacyBackupMarker + ".bak");
            DateTime oldMarkerTime = DateTime.UtcNow.AddSeconds(-5);
            File.WriteAllText(legacyBackupMarker, "migrated");
            File.SetLastWriteTimeUtc(legacyBackupMarker, oldMarkerTime);
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(olderLegacyMain), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyFile, oldMarkerTime.AddSeconds(1));
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(newerLegacyBackup), GameManager.keyChars));
            File.SetLastWriteTimeUtc(legacyBackupPath, oldMarkerTime.AddSeconds(2));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 71, 73),
                "Older legacy main file won over a newer legacy backup after downgrade.");

            StatsAndAcvSave empty = new StatsAndAcvSave();
            StatsAndAcvSave populatedBackup = CreateStats(19, 23);
            File.Delete(legacyBackupMarker);
            if (File.Exists(legacyBackupMarker + ".bak"))
                File.Delete(legacyBackupMarker + ".bak");
            File.WriteAllText(legacyBackupPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(empty), GameManager.keyChars));
            File.WriteAllText(canonical,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(empty), GameManager.keyChars));
            File.WriteAllText(canonical + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(populatedBackup), GameManager.keyChars));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(HasStats(loaded, 19, 23), "Empty canonical statistics did not fall back to the populated backup.");

            File.WriteAllText(canonical,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(empty), GameManager.keyChars));
            File.WriteAllText(canonical + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(empty), GameManager.keyChars));
            File.WriteAllText(legacyFile,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(empty), GameManager.keyChars));
            File.WriteAllText(legacyFile + ".bak",
                ProfileStorageService.Encrypt(JsonUtility.ToJson(empty), GameManager.keyChars));
            loaded = StatsAndAchievementStore.Load(profileDirectory, saveRoot, GameManager.keyChars);
            Require(loaded != null && loaded.OtherStats != null && loaded.OtherStats.Count == 0 &&
                loaded.OverAcvNum != null && loaded.OverAcvNum.Count == 0,
                "All-empty statistics candidates did not return an empty save.");
            Require(StatsAndAchievementStore.Save(profileDirectory, saveRoot, primary, GameManager.keyChars),
                "Canonical statistics save after empty-candidate recovery failed.");

            Require(!StatsAndAchievementStore.Save(outsideDirectory, saveRoot, primary, GameManager.keyChars),
                "Statistics store wrote outside the managed profile root.");
            Require(StatsAndAchievementStore.Load(outsideDirectory, saveRoot, GameManager.keyChars).OtherStats.Count == 0,
                "Statistics store loaded data from outside the managed profile root.");
            Require(!StatsAndAchievementStore.Save(profileDirectory, saveRoot, null, GameManager.keyChars),
                "Statistics store accepted a null save object.");
            Require(!File.Exists(canonical + ".tmp") && !File.Exists(canonical + ".bak"),
                "Statistics recovery left temporary or backup files behind.");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    private static StatsAndAcvSave CreateStats(int otherStatsValue, int achievementValue)
    {
        return new StatsAndAcvSave
        {
            OtherStats = new System.Collections.Generic.List<int> { otherStatsValue },
            OverAcvNum = new System.Collections.Generic.List<int> { achievementValue }
        };
    }

    private static StatsAndAcvSave ReadStats(string path)
    {
        return MyTool.TryParseJson<StatsAndAcvSave>(
            ProfileStorageService.Decrypt(File.ReadAllText(path), GameManager.keyChars),
            out StatsAndAcvSave stats) ? stats : null;
    }

    private static bool HasStats(StatsAndAcvSave stats, int otherStatsValue, int achievementValue)
    {
        return stats != null &&
            stats.OtherStats != null && stats.OtherStats.Count == 1 && stats.OtherStats[0] == otherStatsValue &&
            stats.OverAcvNum != null && stats.OverAcvNum.Count == 1 && stats.OverAcvNum[0] == achievementValue;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
