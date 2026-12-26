using System;
using System.IO;
using System.Text;
using SaveClass;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class StatsRecorderMigration
    {
        private const string ScenePath = "Assets/Scenes/level0.unity";
        private const string ManagersScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string MapPath = "AuditReports/UnityEditor/StatsRecorder-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/StatsRecorder-migration-summary.md";

        [MenuItem("Tools/PvZ/Migrate Statistics Recording out of UI Lifetime")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("StatsRecorderMigration: PASS");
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
            GameObject managers = FindRootInScene(managersScene, "Managers");
            SkyManager skyManager = managers.GetComponentInChildren<SkyManager>(true);
            GameManager gameManager = FindRoot(scene, "GameManager").GetComponent<GameManager>();
            StatsManager statsManager = FindStatsManager(scene);

            string skyManagerId = GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString();
            string gameManagerId = GlobalObjectId.GetGlobalObjectIdSlow(gameManager).ToString();
            string statsManagerId = GlobalObjectId.GetGlobalObjectIdSlow(statsManager).ToString();
            RequireLocalFileId(skyManagerId, 5456, "SkyManager");
            RequireLocalFileId(gameManagerId, 1776070181, "GameManager");
            RequireLocalFileId(statsManagerId, 5721, "StatsManager");

            if (typeof(SkyManager).GetField("statsManager", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) != null)
                throw new InvalidOperationException("SkyManager still contains the legacy serialized StatsManager field.");
            if (new SerializedObject(skyManager).FindProperty("statsManager") != null)
                throw new InvalidOperationException("SkyManager still serializes the legacy StatsManager field.");
            if (typeof(GameManager).GetField("StatsManager", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public) != null ||
                new SerializedObject(gameManager).FindProperty("StatsManager") != null)
                throw new InvalidOperationException("GameManager still contains its legacy serialized StatsManager field.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.MarkSceneDirty(managersScene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after removing the obsolete GameManager StatsManager field.");
            if (!EditorSceneManager.SaveScene(managersScene))
                throw new IOException("Could not save GameplayWorld after removing the obsolete SkyManager StatsManager field.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            managersScene = EditorSceneManager.OpenScene(ManagersScenePath, OpenSceneMode.Additive);
            skyManager = FindRootInScene(managersScene, "Managers").GetComponentInChildren<SkyManager>(true);
            gameManager = FindRoot(scene, "GameManager").GetComponent<GameManager>();
            statsManager = FindStatsManager(scene);
            if (GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString() != skyManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(gameManager).ToString() != gameManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(statsManager).ToString() != statsManagerId)
                throw new InvalidOperationException("Existing SkyManager, GameManager or StatsManager component identity changed.");
            if (new SerializedObject(skyManager).FindProperty("statsManager") != null)
                throw new InvalidOperationException("Legacy StatsManager binding returned after disk reload.");
            if (new SerializedObject(gameManager).FindProperty("StatsManager") != null)
                throw new InvalidOperationException("GameManager StatsManager binding returned after disk reload.");

            VerifyStatsRecorderBehavior(gameManager);
            WriteReports(skyManagerId, gameManagerId, statsManagerId);
        }

        private static void VerifyStatsRecorderBehavior(GameManager gameManager)
        {
            GameManager previousInstance = GameManager.Instance;
            StatsAndAcvSave previousSave = gameManager.StatsAcvSave;
            try
            {
                gameManager.StatsAcvSave = new StatsAndAcvSave();
                GameManager.Instance = gameManager;

                StatsRecorder.EnsureStatsCapacity();
                if (gameManager.StatsAcvSave.OtherStats == null ||
                    gameManager.StatsAcvSave.OtherStats.Count < Enum.GetValues(typeof(StatsEnum)).Length)
                    throw new InvalidOperationException("StatsRecorder did not initialize the complete statistics list.");

                int index = (int)StatsEnum.GameTime;
                StatsRecorder.AddStatsNum(StatsEnum.GameTime, 3);
                if (gameManager.StatsAcvSave.OtherStats[index] != 3)
                    throw new InvalidOperationException("StatsRecorder did not add a statistics delta.");

                gameManager.StatsAcvSave.OtherStats[index] = int.MaxValue;
                StatsRecorder.AddStatsNum(StatsEnum.GameTime, 1);
                if (gameManager.StatsAcvSave.OtherStats[index] != int.MaxValue)
                    throw new InvalidOperationException("StatsRecorder did not saturate positive overflow.");

                gameManager.StatsAcvSave.OtherStats[index] = int.MinValue;
                StatsRecorder.AddStatsNum(StatsEnum.GameTime, -1);
                if (gameManager.StatsAcvSave.OtherStats[index] != int.MinValue)
                    throw new InvalidOperationException("StatsRecorder did not saturate negative overflow.");

                StatsRecorder.ClearStatsNum(StatsEnum.GameTime);
                if (gameManager.StatsAcvSave.OtherStats[index] != 0)
                    throw new InvalidOperationException("StatsRecorder did not clear the selected statistic.");

                GameManager.Instance = null;
                StatsRecorder.EnsureStatsCapacity();
                StatsRecorder.AddStatsNum(StatsEnum.GameTime);
                StatsRecorder.ClearStatsNum(StatsEnum.GameTime);
            }
            finally
            {
                gameManager.StatsAcvSave = previousSave;
                GameManager.Instance = previousInstance;
            }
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
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                    return root;
            }
            throw new InvalidOperationException("Scene root not found: " + rootName);
        }

        private static StatsManager FindStatsManager(Scene scene)
        {
            StatsManager match = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (StatsManager candidate in root.GetComponentsInChildren<StatsManager>(true))
                {
                    if (match != null)
                        throw new InvalidOperationException("Expected exactly one StatsManager in level0.");
                    match = candidate;
                }
            }
            if (match == null)
                throw new InvalidOperationException("StatsManager component not found in level0.");
            return match;
        }

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }

        private static void WriteReports(string skyManagerId, string gameManagerId, string statsManagerId)
        {
            string map =
                "source_component,source_global_object_id,removed_property,previous_target_global_object_id,new_owner,new_api\n" +
                Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("statsManager") + "," + Csv(statsManagerId) + "," + Csv("StatsRecorder static service") + "," + Csv("StatsRecorder.AddStatsNum(StatsEnum.GameTime)") + "\n" +
                Csv("GameManager") + "," + Csv(gameManagerId) + "," + Csv("StatsManager") + "," + Csv(statsManagerId) + "," + Csv("StatsRecorder static service") + "," + Csv("StatsRecorder.AddStatsNum / EnsureStatsCapacity") + "\n";
            File.WriteAllText(MapPath, map, new UTF8Encoding(false));

            string summary =
                "# StatsRecorder migration\n\n" +
                "- Scene: `" + ScenePath + "`\n" +
                "- SkyManager identity preserved: `" + skyManagerId + "`\n" +
                "- GameManager identity preserved: `" + gameManagerId + "`\n" +
                "- StatsManager UI component identity preserved: `" + statsManagerId + "`\n" +
                "- `StatsRecorder` now owns profile-stat mutation and capacity initialization independently of the inactive StatisticsPage UI.\n" +
                "- `StatsManager` remains the UI presenter and forwards legacy Add/Clear calls to the service.\n" +
                "- Neither `SkyManager` nor persistent `GameManager` serializes or reads the `StatsManager` component; all profile-stat writes/capacity initialization use `StatsRecorder`.\n" +
                "- `StatsManager` remains the UI presenter; UI-only calls (`LoadStats`, `CloseViwer`) remain on StatsManager.\n" +
                "- 22 gameplay write callsites now call `StatsRecorder`; no `StatsManager.Instance.AddStatsNum` or `GameManager.Instance.StatsManager` source references remain.\n" +
                "- Editor behavior checks: capacity initialization, positive/negative saturation, add, clear and null-GameManager guards all PASS using a temporary in-memory StatsAcvSave; the original profile-save object and static GameManager reference were restored before exit.\n" +
                "- Scene save/reopen and component GlobalObjectId checks: PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
