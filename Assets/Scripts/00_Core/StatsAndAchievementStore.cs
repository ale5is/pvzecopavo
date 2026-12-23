using System.IO;
using System.Security.Cryptography;
using System.Text;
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
        bool preferUpdatedLegacyMain = false;
        bool allowLegacyMainFallback = false;
        if (legacyBackupMigrationCompleted)
        {
            if (TryReadV2Marker(legacyBackupMigrationMarker, out string migratedLegacyHash, out string migratedCanonicalHash))
            {
                string currentLegacyHash = File.Exists(legacyFile) ? ComputeFileHash(legacyFile) : string.Empty;
                preferUpdatedLegacyMain = File.Exists(legacyFile) &&
                    !string.Equals(currentLegacyHash, migratedLegacyHash, System.StringComparison.OrdinalIgnoreCase);
                allowLegacyMainFallback = File.Exists(legacyFile) &&
                    string.Equals(currentLegacyHash, migratedLegacyHash, System.StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(migratedLegacyHash, migratedCanonicalHash, System.StringComparison.OrdinalIgnoreCase);
            }
            else if (File.Exists(legacyFile))
            {
                // Compatibility with the original marker format during one-time upgrade.
                preferUpdatedLegacyMain = File.GetLastWriteTimeUtc(legacyFile) >
                    File.GetLastWriteTimeUtc(legacyBackupMigrationMarker);
            }
        }
        bool skipLegacyMain = legacyBackupMigrationCompleted &&
            !preferUpdatedLegacyMain && !allowLegacyMainFallback;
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
            if (legacyBackupMigrationCompleted && (i == 3 || (i == 2 && skipLegacyMain)))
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

                    // A selected legacy source supersedes both legacy candidates.
                    // Refresh the legacy main first, then persist its content hash
                    // so later loads can distinguish downgrade writes from stale data.
                    if (savedCanonical && (i > 0 || preferUpdatedLegacyMain))
                    {
                        bool legacyMainCurrent = string.Equals(
                            candidate, legacyFile, System.StringComparison.OrdinalIgnoreCase);
                        if (!legacyMainCurrent)
                        {
                            string legacyContents = ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars);
                            legacyMainCurrent = ProfileStorageService.TryWriteFile(
                                legacyFile,
                                legacyContents,
                                "Legacy statistics compatibility migration");
                        }

                        if (legacyMainCurrent)
                        {
                            try
                            {
                                File.WriteAllText(
                                    legacyBackupMigrationMarker,
                                    BuildV2Marker(ComputeFileHash(legacyFile), ComputeFileHash(canonicalFile)));
                                legacyBackupMigrationCompleted = true;
                            }
                            catch (System.Exception exception)
                            {
                                Debug.LogError(
                                    "[GameManager] Could not write legacy statistics migration marker '" +
                                    legacyBackupMigrationMarker + "': " + exception.Message);
                            }
                        }
                        else
                        {
                            Debug.LogError(
                                "[GameManager] Could not refresh the legacy statistics file after canonical migration; " +
                                "legacy recovery candidates were left available.");
                        }

                        bool legacyBackupDeleted = false;
                        if (legacyMainCurrent)
                        {
                            try
                            {
                                File.Delete(legacyFile + ".bak");
                                legacyBackupDeleted = true;
                            }
                            catch (System.Exception exception)
                            {
                                Debug.LogWarning(
                                    "[GameManager] Could not retire migrated legacy statistics backup '" +
                                    candidate + "': " + exception.Message);
                            }
                        }

                        // If both marker creation and deletion fail, make a best-
                        // effort to refresh the legacy backup with the just-saved
                        // values so it cannot restore older statistics.
                        if (legacyMainCurrent && !legacyBackupMigrationCompleted && !legacyBackupDeleted)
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

    private static bool TryReadV2Marker(
        string markerFile,
        out string legacyHash,
        out string canonicalHash)
    {
        legacyHash = string.Empty;
        canonicalHash = string.Empty;
        try
        {
            string[] parts = File.ReadAllText(markerFile).Trim().Split('|');
            if (parts.Length != 3 || parts[0] != "v2" ||
                (!string.IsNullOrEmpty(parts[1]) && !IsSha256Hash(parts[1])) ||
                !IsSha256Hash(parts[2]))
                return false;
            legacyHash = parts[1];
            canonicalHash = parts[2];
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[GameManager] Could not read statistics migration marker: " + exception.Message);
            return false;
        }
    }

    private static string BuildV2Marker(string legacyHash, string canonicalHash)
    {
        return "v2|" + legacyHash + "|" + canonicalHash;
    }

    private static string ComputeFileHash(string path)
    {
        using (SHA256 sha256 = SHA256.Create())
        using (FileStream stream = File.OpenRead(path))
        {
            byte[] hash = sha256.ComputeHash(stream);
            StringBuilder builder = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
                builder.Append(hash[i].ToString("x2"));
            return builder.ToString();
        }
    }

    private static bool IsSha256Hash(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length != 64)
            return false;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                return false;
        }
        return true;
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
        bool saved = ProfileStorageService.TryWriteFile(
            file,
            contents,
            context);
        if (!saved)
            return false;

        string marker = Path.Combine(profileDirectory, LegacyBackupMigrationMarkerFileName);
        if (File.Exists(marker))
        {
            try
            {
                string legacyFile = Path.Combine(profileDirectory, FixedInfo.SAAInfo);
                string legacyHash = TryReadV2Marker(marker, out string previousLegacyHash, out _)
                    ? previousLegacyHash
                    : (File.Exists(legacyFile) ? ComputeFileHash(legacyFile) : string.Empty);
                File.WriteAllText(marker, BuildV2Marker(legacyHash, ComputeFileHash(file)));
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not refresh statistics migration marker after save: " + exception.Message);
            }
        }
        return true;
    }
}
