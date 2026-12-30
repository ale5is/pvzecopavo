using System.Collections.Generic;
using System.IO;
using SaveClass;
using UnityEngine;

/// <summary>
/// Owns level-progress persistence, legacy recovery, series normalization and
/// result-recording rules. GameManager remains the active-profile facade.
/// </summary>
public static class LevelProgressStore
{
    public static LvSeries Load(
        string file,
        string legacyFile,
        int seriesId,
        int adventureCount,
        int miniGameCount,
        int puzzleCount,
        char[] keyChars,
        out string loadedFromPath,
        out bool migratedAlternateFile)
    {
        loadedFromPath = string.Empty;
        migratedAlternateFile = false;
        LvSeries series = null;
        string[] candidates = { file, file + ".bak", legacyFile, legacyFile + ".bak" };

        for (int i = 0; i < candidates.Length; i++)
        {
            string candidate = candidates[i];
            if (!File.Exists(candidate))
                continue;

            try
            {
                if (!MyTool.TryParseJson<LvSeries>(
                    ProfileStorageService.Decrypt(File.ReadAllText(candidate), keyChars),
                    out LvSeries parsed) || parsed == null)
                {
                    continue;
                }

                if ((parsed.LvSaves == null || parsed.LvSaves.Count == 0) &&
                    (parsed.LvSavesMiniGame == null || parsed.LvSavesMiniGame.Count == 0) &&
                    (parsed.LvSavesPuzzle == null || parsed.LvSavesPuzzle.Count == 0))
                {
                    Debug.LogWarning("[GameManager] Ignoring empty level-progress candidate: " + candidate);
                    continue;
                }

                series = parsed;
                loadedFromPath = candidate;
                migratedAlternateFile = i >= 2 || i == 1;
                break;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[GameManager] Could not load level progress '" + candidate + "': " + exception.Message);
            }
        }

        if (series == null)
            series = new LvSeries();

        if (series.LvSaves == null)
            series.LvSaves = new List<LvSave>();
        if (series.LvSavesMiniGame == null)
            series.LvSavesMiniGame = new List<LvSave>();
        if (series.LvSavesPuzzle == null)
            series.LvSavesPuzzle = new List<LvSave>();

        while (series.LvSaves.Count < adventureCount)
        {
            series.LvSaves.Add(new LvSave
            {
                LvId = seriesId * 10000 + series.LvSaves.Count + 1
            });
        }

        while (series.LvSavesMiniGame.Count < miniGameCount)
        {
            series.LvSavesMiniGame.Add(new LvSave
            {
                LvId = seriesId * 11000 + series.LvSavesMiniGame.Count + 1
            });
        }

        while (series.LvSavesPuzzle.Count < puzzleCount)
        {
            series.LvSavesPuzzle.Add(new LvSave
            {
                LvId = seriesId * 12000 + series.LvSavesPuzzle.Count + 1
            });
        }

        while (series.LvSavesMiniGame.Count > miniGameCount)
            series.LvSavesMiniGame.RemoveAt(series.LvSavesMiniGame.Count - 1);
        while (series.LvSavesPuzzle.Count > puzzleCount)
            series.LvSavesPuzzle.RemoveAt(series.LvSavesPuzzle.Count - 1);

        return series;
    }

    public static bool Save(string file, LvSeries series, char[] keyChars, string context = "Level progress save")
    {
        if (string.IsNullOrWhiteSpace(file) || series == null)
            return false;

        string contents = ProfileStorageService.Encrypt(JsonUtility.ToJson(series), keyChars);
        return ProfileStorageService.TryWriteFile(file, contents, context);
    }

    public static List<LvSave> GetSaves(LvSeries series, int levelId)
    {
        if (series == null)
            return null;

        int type = (levelId % 10000) / 1000;
        if (type == 1)
            return series.LvSavesMiniGame;
        if (type == 2)
            return series.LvSavesPuzzle;
        return series.LvSaves;
    }

    public static LvSave FindSave(LvSeries series, int levelId)
    {
        List<LvSave> saves = GetSaves(series, levelId);
        if (saves == null)
            return null;

        for (int i = 0; i < saves.Count; i++)
        {
            LvSave save = saves[i];
            if (save != null && save.LvId == levelId)
                return save;
        }

        return null;
    }

    public static int GetFirstSeries(LvSeries series)
    {
        if (series == null)
            return 0;

        List<List<LvSave>> saveLists = new List<List<LvSave>>
        {
            series.LvSaves,
            series.LvSavesMiniGame,
            series.LvSavesPuzzle
        };

        for (int i = 0; i < saveLists.Count; i++)
        {
            List<LvSave> saves = saveLists[i];
            if (saves == null)
                continue;

            for (int j = 0; j < saves.Count; j++)
            {
                if (saves[j] != null)
                    return saves[j].LvId / 10000;
            }
        }

        return 0;
    }

    public static bool RecordLevelResult(LvSeries series, int levelId, bool isEasy, int passTime)
    {
        LvSave save = FindSave(series, levelId);
        if (save == null)
            return false;

        if (isEasy)
        {
            if (passTime > 10 && (save.PassTime <= 10 || passTime < save.PassTime))
                save.PassTime = passTime;
            save.PassNum++;
        }
        else
        {
            if (passTime > 10 && (save.HardPTime <= 10 || passTime < save.HardPTime))
                save.HardPTime = passTime;
            save.HardPNum++;
        }

        return true;
    }
}
