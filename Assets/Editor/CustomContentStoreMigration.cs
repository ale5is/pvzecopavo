using System;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;
using System.IO;
using SaveClass;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates custom-content persistence against isolated temporary directories.
/// It never touches the project's custom-content folder or user saves.
/// </summary>
public static class CustomContentStoreMigration
{
    private static readonly string SummaryPath = Path.GetFullPath(Path.Combine(
        Application.dataPath, "..", "AuditReports", "UnityEditor", "CustomContentStore-migration-summary.md"));

    public static void ValidateCurrentProject()
    {
        ValidateGameManagerFacades();
        ValidateFilesystemOperations();
        Directory.CreateDirectory(Path.GetDirectoryName(SummaryPath));
        File.WriteAllText(SummaryPath,
            "# Custom content store extraction\n\n" +
            "- `CustomContentStore` owns custom map/level loading, default creation, path validation, encrypted saves, reference scans and managed deletion. `GameManager` retains platform-specific root selection and compatibility facades.\n" +
            "- Temporary-filesystem validation covers default map/level values, unique names across canonical/backup/legacy candidates (including directory collisions), encrypted round-trip, legacy recovery, corrupt-map/default suppression, incomplete map/level scans, traversal/sibling/wrong-extension/reparse-point rejection and backup-first deletion recovery: PASS.\n" +
            "- Temporary test files are removed after validation; no user saves or project custom content are accessed.\n",
            new System.Text.UTF8Encoding(false));
        Debug.Log("CustomContentStore integration validation: PASS (temporary filesystem, recovery and path containment).");
    }

    private static void ValidateGameManagerFacades()
    {
        string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.cs"));
        string source = File.ReadAllText(sourcePath) + File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(sourcePath), "GameManager.CustomContent.cs"));
        Require(source.Contains("CustomContentStore.LoadMaps("), "GameManager no longer delegates custom-map loading.");
        Require(source.Contains("CustomContentStore.LoadLevels("), "GameManager no longer delegates custom-level loading.");
        Require(source.Contains("CustomContentStore.TryFindMapReference("), "GameManager no longer delegates custom-map reference scans.");
        Require(source.Contains("CustomContentStore.CreateDefaultMap("), "GameManager no longer delegates default map creation.");
        Require(source.Contains("CustomContentStore.CreateDefaultLevel("), "GameManager no longer delegates default level creation.");
    }

    private static void ValidateFilesystemOperations()
    {
        string root = Path.Combine(Path.GetTempPath(), "PvZCustomContentAudit-" + Guid.NewGuid().ToString("N"));
        string maps = Path.Combine(root, "custom", "maps");
        string levels = Path.Combine(root, "custom", "levels");
        string outside = Path.Combine(root, "outside");
        Directory.CreateDirectory(outside);
        try
        {
            Require(CustomContentStore.CreateDefaultMap(maps, FixedInfo.FileExtension, GameManager.keyChars),
                "Default custom map creation failed.");
            var loadedMaps = CustomContentStore.LoadMaps(
                maps, FixedInfo.FileExtension, GameManager.keyChars, false, out bool mapsComplete);
            Require(mapsComplete && loadedMaps.Count == 1, "Default custom map did not round-trip completely.");
            Require(loadedMaps[0].MapName == "newmap" && loadedMaps[0].VerticalNum == 5 &&
                loadedMaps[0].HorizontalNum == 9 && loadedMaps[0].tileTypes.Count == 45,
                "Default custom map values changed.");
            Directory.CreateDirectory(Path.Combine(maps, "newmap1.config"));
            Directory.CreateDirectory(Path.Combine(maps, "newmap2.config.bak"));
            Directory.CreateDirectory(Path.Combine(maps, "newmap3" + FixedInfo.FileExtension));
            Directory.CreateDirectory(Path.Combine(maps, "newmap4" + FixedInfo.FileExtension + ".bak"));
            Require(CustomContentStore.CreateDefaultMap(maps, FixedInfo.FileExtension, GameManager.keyChars),
                "Second default custom map creation failed.");
            loadedMaps = CustomContentStore.LoadMaps(
                maps, FixedInfo.FileExtension, GameManager.keyChars, false, out mapsComplete);
            Require(mapsComplete && loadedMaps.Count == 2 && loadedMaps.Exists(map => map.MapName == "newmap5"),
                "Custom map unique suffix was not applied to the serialized model.");
            CustomMapSave legacyMap = new CustomMapSave
            {
                MapName = "legacy-map",
                HorizontalNum = 9,
                VerticalNum = 5,
                tileTypes = new System.Collections.Generic.List<TileType> { TileType.Grass }
            };
            string legacyMapPath = Path.Combine(maps, "legacy-map" + FixedInfo.FileExtension);
            File.WriteAllText(legacyMapPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(legacyMap), GameManager.keyChars));
            loadedMaps = CustomContentStore.LoadMaps(
                maps, FixedInfo.FileExtension, GameManager.keyChars, false, out mapsComplete);
            Require(loadedMaps.Exists(map => map.MapName == "legacy-map" &&
                map.SavePath == Path.Combine(maps, "legacy-map.config")) &&
                File.Exists(Path.Combine(maps, "legacy-map.config")),
                "Legacy custom map was not migrated to the canonical file.");
            string corruptMapPath = Path.Combine(maps, "corrupt-map.config");
            File.WriteAllText(corruptMapPath, "not-json");
            CustomContentStore.LoadMaps(maps, FixedInfo.FileExtension, GameManager.keyChars, true, out mapsComplete);
            Require(!mapsComplete && !File.Exists(Path.Combine(maps, "newmap6.config")),
                "Corrupt map candidates were masked by creating a fresh default map.");
            File.Delete(corruptMapPath);

            Require(CustomContentStore.CreateDefaultLevel(levels, FixedInfo.FileExtension, GameManager.keyChars),
                "Default custom level creation failed.");
            var loadedLevels = CustomContentStore.LoadLevels(
                levels, FixedInfo.FileExtension, GameManager.keyChars, false, out bool complete);
            Require(complete && loadedLevels.Count == 1, "Default custom level did not round-trip completely.");
            Require(loadedLevels[0].LvName == "newlv" && loadedLevels[0].mapTypes.Count == 1 &&
                loadedLevels[0].mapTypes[0] == MapType.FrontYard &&
                loadedLevels[0].customMapFiles.Count == 1 && loadedLevels[0].customMapFiles[0] == string.Empty,
                "Default custom level values or slot alignment changed.");
            Directory.CreateDirectory(Path.Combine(levels, "newlv1.config"));
            Directory.CreateDirectory(Path.Combine(levels, "newlv2.config.bak"));
            Directory.CreateDirectory(Path.Combine(levels, "newlv3" + FixedInfo.FileExtension));
            Directory.CreateDirectory(Path.Combine(levels, "newlv4" + FixedInfo.FileExtension + ".bak"));
            Require(CustomContentStore.CreateDefaultLevel(levels, FixedInfo.FileExtension, GameManager.keyChars),
                "Second default custom level creation failed.");
            loadedLevels = CustomContentStore.LoadLevels(
                levels, FixedInfo.FileExtension, GameManager.keyChars, false, out complete);
            Require(complete && loadedLevels.Exists(level => level.LvName == "newlv5"),
                "Custom level unique suffix did not account for backup and legacy collisions.");
            CustomLevelSave legacyLevel = new CustomLevelSave
            {
                LvName = "legacy-level",
                mapTypes = new System.Collections.Generic.List<MapType> { MapType.CustomYard },
                customMapFiles = new System.Collections.Generic.List<string> { "legacy-map.config" }
            };
            string legacyLevelPath = Path.Combine(levels, "legacy-level" + FixedInfo.FileExtension);
            File.WriteAllText(legacyLevelPath,
                ProfileStorageService.Encrypt(JsonUtility.ToJson(legacyLevel), GameManager.keyChars));
            loadedLevels = CustomContentStore.LoadLevels(
                levels, FixedInfo.FileExtension, GameManager.keyChars, false, out complete);
            Require(complete && loadedLevels.Exists(level => level.LvName == "legacy-level" &&
                level.SavePath == Path.Combine(levels, "legacy-level.config")) &&
                File.Exists(Path.Combine(levels, "legacy-level.config")),
                "Legacy custom level was not migrated to the canonical file.");
            string corruptLevelPath = Path.Combine(levels, "corrupt.config");
            File.WriteAllText(corruptLevelPath, "not-json");
            CustomContentStore.LoadLevels(
                levels, FixedInfo.FileExtension, GameManager.keyChars, false, out complete);
            Require(!complete, "Corrupt custom level candidate did not mark the reference scan incomplete.");
            File.Delete(corruptLevelPath);
            string corruptOnlyLevels = Path.Combine(root, "custom", "corrupt-only-levels");
            Directory.CreateDirectory(corruptOnlyLevels);
            File.WriteAllText(Path.Combine(corruptOnlyLevels, "broken.config"), "not-json");
            CustomContentStore.LoadLevels(
                corruptOnlyLevels, FixedInfo.FileExtension, GameManager.keyChars, true, out complete);
            Require(!complete && !File.Exists(Path.Combine(corruptOnlyLevels, "newlv.config")),
                "Corrupt-only level directory was masked by creating a fresh default level.");

            string mapPath = loadedMaps[0].SavePath;
            Require(CustomContentStore.IsManagedFile(mapPath, maps), "Valid managed map path was rejected.");
            Require(!CustomContentStore.IsManagedFile(Path.Combine(maps, "..", "outside", "escape.config"), maps),
                "Custom content path traversal was accepted.");
            Require(!CustomContentStore.IsManagedFile(Path.Combine(root, "custom", "maps-sibling", "escape.config"), maps),
                "Sibling directory prefix was accepted as the managed directory.");
            Require(!CustomContentStore.IsManagedFile(Path.Combine(maps, "legacy" + FixedInfo.FileExtension), maps),
                "Legacy extension was accepted as a canonical managed file.");
            Require(!CustomContentStore.IsManagedFile(Path.Combine(outside, "escape.config"), maps),
                "Outside custom content path was accepted.");

            if (Application.platform == RuntimePlatform.WindowsEditor)
            {
                string externalLevels = Path.Combine(outside, "external-levels");
                Directory.CreateDirectory(externalLevels);
                CustomLevelSave externalLevel = new CustomLevelSave
                {
                    LvName = "external-level",
                    mapTypes = new System.Collections.Generic.List<MapType> { MapType.CustomYard },
                    customMapFiles = new System.Collections.Generic.List<string> { Path.GetFileName(loadedMaps[0].SavePath) }
                };
                File.WriteAllText(Path.Combine(externalLevels, "external-level.config"),
                    ProfileStorageService.Encrypt(JsonUtility.ToJson(externalLevel), GameManager.keyChars));
                string levelsJunction = Path.Combine(root, "custom", "levels-junction");
                try
                {
                    Require(CreateJunction(levelsJunction, externalLevels),
                        "Could not create a temporary directory junction for the reparse-point test.");
                    CustomContentStore.LoadLevels(
                        levelsJunction, FixedInfo.FileExtension, GameManager.keyChars, false, out bool junctionScanComplete);
                    Require(!junctionScanComplete,
                        "Custom-level directory junction was treated as a complete scan.");
                    CustomContentStore.LoadMaps(
                        levelsJunction, FixedInfo.FileExtension, GameManager.keyChars, false, out bool junctionMapScanComplete);
                    Require(!junctionMapScanComplete,
                        "Custom-map directory junction was treated as a complete scan.");
                    Require(!CustomContentStore.TryFindMapReference(
                        loadedMaps[0], levelsJunction, FixedInfo.FileExtension, GameManager.keyChars, out _),
                        "Map reference scan trusted levels reached through a directory junction.");
                    Require(!CustomContentStore.IsManagedFile(
                        Path.Combine(levelsJunction, "escape.config"), levelsJunction),
                        "Managed file validation accepted a directory junction.");
                    Require(!CustomContentStore.CreateDefaultMap(
                        levelsJunction, FixedInfo.FileExtension, GameManager.keyChars) &&
                        !File.Exists(Path.Combine(externalLevels, "newmap.config")),
                        "Default map creation wrote through a directory junction.");
                    Require(!CustomContentStore.CreateDefaultLevel(
                        levelsJunction, FixedInfo.FileExtension, GameManager.keyChars) &&
                        !File.Exists(Path.Combine(externalLevels, "newlv.config")),
                        "Default level creation wrote through a directory junction.");
                    CustomLevelSave blockedLevel = new CustomLevelSave
                    {
                        LvName = "blocked-level",
                        SavePath = Path.Combine(levelsJunction, "blocked-level.config")
                    };
                    Require(!CustomContentStore.SaveLevel(blockedLevel, levelsJunction, GameManager.keyChars) &&
                        !File.Exists(Path.Combine(externalLevels, "blocked-level.config")),
                        "Custom-level save wrote through a directory junction.");
                    CustomMapSave blockedMap = new CustomMapSave
                    {
                        MapName = "blocked-map",
                        SavePath = Path.Combine(levelsJunction, "blocked-map.config")
                    };
                    Require(!CustomContentStore.SaveMap(blockedMap, levelsJunction, GameManager.keyChars) &&
                        !File.Exists(Path.Combine(externalLevels, "blocked-map.config")),
                        "Custom-map save wrote through a directory junction.");
                }
                finally
                {
                    if (Directory.Exists(levelsJunction))
                        Directory.Delete(levelsJunction);
                }

                string danglingTarget = Path.Combine(outside, "dangling-target");
                string danglingJunction = Path.Combine(root, "custom", "dangling-levels");
                Directory.CreateDirectory(danglingTarget);
                try
                {
                    Require(CreateJunction(danglingJunction, danglingTarget),
                        "Could not create a temporary junction for the dangling-link test.");
                    Directory.Delete(danglingTarget, true);
                    Require(!CustomContentStore.IsManagedFile(
                        Path.Combine(danglingJunction, "escape.config"), danglingJunction),
                        "Managed path validation accepted a path beneath a dangling directory junction.");
                    Require(!CustomContentStore.CreateDefaultMap(
                        danglingJunction, FixedInfo.FileExtension, GameManager.keyChars) &&
                        !Directory.Exists(danglingTarget),
                        "Default map creation recreated a dangling junction target outside the managed directory.");
                    Require(!CustomContentStore.CreateDefaultLevel(
                        danglingJunction, FixedInfo.FileExtension, GameManager.keyChars) &&
                        !Directory.Exists(danglingTarget),
                        "Default level creation recreated a dangling junction target outside the managed directory.");
                    CustomContentStore.LoadMaps(
                        danglingJunction, FixedInfo.FileExtension, GameManager.keyChars, true, out bool danglingMapScanComplete);
                    Require(!danglingMapScanComplete && !Directory.Exists(danglingTarget),
                        "Map loader recreated a dangling junction target outside the managed directory.");
                    CustomContentStore.LoadLevels(
                        danglingJunction, FixedInfo.FileExtension, GameManager.keyChars, true, out bool danglingLevelScanComplete);
                    Require(!danglingLevelScanComplete && !Directory.Exists(danglingTarget),
                        "Level loader recreated a dangling junction target outside the managed directory.");
                }
                finally
                {
                    RemoveJunction(danglingJunction);
                }

                string sidecarTarget = Path.Combine(outside, "sidecar-target.txt");
                File.WriteAllText(sidecarTarget, "outside sentinel");
                string sidecarTempLink = Path.Combine(maps, "sidecar-temp.config.tmp");
                string sidecarBackupLink = Path.Combine(maps, "sidecar-backup.config.bak");
                try
                {
                    Require(CreateFileSymlink(sidecarTempLink, sidecarTarget),
                        "Could not create a temporary-file symlink for the write-sidecar test.");
                    CustomMapSave blockedTempMap = new CustomMapSave
                    {
                        MapName = "blocked-temp-sidecar",
                        SavePath = Path.Combine(maps, "sidecar-temp.config")
                    };
                    Require(!CustomContentStore.SaveMap(blockedTempMap, maps, GameManager.keyChars) &&
                        File.ReadAllText(sidecarTarget) == "outside sentinel",
                        "Custom-map save followed a pre-existing temporary-file symlink outside the managed directory.");
                }
                finally
                {
                    RemoveFileSymlink(sidecarTempLink);
                }

                try
                {
                    Require(CreateFileSymlink(sidecarBackupLink, sidecarTarget),
                        "Could not create a backup-file symlink for the write-sidecar test.");
                    CustomMapSave blockedBackupMap = new CustomMapSave
                    {
                        MapName = "blocked-backup-sidecar",
                        SavePath = Path.Combine(maps, "sidecar-backup.config")
                    };
                    Require(!CustomContentStore.SaveMap(blockedBackupMap, maps, GameManager.keyChars) &&
                        File.ReadAllText(sidecarTarget) == "outside sentinel",
                        "Custom-map save accepted a pre-existing backup-file symlink.");
                }
                finally
                {
                    RemoveFileSymlink(sidecarBackupLink);
                }
            }

            string canonical = Path.Combine(maps, "delete-order.config");
            string legacy = Path.ChangeExtension(canonical, FixedInfo.FileExtension);
            File.WriteAllText(canonical, "canonical");
            File.WriteAllText(canonical + ".bak", "canonical backup");
            File.WriteAllText(legacy, "legacy");
            File.WriteAllText(legacy + ".bak", "legacy backup");
            if (Application.platform == RuntimePlatform.WindowsEditor)
            {
                bool deleteFailedWhileCanonicalLocked;
                using (FileStream locked = new FileStream(canonical, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    deleteFailedWhileCanonicalLocked = !CustomContentStore.DeleteManagedFile(
                        canonical, maps, FixedInfo.FileExtension, "custom map");
                    Require(File.Exists(canonical), "Locked canonical custom map was deleted.");
                    Require(!File.Exists(canonical + ".bak") && !File.Exists(legacy + ".bak") && !File.Exists(legacy),
                        "Custom-content deletion did not remove backups before the canonical file.");
                }
                Require(deleteFailedWhileCanonicalLocked, "Locked canonical file did not fail deletion as expected.");
            }
            Require(CustomContentStore.DeleteManagedFile(canonical, maps, FixedInfo.FileExtension, "custom map"),
                "Custom map deletion retry failed.");
            Require(!File.Exists(canonical), "Custom map remained after successful deletion retry.");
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

    private static bool CreateJunction(string linkPath, string targetPath)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = "/c mklink /J \"" + linkPath + "\" \"" + targetPath + "\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process started = Process.Start(startInfo);
        if (started == null)
            return false;
        using (Process process = started)
        {
            process.WaitForExit();
            return process.ExitCode == 0 && Directory.Exists(linkPath);
        }
    }

    private static void RemoveJunction(string linkPath)
    {
        if (!HasPathEntry(linkPath))
            return;
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = "/c rmdir \"" + linkPath + "\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process started = Process.Start(startInfo);
        if (started == null)
            throw new InvalidOperationException("Could not start junction cleanup for " + linkPath);
        using (Process process = started)
        {
            process.WaitForExit();
            if (process.ExitCode != 0 || HasPathEntry(linkPath))
                throw new IOException("Could not remove temporary directory junction: " + linkPath);
        }
    }

    private static bool CreateFileSymlink(string linkPath, string targetPath)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = "/c mklink \"" + linkPath + "\" \"" + targetPath + "\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process started = Process.Start(startInfo);
        if (started == null)
            return false;
        using (Process process = started)
        {
            process.WaitForExit();
            return process.ExitCode == 0 && File.Exists(linkPath);
        }
    }

    private static void RemoveFileSymlink(string linkPath)
    {
        if (!HasPathEntry(linkPath))
            return;
        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = "/c del \"" + linkPath + "\"",
            CreateNoWindow = true,
            UseShellExecute = false
        };
        Process started = Process.Start(startInfo);
        if (started == null)
            throw new InvalidOperationException("Could not start file-symlink cleanup for " + linkPath);
        using (Process process = started)
        {
            process.WaitForExit();
            if (process.ExitCode != 0 || HasPathEntry(linkPath))
                throw new IOException("Could not remove temporary file symlink: " + linkPath);
        }
    }

    private static bool HasPathEntry(string path)
    {
        string directory = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            return false;
        string name = Path.GetFileName(path);
        string[] entries = Directory.GetFileSystemEntries(directory);
        for (int i = 0; i < entries.Length; i++)
        {
            if (string.Equals(Path.GetFileName(entries[i]), name, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
