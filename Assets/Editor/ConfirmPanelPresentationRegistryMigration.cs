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
        /// Validates interface composition of the inactive ConfirmPanel and preserves its
        /// serialized component, adapter-owned text references and persistent button callbacks.
    /// </summary>
    public static class ConfirmPanelPresentationRegistryMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string ConfirmPanelGuid = "14045d1d488a417617e3e4249cc3ab7c";
        private const string ConfirmPanelViewGuid = "1b2d4f6a8c0e4397b5d1f3a5260c8e74";

        private sealed class TestProvider : IConfirmPanelPresentation
        {
            public int InitCalls { get; private set; }
            public int ConfirmCalls { get; private set; }
            public int CancelCalls { get; private set; }
            public void InitEvent(UnityEngine.Events.UnityAction action, string title, string content, string warn, Transform focus = null) => InitCalls++;
            public void Confirm() => ConfirmCalls++;
            public void Cancel() => CancelCalls++;
        }

        [MenuItem("Tools/PvZ/Validate ConfirmPanel presentation registry")]
        public static void RunBatch()
        {
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            ValidateCurrentProject();
            Debug.Log("[ConfirmPanelPresentationRegistryMigration] PASS: UIManager resolves the inactive ConfirmPanel through IConfirmPanelPresentation; original behavior, references and both persistent button events are preserved.");
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo property = typeof(UIManager).GetProperty("ConfirmPanelPresentation", flags);
            if (typeof(UIManager).GetField("ConfirmPanel", flags) != null ||
                property == null || property.PropertyType != typeof(IConfirmPanelPresentation) ||
                !typeof(IConfirmPanelPresentation).IsAssignableFrom(typeof(ConfirmPanel)) ||
                typeof(UIManager).GetField("confirmPanelPresentationOwner", flags)?.FieldType != typeof(IConfirmPanelPresentation) ||
                typeof(UIManager).GetMethod("Awake", flags) == null || typeof(UIManager).GetMethod("OnDestroy", flags) == null)
                throw new InvalidOperationException("UIManager/ConfirmPanel no longer satisfy the interface-composition contract.");

            string ui = File.ReadAllText(ScenePath);
            string managerBlock = FindBlock(ui, 114, 5764);
            string panelBlock = FindBlock(ui, 114, 5344);
            string panelViewBlock = FindBlock(ui, 114, 196579843);
            string panelObject = FindBlock(ui, 1, 498);
            string confirmButton = FindBlock(ui, 114, 604086571);
            string cancelButton = FindBlock(ui, 114, 1386838706);
            if (!managerBlock.Contains("guid: " + UIManagerGuid + ", type: 3}") ||
                !managerBlock.Contains("m_GameObject: {fileID: 914}") ||
                Regex.IsMatch(managerBlock, @"(?m)^  ConfirmPanel:"))
                throw new InvalidOperationException("GameplayUI still serializes ConfirmPanel on UIManager or the UIManager component identity changed.");

            if (!panelBlock.Contains("guid: " + ConfirmPanelGuid + ", type: 3}") ||
                !panelBlock.Contains("m_GameObject: {fileID: 498}") ||
                Regex.IsMatch(panelBlock, @"(?m)^  (?:TitleText|ContentText|WarnText|focusOn):"))
                throw new InvalidOperationException("The original ConfirmPanel component identity changed or retained removed view/runtime fields.");

            if (!panelObject.Contains("- component: {fileID: 196579843}") ||
                !panelViewBlock.Contains("guid: " + ConfirmPanelViewGuid + ", type: 3}") ||
                !panelViewBlock.Contains("m_GameObject: {fileID: 498}") ||
                !panelViewBlock.Contains("titleText: {fileID: 1359486280}") ||
                !panelViewBlock.Contains("contentText: {fileID: 142026205}") ||
                !panelViewBlock.Contains("warnText: {fileID: 286437799}"))
                throw new InvalidOperationException("The ConfirmPanel view adapter or its three original text references changed.");

            if (!Regex.IsMatch(panelObject, @"(?m)^  m_IsActive: 0\r?$"))
                throw new InvalidOperationException("The original ConfirmPanel GameObject must remain inactive at startup.");

            ValidateButtonEvent(confirmButton, "Confirm");
            ValidateButtonEvent(cancelButton, "Cancel");

            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            string panelSource = File.ReadAllText("Assets/Scripts/05_UI/ConfirmPanel.cs");
            string contractSource = File.ReadAllText("Assets/Scripts/00_Core/IConfirmPanelPresentation.cs");
            if (!managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<IConfirmPanelPresentation>()") ||
                !managerSource.Contains("ConfirmPanelPresentationRegistry.Register") ||
                !managerSource.Contains("ConfirmPanelPresentationRegistry.Unregister") ||
                !panelSource.Contains("MonoBehaviour, IConfirmPanelPresentation") ||
                !contractSource.Contains("void InitEvent(UnityAction action") ||
                !contractSource.Contains("void Confirm();") || !contractSource.Contains("void Cancel();"))
                throw new InvalidOperationException("ConfirmPanel provider discovery or presentation contract is incomplete.");

            ValidateCallers();
            ValidateRegistryLifecycle();
            ValidatePanelBehavior();
        }

        private static void ValidateCallers()
        {
            string[] callers =
            {
                "Assets/Scripts/00_Core/EditUser.cs",
                "Assets/Scripts/01_Gameplay/World/CustomMapPanel.cs",
                "Assets/Scripts/02_StartScene/Quit.cs",
                "Assets/Scripts/02_StartScene/StoreGoods.cs",
                "Assets/Scripts/05_UI/CustomLevelPanel.cs",
                "Assets/Scripts/05_UI/SetPanel.cs"
            };
            foreach (string path in callers)
            {
                string source = File.ReadAllText(path);
                if (!source.Contains("ConfirmPanelPresentation") || source.Contains("UIManager.Instance.ConfirmPanel."))
                    throw new InvalidOperationException("ConfirmPanel caller has not migrated to IConfirmPanelPresentation: " + path);
            }
        }

        private static void ValidateRegistryLifecycle()
        {
            IConfirmPanelPresentation previous = ConfirmPanelPresentationRegistry.Current;
            TestProvider first = new TestProvider();
            TestProvider second = new TestProvider();
            try
            {
                ConfirmPanelPresentationRegistry.Unregister(previous);
                if (!ConfirmPanelPresentationRegistry.Register(first) ||
                    ConfirmPanelPresentationRegistry.Register(second) ||
                    !ReferenceEquals(ConfirmPanelPresentationRegistry.Current, first))
                    throw new InvalidOperationException("ConfirmPanel registry did not enforce a single identity-owned provider.");

                ConfirmPanelPresentationRegistry.Unregister(second);
                ConfirmPanelPresentationRegistry.Current.Confirm();
                ConfirmPanelPresentationRegistry.Current.Cancel();
                ConfirmPanelPresentationRegistry.Current.InitEvent(null, "title", "content", "warn");
                if (first.InitCalls != 1 || first.ConfirmCalls != 1 || first.CancelCalls != 1 || second.InitCalls != 0)
                    throw new InvalidOperationException("ConfirmPanel registry did not retain and dispatch to its registered provider.");

                ConfirmPanelPresentationRegistry.Unregister(first);
                if (ConfirmPanelPresentationRegistry.Current != null || !ConfirmPanelPresentationRegistry.Register(second))
                    throw new InvalidOperationException("ConfirmPanel provider could not be replaced after its owner unregistered.");
                MethodInfo reset = typeof(ConfirmPanelPresentationRegistry).GetMethod(
                    "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
                if (reset == null)
                    throw new InvalidOperationException("ConfirmPanel registry has no subsystem reset.");
                reset.Invoke(null, null);
                if (ConfirmPanelPresentationRegistry.Current != null)
                    throw new InvalidOperationException("ConfirmPanel registry retained a provider across subsystem registration.");
            }
            finally
            {
                ConfirmPanelPresentationRegistry.Unregister(ConfirmPanelPresentationRegistry.Current);
                if (previous is UnityEngine.Object previousObject && previousObject == null)
                    previous = null;
                if (previous != null)
                    ConfirmPanelPresentationRegistry.Register(previous);
            }
        }

        private static void ValidatePanelBehavior()
        {
            GameObject root = new GameObject("ConfirmPanelPresentationBehaviorTest");
            GameObject focusObject = new GameObject("PreviousFocus");
            try
            {
                ConfirmPanel panel = root.AddComponent<ConfirmPanel>();
                ConfirmPanelViewAdapter adapter = root.AddComponent<ConfirmPanelViewAdapter>();
                Text title = CreateText("Title", root.transform);
                Text content = CreateText("Content", root.transform);
                Text warn = CreateText("Warn", root.transform);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(ConfirmPanelViewAdapter).GetField("titleText", flags).SetValue(adapter, title);
                typeof(ConfirmPanelViewAdapter).GetField("contentText", flags).SetValue(adapter, content);
                typeof(ConfirmPanelViewAdapter).GetField("warnText", flags).SetValue(adapter, warn);
                FieldInfo focusField = typeof(ConfirmPanel).GetField("focusOn", flags);
                if (focusField == null || !focusField.IsDefined(typeof(NonSerializedAttribute), false))
                    throw new InvalidOperationException("ConfirmPanel runtime focus state is missing or serialized.");
                root.transform.localScale = new Vector3(2f, 3f, 4f);
                focusObject.SetActive(false);

                int callbackCount = 0;
                bool callbackSawClearedState = false;
                panel.InitEvent(() =>
                {
                    callbackCount++;
                    callbackSawClearedState = panel.transform.localScale == Vector3.zero && focusField.GetValue(panel) == null;
                }, "title text", "content text", "warning text", focusObject.transform);
                if (!root.activeSelf || root.transform.localScale != Vector3.one || !ReferenceEquals(focusField.GetValue(panel), focusObject.transform) ||
                    title.text != "title text" || content.text != "content text" || warn.text != "warning text")
                    throw new InvalidOperationException("InitEvent did not store action/focus, reset scale, write all text and activate the panel.");

                panel.Confirm();
                panel.Confirm();
                if (root.transform.localScale != Vector3.zero || focusField.GetValue(panel) != null || callbackCount != 1 || !callbackSawClearedState)
                    throw new InvalidOperationException("Confirm did not clear state, scale to zero and invoke its callback exactly once.");

                panel.InitEvent(() => callbackCount++, "cancel", "cancel", "cancel", focusObject.transform);
                panel.Cancel();
                panel.Confirm();
                if (root.transform.localScale != Vector3.zero || focusField.GetValue(panel) != null || callbackCount != 1 || !focusObject.activeSelf)
                    throw new InvalidOperationException("Cancel did not clear the callback, scale to zero and restore the previous focus GameObject.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(focusObject);
            }
        }

        private static Text CreateText(string name, Transform parent)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textObject.transform.SetParent(parent, false);
            return textObject.GetComponent<Text>();
        }

        private static void ValidateButtonEvent(string block, string method)
        {
            if (!block.Contains("m_Target: {fileID: 5344}") ||
                !Regex.IsMatch(block, @"(?m)^        m_MethodName: " + method + @"\r?$"))
                throw new InvalidOperationException("The original ConfirmPanel button persistent event must target " + method + ".");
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
