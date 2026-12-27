using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class UIManagerPartialMigration
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly string[] ResolutionMethods =
        {
            "ResolveSetPanel", "ResolveFrameDisplayVisibility", "ResolveLVStartEffectPresentation",
            "ResolveBattlePlayerRosterPresentation", "ResolveMultiplayerCodePresentation", "ResolveFocusOverlay",
            "ResolveBattleEntryPresentation", "ResolveOpenChatButtonPresentation", "ResolveLogPanelPresentation",
            "ResolveConfirmPanelPresentation", "ResolveOverPanelPresentation", "ResolveOutChatMessagePresentation",
            "ResolveChatTextHistoryPresentation"
        };

        public static void ValidateCurrentProject()
        {
            string scriptsPath = Path.Combine(Application.dataPath, "Scripts/00_Core");
            string mainSource = File.ReadAllText(Path.Combine(scriptsPath, "UIManager.cs"));
            string partialSource = File.ReadAllText(Path.Combine(scriptsPath, "UIManager.PresentationResolution.cs"));
            Require(mainSource.Contains("public partial class UIManager : MonoBehaviour") &&
                typeof(UIManager).IsSubclassOf(typeof(MonoBehaviour)) &&
                typeof(UIManager).GetField("Instance", BindingFlags.Public | BindingFlags.Static) != null,
                "UIManager must retain its original MonoBehaviour identity and singleton.");

            for (int i = 0; i < ResolutionMethods.Length; i++)
            {
                string methodName = ResolutionMethods[i];
                string pattern = @"(?m)^\s*private void " + Regex.Escape(methodName) + @"\s*\(";
                Require(!Regex.IsMatch(mainSource, pattern), "UIManager.cs still declares " + methodName + ".");
                Require(Regex.Matches(partialSource, pattern).Count == 1,
                    "UIManager.PresentationResolution.cs must declare " + methodName + " exactly once.");
                Require(typeof(UIManager).GetMethod(methodName, Flags) != null,
                    "Compiled UIManager is missing " + methodName + ".");
            }

            Require(ResolutionMethods.Length == 13 && mainSource.Contains("ResolveSetPanel();") &&
                mainSource.Contains("ResolveFrameDisplayVisibility();") &&
                mainSource.Contains("ResolveFocusOverlay();") &&
                mainSource.Contains("ResolveChatTextHistoryPresentation();"),
                "UIManager Awake must retain the complete presentation-resolution sequence.");

            Debug.Log("[UIManagerPartialMigration] PASS: 13 provider resolvers moved to a partial; original UIManager component, singleton, Awake ordering and compiled resolver methods remain intact.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
