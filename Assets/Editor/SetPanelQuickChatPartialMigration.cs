using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SetPanelQuickChatPartialMigration
{
    private static readonly string[] QuickChatMethods =
    {
        "QuickChat1Btn", "QuickChat2Btn", "QuickChat3Btn", "SendQuickChat",
        "WaitLimit", "OpenQuickChatBtn"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.cs"));
        string partialSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.QuickChat.cs"));
        string helperSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.SettingsActions.cs"));

        Require(mainSource.Contains("public partial class SetPanel : MonoBehaviour") &&
            partialSource.Contains("public partial class SetPanel") &&
            typeof(SetPanel).IsSubclassOf(typeof(MonoBehaviour)),
            "Quick-chat extraction must preserve the original SetPanel MonoBehaviour identity.");

        MethodInfo[] compiled = typeof(SetPanel).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < QuickChatMethods.Length; i++)
        {
            string methodName = QuickChatMethods[i];
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(methodName) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SetPanel.cs still declares quick-chat action " + methodName + ".");
            Require(Regex.Matches(partialSource, pattern).Count == 1,
                "SetPanel.QuickChat.cs must declare " + methodName + " exactly once.");

            int compiledCount = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == methodName)
                    compiledCount++;
            Require(compiledCount == 1,
                "Compiled SetPanel must expose exactly one " + methodName + ".");
        }

        Require(mainSource.Contains("private bool QuickChatLimit;") &&
            mainSource.Contains("private static readonly WaitForSeconds QuickChatWait") &&
            mainSource.Contains("public bool TryGetQuickChatText(int slot, out string text)") &&
            mainSource.Contains("public void SetQuickChatGroupActive(bool active)"),
            "Quick-chat throttle state and the public settings/presentation bridge methods must remain on SetPanel.");

        Require(partialSource.Contains("SendQuickChat(1)") &&
            partialSource.Contains("SendQuickChat(2)") &&
            partialSource.Contains("SendQuickChat(3)") &&
            partialSource.Contains("StartCoroutine(WaitLimit())") &&
            partialSource.Contains("ChatInput.Instance.SendMessageToAll(") &&
            partialSource.Contains("yield return QuickChatWait") &&
            partialSource.Contains("OpenQuickChat = !OpenQuickChat") &&
            helperSource.Contains("private void SetCheck(Image image, bool value)") &&
            helperSource.Contains("private void PlayButtonSound()"),
            "Quick-chat button callbacks must preserve dispatch, throttle, message delivery, toggle and sound behavior.");

        Debug.Log("[SetPanelQuickChatPartialMigration] PASS: six quick-chat action methods moved to a partial; public bridge methods, throttle state and compiled SetPanel API remain intact.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
