using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Moves the focus-overlay provider onto its inactive BackPanel and validates UIManager's cached discovery.
    /// </summary>
    public static class UIManagerFocusOverlayMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long UIManagerComponentId = 5764;
        private const long OverlayAdapterComponentId = 196579831;
        private const long OverlayRootId = 1243;
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string OverlayGuid = "839d81c53cbd428b852f39520f9870f6";

        [MenuItem("Tools/PvZ/Move focus-overlay adapter to BackPanel")]
        public static void RunBatch()
        {
            MigrateAdapterToOverlayRoot();
            ValidateCurrentProject();
            Debug.Log("[UIManagerFocusOverlayMigration] PASS: inactive BackPanel owns the focus-overlay provider; UIManager discovers and reopens it through the cached interface.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateBindingFixture();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for UIManager focus-overlay save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("UIManager focus-overlay validation must not dirty GameplayUI.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before UIManager focus-overlay disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            Debug.Log("[UIManagerFocusOverlayMigration] PASS: unique inactive BackPanel provider, original self-root binding and GameplayUI close/reopen verified.");
        }

        private static void MigrateAdapterToOverlayRoot()
        {
            Scene loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.IsValid() && loaded.isLoaded)
                throw new InvalidOperationException("Close GameplayUI before moving the focus-overlay adapter in its saved YAML.");

            string original = File.ReadAllText(ScenePath);
            string newline = original.Contains("\r\n") ? "\r\n" : original.Contains('\r') ? "\r" : "\n";
            string yaml = original.Replace("\r\n", "\n").Replace('\r', '\n');
            string canvasBlock = FindYamlBlock(yaml, 1, CanvasId);
            string overlayRootBlock = FindYamlBlock(yaml, 1, OverlayRootId);
            string adapterBlock = FindYamlBlock(yaml, 114, OverlayAdapterComponentId);
            string componentLine = "  - component: {fileID: " + OverlayAdapterComponentId + "}";
            string canvasOwner = "  m_GameObject: {fileID: " + CanvasId + "}";
            string overlayOwner = "  m_GameObject: {fileID: " + OverlayRootId + "}";

            bool onCanvas = canvasBlock.Contains(componentLine) && adapterBlock.Contains(canvasOwner) && !overlayRootBlock.Contains(componentLine);
            bool onOverlayRoot = overlayRootBlock.Contains(componentLine) && adapterBlock.Contains(overlayOwner) && !canvasBlock.Contains(componentLine);
            if (onOverlayRoot)
                return;
            if (!onCanvas || Regex.Matches(canvasBlock, Regex.Escape(componentLine)).Count != 1 ||
                Regex.Matches(adapterBlock, Regex.Escape(canvasOwner)).Count != 1 ||
                Regex.Matches(overlayRootBlock, Regex.Escape("  - component: {fileID: 4677}")).Count != 1 ||
                !overlayRootBlock.Contains("  - component: {fileID: 4677}") ||
                !overlayRootBlock.Contains("  m_IsActive: 0") ||
                !adapterBlock.Contains("overlayRoot: {fileID: " + OverlayRootId + "}") ||
                !adapterBlock.Contains("overlayImage: {fileID: 0}"))
                throw new InvalidOperationException("Focus-overlay adapter must be uniquely attached to Canvas or already migrated to the inactive original BackPanel root.");

            string updatedCanvas = canvasBlock.Replace(componentLine + "\n", string.Empty);
            string updatedOverlayRoot = overlayRootBlock.Replace("  - component: {fileID: 4677}\n",
                "  - component: {fileID: 4677}\n" + componentLine + "\n");
            string updatedAdapter = adapterBlock.Replace(canvasOwner, overlayOwner);
            if (updatedCanvas == canvasBlock || updatedOverlayRoot == overlayRootBlock || updatedAdapter == adapterBlock)
                throw new InvalidOperationException("Could not construct the exact Canvas-to-BackPanel focus-overlay adapter move.");

            string updated = ReplaceExactBlock(yaml, canvasBlock, updatedCanvas);
            updated = ReplaceExactBlock(updated, overlayRootBlock, updatedOverlayRoot);
            updated = ReplaceExactBlock(updated, adapterBlock, updatedAdapter);
            if (updatedCanvas.Contains(componentLine) || !updatedOverlayRoot.Contains(componentLine) ||
                Regex.Matches(updated, Regex.Escape(componentLine)).Count != 1 || !updatedAdapter.Contains(overlayOwner))
                throw new InvalidOperationException("The focus-overlay move did not produce exactly one BackPanel component owner.");

            string output = newline == "\n" ? updated : updated.Replace("\n", newline);
            string temporaryPath = ScenePath + ".focus-overlay-move.tmp";
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
            File.WriteAllText(temporaryPath, output, new System.Text.UTF8Encoding(false));
            if (File.ReadAllText(temporaryPath) != output)
                throw new IOException("Could not verify the temporary GameplayUI focus-overlay migration.");
            File.Replace(temporaryPath, ScenePath, null);
        }

        private static string ReplaceExactBlock(string source, string original, string replacement)
        {
            int first = source.IndexOf(original, StringComparison.Ordinal);
            if (first < 0 || source.IndexOf(original, first + original.Length, StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("Expected one exact scene YAML block while moving UIFocusOverlayAdapter.");
            return source.Substring(0, first) + replacement + source.Substring(first + original.Length);
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (typeof(UIManager).GetField("focusOverlayComponent", flags) != null ||
                typeof(UIManager).GetField("focusOverlayOwner", flags)?.FieldType != typeof(IUIFocusOverlay) ||
                typeof(UIManager).GetProperty("FocusOverlay", flags)?.PropertyType != typeof(IUIFocusOverlay) ||
                typeof(UIManager).GetMethod("ResolveFocusOverlay", flags) == null ||
                !typeof(IUIFocusOverlay).IsAssignableFrom(typeof(UIFocusOverlayAdapter)) ||
                typeof(UIFocusOverlayAdapter).GetMethod("Awake", flags) != null ||
                typeof(UIFocusOverlayAdapter).GetMethod("OnEnable", flags) != null ||
                typeof(UIFocusOverlayAdapter).GetMethod("OnDisable", flags) != null)
                throw new InvalidOperationException("UIManager must own the discovered IUIFocusOverlay contract rather than a serialized MonoBehaviour pointer.");

            string source = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            if (!source.Contains("ResolveFocusOverlay();") ||
                !source.Contains("GetComponentsInChildren<MonoBehaviour>(true)") ||
                !source.Contains("OfType<IUIFocusOverlay>().ToArray()") ||
                !source.Contains("focusOverlays.Length != 1") ||
                !source.Contains("focusOverlayOwner = null;") ||
                source.Contains("focusOverlayComponent"))
                throw new InvalidOperationException("UIManager must discover exactly one inactive-hierarchy focus-overlay provider in Awake and clear the owner in OnDestroy.");
        }

        private static void ValidateBindingFixture()
        {
            UIManager previousInstance = UIManager.Instance;
            bool previousLogEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            GameObject root = new GameObject("UIManagerFocusOverlayBindingFixture");
            try
            {
                GameObject overlayRoot = new GameObject("OverlayRoot");
                overlayRoot.transform.SetParent(root.transform, false);
                overlayRoot.SetActive(false);
                UIFocusOverlayAdapter adapter = overlayRoot.AddComponent<UIFocusOverlayAdapter>();
                const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(UIFocusOverlayAdapter).GetField("overlayRoot", privateInstance).SetValue(adapter, overlayRoot);
                UIManager manager = root.AddComponent<UIManager>();
                MethodInfo resolver = typeof(UIManager).GetMethod("ResolveFocusOverlay", privateInstance);
                if (resolver == null)
                    throw new InvalidOperationException("UIManager focus-overlay resolver is missing.");
                resolver.Invoke(manager, null);

                FieldInfo ownerField = typeof(UIManager).GetField("focusOverlayOwner", privateInstance);
                PropertyInfo overlayProperty = typeof(UIManager).GetProperty("FocusOverlay", privateInstance);
                if (ownerField == null || !ReferenceEquals(ownerField.GetValue(manager), adapter) ||
                    overlayProperty == null || !ReferenceEquals(overlayProperty.GetValue(manager), adapter))
                    throw new InvalidOperationException("UIManager did not resolve the same-object focus-overlay provider through IUIFocusOverlay.");

                ((IUIFocusOverlay)adapter).Open(false);
                if (!overlayRoot.activeSelf)
                    throw new InvalidOperationException("Discovered focus-overlay provider did not open its original overlay root.");
                ((IUIFocusOverlay)adapter).Close();
                if (overlayRoot.activeSelf)
                    throw new InvalidOperationException("Discovered focus-overlay provider did not close its original overlay root.");
                if (!ReferenceEquals(overlayProperty.GetValue(manager), adapter))
                    throw new InvalidOperationException("UIManager lost its cached focus-overlay provider after the BackPanel deactivated itself.");
                ((IUIFocusOverlay)adapter).Open(false);
                if (!overlayRoot.activeSelf)
                    throw new InvalidOperationException("Cached focus-overlay provider could not reopen its own inactive BackPanel.");
                ((IUIFocusOverlay)adapter).Close();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UIManager.Instance = previousInstance;
                Debug.unityLogger.logEnabled = previousLogEnabled;
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string canvas = FindYamlBlock(yaml, 1, CanvasId);
            string overlayRootGameObject = FindYamlBlock(yaml, 1, OverlayRootId);
            string manager = FindYamlBlock(yaml, 114, UIManagerComponentId);
            string overlay = FindYamlBlock(yaml, 114, OverlayAdapterComponentId);
            string battleEntry = FindYamlBlock(yaml, 114, 1776070185);
            if (!canvas.Contains("- component: {fileID: " + UIManagerComponentId + "}") ||
                canvas.Contains("- component: {fileID: " + OverlayAdapterComponentId + "}") ||
                !overlayRootGameObject.Contains("- component: {fileID: " + OverlayAdapterComponentId + "}") ||
                !overlayRootGameObject.Contains("m_IsActive: 0") ||
                !manager.Contains("guid: " + UIManagerGuid) ||
                !manager.Contains("m_GameObject: {fileID: " + CanvasId + "}") ||
                Regex.IsMatch(manager, @"(?m)^  focusOverlayComponent:") ||
                !overlay.Contains("guid: " + OverlayGuid) ||
                !overlay.Contains("m_GameObject: {fileID: " + OverlayRootId + "}") ||
                !overlay.Contains("overlayRoot: {fileID: " + OverlayRootId + "}") ||
                !overlay.Contains("overlayImage: {fileID: 0}") ||
                Regex.IsMatch(manager, @"(?m)^  (BattleUI|LastStandBtn):") ||
                !manager.Contains("SetPanel: {fileID: 6204}") ||
                !manager.Contains("chatInput: {fileID: 2015389941}") ||
                !manager.Contains("ChatBox: {fileID: 0}") ||
                !manager.Contains("OutChatBox: {fileID: 0}") ||
                !manager.Contains("OpenChatButton: {fileID: 539}") ||
                Regex.IsMatch(manager, @"(?m)^  QuickChatGroup:") ||
                !battleEntry.Contains("m_GameObject: {fileID: 1153}") ||
                !battleEntry.Contains("lastStandButton: {fileID: 1022}"))
                throw new InvalidOperationException("GameplayUI must keep the BackPanel focus adapter, retain only three active UIManager bindings, and resolve BattleUI/LastStand through the inactive Battle provider while QuickChatGroup remains delegated to MoreOption.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for UIManager focus-overlay validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            Transform overlayTransform = canvas.transform.Find("BackPanel");
            GameObject overlayRoot = overlayTransform != null ? overlayTransform.gameObject : null;
            Transform battleTransform = canvas.transform.Find("Battle");
            GameObject battleRoot = battleTransform != null ? battleTransform.gameObject : null;
            Transform lastStandTransform = battleTransform != null ? battleTransform.Find("LastStandBtn") : null;
            GameObject lastStandButtonObject = lastStandTransform != null ? lastStandTransform.gameObject : null;
            UIManager[] managers = canvas.GetComponents<UIManager>();
            UIFocusOverlayAdapter[] adapters = canvas.GetComponentsInChildren<UIFocusOverlayAdapter>(true);
            IUIFocusOverlay[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IUIFocusOverlay>().ToArray();
            if (managers.Length != 1 || LocalFileId(managers[0]) != UIManagerComponentId ||
                overlayRoot == null || LocalFileId(overlayRoot) != OverlayRootId || overlayRoot.activeSelf ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != OverlayAdapterComponentId ||
                adapters[0].gameObject != overlayRoot || !adapters[0].enabled || adapters[0].isActiveAndEnabled ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened Canvas must retain exactly one UIManager and one inactive BackPanel focus-overlay provider.");

            MethodInfo resolver = typeof(UIManager).GetMethod("ResolveBattleEntryPresentation", BindingFlags.Instance | BindingFlags.NonPublic);
            if (resolver == null)
                throw new InvalidOperationException("Could not resolve UIManager's inactive Battle provider in the focus-overlay Editor fixture.");
            resolver.Invoke(managers[0], null);
            if (battleRoot == null || lastStandButtonObject == null || LocalFileId(battleRoot) != 1153 ||
                LocalFileId(lastStandButtonObject) != 1022 || managers[0].BattleUI != battleRoot ||
                managers[0].LastStandBtn != lastStandButtonObject)
                throw new InvalidOperationException("UIManager must expose the original Battle root and LastStand button through its inactive Battle-entry provider.");

            SerializedObject manager = new SerializedObject(managers[0]);
            RequireReference(manager, "SetPanel", typeof(SetPanel), 6204, null);
            RequireReference(manager, "chatInput", typeof(ChatInput), 2015389941, null);
            RequireReference(manager, "OpenChatButton", typeof(GameObject), 539, "OpenChatBtn");
            if (manager.FindProperty("BattleUI") != null || manager.FindProperty("LastStandBtn") != null ||
                manager.FindProperty("QuickChatGroup") != null)
                throw new InvalidOperationException("UIManager must not serialize BattleUI, LastStandBtn or QuickChatGroup; the Battle and MoreOption adapters own those view bindings.");
            RequireNullReference(manager, "ChatBox");
            RequireNullReference(manager, "OutChatBox");

            Button lastStandButton = lastStandButtonObject.GetComponent<Button>();
            if (lastStandButton == null || lastStandButton.onClick.GetPersistentEventCount() != 1 ||
                lastStandButton.onClick.GetPersistentTarget(0) != managers[0] ||
                lastStandButton.onClick.GetPersistentMethodName(0) != "StartLastStand")
                throw new InvalidOperationException("LastStandBtn must keep its original persistent UIManager.StartLastStand callback.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty root = serialized.FindProperty("overlayRoot");
            if (root == null || root.objectReferenceValue != overlayRoot || LocalFileId(root.objectReferenceValue) != OverlayRootId)
                throw new InvalidOperationException("BackPanel-owned UIFocusOverlayAdapter lost its original self-root GameObject.");
            SerializedProperty image = serialized.FindProperty("overlayImage");
            if (image == null || image.objectReferenceValue != null)
                throw new InvalidOperationException("UIFocusOverlayAdapter overlayImage must retain its original null optional binding.");
        }

        private static void RequireReference(SerializedObject owner, string propertyName, Type expectedType, long expectedFileId, string expectedName)
        {
            SerializedProperty property = owner.FindProperty(propertyName);
            UnityEngine.Object target = property == null ? null : property.objectReferenceValue;
            if (target == null || !expectedType.IsInstanceOfType(target) || LocalFileId(target) != expectedFileId ||
                (expectedName != null && target.name != expectedName))
                throw new InvalidOperationException("UIManager." + propertyName + " must resolve to the original " + expectedType.Name + " target with fileID " + expectedFileId + ".");
        }

        private static void RequireNullReference(SerializedObject owner, string propertyName)
        {
            SerializedProperty property = owner.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != null)
                throw new InvalidOperationException("UIManager." + propertyName + " must remain unbound; its chat presentation root is not owned by UIManager.");
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
            return fileId;
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
