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
            if (HasReparsePointInPath(mapsDirectory, false))
                return false;
            if (!Directory.Exists(mapsDirectory))
                Directory.CreateDirectory(mapsDirectory);
            if (HasReparsePointInPath(mapsDirectory, false))
                return false;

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
            if (HasReparsePointInPath(levelsDirectory, false))
                return false;
            if (!Directory.Exists(levelsDirectory))
                Directory.CreateDirectory(levelsDirectory);
            if (HasReparsePointInPath(levelsDirectory, false))
                return false;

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

    public static List<CustomMapSave> LoadMaps(
        string mapsDirectory,
        string legacyExtension,
        char[] keyChars,
        bool createDefault,
        out bool loadComplete)
    {
        loadComplete = true;
        List<CustomMapSave> maps = new List<CustomMapSave>();
        string[] files;
        try
        {
            if (HasReparsePointInPath(mapsDirectory, false))
            {
                loadComplete = false;
                Debug.LogError("[CustomContentStore] Custom maps directory contains a reparse point: " + mapsDirectory);
                return maps;
            }
            if (!Directory.Exists(mapsDirectory))
                Directory.CreateDirectory(mapsDirectory);
            if (HasReparsePointInPath(mapsDirectory, false))
            {
                loadComplete = false;
                Debug.LogError("[CustomContentStore] Custom maps directory contains a reparse point: " + mapsDirectory);
                return maps;
            }
            List<string> discovered = new List<string>(Directory.GetFiles(mapsDirectory, "*.config"));
            discovered.AddRange(Directory.GetFiles(mapsDirectory, "*.config.bak"));
            discovered.AddRange(Directory.GetFiles(mapsDirectory, "*" + legacyExtension));
            discovered.AddRange(Directory.GetFiles(mapsDirectory, "*" + legacyExtension + ".bak"));
            files = discovered.ToArray();
        }
        catch (Exception exception)
        {
            Debug.LogError("[CustomContentStore] Could not enumerate custom maps in '" + mapsDirectory + "': " + exception.Message);
            loadComplete = false;
            return maps;
        }

        HashSet<string> loadedCanonicalPaths = new HashSet<string>();
        foreach (string file in files)
        {
            if (!IsSafeCandidateFile(file, mapsDirectory, legacyExtension))
            {
                loadComplete = false;
                continue;
            }
            bool isBackup = file.EndsWith(".bak", StringComparison.OrdinalIgnoreCase);
            string source = isBackup ? file.Substring(0, file.Length - 4) : file;
            bool isLegacy = source.EndsWith(legacyExtension, StringComparison.OrdinalIgnoreCase);
            string canonical = isLegacy ? Path.ChangeExtension(source, ".config") : source;
            if ((isBackup || isLegacy) && loadedCanonicalPaths.Contains(canonical))
                continue;

            try
            {
                if (!MyTool.TryParseJson<CustomMapSave>(
                    ProfileStorageService.Decrypt(File.ReadAllText(file), keyChars), out CustomMapSave map) || map == null)
                {
                    loadComplete = false;
                    continue;
                }
                if (map.HorizontalNum <= 0 || map.VerticalNum <= 0)
                {
                    Debug.LogWarning("[CustomContentStore] Ignoring custom map candidate with invalid dimensions: " + file);
                    loadComplete = false;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(map.MapName))
                    map.MapName = Path.GetFileNameWithoutExtension(canonical);
                if (map.tileTypes == null)
                    map.tileTypes = new List<TileType>();
                map.SavePath = canonical;
                loadedCanonicalPaths.Add(canonical);
                if (isLegacy || isBackup)
                {
                    SaveMap(map, mapsDirectory, keyChars);
                    Debug.Log("[CustomContentStore] Recovered custom map from " +
                        (isLegacy ? (isBackup ? "legacy backup: " : "legacy file: ") : "backup file: ") +
                        Path.GetFileName(file));
                }
                maps.Add(map);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[CustomContentStore] Skipping unreadable custom map '" + file + "': " + exception.Message);
                loadComplete = false;
            }
        }

        if (maps.Count == 0 && createDefault && loadComplete)
        {
            if (CreateDefaultMap(mapsDirectory, legacyExtension, keyChars))
                return LoadMaps(mapsDirectory, legacyExtension, keyChars, false, out loadComplete);
        }
        return maps;
    }

    public static List<CustomLevelSave> LoadLevels(
        string levelsDirectory,
        string legacyExtension,
        char[] keyChars,
        bool createDefault,
        out bool loadComplete)
    {
        loadComplete = true;
        List<CustomLevelSave> levels = new List<CustomLevelSave>();
        string[] files;
        try
        {
            if (HasReparsePointInPath(levelsDirectory, false))
            {
                loadComplete = false;
                Debug.LogError("[CustomContentStore] Custom levels directory contains a reparse point: " + levelsDirectory);
                return levels;
            }
            if (!Directory.Exists(levelsDirectory))
                Directory.CreateDirectory(levelsDirectory);
            if (HasReparsePointInPath(levelsDirectory, false))
            {
                loadComplete = false;
                Debug.LogError("[CustomContentStore] Custom levels directory contains a reparse point: " + levelsDirectory);
                return levels;
            }
            List<string> discovered = new List<string>(Directory.GetFiles(levelsDirectory, "*.config"));
            discovered.AddRange(Directory.GetFiles(levelsDirectory, "*.config.bak"));
            discovered.AddRange(Directory.GetFiles(levelsDirectory, "*" + legacyExtension));
            discovered.AddRange(Directory.GetFiles(levelsDirectory, "*" + legacyExtension + ".bak"));
            files = discovered.ToArray();
        }
        catch (Exception exception)
        {
            Debug.LogError("[CustomContentStore] Could not enumerate custom levels in '" + levelsDirectory + "': " + exception.Message);
            loadComplete = false;
            return levels;
        }

        HashSet<string> loadedCanonicalPaths = new HashSet<string>();
        foreach (string file in files)
        {
            if (!IsSafeCandidateFile(file, levelsDirectory, legacyExtension))
            {
                loadComplete = false;
                continue;
            }
            bool isBackup = file.EndsWith(".bak", StringComparison.OrdinalIgnoreCase);
            string source = isBackup ? file.Substring(0, file.Length - 4) : file;
            bool isLegacy = source.EndsWith(legacyExtension, StringComparison.OrdinalIgnoreCase);
            string canonical = isLegacy ? Path.ChangeExtension(source, ".config") : source;
            if ((isBackup || isLegacy) && loadedCanonicalPaths.Contains(canonical))
                continue;

            try
            {
                bool parsed = MyTool.TryParseJson<CustomLevelSave>(
                    ProfileStorageService.Decrypt(File.ReadAllText(file), keyChars), out CustomLevelSave level);
                if (!parsed || level == null)
                {
                    loadComplete = false;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(level.LvName) &&
                    (level.mapTypes == null || level.mapTypes.Count == 0))
                {
                    Debug.LogWarning("[CustomContentStore] Ignoring empty custom level candidate: " + file);
                    loadComplete = false;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(level.LvName))
                    level.LvName = Path.GetFileNameWithoutExtension(canonical);
                if (level.mapTypes == null)
                    level.mapTypes = new List<MapType>();
                level.SavePath = canonical;
                loadedCanonicalPaths.Add(canonical);
                if (isLegacy || isBackup)
                {
                    SaveLevel(level, levelsDirectory, keyChars);
                    Debug.Log("[CustomContentStore] Recovered custom level from " +
                        (isLegacy ? (isBackup ? "legacy backup: " : "legacy file: ") : "backup file: ") +
                        Path.GetFileName(file));
                }
                levels.Add(level);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[CustomContentStore] Skipping unreadable custom level '" + file + "': " + exception.Message);
                loadComplete = false;
            }
        }

        if (levels.Count == 0 && createDefault && loadComplete &&
            CreateDefaultLevel(levelsDirectory, legacyExtension, keyChars))
            return LoadLevels(levelsDirectory, legacyExtension, keyChars, false, out loadComplete);
        return levels;
    }

    public static bool TryFindMapReference(
        CustomMapSave map,
        string levelsDirectory,
        string legacyExtension,
        char[] keyChars,
        out string referencingLevel)
    {
        referencingLevel = string.Empty;
        if (map == null || string.IsNullOrWhiteSpace(map.SavePath))
            return false;

        string mapFileName = Path.GetFileName(map.SavePath);
        if (string.IsNullOrEmpty(mapFileName))
            return false;

        List<CustomLevelSave> levels = LoadLevels(
            levelsDirectory, legacyExtension, keyChars, false, out bool loadComplete);
        if (!loadComplete || levels == null)
            return false;

        for (int i = 0; i < levels.Count; i++)
        {
            CustomLevelSave level = levels[i];
            if (level == null)
                continue;
            if (level.mapTypes == null)
            {
                referencingLevel = string.IsNullOrWhiteSpace(level.LvName)
                    ? "a custom level with unknown map slots"
                    : level.LvName;
                return true;
            }

            for (int slot = 0; slot < level.mapTypes.Count; slot++)
            {
                if (level.mapTypes[slot] != MapType.CustomYard)
                    continue;
                string referencedFile = level.customMapFiles != null &&
                    slot < level.customMapFiles.Count
                        ? Path.GetFileName(level.customMapFiles[slot])
                        : string.Empty;
                if (string.IsNullOrWhiteSpace(referencedFile) ||
                    string.Equals(referencedFile, mapFileName, StringComparison.OrdinalIgnoreCase))
                {
                    referencingLevel = string.IsNullOrWhiteSpace(level.LvName)
                        ? "a custom level"
                        : level.LvName;
                    return true;
                }
            }
        }

        return true;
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
                string.Equals(Path.GetExtension(fullPath), ".config", StringComparison.OrdinalIgnoreCase) &&
                !HasReparsePointInPath(fullPath, true);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[CustomContentStore] Invalid custom-content path: " + exception.Message);
            return false;
        }
    }

    private static bool IsSafeCandidateFile(string file, string categoryDirectory, string legacyExtension)
    {
        try
        {
            if (!File.Exists(file))
                return false;
            string root = Path.GetFullPath(categoryDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(file);
            string parent = Path.GetDirectoryName(fullPath);
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (string.IsNullOrEmpty(parent) ||
                !string.Equals(parent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), root, comparison) ||
                HasReparsePointInPath(fullPath, true))
                return false;

            string name = Path.GetFileName(fullPath);
            return name.EndsWith(".config", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(".config.bak", StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(legacyExtension, StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(legacyExtension + ".bak", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[CustomContentStore] Ignoring unsafe custom-content candidate '" + file + "': " + exception.Message);
            return false;
        }
    }

    private static bool HasReparsePointInPath(string fullPath, bool includeFile)
    {
        string current;
        if (includeFile)
        {
            if (Directory.Exists(fullPath))
                return true;
            try
            {
                if ((File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != 0)
                    return true;
            }
            catch (FileNotFoundException)
            {
                if (HasDirectoryEntry(Path.GetDirectoryName(fullPath), Path.GetFileName(fullPath)))
                    return true;
            }
            catch (System.UnauthorizedAccessException)
            {
                return true;
            }
            catch (DirectoryNotFoundException) { }
            current = Path.GetDirectoryName(fullPath);
        }
        else
        {
            current = fullPath;
        }
        while (!string.IsNullOrEmpty(current))
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    return true;
            }
            catch (FileNotFoundException)
            {
                if (HasDirectoryEntry(Path.GetDirectoryName(current), Path.GetFileName(current)))
                    return true;
            }
            catch (DirectoryNotFoundException)
            {
                if (HasDirectoryEntry(Path.GetDirectoryName(current), Path.GetFileName(current)))
                    return true;
            }
            catch (System.UnauthorizedAccessException)
            {
                return true;
            }
            string parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || string.Equals(parent, current, StringComparison.Ordinal))
                break;
            current = parent;
        }
        return false;
    }

    private static bool HasDirectoryEntry(string directory, string name)
    {
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            return false;
        try
        {
            string[] entries = Directory.GetFileSystemEntries(directory);
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            for (int i = 0; i < entries.Length; i++)
            {
                if (string.Equals(Path.GetFileName(entries[i]), name, comparison))
                    return true;
            }
            return false;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("[CustomContentStore] Could not verify whether path already exists: " + exception.Message);
            return true;
        }
    }

    public static bool SaveMap(CustomMapSave map, string mapsDirectory, char[] keyChars)
    {
        return map != null &&
            IsManagedWriteTarget(map.SavePath, mapsDirectory) &&
            ProfileStorageService.TryWriteFile(
                map.SavePath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(map), keyChars),
                "Custom map");
    }

    public static bool SaveLevel(CustomLevelSave level, string levelsDirectory, char[] keyChars)
    {
        return level != null &&
            IsManagedWriteTarget(level.SavePath, levelsDirectory) &&
            ProfileStorageService.TryWriteFile(
                level.SavePath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(level), keyChars),
                "Custom level");
    }

    private static bool IsManagedWriteTarget(string file, string categoryDirectory)
    {
        if (!IsManagedFile(file, categoryDirectory))
            return false;

        // TryWriteFile writes through both sidecars. Validate them before any
        // write so a pre-existing file symlink cannot redirect data outside.
        return !HasReparsePointInPath(file + ".tmp", true) &&
            !HasReparsePointInPath(file + ".bak", true);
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
            Directory.Exists(Path.Combine(directory, name + ".config")) ||
            File.Exists(Path.Combine(directory, name + ".config.bak")) ||
            Directory.Exists(Path.Combine(directory, name + ".config.bak")) ||
            File.Exists(Path.Combine(directory, name + legacyExtension)) ||
            Directory.Exists(Path.Combine(directory, name + legacyExtension)) ||
            File.Exists(Path.Combine(directory, name + legacyExtension + ".bak")) ||
            Directory.Exists(Path.Combine(directory, name + legacyExtension + ".bak")))
        {
            suffix++;
            name = baseName + suffix;
        }
        return Path.Combine(directory, name + ".config");
    }
}
