using System;
using System.Collections.Generic;
using System.IO;
using SaveClass;
using UnityEngine;

public partial class GameManager
{
    public void AddNewPlant(
        PlantType plantType)
    {
        PlantUnlockResult result = PlantUnlockService.TryUnlock(LocalPlayerSave, plantType);
        if (!result.Unlocked)
            return;

        if (UIManager.Instance != null && UIManager.Instance.ChooserPresentation != null)
            UIManager.Instance.ChooserPresentation.UnlockPlantCard(plantType);

        SaveUserInfo();

        if (result.UnlockedCount >= 49 &&
            AcvmentManager.Instance != null)
        {
            AcvmentManager.Instance.GetAchievement(
                Acvname.Plant49
            );
        }
    }

    public LvSave GetLvSave(int LVid)
    {
        if (CurrLvSeries == null)
            return null;

        int series = LVid / 10000;
        int currentSeries = LevelProgressStore.GetFirstSeries(CurrLvSeries);
        if (currentSeries == 0 || series != currentSeries)
            LoadLvInfo(series);

        return LevelProgressStore.FindSave(CurrLvSeries, LVid);
    }

    public void LoadLvInfo(int SeriesId)
    {
        if (!TryGetSelectedSeriesCounts(
                out int adventure,
                out int miniGame,
                out int puzzle))
        {
            return;
        }

        if (!IsValidProfileDirectory(lastSavePath))
        {
            Debug.LogWarning(
                "[GameManager] Refusing to load level progress outside the managed profile directory."
            );
            return;
        }

        string file = Path.Combine(lastSavePath, "Wsave" + SeriesId + ".config");
        string legacyFile = Path.Combine(lastSavePath, "Wsave" + SeriesId + FixedInfo.FileExtension);
        CurrLvSeries = LevelProgressStore.Load(
            file,
            legacyFile,
            SeriesId,
            adventure,
            miniGame,
            puzzle,
            keyChars,
            out string loadedFromPath,
            out bool migratedAlternateFile);

        if (!string.IsNullOrEmpty(loadedFromPath) && !string.Equals(loadedFromPath, file, System.StringComparison.Ordinal))
            Debug.LogWarning("[GameManager] Recovered level progress from alternate save file: " + loadedFromPath);

        if (migratedAlternateFile)
            LevelProgressStore.Save(file, CurrLvSeries, keyChars, "Migrated level progress");
    }

    public bool TryGetSelectedSeriesCounts(
        out int adventureCount,
        out int miniGameCount,
        out int puzzleCount)
    {
        IMapSeriesSelectionContext mapSelection = MapSeriesSelectionRegistry.Current;
        if (mapSelection != null)
        {
            return mapSelection.TryGetSelectedSeriesCounts(
                out adventureCount,
                out miniGameCount,
                out puzzleCount);
        }

        adventureCount = 0;
        miniGameCount = 0;
        puzzleCount = 0;
        return false;
    }

    public void SaveLvInfo(bool saveCurrLv)
    {
        if (CurrLvSeries == null ||
            LV.Instance == null ||
            !IsValidProfileDirectory(lastSavePath))
        {
            return;
        }

        List<LvSave> saves = LevelProgressStore.GetSaves(CurrLvSeries, LV.Instance.CurrLvId);

        if (saves == null ||
            saves.Count == 0)
        {
            return;
        }

        if (saveCurrLv)
        {
            int passTime = LVManager.Instance != null ? LVManager.Instance.PassTime : 0;
            LevelProgressStore.RecordLevelResult(CurrLvSeries, LV.Instance.CurrLvId, LV.Instance.IsEasy, passTime);
        }

        int firstValidIndex = saves.FindIndex(save => save != null);
        if (firstValidIndex < 0)
            return;

        int series = saves[firstValidIndex].LvId / 10000;

        string file =
            Path.Combine(
                lastSavePath,
                "Wsave" + series + ".config"
            );

        LevelProgressStore.Save(file, CurrLvSeries, keyChars);
    }
}
