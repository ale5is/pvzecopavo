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
    /// Separates the start menu and its mailbox navigation from the frontend
    /// catalog, and extracts optional Custom, Store, Almanac and Award roots.
    /// The award scene is loaded only when a level is won; its gameplay state
    /// is retained outside the scene.
    /// </summary>
    public static class FrontendOptionalScenesMigration
    {
        private const string CatalogPath = "Assets/Scenes/FrontendCatalog.unity";
        private const string StartPath = "Assets/Scenes/FrontendStart.unity";
        private const string AlmanacPath = "Assets/Scenes/FrontendAlmanac.unity";
        private const string StorePath = "Assets/Scenes/FrontendStore.unity";
        private const string CustomPath = "Assets/Scenes/FrontendCustom.unity";
        private const string AwardPath = "Assets/Scenes/FrontendAward.unity";
        private const string MappingPath = "AuditReports/UnityEditor/FrontendCatalog-migration-map.csv";
        private static readonly string[] ExtractedRoots = { "StartScenes", "AlmanacScence", "StoreScence", "CustomScence", "AwardScene", "Mailbox_table" };

        [MenuItem("Tools/PvZ/Migrations/Extract Lazy Frontend Scenes")]
        public static void RunBatch()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Cannot extract optional frontend scenes during Play Mode.");

            EnsureNoDirtyOpenScenes();
            ValidateNoCrossSceneRootEdges();

            Scene catalog = EditorSceneManager.OpenScene(CatalogPath, OpenSceneMode.Single);
            EnsureSceneAssetExists(StartPath);
            EnsureSceneAssetExists(AlmanacPath);
            EnsureSceneAssetExists(StorePath);
            EnsureSceneAssetExists(CustomPath);
            EnsureSceneAssetExists(AwardPath);

            catalog = SceneManager.GetSceneByPath(CatalogPath);
            Scene start = GetOrOpenScene(StartPath);
            Scene almanac = GetOrOpenScene(AlmanacPath);
            Scene store = GetOrOpenScene(StorePath);
            Scene custom = GetOrOpenScene(CustomPath);
            Scene award = GetOrOpenScene(AwardPath);

            if (!catalog.IsValid() || !catalog.isLoaded)
                throw new InvalidOperationException("FrontendCatalog was not loaded for optional-root extraction.");

            bool catalogChanged = false;
            bool startChanged = MoveRoot(catalog, start, "StartScenes");
            startChanged |= MoveRoot(catalog, start, "Mailbox_table");
            catalogChanged |= startChanged;
            catalogChanged |= MoveRoot(catalog, almanac, "AlmanacScence");
            catalogChanged |= MoveRoot(catalog, store, "StoreScence");
            catalogChanged |= MoveRoot(catalog, custom, "CustomScence");
            bool awardChanged = MoveRoot(catalog, award, "AwardScene");

            if (catalogChanged || awardChanged)
            {
                EditorSceneManager.MarkSceneDirty(catalog);
                Save(catalog, CatalogPath);
            }
            if (startChanged)
            {
                EditorSceneManager.MarkSceneDirty(start);
                Save(start, StartPath);
            }
            if (awardChanged)
            {
                EditorSceneManager.MarkSceneDirty(award);
                Save(award, AwardPath);
            }
            AssetDatabase.Refresh();
            UpdateRootMapping("AwardScene", AwardPath);
            UpdateRootMapping("Mailbox_table", StartPath);

            AddBuildSettingsScene(StartPath);
            AddBuildSettingsScene(AlmanacPath);
            AddBuildSettingsScene(StorePath);
            AddBuildSettingsScene(CustomPath);
            AddBuildSettingsScene(AwardPath);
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
            Scene award = GetOrOpenScene(AwardPath);

            AssertRoot(catalog, "StartScenes", false);
            AssertRoot(catalog, "AlmanacScence", false);
            AssertRoot(catalog, "StoreScence", false);
            AssertRoot(start, "StartScenes", true);
            AssertRoot(almanac, "AlmanacScence", true);
            AssertRoot(store, "StoreScence", true);
            AssertRoot(catalog, "CustomScence", false);
            AssertRoot(custom, "CustomScence", true);
            AssertRoot(catalog, "AwardScene", false);
            AssertRoot(award, "AwardScene", true);
            AssertRoot(catalog, "Mailbox_table", false);
            AssertRoot(start, "Mailbox_table", true);
            AssertBuildSettingsScene(StartPath);
            AssertBuildSettingsScene(AlmanacPath);
            AssertBuildSettingsScene(StorePath);
            AssertBuildSettingsScene(CustomPath);
            AssertBuildSettingsScene(AwardPath);

            string bootstrap = File.ReadAllText("Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs");
            string storeEntry = File.ReadAllText("Assets/Scripts/02_StartScene/Store.cs");
            string almanacEntry = File.ReadAllText("Assets/Scripts/02_StartScene/Almanac.cs");
            string customEntry = File.ReadAllText("Assets/Scripts/02_StartScene/CustomBtn.cs");
            string gameOverEntry = File.ReadAllText("Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs");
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
                !customEntry.Contains("UnloadOptionalScene(") ||
                !bootstrap.Contains("AwardSceneName = \"FrontendAward\"") ||
                !gameOverEntry.Contains("EnsureOptionalSceneLoaded(") ||
                !gameOverEntry.Contains("FrontendCatalogSceneBootstrap.AwardSceneName") ||
                !gameOverEntry.Contains("ContinueAfterAward"))
            {
                throw new InvalidOperationException("Custom, Store, Almanac and Award must use additive scene loading with the award flow decoupled from its presentation scene.");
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

        private static bool MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException("Refusing to duplicate optional root " + rootName + ".");
            if (sourceRoot == null && destinationRoot != null)
                return false;
            if (sourceRoot == null)
                throw new InvalidOperationException("Optional root is missing from both scenes: " + rootName);
            SceneManager.MoveGameObjectToScene(sourceRoot, destination);
            EditorUtility.SetDirty(sourceRoot);
            return true;
        }

        private static void UpdateRootMapping(string rootName, string destinationPath)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", MappingPath));
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("The original frontend migration map is required to preserve AwardScene GlobalObjectIds.", fullPath);

            string catalogGuid = AssetDatabase.AssetPathToGUID(CatalogPath);
            string destinationGuid = AssetDatabase.AssetPathToGUID(destinationPath);
            string rowPrefix = "\"" + rootName + "\",";
            string[] lines = File.ReadAllLines(fullPath);
            int mappedRows = 0;
            for (int i = 1; i < lines.Length; i++)
            {
                if (!lines[i].StartsWith(rowPrefix, StringComparison.Ordinal))
                    continue;
                if (lines[i].Contains(catalogGuid))
                    lines[i] = lines[i].Replace(catalogGuid, destinationGuid);
                else if (!lines[i].Contains(destinationGuid))
                    throw new InvalidOperationException(rootName + " mapping row does not contain the expected source or destination scene GUID: " + lines[i]);
                mappedRows++;
            }

            if (mappedRows == 0)
                throw new InvalidOperationException("No " + rootName + " rows were found in the original frontend migration map.");

            string temporaryPath = fullPath + ".award.tmp";
            File.WriteAllLines(temporaryPath, lines, new System.Text.UTF8Encoding(false));
            string[] verifiedLines = File.ReadAllLines(temporaryPath);
            if (verifiedLines.Length != lines.Length ||
                verifiedLines.Skip(1).Count(line => line.StartsWith(rowPrefix, StringComparison.Ordinal) && line.Contains(destinationGuid)) != mappedRows)
            {
                File.Delete(temporaryPath);
                throw new IOException("AwardScene migration map failed its temporary-file verification.");
            }
            File.Replace(temporaryPath, fullPath, null);

            string summaryPath = Path.Combine(Path.GetDirectoryName(fullPath), "FrontendCatalog-migration-summary.md");
            if (File.Exists(summaryPath))
            {
                string summary = File.ReadAllText(summaryPath);
                string note = "- " + rootName + " root GlobalObjectIds now resolve to `" + Path.GetFileName(destinationPath) + "`; local fileIDs remain unchanged.\n";
                if (!summary.Contains(note))
                    File.AppendAllText(summaryPath, note, new System.Text.UTF8Encoding(false));
            }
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
