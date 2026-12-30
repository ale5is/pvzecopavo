using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class LevelPresentationAdapterMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string ManagersScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string MapPath = "AuditReports/UnityEditor/LevelPresentationAdapter-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/LevelPresentationAdapter-migration-summary.md";

        [MenuItem("Tools/PvZ/Migrate Battle Roster to Presentation Port")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("LevelPresentationAdapterMigration: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void Run()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            Directory.CreateDirectory("AuditReports/UnityEditor");
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Scene managersScene = EditorSceneManager.OpenScene(ManagersScenePath, OpenSceneMode.Additive);
            LVManager levelManager = FindRootInScene(managersScene, "Managers").GetComponentInChildren<LVManager>(true);
            BattlePlayerList playerList = FindSinglePlayerList(scene);
            GameObject canvasRoot = FindRoot(scene, "Canvas");

            string levelManagerGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(levelManager).ToString();
            string playerListGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(playerList).ToString();
            string canvasGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(canvasRoot).ToString();
            RequireLocalFileId(levelManagerGlobalId, 5454, "LVManager");
            RequireLocalFileId(playerListGlobalId, 5914, "BattlePlayerList");
            RequireLocalFileId(canvasGlobalId, 914, "Canvas root");

            BattlePlayerListPresentationAdapter adapter = canvasRoot.GetComponent<BattlePlayerListPresentationAdapter>();
            if (adapter == null)
                adapter = Undo.AddComponent<BattlePlayerListPresentationAdapter>(canvasRoot);
            else if (canvasRoot.GetComponents<BattlePlayerListPresentationAdapter>().Length != 1)
                throw new InvalidOperationException("Canvas must contain exactly one roster presentation adapter.");

            SerializedObject adapterObject = new SerializedObject(adapter);
            SerializedProperty playerListProperty = adapterObject.FindProperty("battlePlayerList");
            if (playerListProperty == null || playerListProperty.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("Adapter battlePlayerList serialized field was not found.");
            playerListProperty.objectReferenceValue = playerList;
            adapterObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adapter);

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after assigning the presentation adapter.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            managersScene = EditorSceneManager.OpenScene(ManagersScenePath, OpenSceneMode.Additive);
            levelManager = FindRootInScene(managersScene, "Managers").GetComponentInChildren<LVManager>(true);
            playerList = FindSinglePlayerList(scene);
            canvasRoot = FindRoot(scene, "Canvas");
            adapter = canvasRoot.GetComponent<BattlePlayerListPresentationAdapter>();

            if (adapter == null || adapter.BoundPlayerList != playerList)
                throw new InvalidOperationException("Adapter reference did not survive scene disk reload.");
            if (GlobalObjectId.GetGlobalObjectIdSlow(levelManager).ToString() != levelManagerGlobalId ||
                GlobalObjectId.GetGlobalObjectIdSlow(playerList).ToString() != playerListGlobalId ||
                GlobalObjectId.GetGlobalObjectIdSlow(canvasRoot).ToString() != canvasGlobalId)
                throw new InvalidOperationException("Existing LVManager, BattlePlayerList or Canvas root identity changed.");

            SerializedObject levelManagerObject = new SerializedObject(levelManager);
            if (levelManagerObject.FindProperty("battlePlayerList") != null ||
                levelManagerObject.FindProperty("FlagMeterui") != null)
                throw new InvalidOperationException("Legacy LVManager UI references remain serialized.");
            if (typeof(LVManager).GetField("battlePlayerList", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) != null ||
                typeof(LVManager).GetField("FlagMeterui", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) != null)
                throw new InvalidOperationException("Legacy LVManager UI fields remain in the compiled component.");

            string adapterGlobalId = GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString();
            WriteReports(levelManagerGlobalId, playerListGlobalId, canvasGlobalId, adapterGlobalId);
        }

        private static GameObject FindRootInScene(Scene scene, string rootName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                    return root;
            }
            throw new InvalidOperationException("Scene root not found: " + rootName + " in " + scene.path);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            if (!scene.IsValid() || scene.path != ScenePath)
                throw new InvalidOperationException("Expected active scene " + ScenePath);
            GameObject match = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != rootName)
                    continue;
                if (match != null)
                    throw new InvalidOperationException("Multiple scene roots named " + rootName);
                match = root;
            }
            if (match == null)
                throw new InvalidOperationException("Scene root not found: " + rootName);
            return match;
        }

        private static BattlePlayerList FindSinglePlayerList(Scene scene)
        {
            BattlePlayerList match = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                BattlePlayerList[] components = root.GetComponentsInChildren<BattlePlayerList>(true);
                foreach (BattlePlayerList component in components)
                {
                    if (match != null)
                throw new InvalidOperationException("Expected one BattlePlayerList in GameplayUI.");
                    match = component;
                }
            }
            if (match == null)
                throw new InvalidOperationException("BattlePlayerList was not found in GameplayUI.");
            return match;
        }

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }

        private static void WriteReports(string levelManagerId, string playerListId, string canvasId, string adapterId)
        {
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_component,source_global_object_id,removed_property,previous_target_global_object_id,new_owner_component,new_owner_global_object_id,new_property");
            map.AppendLine(Csv("LVManager") + "," + Csv(levelManagerId) + "," + Csv("battlePlayerList") + "," + Csv(playerListId) + "," + Csv("BattlePlayerListPresentationAdapter") + "," + Csv(adapterId) + "," + Csv("battlePlayerList"));
            map.AppendLine(Csv("LVManager") + "," + Csv(levelManagerId) + "," + Csv("FlagMeterui (unused; no code reads)") + "," + Csv("GlobalObjectId_V1-2-4226d3f2a33e51747b4863cec4472533-5428-0") + "," + Csv("removed") + "," + Csv("") + "," + Csv(""));
            map.AppendLine(Csv("Canvas") + "," + Csv(canvasId) + "," + Csv("new adapter component") + "," + Csv("") + "," + Csv("BattlePlayerListPresentationAdapter") + "," + Csv(adapterId) + "," + Csv("battlePlayerList"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string summary =
                "# Battle roster presentation adapter migration\n\n" +
                "- Scene: `" + ScenePath + "`\n" +
                "- LVManager component identity preserved: `" + levelManagerId + "`\n" +
                "- BattlePlayerList component identity preserved: `" + playerListId + "`\n" +
                "- Canvas root identity preserved: `" + canvasId + "`\n" +
                "- New adapter component: `" + adapterId + "` on the always-active Canvas root\n" +
                "- LVManager no longer serializes or owns BattlePlayerList; UIManager resolves and caches the active Canvas `IBattlePlayerRosterPresentation` provider for LVManager and both Shovel animation callsites.\n" +
                "- The adapter owns the existing BattlePlayerList reference and preserves its activation-before-load behavior.\n" +
                "- Unused `FlagMeterui` serialized field removed; source search found no code reads. `FlagMeter.Instance` remains unchanged for active behavior.\n" +
                "- Scene save/reopen and existing GlobalObjectId checks: PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
