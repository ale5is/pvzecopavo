using System;
using System.IO;
using System.Collections.Generic;
using SaveClass;
using UnityEngine;

/// <summary>
/// Owns validated custom-map/custom-level file writes and deletion.
/// GameManager retains storage-root selection and gameplay orchestration.
/// </summary>
public static class CustomContentStore
{
    public static bool CreateDefaultMap(string mapsDirectory, string legacyExtension, char[] keyChars)
    {
        try
        {
            if (!Directory.Exists(mapsDirectory))
                Directory.CreateDirectory(mapsDirectory);

            CustomMapSave map = new CustomMapSave
            {
                MapBrief = "Un nuevo mapa personalizado",
                mapType = MapType.CustomYard,
                VerticalNum = 5,
                HorizontalNum = 9,
                MapName = "newmap"
            };
            for (int i = 0; i < 45; i++)
                map.tileTypes.Add(TileType.Grass);

            string path = GetUniquePath(mapsDirectory, map.MapName, legacyExtension);
            if (string.IsNullOrEmpty(path))
                return false;
            map.MapName = Path.GetFileNameWithoutExtension(path);
            map.SavePath = path;
            return SaveMap(map, mapsDirectory, keyChars);
        }
        catch (Exception exception)
        {
            Debug.LogError("[CustomContentStore] Could not create the default custom map: " + exception.Message);
            return false;
        }
    }

    public static bool CreateDefaultLevel(string levelsDirectory, string legacyExtension, char[] keyChars)
    {
        try
        {
            if (!Directory.Exists(levelsDirectory))
                Directory.CreateDirectory(levelsDirectory);

            CustomLevelSave level = new CustomLevelSave
            {
                LvBrief = "Un nuevo nivel personalizado",
                lVType = LVType.Normal,
                series = MapSeries.Yard,
                mapTypes = new List<MapType> { MapType.FrontYard },
                customMapFiles = new List<string> { string.Empty },
                LvName = "newlv"
            };

            string path = GetUniquePath(levelsDirectory, level.LvName, legacyExtension);
            if (string.IsNullOrEmpty(path))
                return false;
            level.LvName = Path.GetFileNameWithoutExtension(path);
            level.SavePath = path;
            return SaveLevel(level, levelsDirectory, keyChars);
        }
        catch (Exception exception)
        {
            Debug.LogError("[CustomContentStore] Could not create the default custom level: " + exception.Message);
            return false;
        }
    }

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

    private static string GetUniquePath(string directory, string baseName, string legacyExtension)
    {
        string name = baseName;
        int suffix = 0;
        while (File.Exists(Path.Combine(directory, name + ".config")) ||
            File.Exists(Path.Combine(directory, name + ".config.bak")) ||
            File.Exists(Path.Combine(directory, name + legacyExtension)) ||
            File.Exists(Path.Combine(directory, name + legacyExtension + ".bak")))
        {
            suffix++;
            name = baseName + suffix;
        }
        return Path.Combine(directory, name + ".config");
    }
}
