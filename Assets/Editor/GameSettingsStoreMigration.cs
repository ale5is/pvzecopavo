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
            "- Real temporary-filesystem validation: canonical load/save, backup recovery, empty canonical fallback, legacy defaults, one-time visible FPS/CPU/RAM preference migration, explicit preference preservation, clamping and no-temp-file cleanup: PASS.\n" +
            "- No user settings file, screen state, audio state or scene object was changed.\n",
            new UTF8Encoding(false));

        Debug.Log("GameSettingsStore integration validation: PASS (settings persistence, backup fallback and legacy normalization).");
    }

    private static void ValidateFacadeSource()
    {
        string sourcePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/GameManager.cs"));
        string source = File.ReadAllText(sourcePath);
        string setPanelSource = File.ReadAllText("Assets/Scripts/05_UI/SetPanel.cs") +
            File.ReadAllText("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs");
        string playerSettings = File.ReadAllText("ProjectSettings/ProjectSettings.asset");
        Require(source.Contains("GameSettingsStore.TryLoad("), "GameManager.LoadSetting no longer delegates settings loading.");
        Require(source.Contains("GameSettingsStore.Save("), "GameManager.SaveSetting no longer delegates settings persistence.");
        Require(source.Contains("UIManager.Instance.SetPanel.SaveInit(setting)"), "GameManager no longer applies loaded settings through the existing UI facade.");
        Require(source.Contains("UIManager.Instance.SetPanel.ApplyStartupResolution()"), "GameManager no longer applies the default desktop resolution when no settings file exists.");
        Require(setPanelSource.Contains("ApplyStartupResolution();") &&
            setPanelSource.Contains("Application.isMobilePlatform"), "SetPanel must apply the default desktop resolution on startup without forcing desktop dimensions on mobile.");
        Require(setPanelSource.Contains("FullScreenMode.ExclusiveFullScreen") &&
            setPanelSource.Contains("FullScreenMode.Windowed") &&
            setPanelSource.Contains("public void SyncFullScreenState()") &&
            setPanelSource.Contains("Screen.resolutions") &&
            setPanelSource.Contains("ResolutionUpBtn()") &&
            setPanelSource.Contains("ResolutionDownBtn()"), "Desktop resolution changes must use supported monitor modes and synchronize native Alt+Enter changes.");
        string uiManagerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
        Require(uiManagerSource.Contains("SetPanel?.ApplyStartupResolution()"), "The always-active UIManager must apply resolution when the Settings panel hierarchy is inactive at startup.");
        Require(uiManagerSource.Contains("SetFrameDisplayVisible(SetPanel == null || SetPanel.isDisFrame)"), "The always-active UIManager must apply FPS/CPU/RAM overlay visibility when SetPanel is inactive at startup.");
        Require(uiManagerSource.Contains("SetPanel?.SyncFullScreenState()"), "The always-active UIManager must synchronize fullscreen state after native Alt+Enter changes.");
        Require(playerSettings.Contains("defaultScreenWidth: 1920") &&
            playerSettings.Contains("defaultScreenHeight: 1080") &&
            playerSettings.Contains("defaultIsNativeResolution: 0"), "Windows Player defaults must use the 1920x1080 project resolution instead of the desktop native resolution.");
        string gameplayScene = File.ReadAllText("Assets/Scenes/GameplayUI.unity");
        string bootScene = File.ReadAllText("Assets/Scenes/Boot.unity");
        string mobileCanvasPolicySource = File.ReadAllText("Assets/Scripts/00_Core/MobileCanvasScalerPolicy.cs");
        Require(gameplayScene.Contains("m_ScreenMatchMode: 2") &&
            bootScene.Contains("m_ScreenMatchMode: 2") &&
            mobileCanvasPolicySource.Contains("CanvasScaler.ScreenMatchMode.Shrink") &&
            mobileCanvasPolicySource.Contains("CanvasScaler.ScreenMatchMode.Expand"),
            "Main UI CanvasScalers must use Shrink on mobile while MobileCanvasScalerPolicy preserves Expand on desktop.");
        Require(!source.Contains("Screen.fullScreen = setting.isFullScreen"), "GameManager must not overwrite the explicit resolution/fullscreen mode applied by SetPanel.SaveInit.");
        Require(source.Contains("setting.isRainFog = SkyManager.Instance.isRainFog"), "GameManager no longer captures the current weather setting.");
        Require(source.Contains("setting.isCardSelector = seedBankPersistenceContext.CardSelector"), "GameManager no longer captures the card-selector setting through its persistence context.");
        Require(setPanelSource.Contains("public bool isDisFrame = true;"), "New installs must show the FPS/CPU/RAM overlay by default.");
        Require(setPanelSource.Contains("UIManager.Instance.SetFrameDisplayVisible(isDisFrame)"), "SetPanel startup must apply the default FPS/CPU/RAM overlay visibility when no settings file exists.");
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
                resolutionWidth = 1920,
                resolutionHeight = 1080,
                resolutionPreferenceVersion = GameSettingsStore.CurrentResolutionPreferenceVersion,
                frameDisplayPreferenceVersion = GameSettingsStore.CurrentFrameDisplayPreferenceVersion,
                FrameType = 3,
                isDisFrame = false,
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
                "{\"lastLoadSavePath\":\"legacy-profile\",\"bgmVolume\":0.25,\"soundVolume\":0.5,\"isF1080P\":false,\"FrameType\":1}");
            File.Delete(file + ".bak");
            Require(GameSettingsStore.TryLoad(file, 2, 0, out loaded, out loadedFrom) &&
                loaded != null && !loaded.isMaxPerformance && loaded.normalQualityLevel == 2 &&
                loaded.FrameType == 1 && loaded.isF1080P &&
                loaded.resolutionWidth == 1920 && loaded.resolutionHeight == 1080 &&
                loaded.resolutionPreferenceVersion == GameSettingsStore.CurrentResolutionPreferenceVersion &&
                loaded.isDisFrame &&
                loaded.frameDisplayPreferenceVersion == GameSettingsStore.CurrentFrameDisplayPreferenceVersion &&
                loadedFrom == file,
                "Legacy settings defaults were not applied.");

            File.WriteAllText(file,
                "{\"lastLoadSavePath\":\"explicit-frame-choice\",\"isDisFrame\":false,\"frameDisplayPreferenceVersion\":1}");
            Require(GameSettingsStore.TryLoad(file, 2, 0, out loaded, out loadedFrom) &&
                loaded != null && !loaded.isDisFrame &&
                loaded.frameDisplayPreferenceVersion == GameSettingsStore.CurrentFrameDisplayPreferenceVersion,
                "An explicit current-version FPS/CPU/RAM overlay preference was not preserved.");

            File.WriteAllText(file,
                "{\"lastLoadSavePath\":\"current-profile\",\"isF1080P\":false,\"resolutionPreferenceVersion\":1}");
            Require(GameSettingsStore.TryLoad(file, 2, 0, out loaded, out loadedFrom) &&
                loaded != null && !loaded.isF1080P &&
                loaded.resolutionWidth == 1280 && loaded.resolutionHeight == 720 &&
                loaded.resolutionPreferenceVersion == GameSettingsStore.CurrentResolutionPreferenceVersion,
                "A version-one explicit 720p preference was not migrated correctly.");

            File.WriteAllText(file,
                "{\"lastLoadSavePath\":\"custom-profile\",\"resolutionWidth\":1600,\"resolutionHeight\":900,\"resolutionPreferenceVersion\":2}");
            Require(GameSettingsStore.TryLoad(file, 2, 0, out loaded, out loadedFrom) &&
                loaded != null && loaded.resolutionWidth == 1600 && loaded.resolutionHeight == 900,
                "A custom resolution preference was not preserved.");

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
