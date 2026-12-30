using System;
using System.IO;
using System.Linq;
using System.Reflection;
using SaveClass;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class StatsManagerPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string AdapterGuid = "d4f6a8c0e2b4497a9c1e3f5b7d9a2c64";
        private const string PrefabGuid = "f764827b2b81ce94794ba9bc008712f4";
        private const long GameObjectId = 867;
        private const long ControllerId = 5721;
        private const long AdapterId = 196579856;
        private static readonly string[] Fields = { "statsDisPreFab", "content", "scrollView" };
        private static readonly long[] TargetIds = { 1709254077376921, 333521969, 1275728461 };
        private static readonly string[] LegacyFields = { "StatsDisPreFab", "Content", "ScrollView" };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in LegacyFields)
                if (typeof(StatsManager).GetField(field, flags) != null)
                    throw new InvalidOperationException("StatsManager still owns serialized view field " + field + ".");
            if (typeof(StatsManager).GetField("view", flags)?.FieldType != typeof(IStatsManagerView) ||
                typeof(StatsManager).GetProperty("View", flags) == null ||
                !typeof(IStatsManagerView).IsAssignableFrom(typeof(StatsManagerPresentationAdapter)) ||
                typeof(IStatsManagerView).GetMethod(nameof(IStatsManagerView.ShowStats), new[] { typeof(StatsAndAcvSave) }) == null ||
                typeof(IStatsManagerView).GetMethod(nameof(IStatsManagerView.HideStats), Type.EmptyTypes) == null ||
                typeof(StatsManager).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null)
                throw new InvalidOperationException("StatsManager view contract or singleton ownership changed.");

            string controllerSource = File.ReadAllText("Assets/Scripts/00_Core/StatsManager.cs");
            string setPanelSource = File.ReadAllText("Assets/Scripts/05_UI/SetPanel.cs") +
                File.ReadAllText("Assets/Scripts/05_UI/SetPanel.MoreOptions.cs");
            if (!controllerSource.Contains("StatsRecorder.AddStatsNum(stats, addNum)") ||
                !controllerSource.Contains("StatsRecorder.ClearStatsNum(stats)") ||
                !controllerSource.Contains("View?.ShowStats(StatsSave)") ||
                !controllerSource.Contains("View?.HideStats()") ||
                controllerSource.Contains("Instantiate(") ||
                controllerSource.Contains("ScrollRect") ||
                controllerSource.Contains("RectTransform") ||
                controllerSource.Contains("GetStatsName(") ||
                !setPanelSource.Contains("StatsManager.Instance.LoadStats()") ||
                !setPanelSource.Contains("StatsManager.Instance.CloseViwer()"))
                throw new InvalidOperationException("StatsManager recording, presentation delegation or settings-panel callsites changed during view extraction.");

            string adapterSource = File.ReadAllText("Assets/Scripts/00_Core/StatsManagerPresentationAdapter.cs");
            if (!adapterSource.Contains("Instantiate(StatsDisPreFab)") ||
                !adapterSource.Contains("ScrollRect") ||
                !adapterSource.Contains("RectTransform") ||
                !adapterSource.Contains("GetStatsName(StatsList[i])") ||
                !adapterSource.Contains("FormatGameTime(statsSave.OtherStats[index])"))
                throw new InvalidOperationException("StatsManager presentation adapter no longer owns row creation and formatting.");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for StatsManager validation.");
            Scene anchor = default(Scene);
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateScene(scene);
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before StatsManager disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (anchor.IsValid() && anchor.isLoaded)
                    EditorSceneManager.CloseScene(anchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previous.IsValid() && previous.isLoaded)
                    EditorSceneManager.SetActiveScene(previous);
            }
            Debug.Log("[StatsManagerPresentationMigration] PASS: all three view bindings and the StatsContent prefab survive scene reopen.");
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for StatsManager validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("MoreOption/StatisticsPage") : null;
            StatsManager controller = root != null ? root.GetComponent<StatsManager>() : null;
            StatsManagerPresentationAdapter[] adapters = root != null
                ? root.GetComponents<StatsManagerPresentationAdapter>() : Array.Empty<StatsManagerPresentationAdapter>();
            IStatsManagerView[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<IStatsManagerView>().ToArray() : Array.Empty<IStatsManagerView>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("StatisticsPage does not have exactly one same-object StatsManager view adapter with preserved component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            for (int i = 0; i < Fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(Fields[i]);
                if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != TargetIds[i])
                    throw new InvalidOperationException("StatsManager adapter binding " + Fields[i] + " no longer targets its original object or asset.");
            }
            string prefabPath = AssetDatabase.GetAssetPath(adapters[0].StatsDisPreFab);
            if (prefabPath != "Assets/GameObject/StatsContent.prefab" || AssetDatabase.AssetPathToGUID(prefabPath) != PrefabGuid)
                throw new InvalidOperationException("StatsManager StatsContent prefab reference changed.");

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in LegacyFields)
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("StatsManager scene still serializes legacy view field " + field + ".");
        }

        private static long LocalId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve stable scene fileID for " + target.name + ".");
            return id;
        }
    }
}
