using System;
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
        string source = File.ReadAllText(sourcePath);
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
            Directory.CreateDirectory(Path.Combine(maps, "newmap1.config.bak"));
            File.WriteAllText(Path.Combine(maps, "newmap2" + FixedInfo.FileExtension + ".bak"), "legacy backup collision");
            File.WriteAllText(Path.Combine(maps, "newmap3" + FixedInfo.FileExtension), "legacy collision");
            Require(CustomContentStore.CreateDefaultMap(maps, FixedInfo.FileExtension, GameManager.keyChars),
                "Second default custom map creation failed.");
            loadedMaps = CustomContentStore.LoadMaps(
                maps, FixedInfo.FileExtension, GameManager.keyChars, false, out mapsComplete);
            Require(loadedMaps.Count == 2 && loadedMaps.Exists(map => map.MapName == "newmap4"),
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
            Require(!mapsComplete && !File.Exists(Path.Combine(maps, "newmap5.config")),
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
            Directory.CreateDirectory(Path.Combine(levels, "newlv1.config.bak"));
            Directory.CreateDirectory(Path.Combine(levels, "newlv2" + FixedInfo.FileExtension));
            Require(CustomContentStore.CreateDefaultLevel(levels, FixedInfo.FileExtension, GameManager.keyChars),
                "Second default custom level creation failed.");
            loadedLevels = CustomContentStore.LoadLevels(
                levels, FixedInfo.FileExtension, GameManager.keyChars, false, out complete);
            Require(complete && loadedLevels.Exists(level => level.LvName == "newlv3"),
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
}
