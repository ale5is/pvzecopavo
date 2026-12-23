using System;
using System.IO;
using SaveClass;
using UnityEngine;

/// <summary>
/// Owns validated custom-map/custom-level file writes and deletion.
/// GameManager retains storage-root selection and gameplay orchestration.
/// </summary>
public static class CustomContentStore
{
    public static bool IsManagedFile(string file, string categoryDirectory)
    {
        if (string.IsNullOrWhiteSpace(file) || string.IsNullOrWhiteSpace(categoryDirectory))
            return false;

        try
        {
            string root = Path.GetFullPath(categoryDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(file);
            string parent = Path.GetDirectoryName(fullPath);
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            return !string.IsNullOrEmpty(parent) &&
                string.Equals(
                    parent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    root,
                    comparison) &&
                string.Equals(Path.GetExtension(fullPath), ".config", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[CustomContentStore] Invalid custom-content path: " + exception.Message);
            return false;
        }
    }

    public static bool SaveMap(CustomMapSave map, string mapsDirectory, char[] keyChars)
    {
        return map != null &&
            IsManagedFile(map.SavePath, mapsDirectory) &&
            ProfileStorageService.TryWriteFile(
                map.SavePath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(map), keyChars),
                "Custom map");
    }

    public static bool SaveLevel(CustomLevelSave level, string levelsDirectory, char[] keyChars)
    {
        return level != null &&
            IsManagedFile(level.SavePath, levelsDirectory) &&
            ProfileStorageService.TryWriteFile(
                level.SavePath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(level), keyChars),
                "Custom level");
    }

    public static bool DeleteManagedFile(
        string file,
        string categoryDirectory,
        string legacyExtension,
        string context)
    {
        if (!IsManagedFile(file, categoryDirectory) || string.IsNullOrWhiteSpace(legacyExtension))
            return false;

        string legacyFile = Path.ChangeExtension(file, legacyExtension);
        string[] candidates = { file + ".bak", legacyFile + ".bak", legacyFile, file };
        try
        {
            // Backups first, canonical file last: a partial failure retains a primary copy.
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                    File.Delete(candidates[i]);
            }
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[CustomContentStore] Could not delete " + context +
                " '" + file + "': " + exception.Message);
            return false;
        }
    }
}
