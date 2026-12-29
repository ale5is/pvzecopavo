using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Separates the start menu from the frontend catalog and extracts optional
    /// Custom, Store and Almanac roots. The start menu remains required; these
    /// content screens are loaded only when their entry points are selected.
    /// </summary>
    public static class FrontendOptionalScenesMigration
    {
        private const string CatalogPath = "Assets/Scenes/FrontendCatalog.unity";
        private const string StartPath = "Assets/Scenes/FrontendStart.unity";
        private const string AlmanacPath = "Assets/Scenes/FrontendAlmanac.unity";
        private const string StorePath = "Assets/Scenes/FrontendStore.unity";
        private const string CustomPath = "Assets/Scenes/FrontendCustom.unity";
        private static readonly string[] ExtractedRoots = { "StartScenes", "AlmanacScence", "StoreScence", "CustomScence" };

        [MenuItem("Tools/PvZ/Migrations/Extract Lazy Frontend Scenes")]
        public static void RunBatch()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Cannot extract optional frontend scenes during Play Mode.");

            EnsureNoDirtyOpenScenes();
            ValidateNoCrossSceneRootEdges();

            Scene catalog = EditorSceneManager.OpenScene(CatalogPath, OpenSceneMode.Single);
            Save(catalog, CatalogPath);
            EnsureSceneAssetExists(StartPath);
            EnsureSceneAssetExists(AlmanacPath);
            EnsureSceneAssetExists(StorePath);
            EnsureSceneAssetExists(CustomPath);

            catalog = SceneManager.GetSceneByPath(CatalogPath);
            Scene start = GetOrOpenScene(StartPath);
            Scene almanac = GetOrOpenScene(AlmanacPath);
            Scene store = GetOrOpenScene(StorePath);
            Scene custom = GetOrOpenScene(CustomPath);

            if (!catalog.IsValid() || !catalog.isLoaded)
                throw new InvalidOperationException("FrontendCatalog was not loaded for optional-root extraction.");

            MoveRoot(catalog, start, "StartScenes");
            MoveRoot(catalog, almanac, "AlmanacScence");
            MoveRoot(catalog, store, "StoreScence");
            MoveRoot(catalog, custom, "CustomScence");

            EditorSceneManager.MarkSceneDirty(catalog);
            EditorSceneManager.MarkSceneDirty(start);
            EditorSceneManager.MarkSceneDirty(almanac);
            EditorSceneManager.MarkSceneDirty(store);
            EditorSceneManager.MarkSceneDirty(custom);
            Save(catalog, CatalogPath);
            Save(start, StartPath);
            Save(almanac, AlmanacPath);
            Save(store, StorePath);
            Save(custom, CustomPath);

            AddBuildSettingsScene(StartPath);
            AddBuildSettingsScene(AlmanacPath);
            AddBuildSettingsScene(StorePath);
            AddBuildSettingsScene(CustomPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ValidateCurrentProject();
            Debug.Log("[PvZ Audit] FrontendOptionalScenesMigration.RunBatch: PASS");
        }

        public static void ValidateCurrentProject()
        {
            Scene catalog = GetOrOpenScene(CatalogPath);
            Scene start = GetOrOpenScene(StartPath);
            Scene almanac = GetOrOpenScene(AlmanacPath);
            Scene store = GetOrOpenScene(StorePath);
            Scene custom = GetOrOpenScene(CustomPath);

            AssertRoot(catalog, "StartScenes", false);
            AssertRoot(catalog, "AlmanacScence", false);
            AssertRoot(catalog, "StoreScence", false);
            AssertRoot(start, "StartScenes", true);
            AssertRoot(almanac, "AlmanacScence", true);
            AssertRoot(store, "StoreScence", true);
            AssertRoot(catalog, "CustomScence", false);
            AssertRoot(custom, "CustomScence", true);
            AssertBuildSettingsScene(StartPath);
            AssertBuildSettingsScene(AlmanacPath);
            AssertBuildSettingsScene(StorePath);
            AssertBuildSettingsScene(CustomPath);

            string bootstrap = File.ReadAllText("Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs");
            string storeEntry = File.ReadAllText("Assets/Scripts/02_StartScene/Store.cs");
            string almanacEntry = File.ReadAllText("Assets/Scripts/02_StartScene/Almanac.cs");
            string customEntry = File.ReadAllText("Assets/Scripts/02_StartScene/CustomBtn.cs");
            if (!bootstrap.Contains("EnsureRequiredSceneLoaded(StartSceneName)") ||
                !bootstrap.Contains("StartSceneName = \"FrontendStart\"") ||
                !bootstrap.Contains("EnsureOptionalSceneLoaded(") ||
                !bootstrap.Contains("AlmanacSceneName = \"FrontendAlmanac\"") ||
                !bootstrap.Contains("StoreSceneName = \"FrontendStore\"") ||
                !storeEntry.Contains("EnsureOptionalSceneLoaded(") ||
                !storeEntry.Contains("FrontendCatalogSceneBootstrap.StoreSceneName") ||
                !almanacEntry.Contains("EnsureOptionalSceneLoaded(") ||
                !almanacEntry.Contains("FrontendCatalogSceneBootstrap.AlmanacSceneName") ||
                !bootstrap.Contains("CustomSceneName = \"FrontendCustom\"") ||
                !customEntry.Contains("EnsureOptionalSceneLoaded(") ||
                !customEntry.Contains("FrontendCatalogSceneBootstrap.CustomSceneName") ||
                !customEntry.Contains("UnloadOptionalScene("))
            {
                throw new InvalidOperationException("Custom, Store and Almanac must be loaded lazily from their frontend entry points.");
            }

            Debug.Log("[PvZ Audit] FrontendOptionalScenesMigration: PASS");
        }

        private static void ValidateNoCrossSceneRootEdges()
        {
            const string reportPath = "AuditReports/46-scene-root-dependency-summary.csv";
            if (!File.Exists(reportPath))
                throw new FileNotFoundException("The current root dependency report is required before extracting optional scenes.", reportPath);

            string[] lines = File.ReadAllLines(reportPath);
            for (int i = 1; i < lines.Length; i++)
            {
                string[] fields = lines[i].Split(',');
                if (fields.Length < 4)
                    continue;
                bool touchesOptionalRoot = ExtractedRoots.Contains(fields[1].Trim('"')) ||
                                           ExtractedRoots.Contains(fields[3].Trim('"'));
                if (touchesOptionalRoot &&
                    !string.Equals(fields[0].Trim('"'), fields[2].Trim('"'), StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Optional frontend root has a serialized cross-scene dependency: " + lines[i]);
                }
            }
        }

        private static void EnsureNoDirtyOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                    throw new InvalidOperationException("Save or close the modified scene before extracting optional frontend roots: " + scene.path);
            }
        }

        private static void EnsureSceneAssetExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                return;

            Scene empty = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Save(empty, path);
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException("Refusing to duplicate optional root " + rootName + ".");
            if (sourceRoot == null && destinationRoot != null)
                return;
            if (sourceRoot == null)
                throw new InvalidOperationException("Optional root is missing from both scenes: " + rootName);
            SceneManager.MoveGameObjectToScene(sourceRoot, destination);
            EditorUtility.SetDirty(sourceRoot);
        }

        private static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Could not save scene " + path + ".");
        }

        private static void AddBuildSettingsScene(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            int index = Array.FindIndex(scenes, scene => scene.path == path);
            if (index < 0)
                scenes = scenes.Concat(new[] { new EditorBuildSettingsScene(path, true) }).ToArray();
            else if (!scenes[index].enabled)
                scenes[index] = new EditorBuildSettingsScene(path, true);
            EditorBuildSettings.scenes = scenes;
        }

        private static void AssertBuildSettingsScene(string path)
        {
            EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == path);
            if (entry == null || !entry.enabled)
                throw new InvalidOperationException("Optional scene must be enabled in Build Settings: " + path);
        }

        private static void AssertRoot(Scene scene, string rootName, bool expected)
        {
            bool found = FindRootOptional(scene, rootName) != null;
            if (found != expected)
                throw new InvalidOperationException(rootName + " scene ownership is incorrect in " + scene.path + ".");
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject root = FindRootOptional(scene, rootName);
            if (root == null)
                throw new InvalidOperationException("Could not find " + rootName + " in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string rootName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene existing = SceneManager.GetSceneByPath(path);
            if (existing.IsValid() && existing.isLoaded)
                return existing;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }
    }
}
