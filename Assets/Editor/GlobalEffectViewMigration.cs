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
    /// Validates the six icon slots moved from GobalEffManager into its same-object view adapter.
    /// </summary>
    public static class GlobalEffectViewMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long EffPanelGameObjectId = 231;
        private const long ControllerId = 5086;
        private const long AdapterId = 196579864;
        private const string AdapterGuid = "5a8c0e2f4b6d4197a3c5e8f0214b6d79";
        private static readonly long[] ImageIds = { 1596335093, 1857098537, 1948989190, 4600, 1196264698, 1170117393 };

        [MenuItem("Tools/PvZ/Validate global effect view adapter")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[GlobalEffectViewMigration] PASS: six global-effect Image slots moved to the same-object adapter; registry subscription and singleton lifecycle preserved.");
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
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for global-effect view save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("GlobalEffectViewMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before global-effect view disk-reopen validation.");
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

            Debug.Log("[GlobalEffectViewMigration] PASS: six exact Image references, activeSelf/inactiveInHierarchy state, registry lifecycle contract and GameplayUI save/close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo listField = typeof(GlobalEffectViewAdapter).GetField("effImages", flags);
            if (listField == null || listField.FieldType != typeof(List<Image>) || !listField.IsDefined(typeof(SerializeField), true) ||
                typeof(GobalEffManager).GetField("EffImages", flags) != null ||
                typeof(GobalEffManager).GetProperty("EffImages", flags)?.PropertyType != typeof(IReadOnlyList<Image>) ||
                typeof(GobalEffManager).GetField("view", flags)?.FieldType != typeof(IGlobalEffectView) ||
                !typeof(IGlobalEffectView).IsAssignableFrom(typeof(GlobalEffectViewAdapter)) ||
                !typeof(IGlobalEffectPresentation).IsAssignableFrom(typeof(GobalEffManager)))
                throw new InvalidOperationException("GobalEffManager must consume the read-only IGlobalEffectView contract while the adapter owns its serialized Image list.");

            string controller = File.ReadAllText("Assets/Scripts/00_Core/GobalEffManager.cs");
            string adapter = File.ReadAllText("Assets/Scripts/00_Core/GlobalEffectViewAdapter.cs");
            if (!controller.Contains("OfType<IGlobalEffectView>()") ||
                !controller.Contains("Expected exactly one same-object global-effect view provider") ||
                !controller.Contains("GlobalEffectStateRegistry.StateChanged += RefreshPresentation;") ||
                !controller.Contains("GlobalEffectStateRegistry.StateChanged -= RefreshPresentation;") ||
                !controller.Contains("if (Instance == this)") ||
                adapter.Contains("Awake(") || adapter.Contains("OnEnable("))
                throw new InvalidOperationException("Global-effect view extraction must preserve unique provider resolution, registry subscriptions, singleton cleanup and adapter lifecycle neutrality.");

            foreach (string method in new[] { "IsHaveThisEff", "RefreshEffect", "RefreshPresentation" })
            {
                if (typeof(GobalEffManager).GetMethod(method, BindingFlags.Instance | BindingFlags.Public) == null)
                    throw new InvalidOperationException("GobalEffManager public registry API was removed: " + method);
            }
        }

        private static void ValidateControllerBindingFixture()
        {
            GobalEffManager previousInstance = GobalEffManager.Instance;
            GameObject root = new GameObject("GlobalEffectViewBindingFixture");
            try
            {
                GlobalEffectViewAdapter adapter = root.AddComponent<GlobalEffectViewAdapter>();
                List<Image> images = new List<Image>();
                for (int i = 0; i < ImageIds.Length; i++)
                {
                    GameObject target = new GameObject("EffectIcon" + (i + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    target.transform.SetParent(root.transform, false);
                    Image image = target.GetComponent<Image>();
                    image.color = Color.white;
                    images.Add(image);
                }
                const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(GlobalEffectViewAdapter).GetField("effImages", privateInstance).SetValue(adapter, images);

                GobalEffManager manager = root.AddComponent<GobalEffManager>();
                MethodInfo awake = typeof(GobalEffManager).GetMethod("Awake", privateInstance);
                if (awake == null)
                    throw new InvalidOperationException("GobalEffManager Awake lifecycle entry point is missing.");
                awake.Invoke(manager, null);

                FieldInfo viewField = typeof(GobalEffManager).GetField("view", privateInstance);
                PropertyInfo imagesProperty = typeof(GobalEffManager).GetProperty("EffImages", privateInstance);
                if (!ReferenceEquals(GobalEffManager.Instance, manager) || viewField == null || !ReferenceEquals(viewField.GetValue(manager), adapter) ||
                    imagesProperty == null || !ReferenceEquals(imagesProperty.GetValue(manager), images))
                    throw new InvalidOperationException("GobalEffManager Awake did not preserve singleton assignment and resolve the six-slot view list.");
                if (images.Any(image => image.color.a != 0f))
                    throw new InvalidOperationException("GobalEffManager Awake did not clear the six discovered icon images.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                GobalEffManager.Instance = previousInstance;
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, EffPanelGameObjectId);
            string controller = FindYamlBlock(yaml, 114, ControllerId);
            string adapter = FindYamlBlock(yaml, 114, AdapterId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterId + "}") ||
                !gameObject.Contains("m_Name: EffPanel") || !gameObject.Contains("m_IsActive: 1") ||
                !controller.Contains("guid: 01d4154f0c635b0b7d76dccadd35a3c4") ||
                !controller.Contains("m_GameObject: {fileID: " + EffPanelGameObjectId + "}") ||
                Regex.IsMatch(controller, @"(?m)^  EffImages:") ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + EffPanelGameObjectId + "}"))
                throw new InvalidOperationException("GameplayUI EffPanel controller/adapter identity or moved Image list changed.");

            foreach (long imageId in ImageIds)
            {
                if (!Regex.IsMatch(adapter, @"(?m)^  - \{fileID: " + imageId + @"\}$"))
                    throw new InvalidOperationException("GlobalEffectViewAdapter lost original Image reference " + imageId + ".");
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for global-effect view validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            GobalEffManager[] managers = canvas.GetComponentsInChildren<GobalEffManager>(true);
            GlobalEffectViewAdapter[] adapters = canvas.GetComponentsInChildren<GlobalEffectViewAdapter>(true);
            if (managers.Length != 1 || LocalFileId(managers[0]) != ControllerId ||
                LocalFileId(managers[0].gameObject) != EffPanelGameObjectId || !managers[0].gameObject.activeSelf || managers[0].gameObject.activeInHierarchy ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterId ||
                LocalFileId(adapters[0].gameObject) != EffPanelGameObjectId)
                throw new InvalidOperationException("Reopened GameplayUI must retain one hierarchy-inactive GobalEffManager and one same-object view adapter.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            SerializedProperty images = serialized.FindProperty("effImages");
            if (images == null || !images.isArray || images.arraySize != ImageIds.Length)
                throw new InvalidOperationException("GlobalEffectViewAdapter must retain exactly six serialized icon slots.");
            for (int i = 0; i < ImageIds.Length; i++)
            {
                SerializedProperty element = images.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue == null || LocalFileId(element.objectReferenceValue) != ImageIds[i])
                    throw new InvalidOperationException("GlobalEffectViewAdapter icon slot identity changed at index " + i + ".");
            }
            if (CapturePersistentEvents(canvas, managers[0]) != 0)
                throw new InvalidOperationException("GobalEffManager unexpectedly owns a persistent Button/Slider event target.");
        }

        private static int CapturePersistentEvents(GameObject canvas, GobalEffManager manager)
        {
            int count = 0;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                count += CountTarget(button.onClick, manager);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                count += CountTarget(slider.onValueChanged, manager);
            return count;
        }

        private static int CountTarget(UnityEventBase unityEvent, GobalEffManager manager)
        {
            int count = 0;
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (ReferenceEquals(unityEvent.GetPersistentTarget(i), manager))
                    count++;
            }
            return count;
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
