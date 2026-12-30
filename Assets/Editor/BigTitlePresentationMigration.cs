using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates BigTitle's same-object text adapter and original singleton lifecycle.
    /// </summary>
    public static class BigTitlePresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long BigTitleGameObjectId = 204;
        private const long BigTitleComponentId = 5057;
        private const long AdapterComponentId = 196579861;
        private const string AdapterGuid = "9b1d3f5a7c0e4286b4d2f6a8193c5e70";

        [MenuItem("Tools/PvZ/Validate BigTitle presentation adapter")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[BigTitlePresentationMigration] PASS: both original Text bindings moved to the same-object adapter; singleton and title lifecycle preserved.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateControllerBindingFixture();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for BigTitle save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("BigTitlePresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before BigTitle disk-reopen validation.");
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

            Debug.Log("[BigTitlePresentationMigration] PASS: exact Text targets, inactive-in-hierarchy state, singleton fixture and GameplayUI save/close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string fieldName in new[] { "titleText", "blackText" })
            {
                FieldInfo field = typeof(BigTitleViewAdapter).GetField(fieldName, flags);
                if (field == null || field.FieldType != typeof(Text) || !field.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("BigTitle adapter field is missing or changed type: " + fieldName);
            }
            foreach (string fieldName in new[] { "TitleText", "BlackText" })
            {
                if (typeof(BigTitle).GetField(fieldName, flags) != null || typeof(BigTitle).GetProperty(fieldName, flags) == null)
                    throw new InvalidOperationException("BigTitle controller still owns a serialized view field or lost its view accessor: " + fieldName);
            }
            if (!typeof(IBigTitleView).IsAssignableFrom(typeof(BigTitleViewAdapter)) ||
                typeof(BigTitle).GetField("view", flags)?.FieldType != typeof(IBigTitleView) ||
                typeof(BigTitle).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null)
                throw new InvalidOperationException("BigTitle singleton/view contract composition is incomplete.");

            string controller = File.ReadAllText("Assets/Scripts/05_UI/BigTitle.cs");
            string adapter = File.ReadAllText("Assets/Scripts/05_UI/BigTitleViewAdapter.cs");
            if (!controller.Contains("OfType<IBigTitleView>()") ||
                !controller.Contains("Expected exactly one same-object BigTitle view provider") ||
                !controller.Contains("if (Instance == this)") ||
                !controller.Contains("base.gameObject.SetActive(value: false)") ||
                adapter.Contains("Awake(") || adapter.Contains("OnEnable("))
                throw new InvalidOperationException("BigTitle must preserve singleton destruction and Start deactivation while resolving a unique same-object view.");

            if (typeof(BigTitle).GetMethod("LvReset", BindingFlags.Instance | BindingFlags.Public) == null ||
                typeof(BigTitle).GetMethod("DisPlayInfo", BindingFlags.Instance | BindingFlags.Public) == null)
                throw new InvalidOperationException("BigTitle public title commands were removed.");
        }

        private static void ValidateControllerBindingFixture()
        {
            BigTitle previousInstance = BigTitle.Instance;
            GameObject root = new GameObject("BigTitlePresentationBindingFixture");
            try
            {
                BigTitleViewAdapter adapter = root.AddComponent<BigTitleViewAdapter>();
                Text title = CreateText("TitleText", root.transform);
                Text shadow = CreateText("BlackText", root.transform);
                const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(BigTitleViewAdapter).GetField("titleText", privateInstance).SetValue(adapter, title);
                typeof(BigTitleViewAdapter).GetField("blackText", privateInstance).SetValue(adapter, shadow);

                BigTitle panel = root.AddComponent<BigTitle>();
                MethodInfo awake = typeof(BigTitle).GetMethod("Awake", privateInstance);
                if (awake == null)
                    throw new InvalidOperationException("BigTitle Awake lifecycle entry point is missing.");
                awake.Invoke(panel, null);
                FieldInfo viewField = typeof(BigTitle).GetField("view", privateInstance);
                PropertyInfo titleProperty = typeof(BigTitle).GetProperty("TitleText", privateInstance);
                PropertyInfo shadowProperty = typeof(BigTitle).GetProperty("BlackText", privateInstance);
                if (!ReferenceEquals(BigTitle.Instance, panel) || viewField == null || !ReferenceEquals(viewField.GetValue(panel), adapter) ||
                    titleProperty == null || !ReferenceEquals(titleProperty.GetValue(panel), title) ||
                    shadowProperty == null || !ReferenceEquals(shadowProperty.GetValue(panel), shadow))
                    throw new InvalidOperationException("BigTitle Awake did not preserve singleton assignment and resolve both original Text targets.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                BigTitle.Instance = previousInstance;
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, BigTitleGameObjectId);
            string controller = FindYamlBlock(yaml, 114, BigTitleComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !gameObject.Contains("m_Name: BigTitle") || !gameObject.Contains("m_IsActive: 1") ||
                !controller.Contains("guid: a1b3019cbdea0f47f969ffd42e7afddd") ||
                !controller.Contains("m_GameObject: {fileID: " + BigTitleGameObjectId + "}") ||
                Regex.IsMatch(controller, @"(?m)^  (?:TitleText|BlackText):") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + BigTitleGameObjectId + "}") ||
                !adapter.Contains("titleText: {fileID: 4411}") || !adapter.Contains("blackText: {fileID: 4205}"))
                throw new InvalidOperationException("GameplayUI BigTitle controller/adapter identity or exact Text bindings changed.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for BigTitle presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            BigTitle[] panels = canvas.GetComponentsInChildren<BigTitle>(true);
            BigTitleViewAdapter[] adapters = canvas.GetComponentsInChildren<BigTitleViewAdapter>(true);
            if (panels.Length != 1 || LocalFileId(panels[0]) != BigTitleComponentId ||
                LocalFileId(panels[0].gameObject) != BigTitleGameObjectId || !panels[0].gameObject.activeSelf || panels[0].gameObject.activeInHierarchy ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != BigTitleGameObjectId)
                throw new InvalidOperationException("Reopened GameplayUI must retain one hierarchy-inactive BigTitle and one same-object view adapter.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            AssertReference(serialized, "titleText", 4411);
            AssertReference(serialized, "blackText", 4205);
            if (CapturePersistentEvents(canvas, panels[0]) != 0)
                throw new InvalidOperationException("BigTitle unexpectedly owns a persistent Button/Slider event target.");
        }

        private static int CapturePersistentEvents(GameObject canvas, BigTitle panel)
        {
            int count = 0;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                count += CountTarget(button.onClick, panel);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                count += CountTarget(slider.onValueChanged, panel);
            return count;
        }

        private static int CountTarget(UnityEventBase unityEvent, BigTitle panel)
        {
            int count = 0;
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (ReferenceEquals(unityEvent.GetPersistentTarget(i), panel))
                    count++;
            }
            return count;
        }

        private static Text CreateText(string name, Transform parent)
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            target.transform.SetParent(parent, false);
            return target.GetComponent<Text>();
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
            return fileId;
        }

        private static void AssertReference(SerializedObject serialized, string propertyName, long expectedId)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null || LocalFileId(property.objectReferenceValue) != expectedId)
                throw new InvalidOperationException("BigTitle adapter reference changed: " + propertyName);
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
