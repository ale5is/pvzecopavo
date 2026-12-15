using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class WeatherPresentationPortMigration
    {
        private const string ScenePath = "Assets/Scenes/level0.unity";
        private const string MapPath = "AuditReports/UnityEditor/WeatherPresentationPort-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/WeatherPresentationPort-migration-summary.md";

        [MenuItem("Tools/PvZ/Migrate SkyManager Weather Presentation Port")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("WeatherPresentationPortMigration: PASS");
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
            SkyManager skyManager = FindRoot(scene, "Managers").GetComponent<SkyManager>();
            AudioManager audioManager = FindRoot(scene, "AudioManager").GetComponent<AudioManager>();
            GameObject canvasRoot = FindRoot(scene, "Canvas");
            Timetable timetable = FindSingleTimetable(scene);

            string skyManagerId = GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString();
            string audioManagerId = GlobalObjectId.GetGlobalObjectIdSlow(audioManager).ToString();
            string timetableId = GlobalObjectId.GetGlobalObjectIdSlow(timetable).ToString();
            string canvasId = GlobalObjectId.GetGlobalObjectIdSlow(canvasRoot).ToString();
            RequireLocalFileId(skyManagerId, 5456, "SkyManager");
            RequireLocalFileId(audioManagerId, 6149, "AudioManager");
            RequireLocalFileId(timetableId, 6193, "Timetable");
            RequireLocalFileId(canvasId, 914, "Canvas root");

            WeatherPresentationAdapter adapter = canvasRoot.GetComponent<WeatherPresentationAdapter>();
            if (adapter == null)
                adapter = Undo.AddComponent<WeatherPresentationAdapter>(canvasRoot);
            else if (canvasRoot.GetComponents<WeatherPresentationAdapter>().Length != 1)
                throw new InvalidOperationException("Canvas must contain exactly one WeatherPresentationAdapter.");

            SerializedObject adapterObject = new SerializedObject(adapter);
            SerializedProperty timetableProperty = adapterObject.FindProperty("timetable");
            if (timetableProperty == null || timetableProperty.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("Adapter timetable serialized field was not found.");
            timetableProperty.objectReferenceValue = timetable;
            adapterObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adapter);

            SerializedObject skyObject = new SerializedObject(skyManager);
            SerializedProperty audioProperty = skyObject.FindProperty("weatherAudioCommandsComponent");
            if (audioProperty == null || audioProperty.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("SkyManager weatherAudioCommandsComponent serialized field was not found.");
            if (audioProperty.objectReferenceValue != audioManager)
                throw new InvalidOperationException("FormerlySerializedAs did not preserve the existing AudioManager component reference.");

            SerializedProperty presentationProperty = skyObject.FindProperty("weatherPresentationComponent");
            if (presentationProperty == null || presentationProperty.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("SkyManager weatherPresentationComponent serialized field was not found.");
            presentationProperty.objectReferenceValue = adapter;
            skyObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skyManager);

            if (!(skyManager is IWeatherStateProvider) || !(adapter is IWeatherPresentation) ||
                !(audioManager is ISkyWeatherAudioCommands))
                throw new InvalidOperationException("Weather state, presentation or audio command ports are not implemented by the expected components.");

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after assigning the weather presentation port.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            skyManager = FindRoot(scene, "Managers").GetComponent<SkyManager>();
            audioManager = FindRoot(scene, "AudioManager").GetComponent<AudioManager>();
            canvasRoot = FindRoot(scene, "Canvas");
            timetable = FindSingleTimetable(scene);
            adapter = canvasRoot.GetComponent<WeatherPresentationAdapter>();

            if (adapter == null || adapter.BoundTimetable != timetable)
                throw new InvalidOperationException("Weather adapter timetable reference did not survive disk reload.");
            if (new SerializedObject(skyManager).FindProperty("timetable") != null ||
                new SerializedObject(timetable).FindProperty("skyManager") != null)
                throw new InvalidOperationException("Legacy concrete SkyManager/Timetable bindings remain serialized.");
            if (new SerializedObject(skyManager).FindProperty("weatherPresentationComponent").objectReferenceValue != adapter)
                throw new InvalidOperationException("SkyManager does not reference the verified presentation adapter after disk reload.");
            if (new SerializedObject(skyManager).FindProperty("weatherAudioCommandsComponent").objectReferenceValue != audioManager)
                throw new InvalidOperationException("SkyManager does not reference the verified audio command port after disk reload.");

            string adapterId = GlobalObjectId.GetGlobalObjectIdSlow(adapter).ToString();
            if (GlobalObjectId.GetGlobalObjectIdSlow(skyManager).ToString() != skyManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(audioManager).ToString() != audioManagerId ||
                GlobalObjectId.GetGlobalObjectIdSlow(timetable).ToString() != timetableId ||
                GlobalObjectId.GetGlobalObjectIdSlow(canvasRoot).ToString() != canvasId)
                throw new InvalidOperationException("Existing SkyManager, Timetable or Canvas root identity changed.");

            WriteReports(skyManagerId, audioManagerId, timetableId, canvasId, adapterId);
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

        private static Timetable FindSingleTimetable(Scene scene)
        {
            Timetable match = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Timetable candidate in root.GetComponentsInChildren<Timetable>(true))
                {
                    if (match != null)
                        throw new InvalidOperationException("Expected exactly one Timetable in level0.");
                    match = candidate;
                }
            }
            if (match == null)
                throw new InvalidOperationException("Timetable component was not found in level0.");
            return match;
        }

        private static void RequireLocalFileId(string globalId, long expected, string label)
        {
            string[] parts = globalId.Split('-');
            if (parts.Length < 3 || parts[parts.Length - 2] != expected.ToString())
                throw new InvalidOperationException(label + " identity changed: " + globalId);
        }

        private static void WriteReports(string skyManagerId, string audioManagerId, string timetableId, string canvasId, string adapterId)
        {
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_component,source_global_object_id,removed_property,previous_target_global_object_id,new_owner_component,new_owner_global_object_id,new_property");
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("timetable") + "," + Csv(timetableId) + "," + Csv("WeatherPresentationAdapter") + "," + Csv(adapterId) + "," + Csv("weatherPresentationComponent (interface IWeatherPresentation)"));
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyManagerId) + "," + Csv("audioManager") + "," + Csv(audioManagerId) + "," + Csv("AudioManager") + "," + Csv(audioManagerId) + "," + Csv("weatherAudioCommandsComponent (interface ISkyWeatherAudioCommands)"));
            map.AppendLine(Csv("Timetable") + "," + Csv(timetableId) + "," + Csv("skyManager") + "," + Csv(skyManagerId) + "," + Csv("WeatherStateRegistry") + "," + Csv("") + "," + Csv("IWeatherStateProvider.Current"));
            map.AppendLine(Csv("Canvas") + "," + Csv(canvasId) + "," + Csv("new adapter component") + "," + Csv("") + "," + Csv("WeatherPresentationAdapter") + "," + Csv(adapterId) + "," + Csv("timetable"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            string summary =
                "# Weather presentation port migration\n\n" +
                "- Scene: `" + ScenePath + "`\n" +
                "- SkyManager identity preserved: `" + skyManagerId + "`\n" +
                "- AudioManager identity preserved: `" + audioManagerId + "`\n" +
                "- Timetable identity preserved: `" + timetableId + "`\n" +
                "- Canvas root identity preserved: `" + canvasId + "`\n" +
                "- New WeatherPresentationAdapter: `" + adapterId + "` on the always-active Canvas root\n" +
                "- SkyManager now consumes `IWeatherPresentation`; it no longer references the concrete Timetable type.\n" +
                "- SkyManager consumes `ISkyWeatherAudioCommands` through a serialized MonoBehaviour port; `FormerlySerializedAs` preserved the existing AudioManager component reference. AudioManager receives weather intensity values and no longer reads SkyManager state.\n" +
                "- Timetable consumes `IWeatherStateProvider` from `WeatherStateRegistry`; it no longer references the concrete SkyManager type.\n" +
                "- The adapter owns the existing inactive Canvas/Battle/Timetable component reference and delegates time/weather/report updates.\n" +
                "- Scene save/reopen and existing GlobalObjectId checks: PASS\n";
            File.WriteAllText(SummaryPath, summary, new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }
    }
}
