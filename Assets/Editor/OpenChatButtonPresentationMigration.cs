using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates the OpenChatBtn view owner, Android visibility behavior and original Button callback.
    /// </summary>
    public static class OpenChatButtonPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long UIManagerComponentId = 5764;
        private const long ButtonGameObjectId = 539;
        private const long ButtonComponentId = 173571582;
        private const long AdapterComponentId = 196580121;
        private const string UIManagerGuid = "8fee9c72e836bc0b2aee6c80f9b602fb";
        private const string ButtonGuid = "4e29b1a8efbd4b44bb3f3716e73f07ff";
        private const string AdapterGuid = "defd4b2662f34162babb042da9a0a7f5";

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for OpenChatButton validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("OpenChatButton validation dirtied GameplayUI; refusing to serialize unrelated scene data.");
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            Debug.Log("[OpenChatButtonPresentationMigration] PASS: GO539 owns its visibility adapter and retains the original UIManager.OpenChatBtn callback.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo setVisible = typeof(OpenChatButtonPresentationAdapter).GetMethod("SetVisible", flags);
            FieldInfo owner = typeof(UIManager).GetField("openChatButtonPresentationOwner", flags);
            if (!typeof(IOpenChatButtonPresentation).IsAssignableFrom(typeof(OpenChatButtonPresentationAdapter)) ||
                setVisible == null || setVisible.ReturnType != typeof(void) ||
                setVisible.GetParameters().Length != 1 || setVisible.GetParameters()[0].ParameterType != typeof(bool) ||
                owner?.FieldType != typeof(IOpenChatButtonPresentation) ||
                typeof(UIManager).GetField("OpenChatButton", flags) != null ||
                typeof(UIManager).GetMethod("ResolveOpenChatButtonPresentation", flags) == null)
                throw new InvalidOperationException("UIManager must resolve the OpenChatBtn visibility owner through IOpenChatButtonPresentation, not a serialized GameObject pointer.");

            string manager = File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs") + File.ReadAllText("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs");
            string adapter = File.ReadAllText("Assets/Scripts/05_UI/OpenChatButtonPresentationAdapter.cs");
            string gameManager = File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs");
            if (!manager.Contains("ResolveOpenChatButtonPresentation();") ||
                !manager.Contains("OfType<IOpenChatButtonPresentation>().ToArray()") ||
                !manager.Contains("openChatButtonPresentationOwner?.SetVisible(gameManager != null && gameManager.isAndroid);") ||
                !adapter.Contains("gameObject.SetActive(visible)") ||
                adapter.Contains("[SerializeField]") ||
                Regex.IsMatch(adapter, @"\b(?:Awake|OnEnable|OnDisable)\s*\(") ||
                !Regex.IsMatch(gameManager, @"isAndroid\s*=\s*Application\.platform\s*==\s*RuntimePlatform\.Android\s*;"))
                throw new InvalidOperationException("OpenChatButton visibility must preserve the Android platform gate without adapter lifecycle-order dependencies.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string buttonObject = FindYamlBlock(yaml, 1, ButtonGameObjectId);
            string manager = FindYamlBlock(yaml, 114, UIManagerComponentId);
            string button = FindYamlBlock(yaml, 114, ButtonComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!buttonObject.Contains("m_Name: OpenChatBtn") ||
                !buttonObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !manager.Contains("guid: " + UIManagerGuid + ", type: 3}") ||
                Regex.IsMatch(manager, @"(?m)^  OpenChatButton:") ||
                !button.Contains("guid: " + ButtonGuid + ", type: 3}") ||
                !button.Contains("m_GameObject: {fileID: " + ButtonGameObjectId + "}") ||
                Regex.Matches(button, @"(?m)^      - m_Target: \{fileID: " + UIManagerComponentId + @"\}$").Count != 1 ||
                !button.Contains("m_TargetAssemblyTypeName: UIManager, Assembly-CSharp") ||
                !button.Contains("m_MethodName: OpenChatBtn") ||
                !adapter.Contains("guid: " + AdapterGuid + ", type: 3}") ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + ButtonGameObjectId + @"\}$"))
                throw new InvalidOperationException("GameplayUI must attach the OpenChatButton adapter to original GO539 and preserve Button 173571582's UIManager.OpenChatBtn event.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not loaded for OpenChatButton presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            Transform buttonTransform = canvas.transform.Find("OpenChatBtn");
            GameObject buttonObject = buttonTransform != null ? buttonTransform.gameObject : null;
            UIManager[] managers = canvas.GetComponents<UIManager>();
            OpenChatButtonPresentationAdapter[] adapters = canvas.GetComponentsInChildren<OpenChatButtonPresentationAdapter>(true);
            IOpenChatButtonPresentation[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IOpenChatButtonPresentation>().ToArray();
            if (buttonObject == null || LocalFileId(buttonObject) != ButtonGameObjectId ||
                managers.Length != 1 || LocalFileId(managers[0]) != UIManagerComponentId ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                adapters[0].gameObject != buttonObject || providers.Length != 1 ||
                !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("Reopened GameplayUI must contain one OpenChatButton provider on original GO539 and one UIManager.");

            MethodInfo resolver = typeof(UIManager).GetMethod("ResolveOpenChatButtonPresentation", BindingFlags.Instance | BindingFlags.NonPublic);
            if (resolver == null)
                throw new InvalidOperationException("UIManager OpenChatButton provider resolver is missing.");
            resolver.Invoke(managers[0], null);
            FieldInfo owner = typeof(UIManager).GetField("openChatButtonPresentationOwner", BindingFlags.Instance | BindingFlags.NonPublic);
            if (owner == null || !ReferenceEquals(owner.GetValue(managers[0]), adapters[0]))
                throw new InvalidOperationException("UIManager did not resolve the original GO539 OpenChatButton provider.");

            SerializedObject serializedManager = new SerializedObject(managers[0]);
            if (serializedManager.FindProperty("OpenChatButton") != null)
                throw new InvalidOperationException("UIManager must not retain a serialized OpenChatButton field.");

            Button button = buttonObject.GetComponent<Button>();
            if (button == null || button.onClick.GetPersistentEventCount() != 1 ||
                button.onClick.GetPersistentTarget(0) != managers[0] ||
                button.onClick.GetPersistentMethodName(0) != "OpenChatBtn")
                throw new InvalidOperationException("OpenChatBtn must preserve its original single persistent UIManager.OpenChatBtn callback.");

            bool wasActive = buttonObject.activeSelf;
            adapters[0].SetVisible(!wasActive);
            if (buttonObject.activeSelf == wasActive)
                throw new InvalidOperationException("OpenChatButton adapter did not change the original button root visibility.");
            adapters[0].SetVisible(wasActive);
            if (buttonObject.activeSelf != wasActive)
                throw new InvalidOperationException("OpenChatButton adapter did not restore the original button root visibility.");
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
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\r?\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
