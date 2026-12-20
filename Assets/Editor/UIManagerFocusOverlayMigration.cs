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
    /// Validates UIManager's discovery of the existing focus-overlay interface provider.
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

        [MenuItem("Tools/PvZ/Validate UIManager focus-overlay discovery")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[UIManagerFocusOverlayMigration] PASS: unique focus-overlay provider, six active UIManager bindings and two intentionally unbound chat roots are verified.");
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
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save GameplayUI during UIManager focus-overlay validation.");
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

            Debug.Log("[UIManagerFocusOverlayMigration] PASS: unique provider discovery, original overlay-root binding and GameplayUI save/close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (typeof(UIManager).GetField("focusOverlayComponent", flags) != null ||
                typeof(UIManager).GetField("focusOverlayOwner", flags)?.FieldType != typeof(IUIFocusOverlay) ||
                typeof(UIManager).GetProperty("FocusOverlay", flags)?.PropertyType != typeof(IUIFocusOverlay) ||
                typeof(UIManager).GetMethod("ResolveFocusOverlay", flags) == null ||
                !typeof(IUIFocusOverlay).IsAssignableFrom(typeof(UIFocusOverlayAdapter)))
                throw new InvalidOperationException("UIManager must own the discovered IUIFocusOverlay contract rather than a serialized MonoBehaviour pointer.");

            string source = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs");
            if (!source.Contains("ResolveFocusOverlay();") ||
                !source.Contains("OfType<IUIFocusOverlay>().ToArray()") ||
                !source.Contains("focusOverlays.Length != 1") ||
                !source.Contains("focusOverlayOwner = null;") ||
                source.Contains("focusOverlayComponent"))
                throw new InvalidOperationException("UIManager must discover exactly one focus-overlay provider in Awake and clear the owner in OnDestroy.");
        }

        private static void ValidateBindingFixture()
        {
            UIManager previousInstance = UIManager.Instance;
            GameObject root = new GameObject("UIManagerFocusOverlayBindingFixture");
            try
            {
                GameObject overlayRoot = new GameObject("OverlayRoot");
                overlayRoot.transform.SetParent(root.transform, false);
                overlayRoot.SetActive(false);
                UIFocusOverlayAdapter adapter = root.AddComponent<UIFocusOverlayAdapter>();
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
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UIManager.Instance = previousInstance;
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string canvas = FindYamlBlock(yaml, 1, CanvasId);
            string manager = FindYamlBlock(yaml, 114, UIManagerComponentId);
            string overlay = FindYamlBlock(yaml, 114, OverlayAdapterComponentId);
            if (!canvas.Contains("- component: {fileID: " + UIManagerComponentId + "}") ||
                !canvas.Contains("- component: {fileID: " + OverlayAdapterComponentId + "}") ||
                !manager.Contains("guid: " + UIManagerGuid) ||
                !manager.Contains("m_GameObject: {fileID: " + CanvasId + "}") ||
                Regex.IsMatch(manager, @"(?m)^  focusOverlayComponent:") ||
                !overlay.Contains("guid: " + OverlayGuid) ||
                !overlay.Contains("m_GameObject: {fileID: " + CanvasId + "}") ||
                !overlay.Contains("overlayRoot: {fileID: " + OverlayRootId + "}") ||
                !overlay.Contains("overlayImage: {fileID: 0}") ||
                !manager.Contains("BattleUI: {fileID: 1153}") ||
                !manager.Contains("SetPanel: {fileID: 6204}") ||
                !manager.Contains("LastStandBtn: {fileID: 1022}") ||
                !manager.Contains("chatInput: {fileID: 2015389941}") ||
                !manager.Contains("ChatBox: {fileID: 0}") ||
                !manager.Contains("OutChatBox: {fileID: 0}") ||
                !manager.Contains("OpenChatButton: {fileID: 539}") ||
                !manager.Contains("QuickChatGroup: {fileID: 69}"))
                throw new InvalidOperationException("GameplayUI must keep the original focus adapter, restore six active UIManager bindings and leave the two chat roots unbound for their presentation providers.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for UIManager focus-overlay validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            UIManager[] managers = canvas.GetComponents<UIManager>();
            UIFocusOverlayAdapter[] adapters = canvas.GetComponents<UIFocusOverlayAdapter>();
            IUIFocusOverlay[] providers = canvas.GetComponents<MonoBehaviour>()
                .OfType<IUIFocusOverlay>().ToArray();
            if (managers.Length != 1 || LocalFileId(managers[0]) != UIManagerComponentId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != OverlayAdapterComponentId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened Canvas must retain exactly one UIManager and one same-object focus-overlay provider.");

            SerializedObject manager = new SerializedObject(managers[0]);
            RequireReference(manager, "BattleUI", typeof(GameObject), 1153, "Battle");
            RequireReference(manager, "SetPanel", typeof(SetPanel), 6204, null);
            RequireReference(manager, "LastStandBtn", typeof(GameObject), 1022, "LastStandBtn");
            RequireReference(manager, "chatInput", typeof(ChatInput), 2015389941, null);
            RequireReference(manager, "OpenChatButton", typeof(GameObject), 539, "OpenChatBtn");
            RequireReference(manager, "QuickChatGroup", typeof(GameObject), 69, "QuickChatPage");
            RequireNullReference(manager, "ChatBox");
            RequireNullReference(manager, "OutChatBox");

            GameObject lastStandButtonObject = (GameObject)manager.FindProperty("LastStandBtn").objectReferenceValue;
            Button lastStandButton = lastStandButtonObject.GetComponent<Button>();
            if (lastStandButton == null || lastStandButton.onClick.GetPersistentEventCount() != 1 ||
                lastStandButton.onClick.GetPersistentTarget(0) != managers[0] ||
                lastStandButton.onClick.GetPersistentMethodName(0) != "StartLastStand")
                throw new InvalidOperationException("LastStandBtn must keep its original persistent UIManager.StartLastStand callback.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty root = serialized.FindProperty("overlayRoot");
            if (root == null || root.objectReferenceValue == null || LocalFileId(root.objectReferenceValue) != OverlayRootId)
                throw new InvalidOperationException("UIFocusOverlayAdapter lost its original overlay root GameObject.");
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
