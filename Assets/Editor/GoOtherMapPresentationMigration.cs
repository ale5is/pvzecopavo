using System;
using System.Collections.Generic;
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
    /// Validates GoOtherMap's two-button Image adapter and existing singleton/gameplay API.
    /// </summary>
    public static class GoOtherMapPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long GameObjectId = 1060;
        private const long ControllerId = 5903;
        private const long AdapterId = 196579862;
        private const string AdapterGuid = "1c4e6a8b0d2f4397a5c3e8f6210b4d76";
        private static readonly string[] ExpectedEvents =
        {
            "4198:GoOtherYard:RuntimeOnly",
            "1408608699:GoOtherYard2:RuntimeOnly"
        };

        [MenuItem("Tools/PvZ/Validate GoOtherMap presentation adapter")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[GoOtherMapPresentationMigration] PASS: both original map-button Images moved to the same-object adapter; map cycling and singleton API preserved.");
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
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for GoOtherMap save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("GoOtherMapPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before GoOtherMap disk-reopen validation.");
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

            Debug.Log("[GoOtherMapPresentationMigration] PASS: exact two Image targets, inactive-in-hierarchy state, singleton fixture and GameplayUI save/close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string fieldName in new[] { "gotoMap1", "gotoMap2" })
            {
                FieldInfo field = typeof(GoOtherMapViewAdapter).GetField(fieldName, flags);
                if (field == null || field.FieldType != typeof(Image) || !field.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("GoOtherMap adapter field is missing or changed type: " + fieldName);
            }
            foreach (string fieldName in new[] { "GotoMap1", "GotoMap2" })
            {
                if (typeof(GoOtherMap).GetField(fieldName, flags) != null || typeof(GoOtherMap).GetProperty(fieldName, flags) == null)
                    throw new InvalidOperationException("GoOtherMap controller still owns a serialized view field or lost its view accessor: " + fieldName);
            }
            if (!typeof(IGoOtherMapView).IsAssignableFrom(typeof(GoOtherMapViewAdapter)) ||
                typeof(GoOtherMap).GetField("view", flags)?.FieldType != typeof(IGoOtherMapView) ||
                typeof(GoOtherMap).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null)
                throw new InvalidOperationException("GoOtherMap singleton/view contract composition is incomplete.");

            string controller = File.ReadAllText("Assets/Scripts/01_Gameplay/World/GoOtherMap.cs");
            string adapter = File.ReadAllText("Assets/Scripts/01_Gameplay/World/GoOtherMapViewAdapter.cs");
            if (!controller.Contains("OfType<IGoOtherMapView>()") ||
                !controller.Contains("Expected exactly one same-object view provider") ||
                adapter.Contains("Awake(") || adapter.Contains("OnEnable("))
                throw new InvalidOperationException("GoOtherMap must resolve a unique same-object provider without adding adapter lifecycle behavior.");

            foreach (string method in new[] { "LoadInit", "GoOtherYard", "GoOtherYard2" })
            {
                if (typeof(GoOtherMap).GetMethod(method, BindingFlags.Instance | BindingFlags.Public) == null)
                    throw new InvalidOperationException("GoOtherMap public map-cycling API was removed: " + method);
            }
        }

        private static void ValidateControllerBindingFixture()
        {
            GoOtherMap previousInstance = GoOtherMap.Instance;
            GameObject root = new GameObject("GoOtherMapPresentationBindingFixture");
            try
            {
                GoOtherMapViewAdapter adapter = root.AddComponent<GoOtherMapViewAdapter>();
                Image map1 = CreateImage("GotoMap1", root.transform);
                Image map2 = CreateImage("GotoMap2", root.transform);
                const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(GoOtherMapViewAdapter).GetField("gotoMap1", privateInstance).SetValue(adapter, map1);
                typeof(GoOtherMapViewAdapter).GetField("gotoMap2", privateInstance).SetValue(adapter, map2);

                GoOtherMap controller = root.AddComponent<GoOtherMap>();
                MethodInfo awake = typeof(GoOtherMap).GetMethod("Awake", privateInstance);
                if (awake == null)
                    throw new InvalidOperationException("GoOtherMap Awake lifecycle entry point is missing.");
                awake.Invoke(controller, null);
                FieldInfo viewField = typeof(GoOtherMap).GetField("view", privateInstance);
                PropertyInfo map1Property = typeof(GoOtherMap).GetProperty("GotoMap1", privateInstance);
                PropertyInfo map2Property = typeof(GoOtherMap).GetProperty("GotoMap2", privateInstance);
                if (!ReferenceEquals(GoOtherMap.Instance, controller) || viewField == null || !ReferenceEquals(viewField.GetValue(controller), adapter) ||
                    map1Property == null || !ReferenceEquals(map1Property.GetValue(controller), map1) ||
                    map2Property == null || !ReferenceEquals(map2Property.GetValue(controller), map2))
                    throw new InvalidOperationException("GoOtherMap Awake did not preserve singleton assignment and resolve both original Image targets.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                GoOtherMap.Instance = previousInstance;
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, GameObjectId);
            string controller = FindYamlBlock(yaml, 114, ControllerId);
            string adapter = FindYamlBlock(yaml, 114, AdapterId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterId + "}") ||
                !gameObject.Contains("m_Name: GotoOtherMap") || !gameObject.Contains("m_IsActive: 1") ||
                !controller.Contains("guid: c572d551128aa694f6f7b0f8707b550e") ||
                !controller.Contains("m_GameObject: {fileID: " + GameObjectId + "}") ||
                Regex.IsMatch(controller, @"(?m)^  (?:GotoMap1|GotoMap2):") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + GameObjectId + "}") ||
                !adapter.Contains("gotoMap1: {fileID: 4197}") ||
                !adapter.Contains("gotoMap2: {fileID: 1408608700}"))
                throw new InvalidOperationException("GameplayUI GoOtherMap controller/adapter identity or exact Image bindings changed.");
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for GoOtherMap presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            GoOtherMap[] controllers = canvas.GetComponentsInChildren<GoOtherMap>(true);
            GoOtherMapViewAdapter[] adapters = canvas.GetComponentsInChildren<GoOtherMapViewAdapter>(true);
            if (controllers.Length != 1 || LocalFileId(controllers[0]) != ControllerId ||
                LocalFileId(controllers[0].gameObject) != GameObjectId || !controllers[0].gameObject.activeSelf || controllers[0].gameObject.activeInHierarchy ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterId ||
                LocalFileId(adapters[0].gameObject) != GameObjectId)
                throw new InvalidOperationException("Reopened GameplayUI must retain one hierarchy-inactive GoOtherMap and one same-object view adapter.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            AssertReference(serialized, "gotoMap1", 4197);
            AssertReference(serialized, "gotoMap2", 1408608700);
            List<string> actualEvents = CapturePersistentEvents(canvas, controllers[0]);
            Array.Sort(ExpectedEvents, StringComparer.Ordinal);
            actualEvents.Sort(StringComparer.Ordinal);
            if (!actualEvents.SequenceEqual(ExpectedEvents, StringComparer.Ordinal))
                throw new InvalidOperationException("GoOtherMap's two original persistent Button events changed source, method, target or RuntimeOnly state.");
        }

        private static List<string> CapturePersistentEvents(GameObject canvas, GoOtherMap controller)
        {
            List<string> result = new List<string>();
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                CaptureEvent(button.onClick, button, controller, result);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                CaptureEvent(slider.onValueChanged, slider, controller, result);
            return result;
        }

        private static void CaptureEvent(UnityEventBase unityEvent, Component source, GoOtherMap controller, List<string> result)
        {
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (!ReferenceEquals(unityEvent.GetPersistentTarget(i), controller))
                    continue;
                result.Add(LocalFileId(source) + ":" + unityEvent.GetPersistentMethodName(i) + ":" +
                    unityEvent.GetPersistentListenerState(i));
            }
        }

        private static Image CreateImage(string name, Transform parent)
        {
            GameObject target = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            target.transform.SetParent(parent, false);
            return target.GetComponent<Image>();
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
                throw new InvalidOperationException("GoOtherMap adapter reference changed: " + propertyName);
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
