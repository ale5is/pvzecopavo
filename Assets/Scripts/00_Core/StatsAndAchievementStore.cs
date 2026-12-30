using System;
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
        bool legacyBackupMigrationCompleted = File.Exists(legacyBackupMigrationMarker) ||
            File.Exists(legacyBackupMigrationMarker + ".bak");
        string legacyFile = Path.Combine(profileDirectory, FixedInfo.SAAInfo);
        bool preferUpdatedLegacyMain = false;
        bool preferUpdatedLegacyBackup = false;
        bool legacyChanged = false;
        bool legacyBackupChanged = false;
        bool allowLegacyMainFallback = false;
        bool skipLegacyMain = false;
        if (legacyBackupMigrationCompleted)
        {
            if (TryReadV2Marker(
                legacyBackupMigrationMarker,
                out string migratedLegacyHash,
                out string migratedCanonicalHash,
                out _))
            {
                bool legacyHashAvailable = !File.Exists(legacyFile);
                string currentLegacyHash = string.Empty;
                if (File.Exists(legacyFile))
                {
                    try
                    {
                        currentLegacyHash = ComputeFileHash(legacyFile);
                        legacyHashAvailable = true;
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogWarning("[GameManager] Could not verify legacy statistics snapshot: " + exception.Message);
                    }
                }
                string legacyBackupFile = legacyFile + ".bak";
                bool legacyBackupHashAvailable = !File.Exists(legacyBackupFile);
                string currentLegacyBackupHash = string.Empty;
                if (File.Exists(legacyBackupFile))
                {
                    try
                    {
                        currentLegacyBackupHash = ComputeFileHash(legacyBackupFile);
                        legacyBackupHashAvailable = true;
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogWarning("[GameManager] Could not verify legacy statistics backup snapshot: " + exception.Message);
                    }
                }
                bool canonicalHashAvailable = !File.Exists(canonicalFile);
                string currentCanonicalHash = string.Empty;
                if (File.Exists(canonicalFile))
                {
                    try
                    {
                        currentCanonicalHash = ComputeFileHash(canonicalFile);
                        canonicalHashAvailable = true;
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogWarning("[GameManager] Could not verify canonical statistics snapshot: " + exception.Message);
                    }
                }
                bool canonicalUnchanged = canonicalHashAvailable &&
                    (File.Exists(canonicalFile)
                        ? string.Equals(currentCanonicalHash, migratedCanonicalHash, System.StringComparison.OrdinalIgnoreCase)
                        : string.Equals(migratedLegacyHash, migratedCanonicalHash, System.StringComparison.OrdinalIgnoreCase));
                legacyChanged = legacyHashAvailable && File.Exists(legacyFile) &&
                    !string.Equals(currentLegacyHash, migratedLegacyHash, System.StringComparison.OrdinalIgnoreCase);
                legacyBackupChanged = legacyBackupHashAvailable && File.Exists(legacyBackupFile) &&
                    !string.Equals(currentLegacyBackupHash, migratedLegacyHash, System.StringComparison.OrdinalIgnoreCase);
                preferUpdatedLegacyMain = canonicalUnchanged && legacyChanged;
                preferUpdatedLegacyBackup = canonicalUnchanged && legacyBackupChanged;
                if (preferUpdatedLegacyMain && preferUpdatedLegacyBackup)
                {
                    DateTime legacyMainTime = File.GetLastWriteTimeUtc(legacyFile);
                    DateTime legacyBackupTime = File.GetLastWriteTimeUtc(legacyBackupFile);
                    if (legacyBackupTime > legacyMainTime)
                        preferUpdatedLegacyMain = false;
                    else
                        preferUpdatedLegacyBackup = true;
                }
                allowLegacyMainFallback = legacyHashAvailable && File.Exists(legacyFile) &&
                    string.Equals(currentLegacyHash, migratedLegacyHash, System.StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(migratedLegacyHash, migratedCanonicalHash, System.StringComparison.OrdinalIgnoreCase);
                if (canonicalUnchanged && legacyChanged && legacyBackupChanged &&
                    preferUpdatedLegacyBackup && !preferUpdatedLegacyMain)
                    allowLegacyMainFallback = true;
            }
            else if (TryReadLegacyMarkerTimestamp(legacyBackupMigrationMarker, out DateTime legacyMarkerTime))
            {
                // Compatibility with the original marker format during one-time upgrade.
                DateTime legacyMainTime = File.Exists(legacyFile)
                    ? File.GetLastWriteTimeUtc(legacyFile)
                    : DateTime.MinValue;
                DateTime legacyBackupTime = File.Exists(legacyFile + ".bak")
                    ? File.GetLastWriteTimeUtc(legacyFile + ".bak")
                    : DateTime.MinValue;
                preferUpdatedLegacyMain = legacyMainTime > legacyMarkerTime &&
                    legacyMainTime >= legacyBackupTime;
                preferUpdatedLegacyBackup = legacyBackupTime > legacyMarkerTime &&
                    legacyBackupTime > legacyMainTime;
            }
            else
            {
                // An unreadable/partial marker must never re-enable stale legacy recovery.
                skipLegacyMain = true;
            }
        }
        if (legacyBackupMigrationCompleted && !preferUpdatedLegacyMain &&
            !allowLegacyMainFallback && !legacyChanged)
            skipLegacyMain = true;
        string[] candidates =
        {
            canonicalFile,
            canonicalFile + ".bak",
            legacyFile,
            legacyFile + ".bak"
        };
        if (preferUpdatedLegacyMain)
        {
            candidates = preferUpdatedLegacyBackup
                ? new[] { legacyFile, legacyFile + ".bak", canonicalFile, canonicalFile + ".bak" }
                : new[] { legacyFile, canonicalFile, canonicalFile + ".bak", legacyFile + ".bak" };
        }
        else if (preferUpdatedLegacyBackup)
        {
            candidates = legacyChanged
                ? new[] { legacyFile + ".bak", legacyFile, canonicalFile, canonicalFile + ".bak" }
                : new[] { legacyFile + ".bak", canonicalFile, canonicalFile + ".bak", legacyFile };
        }
        else if (allowLegacyMainFallback)
        {
            candidates = new[]
            {
                canonicalFile,
                canonicalFile + ".bak",
                legacyFile,
                legacyFile + ".bak"
            };
        }
        else if (legacyChanged && legacyBackupChanged)
        {
            DateTime legacyMainTime = File.GetLastWriteTimeUtc(legacyFile);
            DateTime legacyBackupTime = File.GetLastWriteTimeUtc(legacyFile + ".bak");
            candidates = legacyBackupTime > legacyMainTime
                ? new[] { canonicalFile, canonicalFile + ".bak", legacyFile + ".bak", legacyFile }
                : new[] { canonicalFile, canonicalFile + ".bak", legacyFile, legacyFile + ".bak" };
        }

        for (int i = 0; i < candidates.Length; i++)
        {
            string candidate = candidates[i];
            bool isLegacyMainCandidate = string.Equals(
                candidate, legacyFile, System.StringComparison.OrdinalIgnoreCase);
            bool isLegacyBackupCandidate = string.Equals(
                candidate, legacyFile + ".bak", System.StringComparison.OrdinalIgnoreCase);
            if (legacyBackupMigrationCompleted &&
                ((isLegacyBackupCandidate && !preferUpdatedLegacyBackup && !legacyBackupChanged) ||
                    (isLegacyMainCandidate && skipLegacyMain)))
                continue;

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

                if (i > 0 || preferUpdatedLegacyMain || preferUpdatedLegacyBackup)
                {
                    Debug.LogWarning(
                        "[GameManager] Recovered statistics from an alternate save file: " + candidate);
                    bool savedCanonical = Save(
                        profileDirectory,
                        saveRoot,
                        stats,
                        keyChars,
                        "Migrated statistics and achievements",
                        false);

                    // A selected legacy source supersedes both legacy candidates.
                    // Refresh the legacy main first, then persist its content hash
                    // so later loads can distinguish downgrade writes from stale data.
                    if (savedCanonical && (i > 0 || preferUpdatedLegacyMain || preferUpdatedLegacyBackup))
                    {
                        string legacyContents = ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars);
                        bool legacyMainCurrent = ProfileStorageService.TryWriteFile(
                            legacyFile,
                            legacyContents,
                            "Legacy statistics compatibility migration");

                        if (legacyMainCurrent)
                        {
                            try
                            {
                                legacyBackupMigrationCompleted = TryWriteMigrationMarker(
                                    legacyBackupMigrationMarker,
                                    BuildV2Marker(ComputeFileHash(legacyFile), ComputeFileHash(canonicalFile)),
                                    "Statistics migration marker");
                                if (!legacyBackupMigrationCompleted)
                                    Debug.LogError("[GameManager] Could not persist statistics migration marker.");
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
        out string canonicalHash,
        out string validMarkerPath)
    {
        legacyHash = string.Empty;
        canonicalHash = string.Empty;
        validMarkerPath = string.Empty;
        string[] candidates = { markerFile, markerFile + ".bak" };
        for (int i = 0; i < candidates.Length; i++)
        {
            if (!File.Exists(candidates[i]))
                continue;
            try
            {
                string[] parts = File.ReadAllText(candidates[i]).Trim().Split('|');
                if (parts.Length != 3 || parts[0] != "v2" ||
                    (!string.IsNullOrEmpty(parts[1]) && !IsSha256Hash(parts[1])) ||
                    !IsSha256Hash(parts[2]))
                    continue;
                legacyHash = parts[1];
                canonicalHash = parts[2];
                validMarkerPath = candidates[i];
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Could not read statistics migration marker '" +
                    candidates[i] + "': " + exception.Message);
            }
        }
        return false;
    }

    private static bool TryReadLegacyMarkerTimestamp(string markerFile, out DateTime markerTime)
    {
        string[] candidates = { markerFile, markerFile + ".bak" };
        for (int i = 0; i < candidates.Length; i++)
        {
            if (!File.Exists(candidates[i]))
                continue;
            try
            {
                if (File.ReadAllText(candidates[i]).Trim() == "migrated")
                {
                    markerTime = File.GetLastWriteTimeUtc(candidates[i]);
                    return true;
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Could not read legacy statistics marker '" +
                    candidates[i] + "': " + exception.Message);
            }
        }
        markerTime = DateTime.MinValue;
        return false;
    }

    private static bool TryWriteMigrationMarker(string markerFile, string contents, string context)
    {
        // If the primary is corrupt but its backup is valid, restore the known-good
        // marker first. The shared writer otherwise copies the corrupt primary over
        // the valid backup while preparing its own replacement backup.
        if (TryReadV2Marker(markerFile, out _, out _, out string validMarkerPath) &&
            !string.Equals(validMarkerPath, markerFile, System.StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                File.Copy(validMarkerPath, markerFile, true);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not restore valid statistics migration marker before update: " + exception.Message);
                return false;
            }
        }

        return ProfileStorageService.TryWriteFile(markerFile, contents, context);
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
        string context = "Statistics and achievements save",
        bool updateMigrationMarker = true)
    {
        if (stats == null ||
            !ProfileStorageService.IsValidProfileDirectory(profileDirectory, saveRoot))
        {
            return false;
        }

        string file = Path.Combine(profileDirectory, StatsSaveFileName);
        string marker = Path.Combine(profileDirectory, LegacyBackupMigrationMarkerFileName);
        string legacyFile = Path.Combine(profileDirectory, FixedInfo.SAAInfo);
        string legacyHash = string.Empty;
        bool canWriteMigrationMarker = true;
        bool hasMarker = File.Exists(marker) || File.Exists(marker + ".bak");
        try
        {
            if (updateMigrationMarker && hasMarker &&
                TryReadV2Marker(
                    marker,
                    out string previousLegacyHash,
                    out string previousCanonicalHash,
                    out _))
            {
                bool canonicalStillMatchesMarker = File.Exists(file) &&
                    string.Equals(ComputeFileHash(file), previousCanonicalHash, System.StringComparison.OrdinalIgnoreCase);
                if (canonicalStillMatchesMarker)
                    legacyHash = previousLegacyHash;
                else if (File.Exists(legacyFile))
                    legacyHash = ComputeFileHash(legacyFile);
            }
            else if (updateMigrationMarker && File.Exists(legacyFile))
            {
                legacyHash = ComputeFileHash(legacyFile);
            }
        }
        catch (System.Exception exception)
        {
            canWriteMigrationMarker = false;
            Debug.LogWarning("[GameManager] Could not prepare statistics migration marker before save: " + exception.Message);
        }

        string contents = ProfileStorageService.Encrypt(JsonUtility.ToJson(stats), keyChars);
        bool saved = ProfileStorageService.TryWriteFile(
            file,
            contents,
            context);
        if (!saved)
            return false;

        if (updateMigrationMarker && canWriteMigrationMarker &&
            (File.Exists(marker) || File.Exists(marker + ".bak") || File.Exists(legacyFile)))
        {
            try
            {
                if (!TryWriteMigrationMarker(
                    marker,
                    BuildV2Marker(legacyHash, ComputeFileHash(file)),
                    "Statistics migration marker update"))
                {
                    Debug.LogError("[GameManager] Could not atomically refresh statistics migration marker.");
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[GameManager] Could not refresh statistics migration marker after save: " + exception.Message);
            }
        }
        return true;
    }
}
