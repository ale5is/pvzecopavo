using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates removal of UIManager's serialized LogPanel reference while preserving
    /// the inactive panel, its text/button bindings and its persistent Confirm event.
    /// UIManager composes the provider by interface from its full Canvas hierarchy.
    /// </summary>
    public static class LogPanelPresentationRegistryMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string LogPanelGuid = "1bd136189776b9d1842cf49e812010a9";
        private const string LogPanelAdapterGuid = "d7f1a3c5e9b24a6c8d0f1b3e5a7c9d42";

        private sealed class TestProvider : ILogPanelPresentation
        {
            public int DisplayCalls { get; private set; }
            public int ConfirmCalls { get; private set; }
            public int CancelConfirmCalls { get; private set; }
            public int CloseCalls { get; private set; }
            public int ButtonTextCalls { get; private set; }
            public int ButtonVisibilityCalls { get; private set; }
            public void DisplayLog(string logContent, Action confirmAction) => DisplayCalls++;
            public void Confirm() => ConfirmCalls++;
            public void CancelConfirm() => CancelConfirmCalls++;
            public void Close() => CloseCalls++;
            public void SetButtonText(string text) => ButtonTextCalls++;
            public void SetButtonVisible(bool visible) => ButtonVisibilityCalls++;
        }

        [MenuItem("Tools/PvZ/Validate LogPanel presentation registry")]
        public static void RunBatch()
        {
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            ValidateCurrentProject();
            Debug.Log("[LogPanelPresentationRegistryMigration] PASS: UIManager resolves the inactive LogPanel through ILogPanelPresentation; original behavior, text/button bindings and persistent Confirm event are preserved.");
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo property = typeof(UIManager).GetProperty("LogPanel", flags);
            if (typeof(UIManager).GetField("LogPanel", flags) != null ||
                property == null || property.PropertyType != typeof(ILogPanelPresentation) ||
                !typeof(ILogPanelPresentation).IsAssignableFrom(typeof(LogPanel)) ||
                typeof(LogPanel).GetField("logText", flags) != null ||
                typeof(LogPanel).GetField("ButtonText", flags) != null ||
                typeof(LogPanel).GetField("Button", flags) != null ||
                typeof(LogPanel).GetField("view", flags)?.FieldType != typeof(ILogPanelView) ||
                !typeof(ILogPanelView).IsAssignableFrom(typeof(LogPanelPresentationAdapter)) ||
                typeof(UIManager).GetField("logPanelPresentationOwner", flags)?.FieldType != typeof(ILogPanelPresentation) ||
                typeof(UIManager).GetMethod("Awake", flags) == null || typeof(UIManager).GetMethod("OnDestroy", flags) == null)
                throw new InvalidOperationException("UIManager/LogPanel no longer satisfy the interface-composition contract.");

            string ui = File.ReadAllText(ScenePath);
            string managerBlock = FindBlock(ui, 114, 5764);
            string panelBlock = FindBlock(ui, 114, 6016);
            string adapterBlock = FindBlock(ui, 114, 196579853);
            string buttonBlock = FindBlock(ui, 114, 1554633400);
            string managerObject = FindBlock(ui, 1, 914);
            string panelObject = FindBlock(ui, 1, 1181);
            if (!managerBlock.Contains("guid: " + UIManagerGuid + ", type: 3}") ||
                !managerBlock.Contains("m_GameObject: {fileID: 914}") ||
                Regex.IsMatch(managerBlock, @"(?m)^  LogPanel:"))
                throw new InvalidOperationException("GameplayUI still serializes LogPanel on UIManager or its component identity changed.");

            if (!panelBlock.Contains("guid: " + LogPanelGuid + ", type: 3}") ||
                !panelBlock.Contains("m_GameObject: {fileID: 1181}") ||
                panelBlock.Contains("logText:") || panelBlock.Contains("ButtonText:") || panelBlock.Contains("Button:"))
                throw new InvalidOperationException("The original LogPanel component must no longer serialize concrete view bindings.");

            if (!adapterBlock.Contains("guid: " + LogPanelAdapterGuid + ", type: 3}") ||
                !adapterBlock.Contains("m_GameObject: {fileID: 1181}") ||
                !adapterBlock.Contains("logText: {fileID: 2092101504}") ||
                !adapterBlock.Contains("buttonText: {fileID: 1297773574}") ||
                !adapterBlock.Contains("button: {fileID: 1554633400}") ||
                !panelObject.Contains("- component: {fileID: 196579853}"))
                throw new InvalidOperationException("LogPanelPresentationAdapter must retain the exact original Text/Button targets on the inactive panel object.");

            if (!Regex.IsMatch(managerObject, @"(?m)^  m_IsActive: 1\r?$") ||
                !Regex.IsMatch(panelObject, @"(?m)^  m_IsActive: 0\r?$"))
                throw new InvalidOperationException("The Canvas must remain active and the original LogPanel view must remain inactive at startup.");

            if (!buttonBlock.Contains("m_Target: {fileID: 6016}") ||
                !Regex.IsMatch(buttonBlock, @"(?m)^        m_MethodName: Confirm\r?$"))
                throw new InvalidOperationException("The original Confirm Button persistent event must continue targeting LogPanel.Confirm.");

            string uiManagerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            string logPanelSource = File.ReadAllText("Assets/Scripts/05_UI/LogPanel.cs");
            string levelSource = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs");
            string feedbackSource = File.ReadAllText("Assets/Scripts/05_UI/MultiplayerConnectionFeedbackAdapter.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/LogPanelPresentationAdapter.cs");
            if (!uiManagerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !uiManagerSource.Contains("OfType<ILogPanelPresentation>()") ||
                !uiManagerSource.Contains("LogPanelPresentationRegistry.Register") ||
                !uiManagerSource.Contains("LogPanelPresentationRegistry.Unregister") ||
                !logPanelSource.Contains("MonoBehaviour, ILogPanelPresentation") ||
                !logPanelSource.Contains("DisplayLog(string logContent, Action confirmAction)") ||
                !logPanelSource.Contains("public void CancelConfirm()") ||
                !logPanelSource.Contains("SetButtonText(string text)") ||
                !logPanelSource.Contains("SetButtonVisible(bool visible)") ||
                !logPanelSource.Contains("OfType<ILogPanelView>().ToArray()") ||
                !adapterSource.Contains("MonoBehaviour, ILogPanelView") ||
                Regex.IsMatch(levelSource, @"\.ButtonText\b|\.Button\.gameObject") ||
                !levelSource.Contains("SetButtonText(") || !levelSource.Contains("SetButtonVisible(") ||
                !feedbackSource.Contains("ILogPanelPresentation panel"))
                throw new InvalidOperationException("One or more LogPanel consumers still bypass the presentation contract.");

            int audioIndex = logPanelSource.IndexOf("PlayEFAudio(", StringComparison.Ordinal);
            int callbackCaptureIndex = logPanelSource.IndexOf("Action callback = action;", StringComparison.Ordinal);
            int callbackClearIndex = logPanelSource.IndexOf("action = null;", callbackCaptureIndex, StringComparison.Ordinal);
            int closeIndex = logPanelSource.IndexOf("Close();", callbackClearIndex, StringComparison.Ordinal);
            int callbackInvokeIndex = logPanelSource.IndexOf("callback?.Invoke();", closeIndex, StringComparison.Ordinal);
            if (audioIndex < 0 || callbackCaptureIndex <= audioIndex || callbackClearIndex <= callbackCaptureIndex ||
                closeIndex <= callbackClearIndex || callbackInvokeIndex <= closeIndex)
                throw new InvalidOperationException("Confirm must preserve audio, clear the action, close the panel, then invoke the captured callback.");

            ValidateRegistryLifecycle();
            ValidatePanelBehavior();
        }

        private static void ValidateRegistryLifecycle()
        {
            ILogPanelPresentation previous = LogPanelPresentationRegistry.Current;
            TestProvider first = new TestProvider();
            TestProvider second = new TestProvider();
            try
            {
                LogPanelPresentationRegistry.Unregister(previous);
                if (!LogPanelPresentationRegistry.Register(first) ||
                    LogPanelPresentationRegistry.Register(second) ||
                    !ReferenceEquals(LogPanelPresentationRegistry.Current, first))
                    throw new InvalidOperationException("LogPanel presentation registry did not enforce one provider.");

                LogPanelPresentationRegistry.Unregister(second);
                LogPanelPresentationRegistry.Current.DisplayLog("message", null);
                LogPanelPresentationRegistry.Current.Confirm();
                LogPanelPresentationRegistry.Current.CancelConfirm();
                LogPanelPresentationRegistry.Current.Close();
                LogPanelPresentationRegistry.Current.SetButtonText("confirm");
                LogPanelPresentationRegistry.Current.SetButtonVisible(false);
                if (first.DisplayCalls != 1 || first.ConfirmCalls != 1 || first.CancelConfirmCalls != 1 || first.CloseCalls != 1 ||
                    first.ButtonTextCalls != 1 || first.ButtonVisibilityCalls != 1 || second.DisplayCalls != 0)
                    throw new InvalidOperationException("LogPanel presentation methods did not forward to the active provider.");

                LogPanelPresentationRegistry.Unregister(first);
                if (LogPanelPresentationRegistry.Current != null || !LogPanelPresentationRegistry.Register(second))
                    throw new InvalidOperationException("LogPanel provider could not be replaced after owner teardown.");
                MethodInfo reset = typeof(LogPanelPresentationRegistry).GetMethod(
                    "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
                if (reset == null)
                    throw new InvalidOperationException("LogPanel registry has no subsystem reset.");
                reset.Invoke(null, null);
                if (LogPanelPresentationRegistry.Current != null)
                    throw new InvalidOperationException("LogPanel registry retained a provider across subsystem registration.");
            }
            finally
            {
                LogPanelPresentationRegistry.Unregister(LogPanelPresentationRegistry.Current);
                if (previous is UnityEngine.Object previousObject && previousObject == null)
                    previous = null;
                if (previous != null)
                    LogPanelPresentationRegistry.Register(previous);
            }
        }

        private static void ValidatePanelBehavior()
        {
            GameObject root = new GameObject("LogPanelPresentationBehaviorTest");
            try
            {
                GameObject logTextObject = new GameObject("LogText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                logTextObject.transform.SetParent(root.transform, false);
                Text logText = logTextObject.GetComponent<Text>();

                GameObject buttonObject = new GameObject("ConfirmButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                buttonObject.transform.SetParent(root.transform, false);
                Button button = buttonObject.GetComponent<Button>();

                GameObject buttonTextObject = new GameObject("ButtonText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                buttonTextObject.transform.SetParent(buttonObject.transform, false);
                Text buttonText = buttonTextObject.GetComponent<Text>();
                LogPanelPresentationAdapter adapter = root.AddComponent<LogPanelPresentationAdapter>();
                const BindingFlags adapterFlags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(LogPanelPresentationAdapter).GetField("logText", adapterFlags).SetValue(adapter, logText);
                typeof(LogPanelPresentationAdapter).GetField("buttonText", adapterFlags).SetValue(adapter, buttonText);
                typeof(LogPanelPresentationAdapter).GetField("button", adapterFlags).SetValue(adapter, button);
                LogPanel panel = root.AddComponent<LogPanel>();

                panel.Close();
                int callbackCount = 0;
                bool callbackSawClosedPanel = false;
                panel.DisplayLog("test message", () =>
                {
                    callbackCount++;
                    callbackSawClosedPanel = !root.activeSelf;
                });
                if (!root.activeSelf || !buttonObject.activeSelf || logText.text != "test message" || buttonText.text != "SI")
                    throw new InvalidOperationException("DisplayLog did not activate the panel/button, set the message and restore the SI default.");

                panel.Confirm();
                panel.Confirm();
                if (root.activeSelf || callbackCount != 1 || !callbackSawClosedPanel)
                    throw new InvalidOperationException("Confirm did not close before invoking its callback exactly once.");

                panel.DisplayLog("cancel", () => callbackCount++);
                panel.CancelConfirm();
                if (!root.activeSelf || buttonObject.activeSelf)
                    throw new InvalidOperationException("CancelConfirm must clear the callback and hide only the button.");
                panel.Confirm();
                if (callbackCount != 1 || root.activeSelf)
                    throw new InvalidOperationException("CancelConfirm left a callback armed or Confirm failed to close.");

                panel.DisplayLog("close", () => callbackCount++);
                panel.Close();
                panel.Confirm();
                if (root.activeSelf || callbackCount != 1)
                    throw new InvalidOperationException("Close did not clear the callback and deactivate the panel.");

                panel.DisplayLog("client", null);
                panel.SetButtonText("返回主界面");
                panel.SetButtonVisible(false);
                if (buttonText.text != "返回主界面" || buttonObject.activeSelf)
                    throw new InvalidOperationException("The presentation contract did not preserve win-label/client-button behavior.");
                panel.SetButtonText("重新开始");
                panel.SetButtonVisible(true);
                if (buttonText.text != "重新开始" || !buttonObject.activeSelf)
                    throw new InvalidOperationException("The presentation contract did not preserve end-label/button visibility behavior.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static string FindBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
