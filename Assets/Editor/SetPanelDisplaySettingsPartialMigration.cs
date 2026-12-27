using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SetPanelDisplaySettingsPartialMigration
{
    private static readonly string[] DisplayMethods =
    {
        "SyncFullScreenState", "CreateMaximumPerformanceControl", "RefreshMaximumPerformanceUI",
        "ToggleMaximumPerformance", "SetFrameType", "VsyncBtn", "FrameUpBtn", "FrameDownBtn",
        "ChangeFrame", "ResolutionUpBtn", "ResolutionDownBtn", "ChangeResolution",
        "EnsureResolutionOptions", "ApplyResolution", "ApplyStartupResolution", "FrameDisplayBtn",
        "FullScreenButton", "IsMobileResolutionPlatform"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.cs"));
        string displaySource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.DisplaySettings.cs"));

        Require(mainSource.Contains("public partial class SetPanel : MonoBehaviour") &&
            displaySource.Contains("public partial class SetPanel"),
            "SetPanel must remain the same MonoBehaviour across its partial source files.");

        MethodInfo[] methods = typeof(SetPanel).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < DisplayMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+(?:(?:static)\s+)?[^\n]*\b" +
                Regex.Escape(DisplayMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SetPanel.cs still declares display-settings method " + DisplayMethods[i] + ".");
            Require(Regex.Matches(displaySource, pattern).Count == 1,
                "SetPanel.DisplaySettings.cs must contain exactly one " + DisplayMethods[i] + " declaration.");

            int compiledCount = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == DisplayMethods[i])
                    compiledCount++;
            Require(compiledCount == 1,
                "Compiled SetPanel must expose exactly one " + DisplayMethods[i] + " declaration.");
        }

        Require(displaySource.Contains("DisplayResolutionOptionsCatalog.Build(") &&
            displaySource.Contains("DisplayResolutionOptionsCatalog.TryCycle(") &&
            displaySource.Contains("FrameRateCatalog.Resolve(frameType)") &&
            displaySource.Contains("MobileDisplayResolution.TryApply(width, height, out string error)") &&
            displaySource.Contains("PerformanceMode.SetMaximumPerformance(isMaxPerformance)"),
            "Display settings must keep their existing policy/catalogue/service dependencies in the partial.");

        Require(mainSource.Contains("private int resolutionWidth = 1920;") &&
            mainSource.Contains("private int resolutionHeight = 1080;") &&
            mainSource.Contains("private readonly List<Vector2Int> availableResolutions") &&
            mainSource.Contains("CreateMaximumPerformanceControl();") &&
            mainSource.Contains("Application.targetFrameRate = SetFrameType(FrameType);"),
            "SetPanel must retain settings state and its original Awake/Start integration points.");

        Require(typeof(SetPanel).GetProperty("ResolutionWidth", BindingFlags.Instance | BindingFlags.Public) != null &&
            typeof(SetPanel).GetProperty("ResolutionHeight", BindingFlags.Instance | BindingFlags.Public) != null,
            "SetPanel public resolution read-only properties changed during extraction.");

        Debug.Log("[SetPanelDisplaySettingsPartialMigration] PASS: 18 display/performance methods and two properties remain on the same compiled SetPanel type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
