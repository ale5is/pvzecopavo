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
            GameObject canvas = FindRoot(scene, "Canvas");
            SkyManager skyManager = managers.GetComponent<SkyManager>();
            if (skyManager == null || managers.GetComponents<SkyManager>().Length != 1)
                throw new InvalidOperationException("Expected exactly one SkyManager on Managers.");

            string skyManagerId = GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString();
            RequireLocalFileId(skyManagerId, 5456, "SkyManager");

            SkyManagerGameplayPortsAdapter[] adapters = canvas.GetComponents<SkyManagerGameplayPortsAdapter>();
            if (adapters.Length > 1)
                throw new InvalidOperationException("Canvas has duplicate SkyManagerGameplayPortsAdapter components.");
            SkyManagerGameplayPortsAdapter adapter = adapters.Length == 1
                ? adapters[0]
                : canvas.AddComponent<SkyManagerGameplayPortsAdapter>();

            SerializedObject skySerialized = new SerializedObject(skyManager);
            SerializedProperty gameplayPortsProperty = skySerialized.FindProperty("gameplayPortsComponent");
            SerializedProperty legacyEffectsProperty = skySerialized.FindProperty("globalEffectPresentationComponent");
            SerializedProperty legacyPvpProperty = skySerialized.FindProperty("pvpTeamResolverComponent");
            if (gameplayPortsProperty == null)
                throw new InvalidOperationException("SkyManager gameplayPortsComponent was not serialized.");

            SerializedObject adapterSerialized = new SerializedObject(adapter);
            SerializedProperty effectsProperty = adapterSerialized.FindProperty("globalEffectManager");
            SerializedProperty pvpProperty = adapterSerialized.FindProperty("pvpSelector");
            if (effectsProperty == null || pvpProperty == null)
                throw new InvalidOperationException("Canvas gameplay adapter fields were not serialized.");

            GobalEffManager globalEffects = legacyEffectsProperty != null
                ? legacyEffectsProperty.objectReferenceValue as GobalEffManager
                : null;
            if (globalEffects == null)
                globalEffects = effectsProperty.objectReferenceValue as GobalEffManager;
            PvPSelector pvpTeams = legacyPvpProperty != null
                ? legacyPvpProperty.objectReferenceValue as PvPSelector
                : null;
            if (pvpTeams == null)
                pvpTeams = pvpProperty.objectReferenceValue as PvPSelector;
            if (globalEffects == null || pvpTeams == null)
                throw new InvalidOperationException("The former SkyManager effect/PvP references are missing.");

            string globalEffectsId = GlobalObjectId.GetGlobalObjectIdSlow(globalEffects).ToString();
            string pvpTeamsId = GlobalObjectId.GetGlobalObjectIdSlow(pvpTeams).ToString();
            RequireLocalFileId(globalEffectsId, 5086, "GobalEffManager");
            RequireLocalFileId(pvpTeamsId, 6292, "PvPSelector");

            if (effectsProperty.objectReferenceValue != null && effectsProperty.objectReferenceValue != globalEffects)
                throw new InvalidOperationException("Canvas adapter already owns a different GobalEffManager reference.");
            if (pvpProperty.objectReferenceValue != null && pvpProperty.objectReferenceValue != pvpTeams)
                throw new InvalidOperationException("Canvas adapter already owns a different PvPSelector reference.");
            if (gameplayPortsProperty.objectReferenceValue != null && gameplayPortsProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("SkyManager already references a different gameplay ports adapter.");

            effectsProperty.objectReferenceValue = globalEffects;
            pvpProperty.objectReferenceValue = pvpTeams;
            adapterSerialized.ApplyModifiedPropertiesWithoutUndo();
            gameplayPortsProperty.objectReferenceValue = adapter;
            if (legacyEffectsProperty != null)
                legacyEffectsProperty.objectReferenceValue = null;
            if (legacyPvpProperty != null)
                legacyPvpProperty.objectReferenceValue = null;
            skySerialized.ApplyModifiedPropertiesWithoutUndo();

            string adapterId = GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after assigning the Canvas gameplay ports adapter.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            skyManager = FindRoot(scene, "Managers").GetComponent<SkyManager>();
            canvas = FindRoot(scene, "Canvas");
            adapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
            if (adapter == null || canvas.GetComponents<SkyManagerGameplayPortsAdapter>().Length != 1)
                throw new InvalidOperationException("Canvas gameplay ports adapter did not survive disk reload.");

            skySerialized = new SerializedObject(skyManager);
            gameplayPortsProperty = skySerialized.FindProperty("gameplayPortsComponent");
            if (gameplayPortsProperty == null || gameplayPortsProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("SkyManager does not reference the Canvas gameplay ports adapter after reload.");
            if (skySerialized.FindProperty("gobalEffManager") != null || skySerialized.FindProperty("pvpSelector") != null)
                throw new InvalidOperationException("Original concrete SkyManager field names remain exposed.");
            if (legacyEffectsProperty != null && skySerialized.FindProperty("globalEffectPresentationComponent").objectReferenceValue != null)
                throw new InvalidOperationException("Legacy global effect reference was not cleared.");
            if (legacyPvpProperty != null && skySerialized.FindProperty("pvpTeamResolverComponent").objectReferenceValue != null)
                throw new InvalidOperationException("Legacy PvP reference was not cleared.");

            adapterSerialized = new SerializedObject(adapter);
            effectsProperty = adapterSerialized.FindProperty("globalEffectManager");
            pvpProperty = adapterSerialized.FindProperty("pvpSelector");
            globalEffects = effectsProperty != null ? effectsProperty.objectReferenceValue as GobalEffManager : null;
            pvpTeams = pvpProperty != null ? pvpProperty.objectReferenceValue as PvPSelector : null;
            if (globalEffects == null || pvpTeams == null ||
                GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString() != skyManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString() != adapterId ||
                GlobalObjectId.GetGlobalObjectIdSlow(globalEffects).ToString() != globalEffectsId ||
                GlobalObjectId.GetGlobalObjectIdSlow(pvpTeams).ToString() != pvpTeamsId)
                throw new InvalidOperationException("SkyManager, adapter or former target GlobalObjectIds changed.");

            WriteReports(skyManagerId, adapterId, globalEffectsId, pvpTeamsId);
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

        private static void WriteReports(string skyManagerId, string adapterId, string globalEffectsId, string pvpTeamsId)
        {
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_component,source_global_object_id,former_field,previous_target_global_object_id,new_owner,new_owner_global_object_id,new_field,port_contract");
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("gobalEffManager") + "," + Csv(globalEffectsId) + "," + Csv("Canvas") + "," + Csv(adapterId) + "," + Csv("globalEffectManager") + "," + Csv("IGlobalEffectPresentation"));
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("pvpSelector") + "," + Csv(pvpTeamsId) + "," + Csv("Canvas") + "," + Csv(adapterId) + "," + Csv("pvpSelector") + "," + Csv("IPvpTeamResolver"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string summary =
                "# SkyManager gameplay ports migration\n\n" +
                "- SkyManager identity preserved: `" + skyManagerId + "`\n" +
                "- Canvas adapter identity: `" + adapterId + "`\n" +
                "- GobalEffManager target preserved: `" + globalEffectsId + "`\n" +
                "- PvPSelector target preserved: `" + pvpTeamsId + "`\n" +
                "- `SkyManager` now has one gameplay ports binding to the Canvas-owned adapter.\n" +
                "- The adapter implements `IGlobalEffectPresentation` and `IPvpTeamResolver`, and owns both former concrete UI references.\n" +
                "- The adapter delegates weather values to `GobalEffManager` and team queries to `PvPSelector`; `IsReady` preserves the old missing-selector guard.\n" +
                "- Scene save/reopen and all four GlobalObjectId checks: PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
