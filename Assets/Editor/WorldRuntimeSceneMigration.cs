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
    public static class WorldRuntimeSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string WorldRuntimeScenePath = "Assets/Scenes/WorldRuntime.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";

        [MenuItem("Tools/PvZ/Migrations/Extract World Runtime Scene")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene worldRuntimeScene = GetOrCreateWorldRuntimeScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, worldRuntimeScene, "MapManager");

                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(worldRuntimeScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after extracting MapManager.");
                if (!EditorSceneManager.SaveScene(worldRuntimeScene))
                    throw new InvalidOperationException("Could not save WorldRuntime.unity.");

                EnsureBuildSettingsEntry();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] WorldRuntimeSceneMigration.RunBatch: PASS");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            Scene worldRuntimeScene = GetOrOpenScene(WorldRuntimeScenePath);
            GameObject mapRoot = FindRoot(worldRuntimeScene, "MapManager");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "MapManager"))
                throw new InvalidOperationException("MapManager must be absent from level0 after extraction.");
            MapManager mapManager = mapRoot.GetComponent<MapManager>();
            if (!mapRoot.activeSelf || mapManager == null || !mapManager.enabled || GetComponentsInScene<MapManager>(worldRuntimeScene).Length != 1)
                throw new InvalidOperationException("WorldRuntime must contain exactly one active MapManager component.");

            GameObject itemsRoot = FindRoot(worldRuntimeScene, "LvItemManager");
            LvItemManager items = itemsRoot.GetComponent<LvItemManager>();
            if (!itemsRoot.activeSelf || itemsRoot.transform.childCount != 0 || items == null || !items.enabled ||
                GetComponentsInScene<LvItemManager>(worldRuntimeScene).Length != 1)
                throw new InvalidOperationException("WorldRuntime must own exactly one active, independent LvItemManager.");

            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo mapManagerProperty = typeof(SkyManager).GetProperty("mapManager", instanceFlags);
            if (typeof(SkyManager).GetField("mapManager", instanceFlags) != null ||
                mapManagerProperty == null || mapManagerProperty.PropertyType != typeof(MapManager))
            {
                throw new InvalidOperationException("SkyManager must resolve MapManager through its live singleton property, without a serialized scene reference.");
            }

            PropertyInfo itemManagerProperty = typeof(SkyManager).GetProperty("lvItemManager", instanceFlags);
            if (typeof(SkyManager).GetField("lvItemManager", instanceFlags) != null ||
                itemManagerProperty == null || itemManagerProperty.PropertyType != typeof(LvItemManager))
                throw new InvalidOperationException("SkyManager must resolve LvItemManager through its live singleton property, without a serialized scene reference.");

            const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
            if (typeof(MapManager).GetMethod("ResetInstance", staticFlags) == null ||
                typeof(MapManager).GetMethod("OnDestroy", instanceFlags) == null)
                throw new InvalidOperationException("MapManager must clear its singleton by identity and reset it at SubsystemRegistration.");

            ValidateBootstrapAndBuildSettings();
            Debug.Log("[PvZ Audit] WorldRuntimeSceneMigration: PASS");
        }

        private static void ValidateBootstrapAndBuildSettings()
        {
            string bootstrap = File.ReadAllText(BootstrapPath);
            if (!bootstrap.Contains("WorldRuntimeSceneName = \"WorldRuntime\"") ||
                !bootstrap.Contains("EnsureRequiredSceneLoaded(WorldRuntimeSceneName") ||
                !bootstrap.Contains("worldRuntime.IsValid() && worldRuntime.isLoaded"))
                throw new InvalidOperationException("FrontendCatalogSceneBootstrap must load WorldRuntime after CoreServices and include it in readiness.");

            EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == WorldRuntimeScenePath);
            if (entry == null || !entry.enabled)
                throw new InvalidOperationException("WorldRuntime must be enabled in Build Settings for additive loading.");
        }

        private static void EnsureBuildSettingsEntry()
        {
            string guid = AssetDatabase.AssetPathToGUID(WorldRuntimeScenePath);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("WorldRuntime scene GUID is missing after saving the scene.");

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Any(scene => scene.path == WorldRuntimeScenePath))
                return;

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
            Array.Copy(scenes, updated, scenes.Length);
            updated[scenes.Length] = new EditorBuildSettingsScene(WorldRuntimeScenePath, true);
            EditorBuildSettings.scenes = updated;
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException(rootName + " exists in both level0 and WorldRuntime.");
            if (sourceRoot == null && destinationRoot != null)
                return;
            if (sourceRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " in either scene.");

            SceneManager.MoveGameObjectToScene(sourceRoot, destination);
            EditorUtility.SetDirty(sourceRoot);
        }

        private static Scene GetOrCreateWorldRuntimeScene()
        {
            Scene existing = SceneManager.GetSceneByPath(WorldRuntimeScenePath);
            if (existing.IsValid() && existing.isLoaded)
                return existing;
            if (File.Exists(WorldRuntimeScenePath))
                return EditorSceneManager.OpenScene(WorldRuntimeScenePath, OpenSceneMode.Additive);

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !string.IsNullOrEmpty(activeScene.path) || activeScene.GetRootGameObjects().Length != 0)
                throw new InvalidOperationException("Cannot create WorldRuntime while the active untitled scene contains unsaved objects.");
            if (!EditorSceneManager.SaveScene(activeScene, WorldRuntimeScenePath))
                throw new InvalidOperationException("Could not create WorldRuntime.unity.");
            AssetDatabase.Refresh();
            return SceneManager.GetSceneByPath(WorldRuntimeScenePath);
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
