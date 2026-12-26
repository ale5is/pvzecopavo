using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class GameManagerBootSceneMigration
    {
        private const string BootScenePath = "Assets/Scenes/Boot.unity";
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";

        [MenuItem("Tools/PvZ/Migrations/Move GameManager To Boot")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene bootScene = GetOrOpenScene(BootScenePath);
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, bootScene, "GameManager");

                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(bootScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after moving GameManager to Boot.");
                if (!EditorSceneManager.SaveScene(bootScene))
                    throw new InvalidOperationException("Could not save Boot after moving GameManager.");

                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] GameManagerBootSceneMigration.RunBatch: PASS");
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
            GameObject managerRoot = FindRoot(bootScene, "GameManager");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "GameManager"))
                throw new InvalidOperationException("GameManager must be absent from level0 after moving its persistent owner to Boot.");
            if (GetComponentsInScene<GameManager>(gameplayScene).Length != 0)
                throw new InvalidOperationException("level0 must not retain a nested or duplicate GameManager component.");
            if (!managerRoot.activeSelf || managerRoot.transform.parent != null || managerRoot.transform.childCount != 0)
                throw new InvalidOperationException("GameManager must remain an active, independent root in Boot.");

            GameManager manager = managerRoot.GetComponent<GameManager>();
            if (manager == null || !manager.enabled || GetComponentsInScene<GameManager>(bootScene).Length != 1)
                throw new InvalidOperationException("Boot must contain exactly one active GameManager component.");

            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
            if (typeof(GameManager).GetMethod("OnDestroy", instanceFlags) == null ||
                typeof(GameManager).GetMethod("ResetInstance", staticFlags) == null)
                throw new InvalidOperationException("GameManager must clear its singleton by identity and reset it at SubsystemRegistration.");
            string gameManagerSource = File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                File.ReadAllText("Assets/Scripts/00_Core/GameManager.Startup.cs");
            if (!gameManagerSource.Contains("if (Instance != null)") ||
                !gameManagerSource.Contains("Destroy(gameObject)") ||
                !gameManagerSource.Contains("Instance = this;"))
                throw new InvalidOperationException("GameManager must reject duplicate singleton owners.");

            RequireSingletonProperty(typeof(UIManager), "gameManager", instanceFlags);
            RequireSingletonProperty(typeof(SkyManager), "gameManager", instanceFlags);
            RequireSingletonProperty(typeof(SeedChooser), "gameManager", instanceFlags);
            RequireSingletonProperty(typeof(Timetable), "gameManager", instanceFlags);
            if (typeof(UIManager).GetField("gameManager", instanceFlags) != null ||
                typeof(SkyManager).GetField("gameManager", instanceFlags) != null ||
                typeof(SeedChooser).GetField("gameManager", instanceFlags) != null ||
                typeof(Timetable).GetField("gameManager", instanceFlags) != null)
            {
                throw new InvalidOperationException("Scene consumers must resolve GameManager.Instance without serialized cross-scene references.");
            }

            string bootstrapSource = File.ReadAllText("Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs");
            string bootLoaderSource = File.ReadAllText("Assets/Scripts/00_Core/BootLoader/BootLoader.cs");
            string chooseSaveSource = File.ReadAllText("Assets/Scripts/00_Core/ChooseSave.cs");
            string seedBankSource = File.ReadAllText("Assets/Scripts/05_UI/SeedBank.cs");
            if (!gameManagerSource.Contains("DontDestroyOnLoad(gameObject)") ||
                !gameManagerSource.Contains("while (FrontendCatalogSceneBootstrap.IsRequired") ||
                !bootstrapSource.Contains("IsSceneLoaded(\"Boot\")") ||
                !bootstrapSource.Contains("isRequired || IsSceneLoaded(\"Boot\")") ||
                !bootLoaderSource.Contains("firstScene = \"level0\"") ||
                !bootLoaderSource.Contains("SceneManager.LoadSceneAsync(firstScene)") ||
                !bootLoaderSource.Contains("DontDestroyOnLoad(gameObject)"))
            {
                throw new InvalidOperationException("Boot must initialize and persist GameManager before BootLoader transitions to level0, while startup waits for additive-scene readiness.");
            }

            if (!chooseSaveSource.Contains("GameManager.Instance.BindProfileSelectionPresentation(this)") ||
                !seedBankSource.Contains("GameManager.Instance.BindSeedBankPersistenceContext(this)"))
                throw new InvalidOperationException("Canvas-owned profile and seed-bank contexts must bind to the already initialized Boot GameManager when their scenes load.");

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            if (buildScenes.Length == 0 || buildScenes[0].path != BootScenePath || !buildScenes[0].enabled)
                throw new InvalidOperationException("Boot must remain the first enabled Build Settings scene.");

            Debug.Log("[PvZ Audit] GameManagerBootSceneMigration: PASS");
        }

        private static void RequireSingletonProperty(Type type, string name, BindingFlags flags)
        {
            PropertyInfo property = type.GetProperty(name, flags);
            if (property == null || property.PropertyType != typeof(GameManager))
                throw new InvalidOperationException(type.Name + "." + name + " must resolve GameManager.Instance.");
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException(rootName + " exists in both level0 and Boot.");
            if (sourceRoot == null && destinationRoot != null)
                return;
            if (sourceRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " in either scene.");

            SceneManager.MoveGameObjectToScene(sourceRoot, destination);
            EditorUtility.SetDirty(sourceRoot);
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene existing = SceneManager.GetSceneByPath(path);
            if (existing.IsValid() && existing.isLoaded)
                return existing;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject root = FindRootOptional(scene, rootName);
            if (root == null)
                throw new InvalidOperationException("Could not find root " + rootName + " in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string rootName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
        }

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>()
                .Where(component => component != null && component.gameObject.scene == scene)
                .ToArray();
        }
    }
}
