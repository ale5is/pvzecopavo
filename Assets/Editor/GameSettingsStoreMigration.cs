using System;
using System.IO;
using System.Text;
using SaveClass;
using UnityEngine;

/// <summary>
/// Exercises settings persistence and legacy normalization with temporary files.
/// No runtime UI, screen settings or user save paths are changed.
/// </summary>
public static class GameSettingsStoreMigration
{
    private static readonly string SummaryPath = Path.GetFullPath(Path.Combine(
        Application.dataPath, "..", "AuditReports", "UnityEditor", "GameSettingsStore-migration-summary.md"));

    public static void ValidateCurrentProject()
    {
        ValidateFacadeSource();
        ValidateSettingsRoundTrips();
        Directory.CreateDirectory(Path.GetDirectoryName(SummaryPath));
        File.WriteAllText(SummaryPath,
            "# Game settings store extraction\n\n" +
            "- `GameSettingsStore` owns settings-file read/write, backup fallback, empty-file rejection, legacy defaults and value normalization.\n" +
            "- `GameManager` retains `LoadSetting`/`SaveSetting` and continues to apply settings to SetPanel, Screen, profile selection, audio and gameplay systems.\n" +
            "- The `SettingSave` serialized schema and `FixedInfo.SettingInfoName` file path are unchanged.\n" +
            "- Real temporary-filesystem validation: canonical load/save, backup recovery, empty canonical fallback, legacy defaults, clamping and no-temp-file cleanup: PASS.\n" +
            "- No user settings file, screen state, audio state or scene object was changed.\n",
            new UTF8Encoding(false));

        Debug.Log("GameSettingsStore integration validation: PASS (settings persistence, backup fallback and legacy normalization).");
    }

    private static void ValidateFacadeSource()
    {
        string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.cs"));
        string source = File.ReadAllText(sourcePath);
        Require(source.Contains("GameSettingsStore.TryLoad("), "GameManager.LoadSetting no longer delegates settings loading.");
        Require(source.Contains("GameSettingsStore.Save("), "GameManager.SaveSetting no longer delegates settings persistence.");
        Require(source.Contains("UIManager.Instance.SetPanel.SaveInit(setting)"), "GameManager no longer applies loaded settings through the existing UI facade.");
        Require(source.Contains("Screen.fullScreen = setting.isFullScreen"), "GameManager no longer applies the saved fullscreen state.");
        Require(source.Contains("setting.isRainFog = SkyManager.Instance.isRainFog"), "GameManager no longer captures the current weather setting.");
        Require(source.Contains("setting.isCardSelector = seedBankPersistenceContext.CardSelector"), "GameManager no longer captures the card-selector setting through its persistence context.");
    }

    private static void ValidateSettingsRoundTrips()
    {
        string root = Path.Combine(Path.GetTempPath(), "PvZGameSettingsAudit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string file = Path.Combine(root, FixedInfo.SettingInfoName);

        try
        {
            SettingSave initial = new SettingSave
            {
                lastLoadSavePath = Path.Combine(root, "profile"),
                bgmVolume = 0.35f,
                soundVolume = 0.8f,
                isFullScreen = true,
                isF1080P = true,
                FrameType = 3,
                isVsync = true,
                isRainFog = true,
                isCardSelector = false,
                isMaxPerformance = true,
                normalQualityLevel = 2
            };
            Require(GameSettingsStore.Save(file, initial), "Canonical settings save failed.");
            Require(GameSettingsStore.TryLoad(file, 1, 5, out SettingSave loaded, out string loadedFrom) &&
                loaded != null && loadedFrom == file && Mathf.Abs(loaded.bgmVolume - 0.35f) < 0.0001f &&
                Mathf.Abs(loaded.soundVolume - 0.8f) < 0.0001f && loaded.isFullScreen && loaded.isMaxPerformance,
                "Canonical settings round-trip failed.");

            SettingSave backup = new SettingSave
            {
                bgmVolume = 1.5f,
                soundVolume = -0.5f,
                FrameType = 9,
                normalQualityLevel = 9,
                isMaxPerformance = true
            };
            File.WriteAllText(file + ".bak", JsonUtility.ToJson(backup));
            File.WriteAllText(file, "{}");
            Require(GameSettingsStore.TryLoad(file, 2, 4, out loaded, out loadedFrom) &&
                loadedFrom == file + ".bak" && Mathf.Abs(loaded.bgmVolume - 1f) < 0.0001f &&
                Mathf.Abs(loaded.soundVolume) < 0.0001f && loaded.FrameType == 5 &&
                loaded.normalQualityLevel == 3 && loaded.isMaxPerformance,
                "Empty canonical settings did not fall back to the normalized backup.");

            File.WriteAllText(file,
                "{\"lastLoadSavePath\":\"legacy-profile\",\"bgmVolume\":0.25,\"soundVolume\":0.5,\"FrameType\":1}");
            File.Delete(file + ".bak");
            Require(GameSettingsStore.TryLoad(file, 2, 0, out loaded, out loadedFrom) &&
                loaded != null && !loaded.isMaxPerformance && loaded.normalQualityLevel == 2 &&
                loaded.FrameType == 1 && loadedFrom == file,
                "Legacy settings defaults were not applied.");

            Require(!File.Exists(file + ".tmp"), "Settings persistence left a temporary file behind.");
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
