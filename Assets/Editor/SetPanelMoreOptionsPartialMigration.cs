using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SetPanelMoreOptionsPartialMigration
{
    private static readonly string[] MoreOptionsMethods =
    {
        "SetMorePage", "InitMoreOption", "OpenMoreOption", "MoreOptionBack", "OpenQuickChatPage",
        "OpenStatisticsPage", "OpenHardPage", "OpenGraphicsPage", "MoreOptionRead", "CDDownBtn",
        "LightningBtn", "NormalSunBtn", "SunUpBtn", "SlowSunBtn", "RainFogBtn", "CardSlectorBtn"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.cs"));
        string moreOptionsSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.MoreOptions.cs"));

        Require(mainSource.Contains("public partial class SetPanel : MonoBehaviour") &&
            moreOptionsSource.Contains("public partial class SetPanel"),
            "SetPanel must retain the same MonoBehaviour identity across its partial source files.");

        MethodInfo[] methods = typeof(SetPanel).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < MoreOptionsMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(MoreOptionsMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SetPanel.cs still declares more-options method " + MoreOptionsMethods[i] + ".");
            Require(Regex.Matches(moreOptionsSource, pattern).Count == 1,
                "SetPanel.MoreOptions.cs must contain exactly one " + MoreOptionsMethods[i] + " declaration.");

            int compiledCount = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == MoreOptionsMethods[i])
                    compiledCount++;
            Require(compiledCount == 1,
                "Compiled SetPanel must expose exactly one " + MoreOptionsMethods[i] + " declaration.");
        }

        PropertyInfo page = typeof(SetPanel).GetProperty(
            "AllMoreOptionPage", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(page != null && page.PropertyType == typeof(GameObject) &&
            moreOptionsSource.Contains("moreOptionPresentation.AllMoreOptionPage"),
            "The original adapter-backed AllMoreOptionPage property must remain on SetPanel.");

        Require(mainSource.Contains("private IMoreOptionPresentation moreOptionPresentation;") &&
            mainSource.Contains("InitMoreOption();") == false &&
            moreOptionsSource.Contains("IGlobalLightContext globalLightContext = GlobalLightContextRegistry.Current;") &&
            moreOptionsSource.Contains("seedBankSettingsContext.IsCooldownDown") &&
            moreOptionsSource.Contains("PlayerManager.Instance.NormalSunUp") &&
            moreOptionsSource.Contains("SkyManager.Instance.SlowSunAutoCollect"),
            "More-options state must remain delegated through the existing presentation and gameplay context owners.");

        Debug.Log("[SetPanelMoreOptionsPartialMigration] PASS: 16 more-options methods and the adapter-backed page property remain on the same compiled SetPanel type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
