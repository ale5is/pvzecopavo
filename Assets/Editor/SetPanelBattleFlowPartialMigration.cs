using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SetPanelBattleFlowPartialMigration
{
    private static readonly string[] BattleFlowMethods =
    {
        "SetGameSpeed", "ShowPanel", "LvReset", "RestartScene", "BackMainScene",
        "DoClientQuit", "CloseSetPanel", "XSpeedButton"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.cs"));
        string partialSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.BattleFlow.cs"));

        Require(mainSource.Contains("public partial class SetPanel : MonoBehaviour") &&
            partialSource.Contains("public partial class SetPanel") &&
            typeof(SetPanel).IsSubclassOf(typeof(MonoBehaviour)),
            "Battle-flow extraction must preserve the original SetPanel MonoBehaviour identity.");

        for (int i = 0; i < BattleFlowMethods.Length; i++)
        {
            string methodName = BattleFlowMethods[i];
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(methodName) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SetPanel.cs still declares battle-flow method " + methodName + ".");
            Require(Regex.Matches(partialSource, pattern).Count == 1,
                "SetPanel.BattleFlow.cs must declare " + methodName + " exactly once.");

            MethodInfo[] compiled = typeof(SetPanel).GetMethods(
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == methodName)
                    count++;
            Require(count == 1, "Compiled SetPanel must expose exactly one " + methodName + ".");
        }

        Require(partialSource.Contains("UIManager.Instance.ConfirmPanelPresentation.InitEvent(") &&
            partialSource.Contains("GameManager.Instance.isClient") &&
            partialSource.Contains("GameManager.Instance.isOnline") &&
            partialSource.Contains("OnlineNetworkClient.Instance.CloseClient()") &&
            partialSource.Contains("Time.timeScale = 0f") &&
            partialSource.Contains("Time.timeScale = 1f") &&
            partialSource.Contains("AudioManager.Instance.StopBgAudio()") &&
            partialSource.Contains("AudioManager.Instance.ResumeBgAudio()"),
            "Battle-flow callbacks must preserve confirmation, authority guards, pause, audio and time-scale paths.");

        Require(mainSource.Contains("public bool isOpen;") &&
            mainSource.Contains("private bool wasBattle;") &&
            mainSource.Contains("private static readonly WaitForSeconds QuickChatWait"),
            "SetPanel runtime state and unrelated quick-chat timing state must remain on the original component.");

        Debug.Log("[SetPanelBattleFlowPartialMigration] PASS: eight battle-flow methods moved to a partial; original SetPanel component, compiled API, authority guards, pause/audio transitions and confirmation paths remain intact.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
