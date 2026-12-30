using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FTRuntime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Gives the SWF runtime manager an application-lifetime owner in Boot.
    /// </summary>
    public static class SwfManagerBootSceneMigration
    {
        private const string BootScenePath = "Assets/Scenes/Boot.unity";
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string BootLoaderPath = "Assets/Scripts/00_Core/BootLoader/BootLoader.cs";
        private const string SwfManagerPath = "Assets/Scripts/07_Framework/FTRuntime/SwfManager.cs";
        private const string SwfClipPath = "Assets/Scripts/07_Framework/FTRuntime/SwfClip.cs";
        private const string SwfClipControllerPath = "Assets/Scripts/07_Framework/FTRuntime/SwfClipController.cs";

        [MenuItem("Tools/PvZ/Migrations/Migrate Boot Runtime Ownership")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene bootScene = GetOrOpenScene(BootScenePath);
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, bootScene, "SwfManager");
                MoveBootLoaderToCanvasRoot(bootScene);

                EditorSceneManager.MarkSceneDirty(bootScene);
                EditorSceneManager.MarkSceneDirty(gameplayScene);
                if (!EditorSceneManager.SaveScene(bootScene))
                    throw new InvalidOperationException("Could not save Boot.unity after moving SwfManager.");
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0.unity after moving SwfManager.");

                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] SwfManagerBootSceneMigration.RunBatch: PASS");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene bootScene = GetOrOpenScene(BootScenePath);
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            GameObject managerRoot = FindRoot(bootScene, "SwfManager");
            GameObject canvasRoot = FindRoot(bootScene, "Canvas");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "SwfManager"))
                throw new InvalidOperationException("SwfManager must be absent from level0 after moving to Boot.");

            SwfManager manager = managerRoot.GetComponent<SwfManager>();
            if (!managerRoot.activeSelf || manager == null || !manager.enabled)
                throw new InvalidOperationException("Boot must contain one active, enabled SwfManager component.");

            BootLoader bootLoader = canvasRoot.GetComponent<BootLoader>();
            BootLoader[] bootLoaders = canvasRoot.GetComponentsInChildren<BootLoader>(true);
            if (bootLoader == null || !bootLoader.enabled || bootLoaders.Length != 1 || bootLoaders[0] != bootLoader)
                throw new InvalidOperationException("BootLoader must be attached to the root Canvas so DontDestroyOnLoad persists the complete loading UI.");

            SerializedObject serializedBootLoader = new SerializedObject(bootLoader);
            string firstScene = serializedBootLoader.FindProperty("firstScene").stringValue;
            Slider progressSlider = serializedBootLoader.FindProperty("progressSlider").objectReferenceValue as Slider;
            TextMeshProUGUI progressText = serializedBootLoader.FindProperty("progressText").objectReferenceValue as TextMeshProUGUI;
            if (firstScene != "level0" || progressSlider == null || progressText == null ||
                progressSlider.transform.root != canvasRoot.transform || progressText.transform.root != canvasRoot.transform)
            {
                throw new InvalidOperationException("Root BootLoader must retain its level0 target and progress UI references inside Canvas.");
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            if (typeof(SwfManager).GetMethod("Awake", flags) == null ||
                typeof(SwfManager).GetMethod("OnDestroy", flags) == null ||
                typeof(SwfManager).GetMethod("ResetInstance", flags) == null)
            {
                throw new InvalidOperationException("SwfManager must own its singleton and reset lifecycle.");
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string managerSource = ReadProjectFile(projectRoot, SwfManagerPath);
            string clipSource = ReadProjectFile(projectRoot, SwfClipPath);
            string controllerSource = ReadProjectFile(projectRoot, SwfClipControllerPath);
            string bootLoaderSource = ReadProjectFile(projectRoot, BootLoaderPath);

            if (!managerSource.Contains("DontDestroyOnLoad(gameObject)") ||
                !managerSource.Contains("if (Application.isPlaying)") ||
                !managerSource.Contains("if (_instance == this)") ||
                !managerSource.Contains("FindObjectOfType<SwfManager>()") ||
                !managerSource.Contains("allow_create && !_instance && Application.isPlaying") ||
                !managerSource.Contains("new GameObject(\"SwfManager\")"))
            {
                throw new InvalidOperationException("SwfManager must persist in Play Mode, clear its singleton by identity and retain the lazy fallback.");
            }

            if (!clipSource.Contains("SwfManager.GetInstance(allow_create: true)") ||
                !clipSource.Contains("instance.AddClip(this)") ||
                !clipSource.Contains("instance.RemoveClip(this)") ||
                !controllerSource.Contains("SwfManager.GetInstance(allow_create: true)") ||
                !controllerSource.Contains("instance.AddController(this)") ||
                !controllerSource.Contains("instance.RemoveController(this)"))
            {
                throw new InvalidOperationException("SwfClip and SwfClipController must register and unregister through GetInstance.");
            }

            if (!bootLoaderSource.Contains("firstScene = \"level0\"") ||
                !bootLoaderSource.Contains("SceneManager.LoadSceneAsync(firstScene)") ||
                !bootLoaderSource.Contains("DontDestroyOnLoad(gameObject)"))
            {
                throw new InvalidOperationException("Root BootLoader must persist its Canvas while transitioning from Boot to level0.");
            }

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            if (buildScenes.Length < 2 ||
                buildScenes[0].path != BootScenePath || !buildScenes[0].enabled ||
                buildScenes[1].path != GameplayScenePath || !buildScenes[1].enabled)
            {
                throw new InvalidOperationException("Boot must remain the first enabled build scene, followed by level0.");
            }

            Debug.Log("[PvZ Audit] SwfManagerBootSceneMigration: PASS");
        }

        private static string ReadProjectFile(string projectRoot, string relativePath)
        {
            return File.ReadAllText(Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException("Duplicate " + rootName + " root exists in level0 and Boot.");
            if (sourceRoot == null && destinationRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " root in either scene.");
            if (sourceRoot != null)
                SceneManager.MoveGameObjectToScene(sourceRoot, destination);
        }

        private static void MoveBootLoaderToCanvasRoot(Scene bootScene)
        {
            GameObject canvasRoot = FindRoot(bootScene, "Canvas");
            BootLoader rootLoader = canvasRoot.GetComponent<BootLoader>();
            BootLoader[] allLoaders = canvasRoot.GetComponentsInChildren<BootLoader>(true);
            if (rootLoader != null && allLoaders.Length == 1)
                return;
            if (rootLoader != null || allLoaders.Length != 1)
                throw new InvalidOperationException("Boot must contain exactly one BootLoader before moving it to the Canvas root.");

            BootLoader sourceLoader = allLoaders[0];
            BootLoader destinationLoader = canvasRoot.AddComponent<BootLoader>();
            SerializedObject source = new SerializedObject(sourceLoader);
            SerializedObject destination = new SerializedObject(destinationLoader);
            destination.FindProperty("firstScene").stringValue = source.FindProperty("firstScene").stringValue;
            destination.FindProperty("progressSlider").objectReferenceValue = source.FindProperty("progressSlider").objectReferenceValue;
            destination.FindProperty("progressText").objectReferenceValue = source.FindProperty("progressText").objectReferenceValue;
            destination.FindProperty("progressSpeed").floatValue = source.FindProperty("progressSpeed").floatValue;
            destination.FindProperty("finalDelay").floatValue = source.FindProperty("finalDelay").floatValue;
            destination.ApplyModifiedPropertiesWithoutUndo();
            destinationLoader.enabled = sourceLoader.enabled;
            EditorUtility.SetDirty(destinationLoader);
            Undo.DestroyObjectImmediate(sourceLoader);
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded)
                return scene;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject root = FindRootOptional(scene, rootName);
            if (root == null)
                throw new InvalidOperationException("Missing " + rootName + " root in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string rootName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
        }
    }
}
