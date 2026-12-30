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
    /// Validates the inactive confirmation dialog's same-object text-view adapter.
    /// </summary>
    public static class ConfirmPanelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long ConfirmPanelGameObjectId = 498;
        private const long ConfirmPanelComponentId = 5344;
        private const long AdapterComponentId = 196579843;
        private const long TitleTextId = 1359486280;
        private const long ContentTextId = 142026205;
        private const long WarnTextId = 286437799;
        private const string AdapterGuid = "1b2d4f6a8c0e4397b5d1f3a5260c8e74";

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for ConfirmPanel save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("ConfirmPanelPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before ConfirmPanel disk-reopen validation.");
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

            Debug.Log("[ConfirmPanelPresentationMigration] PASS: inactive GO498 adapter retains the three original Text components; Confirm/Cancel events and save/reopen identities verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type contract = typeof(IConfirmPanelView);
            Type adapter = typeof(ConfirmPanelViewAdapter);
            string[] fields = { "titleText", "contentText", "warnText" };
            foreach (string fieldName in fields)
            {
                FieldInfo field = adapter.GetField(fieldName, flags);
                if (field == null || field.FieldType != typeof(Text) || !field.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("ConfirmPanel adapter field is missing or changed type: " + fieldName);
            }
            if (!contract.IsAssignableFrom(adapter) ||
                typeof(ConfirmPanel).GetField("TitleText", flags) != null ||
                typeof(ConfirmPanel).GetField("ContentText", flags) != null ||
                typeof(ConfirmPanel).GetField("WarnText", flags) != null ||
                typeof(ConfirmPanel).GetField("focusOn", flags)?.IsDefined(typeof(NonSerializedAttribute), false) != true ||
                !typeof(ConfirmPanel).GetInterfaces().Contains(typeof(IConfirmPanelPresentation)))
                throw new InvalidOperationException("ConfirmPanel must retain its command interface while moving text bindings and making focusOn runtime-only.");

            string controller = File.ReadAllText("Assets/Scripts/05_UI/ConfirmPanel.cs");
            string adapterSource = File.ReadAllText("Assets/Scripts/05_UI/ConfirmPanelViewAdapter.cs");
            if (!controller.Contains("OfType<IConfirmPanelView>()") ||
                !controller.Contains("IConfirmPanelView panelView = ResolveView();") ||
                !controller.Contains("action?.Invoke()") ||
                !adapterSource.Contains("IConfirmPanelView.TitleText => titleText") ||
                adapterSource.Contains("Awake(") || adapterSource.Contains("OnEnable("))
                throw new InvalidOperationException("ConfirmPanel must resolve its inactive same-object view lazily and preserve one-shot confirmation callback semantics.");
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath);
            string gameObject = FindYamlBlock(yaml, 1, ConfirmPanelGameObjectId);
            string controller = FindYamlBlock(yaml, 114, ConfirmPanelComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !gameObject.Contains("m_IsActive: 0") ||
                !controller.Contains("guid: 14045d1d488a417617e3e4249cc3ab7c") ||
                Regex.IsMatch(controller, @"(?m)^  (?:TitleText|ContentText|WarnText|focusOn):") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !Regex.IsMatch(adapter, @"(?m)^  m_GameObject: \{fileID: " + ConfirmPanelGameObjectId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  titleText: \{fileID: " + TitleTextId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  contentText: \{fileID: " + ContentTextId + @"\}$") ||
                !Regex.IsMatch(adapter, @"(?m)^  warnText: \{fileID: " + WarnTextId + @"\}$"))
                throw new InvalidOperationException("GameplayUI must preserve the inactive ConfirmPanel root and all three exact Text references on its adapter.");

            string[] methods = { "Confirm", "Cancel" };
            foreach (string method in methods)
            {
                string pattern = @"(?ms)^      - m_Target: \{fileID: " + ConfirmPanelComponentId + @"\}\r?\n" +
                    @"        m_TargetAssemblyTypeName: ConfirmPanel, Assembly-CSharp\r?\n" +
                    @"        m_MethodName: " + method + @"\r?\n" +
                    @"        m_Mode: 1\r?\n        m_Arguments:.*?\r?\n        m_CallState: 2$";
                if (!Regex.IsMatch(yaml, pattern))
                    throw new InvalidOperationException("ConfirmPanel persistent Button event was not preserved: " + method);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for ConfirmPanel presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            ConfirmPanel[] controllers = canvas.GetComponentsInChildren<ConfirmPanel>(true);
            ConfirmPanelViewAdapter[] adapters = canvas.GetComponentsInChildren<ConfirmPanelViewAdapter>(true);
            IConfirmPanelView[] providers = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IConfirmPanelView>().ToArray();
            IConfirmPanelPresentation[] commandProviders = canvas.GetComponentsInChildren<MonoBehaviour>(true)
                .OfType<IConfirmPanelPresentation>().ToArray();
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != ConfirmPanelComponentId ||
                LocalFileId(controllers[0].gameObject) != ConfirmPanelGameObjectId || controllers[0].gameObject.activeSelf ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != ConfirmPanelGameObjectId ||
                providers.Length != 1 || !ReferenceEquals(providers[0], adapters[0]) ||
                commandProviders.Length != 1 || !ReferenceEquals(commandProviders[0], controllers[0]))
                throw new InvalidOperationException("Reopened GameplayUI must retain one inactive ConfirmPanel command provider and one same-object text view provider.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            AssertReference(serialized, "titleText", TitleTextId);
            AssertReference(serialized, "contentText", ContentTextId);
            AssertReference(serialized, "warnText", WarnTextId);

            Button[] buttons = controllers[0].GetComponentsInChildren<Button>(true);
            int count = 0;
            foreach (Button button in buttons)
            {
                for (int index = 0; index < button.onClick.GetPersistentEventCount(); index++)
                {
                    string method = button.onClick.GetPersistentMethodName(index);
                    if (button.onClick.GetPersistentTarget(index) == controllers[0] &&
                        (method == "Confirm" || method == "Cancel"))
                    {
                        if (button.onClick.GetPersistentListenerState(index) != UnityEngine.Events.UnityEventCallState.RuntimeOnly)
                            throw new InvalidOperationException("ConfirmPanel Button event changed its RuntimeOnly call state.");
                        count++;
                    }
                }
            }
            if (count != 2)
                throw new InvalidOperationException("ConfirmPanel must retain exactly two persistent Confirm/Cancel Button events.");
        }

        private static void AssertReference(SerializedObject serialized, string propertyName, long expectedId)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null ||
                LocalFileId(property.objectReferenceValue) != expectedId)
                throw new InvalidOperationException("ConfirmPanel adapter reference changed: " + propertyName);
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
