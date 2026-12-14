using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class SkyManagerGameplayPortsMigration
    {
        private const string ScenePath = "Assets/Scenes/level0.unity";
        private const string MapPath = "AuditReports/UnityEditor/SkyManagerGameplayPorts-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/SkyManagerGameplayPorts-migration-summary.md";

        [MenuItem("Tools/PvZ/Migrate SkyManager Gameplay Ports")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("SkyManagerGameplayPortsMigration: PASS");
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
            GameObject managers = FindRoot(scene, "Managers");
            SkyManager skyManager = managers.GetComponent<SkyManager>();
            if (skyManager == null || managers.GetComponents<SkyManager>().Length != 1)
                throw new InvalidOperationException("Expected exactly one SkyManager on Managers.");

            string skyManagerId = GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString();
            RequireLocalFileId(skyManagerId, 5456, "SkyManager");

            SerializedObject serialized = new SerializedObject(skyManager);
            SerializedProperty globalEffectsProperty = serialized.FindProperty("globalEffectPresentationComponent");
            SerializedProperty pvpTeamsProperty = serialized.FindProperty("pvpTeamResolverComponent");
            if (globalEffectsProperty == null || pvpTeamsProperty == null)
                throw new InvalidOperationException("SkyManager gameplay port fields were not serialized.");

            GobalEffManager globalEffects = globalEffectsProperty.objectReferenceValue as GobalEffManager;
            PvPSelector pvpTeams = pvpTeamsProperty.objectReferenceValue as PvPSelector;
            if (globalEffects == null || pvpTeams == null)
                throw new InvalidOperationException("FormerlySerializedAs did not preserve the GobalEffManager/PvPSelector scene references.");
            if (!(globalEffects is IGlobalEffectPresentation) || !(pvpTeams is IPvpTeamResolver))
                throw new InvalidOperationException("The assigned components do not implement their gameplay ports.");

            string globalEffectsId = GlobalObjectId.GetGlobalObjectIdSlow(globalEffects).ToString();
            string pvpTeamsId = GlobalObjectId.GetGlobalObjectIdSlow(pvpTeams).ToString();
            RequireLocalFileId(globalEffectsId, 5086, "GobalEffManager");
            RequireLocalFileId(pvpTeamsId, 6292, "PvPSelector");

            if (serialized.FindProperty("gobalEffManager") != null || serialized.FindProperty("pvpSelector") != null)
                throw new InvalidOperationException("Legacy concrete SkyManager serialized field names remain exposed.");

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after verifying gameplay port field migration.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            skyManager = FindRoot(scene, "Managers").GetComponent<SkyManager>();
            serialized = new SerializedObject(skyManager);
            globalEffectsProperty = serialized.FindProperty("globalEffectPresentationComponent");
            pvpTeamsProperty = serialized.FindProperty("pvpTeamResolverComponent");
            if (globalEffectsProperty == null || globalEffectsProperty.objectReferenceValue == null ||
                pvpTeamsProperty == null || pvpTeamsProperty.objectReferenceValue == null)
                throw new InvalidOperationException("Gameplay port references did not survive scene disk reload.");

            globalEffects = globalEffectsProperty.objectReferenceValue as GobalEffManager;
            pvpTeams = pvpTeamsProperty.objectReferenceValue as PvPSelector;
            if (globalEffects == null || pvpTeams == null ||
                GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString() != skyManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(globalEffects).ToString() != globalEffectsId ||
                GlobalObjectId.GetGlobalObjectIdSlow(pvpTeams).ToString() != pvpTeamsId)
                throw new InvalidOperationException("SkyManager or gameplay port target GlobalObjectIds changed.");

            WriteReports(skyManagerId, globalEffectsId, pvpTeamsId);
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

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }

        private static void WriteReports(string skyManagerId, string globalEffectsId, string pvpTeamsId)
        {
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_component,source_global_object_id,former_field,previous_target_global_object_id,new_field,port_contract");
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("gobalEffManager") + "," + Csv(globalEffectsId) + "," + Csv("globalEffectPresentationComponent") + "," + Csv("IGlobalEffectPresentation"));
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("pvpSelector") + "," + Csv(pvpTeamsId) + "," + Csv("pvpTeamResolverComponent") + "," + Csv("IPvpTeamResolver"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string summary =
                "# SkyManager gameplay ports migration\n\n" +
                "- SkyManager identity preserved: `" + skyManagerId + "`\n" +
                "- GobalEffManager target preserved: `" + globalEffectsId + "`\n" +
                "- PvPSelector target preserved: `" + pvpTeamsId + "`\n" +
                "- `GobalEffManager` implements `IGlobalEffectPresentation` and receives `IWeatherStateProvider` rather than reading `SkyManager.Instance`.\n" +
                "- `PvPSelector` implements `IPvpTeamResolver`; `SkyManager` no longer references the concrete selector type.\n" +
                "- FormerlySerializedAs field migration, scene save/reopen and GlobalObjectId checks: PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
