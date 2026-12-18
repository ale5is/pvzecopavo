using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates interface composition for the original inactive OverPanel and its animation callback.
    /// </summary>
    public static class OverPanelPresentationRegistryMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string ClipPath = "Assets/AnimationClip/OverPanel.anim";
        private const string ControllerPath = "Assets/AnimatorController/OverPanel.controller";
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string OverPanelGuid = "adf203b908f2a2b8bbd8ef2b36c064f0";
        private const string ControllerGuid = "d77e7adfd89260f4ba90683c6faf5571";

        private sealed class TestProvider : IOverPanelPresentation
        {
            public int OverCalls { get; private set; }
            public int HideCalls { get; private set; }
            public void Over() => OverCalls++;
            public void Hide() => HideCalls++;
        }

        [MenuItem("Tools/PvZ/Validate OverPanel presentation registry")]
        public static void RunBatch()
        {
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            ValidateCurrentProject();
            Debug.Log("[OverPanelPresentationRegistryMigration] PASS: UIManager resolves the inactive OverPanel through IOverPanelPresentation; original Animator, Image and AnimtionOver event are preserved.");
        }

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo property = typeof(UIManager).GetProperty("OverPanelPresentation", flags);
            if (typeof(UIManager).GetField("OverPanel", flags) != null ||
                property == null || property.PropertyType != typeof(IOverPanelPresentation) ||
                !typeof(IOverPanelPresentation).IsAssignableFrom(typeof(OverPanel)) ||
                typeof(UIManager).GetField("overPanelPresentationOwner", flags)?.FieldType != typeof(IOverPanelPresentation) ||
                typeof(UIManager).GetMethod("Awake", flags) == null || typeof(UIManager).GetMethod("OnDestroy", flags) == null)
                throw new InvalidOperationException("UIManager/OverPanel no longer satisfy the interface-composition contract.");

            string ui = File.ReadAllText(ScenePath);
            string managerBlock = FindBlock(ui, 114, 5764);
            string panelBlock = FindBlock(ui, 114, 6199);
            string animatorBlock = FindBlock(ui, 95, 2295);
            string canvasRendererBlock = FindBlock(ui, 222, 3751);
            string imageBlock = FindBlock(ui, 114, 4452);
            string imageObject = FindBlock(ui, 1, 898);
            string blackPanelBlock = FindBlock(ui, 114, 4146);
            string blackPanelObject = FindBlock(ui, 1, 457);
            string panelObject = FindBlock(ui, 1, 1372);
            if (!managerBlock.Contains("guid: " + UIManagerGuid + ", type: 3}") ||
                !managerBlock.Contains("m_GameObject: {fileID: 914}") ||
                Regex.IsMatch(managerBlock, @"(?m)^  OverPanel:"))
                throw new InvalidOperationException("GameplayUI still serializes OverPanel on UIManager or component 5764 changed.");
            if (!panelBlock.Contains("guid: " + OverPanelGuid + ", type: 3}") ||
                !panelBlock.Contains("m_GameObject: {fileID: 1372}") ||
                !animatorBlock.Contains("m_GameObject: {fileID: 1372}") ||
                !animatorBlock.Contains("guid: " + ControllerGuid + ", type: 2}") ||
                !canvasRendererBlock.Contains("m_GameObject: {fileID: 1372}") ||
                !imageBlock.Contains("m_GameObject: {fileID: 898}") ||
                !imageBlock.Contains("guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}") ||
                !imageBlock.Contains("guid: 7f557398425f1e147bd28bd517eca774, type: 2}") ||
                !imageObject.Contains("m_Name: Image") ||
                !blackPanelBlock.Contains("m_GameObject: {fileID: 457}") ||
                !blackPanelBlock.Contains("guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}") ||
                !blackPanelBlock.Contains("guid: 46eff2bfa5ff457479bd977946ae1287, type: 2}") ||
                !blackPanelObject.Contains("m_Name: BlackPanel"))
                throw new InvalidOperationException("Original OverPanel component, Animator or Image identity changed.");
            foreach (long componentId in new long[] { 6199, 3751, 2295 })
            {
                if (!panelObject.Contains("- component: {fileID: " + componentId + "}"))
                    throw new InvalidOperationException("OverPanel GameObject 1372 lost component " + componentId + ".");
            }
            if (!panelObject.Contains("m_Name: OverPanel") || !Regex.IsMatch(panelObject, @"(?m)^  m_IsActive: 0\r?$"))
                throw new InvalidOperationException("Original OverPanel GameObject 1372 must remain inactive and retain its name.");

            string managerSource = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            string panelSource = File.ReadAllText("Assets/Scripts/05_UI/OverPanel.cs");
            string levelSource = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.cs");
            if (!managerSource.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !managerSource.Contains("OfType<IOverPanelPresentation>()") ||
                !managerSource.Contains("OverPanelPresentationRegistry.Register") ||
                !managerSource.Contains("OverPanelPresentationRegistry.Unregister") ||
                !panelSource.Contains("MonoBehaviour, IOverPanelPresentation") ||
                !levelSource.Contains("OverPanelPresentation?.Hide()") ||
                !levelSource.Contains("OverPanelPresentation?.Over()"))
                throw new InvalidOperationException("OverPanel provider discovery or LVManager consumers are incomplete.");

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (clip == null || controller == null ||
                !controller.layers.SelectMany(layer => layer.stateMachine.states).Any(state =>
                    state.state.name == "OverPanel" && state.state.motion == clip))
                throw new InvalidOperationException("The original OverPanel Animator state/clip binding is missing.");
            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
            if (events.Count(animationEvent => animationEvent.functionName == "AnimtionOver") != 1)
                throw new InvalidOperationException("OverPanel.anim must retain exactly one AnimtionOver animation event.");

            ValidateRegistryLifecycle();
            ValidatePanelBehavior(controller);
        }

        private static void ValidateRegistryLifecycle()
        {
            IOverPanelPresentation previous = OverPanelPresentationRegistry.Current;
            TestProvider first = new TestProvider();
            TestProvider second = new TestProvider();
            try
            {
                OverPanelPresentationRegistry.Unregister(previous);
                if (!OverPanelPresentationRegistry.Register(first) ||
                    OverPanelPresentationRegistry.Register(second) ||
                    !ReferenceEquals(OverPanelPresentationRegistry.Current, first))
                    throw new InvalidOperationException("OverPanel registry did not enforce a single provider identity.");
                OverPanelPresentationRegistry.Unregister(second);
                OverPanelPresentationRegistry.Current.Over();
                OverPanelPresentationRegistry.Current.Hide();
                if (first.OverCalls != 1 || first.HideCalls != 1 || second.OverCalls != 0)
                    throw new InvalidOperationException("OverPanel registry did not dispatch to its registered provider.");
                OverPanelPresentationRegistry.Unregister(first);
                if (OverPanelPresentationRegistry.Current != null || !OverPanelPresentationRegistry.Register(second))
                    throw new InvalidOperationException("OverPanel provider could not be replaced after owner teardown.");
                MethodInfo reset = typeof(OverPanelPresentationRegistry).GetMethod(
                    "ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic);
                if (reset == null)
                    throw new InvalidOperationException("OverPanel registry has no subsystem reset.");
                reset.Invoke(null, null);
                if (OverPanelPresentationRegistry.Current != null)
                    throw new InvalidOperationException("OverPanel registry retained a provider across subsystem registration.");
            }
            finally
            {
                OverPanelPresentationRegistry.Unregister(OverPanelPresentationRegistry.Current);
                if (previous is UnityEngine.Object previousObject && previousObject == null)
                    previous = null;
                if (previous != null)
                    OverPanelPresentationRegistry.Register(previous);
            }
        }

        private static void ValidatePanelBehavior(AnimatorController controller)
        {
            GameObject root = new GameObject("OverPanelPresentationBehaviorTest");
            try
            {
                Animator animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                OverPanel panel = root.AddComponent<OverPanel>();
                root.SetActive(false);
                panel.Over();
                animator.Update(0f);
                if (!root.activeSelf || !animator.GetCurrentAnimatorStateInfo(0).IsName("OverPanel"))
                    throw new InvalidOperationException("Over() must activate the panel and play the original OverPanel state.");
                panel.Hide();
                if (root.activeSelf)
                    throw new InvalidOperationException("Hide() must deactivate the original panel GameObject.");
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
