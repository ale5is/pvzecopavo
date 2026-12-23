using System.IO;
using SaveClass;
using UnityEngine;

/// <summary>
/// Owns encrypted statistics/achievement file recovery and persistence.
/// GameManager retains profile lifecycle and achievement presentation orchestration.
/// </summary>
public static class StatsAndAchievementStore
{
    public const string StatsSaveFileName = "SAAInfo.config";
    public const string LegacyBackupMigrationMarkerFileName = "SAAInfo.config.legacy-backup-migrated";

    public static StatsAndAcvSave Load(string profileDirectory, string saveRoot, char[] keyChars)
    {
        if (!ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot))
            return new StatsAndAcvSave();

        string canonicalFile = Path.Combine(profileDirectory, StatsSaveFileName);
        string legacyBackupMigrationMarker = Path.Combine(profileDirectory, LegacyBackupMigrationMarkerFileName);
        bool legacyBackupMigrationCompleted = File.Exists(legacyBackupMigrationMarker);
        string legacyFile = Path.Combine(profileDirectory, FixedInfo.SAAInfo);
        bool preferUpdatedLegacyMain = legacyBackupMigrationCompleted &&
            File.Exists(legacyFile) &&
            File.Exists(legacyBackupMigrationMarker) &&
            File.GetLastWriteTimeUtc(legacyFile) > File.GetLastWriteTimeUtc(legacyBackupMigrationMarker);
        string[] candidates =
        {
            canonicalFile,
            canonicalFile + ".bak",
            legacyFile,
            legacyFile + ".bak"
        };
        if (preferUpdatedLegacyMain)
        {
            candidates = new[]
            {
                legacyFile,
                canonicalFile,
                canonicalFile + ".bak",
                legacyFile + ".bak"
            };
        }

        for (int i = 0; i < candidates.Length; i++)
        {
            if (i == 3 && legacyBackupMigrationCompleted)
                continue;

            string candidate = candidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                if (!MyTool.TryParseJson<StatsAndAcvSave>(
                    ProfileStorageService.Decrypt(File.ReadAllText(candidate), keyChars),
                    out StatsAndAcvSave stats) ||
                    stats == null)
                {
                    continue;
                }

                if ((stats.OtherStats == null || stats.OtherStats.Count == 0) &&
                    (stats.OverAcvNum == null || stats.OverAcvNum.Count == 0))
                {
                    Debug.LogWarning(
                        "[GameManager] Ignoring empty statistics candidate: " + candidate);
                    continue;
                }

                if (i > 0 || preferUpdatedLegacyMain)
                {
                    Debug.LogWarning(
                        "[GameManager] Recovered statistics from an alternate save file: " + candidate);
                    bool savedCanonical = Save(
                        profileDirectory,
                        saveRoot,
                        stats,
                        keyChars,
                        "Migrated statistics and achievements");

                    // A selected legacy source supersedes the legacy backup.
                    // Persist a marker before cleanup so a locked backup cannot
                    // resurrect stale data after the canonical file is damaged.
                    if (savedCanonical && (i >= 2 || preferUpdatedLegacyMain))
                    {
                        try
                        {
                            File.WriteAllText(legacyBackupMigrationMarker, "migrated");
                            legacyBackupMigrationCompleted = true;
                        }
                        catch (System.Exception exception)
                        {
                            Debug.LogError(
                                "[GameManager] Could not mark migrated legacy statistics backup '" +
                                candidate + "' as retired: " + exception.Message);
                        }

                        bool legacyBackupDeleted = false;
                        try
                        {
                            File.Delete(legacyFile + ".bak");
                            legacyBackupDeleted = true;
                        }
                        catch (System.Exception exception)
                        {
                            if (legacyBackupMigrationCompleted)
                            {
                                Debug.LogWarning(
                                    "[GameManager] Migrated legacy statistics backup remains on disk but is disabled by its marker: '" +
                                    candidate + "'. " + exception.Message);
                            }
                            else
                            {
                                Debug.LogWarning(
                                    "[GameManager] Could not retire migrated legacy statistics backup '" +
                                    candidate + "'; stale recovery may remain available: " + exception.Message);
                            }
                        }

                        // If both marker creation and deletion fail, make a best-
                        // effort to refresh the legacy backup with the just-saved
                        // values so it cannot restore older statistics.
                        if (!legacyBackupMigrationCompleted && !legacyBackupDeleted)
                        {
                            try
                            {
                                File.WriteAllText(
                                    legacyFile + ".bak",
                                    ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars));
                            }
                            catch (System.Exception exception)
                            {
                                Debug.LogError(
                                    "[GameManager] Could not retire or refresh migrated legacy statistics backup '" +
                                    candidate + "': " + exception.Message);
                            }
                        }
                    }
                }

                return stats;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning(
                    "[GameManager] Could not load statistics candidate '" +
                    candidate + "': " + exception.Message);
            }
        }

        return new StatsAndAcvSave();
    }

    public static bool Save(
        string profileDirectory,
        string saveRoot,
        StatsAndAcvSave stats,
        char[] keyChars,
        string context = "Statistics and achievements save")
    {
        if (stats == null ||
            !ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot))
        {
            return false;
        }

        string file = Path.Combine(profileDirectory, StatsSaveFileName);
        string contents = ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars);
        return ProfileStorageService.TryWriteFile(
            file,
            contents,
            context);
    }
}
