using System;
using System.IO;
using System.Text;
using SaveClass;
using UnityEngine;

/// <summary>
/// Validates level-progress storage and result rules with temporary files/data.
/// The active profile, SelectMap and live level state are never changed.
/// </summary>
public static class LevelProgressStoreMigration
{
    private static readonly string SummaryPath = Path.GetFullPath(Path.Combine(
        Application.dataPath, "..", "AuditReports", "UnityEditor", "LevelProgressStore-migration-summary.md"));

    public static void ValidateCurrentProject()
    {
        ValidateFacadeSource();
        ValidateProgressRoundTrips();
        Directory.CreateDirectory(Path.GetDirectoryName(SummaryPath));
        File.WriteAllText(SummaryPath,
            "# Level progress store extraction\n\n" +
            "- `LevelProgressStore` owns Wsave file recovery, legacy filename migration, list normalization, level ID generation, level-category selection and easy/hard result-recording rules.\n" +
            "- `GameManager` retains the public progress facade and current-level lifecycle; selected map-series counts and selection are supplied through `IMapSeriesSelectionContext`.\n" +
            "- `LvSeries`/`LvSave` serialized schemas and `Wsave{series}.config` encryption/format remain unchanged.\n" +
            "- Real temporary-filesystem validation: canonical load/save, backup and legacy recovery, empty-save fallback, list sizing/IDs, result best-times/counters and cleanup: PASS.\n" +
            "- No user progress file or live level state was changed.\n",
            new UTF8Encoding(false));

        Debug.Log("LevelProgressStore integration validation: PASS (progress recovery, normalization and result recording).");
    }

    private static void ValidateFacadeSource()
    {
        string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.cs"));
        string source = File.ReadAllText(sourcePath) + File.ReadAllText(
            Path.Combine(Path.GetDirectoryName(sourcePath), "GameManager.Progress.cs"));
        Require(source.Contains("LevelProgressStore.Load("), "GameManager.LoadLvInfo no longer delegates progress loading.");
        Require(source.Contains("LevelProgressStore.Save(file, CurrLvSeries, keyChars)"), "GameManager.SaveLvInfo no longer delegates progress persistence.");
        Require(source.Contains("LevelProgressStore.RecordLevelResult("), "GameManager no longer delegates result-recording rules.");
        Require(source.Contains("LevelProgressStore.FindSave(CurrLvSeries, LVid)"), "GameManager.GetLvSave no longer uses the progress data service.");
        Require(source.Contains("TryGetSelectedSeriesCounts("), "GameManager no longer obtains scene-specific level counts through the map-series context.");
        Require(!source.Contains("SelectMap.Instance") && !source.Contains("MapStoneBase"), "GameManager still depends on concrete map-selection presentation types.");
    }

    private static void ValidateProgressRoundTrips()
    {
        string root = Path.Combine(Path.GetTempPath(), "PvZLevelProgressAudit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string file = Path.Combine(root, "Wsave1.config");
        string legacyFile = Path.Combine(root, "Wsave1" + FixedInfo.FileExtension);

        try
        {
            LvSeries initial = new LvSeries();
            initial.LvSaves.Add(new LvSave { LvId = 10001, PassTime = 60, PassNum = 2, HardPTime = 90, HardPNum = 1 });
            initial.LvSavesMiniGame.Add(new LvSave { LvId = 11001 });
            initial.LvSavesPuzzle.Add(new LvSave { LvId = 12001 });
            Require(LevelProgressStore.Save(file, initial, GameManager.keyChars), "Canonical level progress save failed.");

            LvSeries loaded = LevelProgressStore.Load(file, legacyFile, 1, 2, 2, 1, GameManager.keyChars,
                out string loadedFrom, out bool migrated);
            Require(loadedFrom == file && !migrated, "Canonical level progress path was not preferred.");
            Require(loaded.LvSaves.Count == 2 && loaded.LvSavesMiniGame.Count == 2 && loaded.LvSavesPuzzle.Count == 1,
                "Level progress lists were not normalized to the map's level counts.");
            Require(loaded.LvSaves[1].LvId == 10002 && loaded.LvSavesMiniGame[1].LvId == 11002,
                "New level IDs did not preserve the series/category encoding.");

            LvSave easy = loaded.LvSaves[0];
            Require(LevelProgressStore.RecordLevelResult(loaded, 10001, true, 50), "Easy result was not recorded.");
            Require(easy.PassTime == 50 && easy.PassNum == 3, "Easy best time/pass count did not update correctly.");
            Require(LevelProgressStore.RecordLevelResult(loaded, 10001, true, 70), "Repeated easy result was not recorded.");
            Require(easy.PassTime == 50 && easy.PassNum == 4, "A slower easy run replaced the best time or missed its counter.");
            Require(LevelProgressStore.RecordLevelResult(loaded, 10001, false, 80), "Hard result was not recorded.");
            Require(easy.HardPTime == 80 && easy.HardPNum == 2, "Hard best time/pass count did not update correctly.");
            Require(ReferenceEquals(LevelProgressStore.GetSaves(loaded, 10001), loaded.LvSaves) &&
                ReferenceEquals(LevelProgressStore.GetSaves(loaded, 11001), loaded.LvSavesMiniGame) &&
                ReferenceEquals(LevelProgressStore.GetSaves(loaded, 12001), loaded.LvSavesPuzzle),
                "Level ID category routing changed.");
            Require(ReferenceEquals(LevelProgressStore.FindSave(loaded, 10001), loaded.LvSaves[0]) &&
                ReferenceEquals(LevelProgressStore.FindSave(loaded, 11001), loaded.LvSavesMiniGame[0]) &&
                ReferenceEquals(LevelProgressStore.FindSave(loaded, 12001), loaded.LvSavesPuzzle[0]) &&
                LevelProgressStore.FindSave(loaded, 19999) == null && LevelProgressStore.FindSave(null, 10001) == null,
                "Level ID lookup did not return the first matching save or handle missing data.");
            Require(LevelProgressStore.GetFirstSeries(loaded) == 1, "First populated series was not identified correctly.");
            Require(LevelProgressStore.Save(file, loaded, GameManager.keyChars), "Updated level progress save failed.");

            File.WriteAllText(file + ".bak", ProfileStorageService.Encrypt(JsonUtility.ToJson(initial), GameManager.keyChars));
            File.WriteAllText(file, ProfileStorageService.Encrypt(JsonUtility.ToJson(new LvSeries()), GameManager.keyChars));
            loaded = LevelProgressStore.Load(file, legacyFile, 1, 1, 1, 1, GameManager.keyChars,
                out loadedFrom, out migrated);
            Require(loadedFrom == file + ".bak" && migrated && loaded.LvSaves.Count == 1,
                "Empty canonical progress did not recover from the backup.");

            File.Delete(file);
            File.Delete(file + ".bak");
            File.WriteAllText(legacyFile, ProfileStorageService.Encrypt(JsonUtility.ToJson(initial), GameManager.keyChars));
            loaded = LevelProgressStore.Load(file, legacyFile, 1, 1, 1, 1, GameManager.keyChars,
                out loadedFrom, out migrated);
            Require(loadedFrom == legacyFile && migrated, "Legacy Wsave filename was not recovered.");

            Require(LevelProgressStore.Save(file, loaded, GameManager.keyChars, "Migrated level progress"),
                "Recovered legacy progress could not be written to the canonical filename.");
            Require(File.Exists(file) && !File.Exists(file + ".tmp"), "Progress migration did not produce a clean canonical file.");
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
