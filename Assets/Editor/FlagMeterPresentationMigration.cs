using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Validates FlagMeter's same-object UI adapter while retaining its LVFlag prefab dependency.
    /// </summary>
    public static class FlagMeterPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const long CanvasId = 914;
        private const long FlagMeterGameObjectId = 574;
        private const long FlagMeterComponentId = 5428;
        private const long AdapterComponentId = 196579860;
        private const string AdapterGuid = "7d9f1a3b5c6e4a82b4d6f8c0132e5a79";
        private const string FlagPrefabGuid = "a4f71e517825f4c4c963634c79941773";
        private const long FlagPrefabLocalId = 114703437598541787;

        private static readonly string[] ViewFields =
        {
            "Head", "MaskImg", "SizeMark1", "SizeMark2", "SizeMark3", "name1", "name2", "name3",
            "LvSpText1", "LvSpText2", "LvSpText3", "NextSubLvText"
        };

        [MenuItem("Tools/PvZ/Validate FlagMeter presentation adapter")]
        public static void RunBatch()
        {
            ValidateCurrentProject();
            Debug.Log("[FlagMeterPresentationMigration] PASS: 12 exact UI bindings moved to the same-object adapter; LVFlag prefab and gameplay API preserved.");
        }

        public static void ValidateCurrentProject()
        {
            ValidateSourceContract();
            ValidateControllerBindingFixture();
            ValidateSavedSceneYaml();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previousActiveScene == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved in-memory changes; refusing to close it for FlagMeter save/reopen validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            Scene temporaryAnchor = default(Scene);
            try
            {
                ValidateLoadedScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("FlagMeterPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    temporaryAnchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before FlagMeter disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateLoadedScene(scene);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
                if (temporaryAnchor.IsValid() && temporaryAnchor.isLoaded)
                    EditorSceneManager.CloseScene(temporaryAnchor, true);
                if (wasLoaded && wasActive && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.SetActiveScene(scene);
                else if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            Debug.Log("[FlagMeterPresentationMigration] PASS: inactive-in-hierarchy FlagMeter identity, 12 exact view targets, retained LVFlag prefab and save/close/reopen verified.");
        }

        private static void ValidateSourceContract()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type[] expectedTypes =
            {
                typeof(Image), typeof(Image), typeof(RectTransform), typeof(RectTransform), typeof(RectTransform),
                typeof(Text), typeof(Text), typeof(Text), typeof(Text), typeof(Text), typeof(Text), typeof(Text)
            };
            string[] adapterFields =
            {
                "head", "maskImg", "sizeMark1", "sizeMark2", "sizeMark3", "name1", "name2", "name3",
                "lvSpText1", "lvSpText2", "lvSpText3", "nextSubLvText"
            };
            for (int i = 0; i < adapterFields.Length; i++)
            {
                FieldInfo field = typeof(FlagMeterViewAdapter).GetField(adapterFields[i], flags);
                if (field == null || field.FieldType != expectedTypes[i] || !field.IsDefined(typeof(SerializeField), true))
                    throw new InvalidOperationException("FlagMeter adapter field is missing or changed type: " + adapterFields[i]);
            }

            foreach (string fieldName in ViewFields)
            {
                if (typeof(FlagMeter).GetField(fieldName, flags) != null || typeof(FlagMeter).GetProperty(fieldName, flags) == null)
                    throw new InvalidOperationException("FlagMeter controller still owns a serialized view field or lost its view accessor: " + fieldName);
            }
            FieldInfo prefabField = typeof(FlagMeter).GetField("lvFlagPrefab", flags);
            if (prefabField == null || prefabField.FieldType != typeof(LVFlag) || !prefabField.IsDefined(typeof(SerializeField), true) ||
                typeof(FlagMeter).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null ||
                !typeof(IFlagMeterView).IsAssignableFrom(typeof(FlagMeterViewAdapter)) ||
                typeof(FlagMeter).GetField("view", flags)?.FieldType != typeof(IFlagMeterView))
                throw new InvalidOperationException("FlagMeter must retain its LVFlag prefab, singleton API and gameplay view contract.");

            string controller = File.ReadAllText("Assets/Scripts/01_Gameplay/World/FlagMeter.cs");
            string adapter = File.ReadAllText("Assets/Scripts/01_Gameplay/World/FlagMeterViewAdapter.cs");
            if (!controller.Contains("OfType<IFlagMeterView>()") ||
                !controller.Contains("Expected exactly one same-object FlagMeter view provider") ||
                adapter.Contains("Awake(") || adapter.Contains("OnEnable("))
                throw new InvalidOperationException("FlagMeter must resolve a unique same-object provider without adding adapter lifecycle behavior.");

            string[] publicMethods = { "SetLvlName", "UpdateHead", "IZUpdate", "SetRestTimeText", "ClientSyn", "CreateFlag", "FlagRise" };
            foreach (string method in publicMethods)
            {
                if (!typeof(FlagMeter).GetMethods(BindingFlags.Instance | BindingFlags.Public).Any(candidate => candidate.Name == method))
                    throw new InvalidOperationException("FlagMeter gameplay API was removed: " + method);
            }
        }

        private static void ValidateControllerBindingFixture()
        {
            FlagMeter previousInstance = FlagMeter.Instance;
            GameObject root = new GameObject("FlagMeterPresentationBindingFixture");
            try
            {
                FlagMeterViewAdapter adapter = root.AddComponent<FlagMeterViewAdapter>();
                const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                object[] targets =
                {
                    CreateComponent<Image>("Head", root.transform),
                    CreateComponent<Image>("MaskImg", root.transform),
                    CreateComponent<RectTransform>("SizeMark1", root.transform),
                    CreateComponent<RectTransform>("SizeMark2", root.transform),
                    CreateComponent<RectTransform>("SizeMark3", root.transform),
                    CreateComponent<Text>("name1", root.transform), CreateComponent<Text>("name2", root.transform),
                    CreateComponent<Text>("name3", root.transform), CreateComponent<Text>("LvSpText1", root.transform),
                    CreateComponent<Text>("LvSpText2", root.transform), CreateComponent<Text>("LvSpText3", root.transform),
                    CreateComponent<Text>("NextSubLvText", root.transform)
                };
                string[] fields =
                {
                    "head", "maskImg", "sizeMark1", "sizeMark2", "sizeMark3", "name1", "name2", "name3",
                    "lvSpText1", "lvSpText2", "lvSpText3", "nextSubLvText"
                };
                for (int i = 0; i < fields.Length; i++)
                    typeof(FlagMeterViewAdapter).GetField(fields[i], privateInstance).SetValue(adapter, targets[i]);

                FlagMeter panel = root.AddComponent<FlagMeter>();
                MethodInfo awake = typeof(FlagMeter).GetMethod("Awake", privateInstance);
                if (awake == null)
                    throw new InvalidOperationException("FlagMeter Awake lifecycle entry point is missing.");
                awake.Invoke(panel, null);
                FieldInfo viewField = typeof(FlagMeter).GetField("view", privateInstance);
                if (!ReferenceEquals(FlagMeter.Instance, panel) || viewField == null || !ReferenceEquals(viewField.GetValue(panel), adapter))
                    throw new InvalidOperationException("FlagMeter Awake did not preserve singleton assignment and resolve its same-object view provider.");

                for (int i = 0; i < ViewFields.Length; i++)
                {
                    PropertyInfo property = typeof(FlagMeter).GetProperty(ViewFields[i], privateInstance);
                    if (property == null || !ReferenceEquals(property.GetValue(panel), targets[i]))
                        throw new InvalidOperationException("FlagMeter controller resolved a different view target: " + ViewFields[i]);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                FlagMeter.Instance = previousInstance;
            }
        }

        private static void ValidateSavedSceneYaml()
        {
            string yaml = File.ReadAllText(ScenePath).Replace("\r\n", "\n").Replace('\r', '\n');
            string gameObject = FindYamlBlock(yaml, 1, FlagMeterGameObjectId);
            string controller = FindYamlBlock(yaml, 114, FlagMeterComponentId);
            string adapter = FindYamlBlock(yaml, 114, AdapterComponentId);
            if (!gameObject.Contains("- component: {fileID: " + AdapterComponentId + "}") ||
                !gameObject.Contains("m_Name: FlagMeter") || !gameObject.Contains("m_IsActive: 1") ||
                !controller.Contains("guid: 958ba7cf48b461732796a07259fa2aed") ||
                !controller.Contains("m_GameObject: {fileID: " + FlagMeterGameObjectId + "}") ||
                !controller.Contains("lvFlagPrefab: {fileID: " + FlagPrefabLocalId + ", guid: " + FlagPrefabGuid + ", type: 3}" ) ||
                !adapter.Contains("guid: " + AdapterGuid) ||
                !adapter.Contains("m_GameObject: {fileID: " + FlagMeterGameObjectId + "}"))
                throw new InvalidOperationException("GameplayUI FlagMeter controller/adapter identity or retained LVFlag prefab changed.");

            string[] removedFields = { "Head", "MaskImg", "SizeMark1", "SizeMark2", "SizeMark3", "name1", "name2", "name3", "LvSpText1", "LvSpText2", "LvSpText3", "NextSubLvText" };
            foreach (string field in removedFields)
            {
                if (Regex.IsMatch(controller, @"(?m)^  " + Regex.Escape(field) + @":"))
                    throw new InvalidOperationException("FlagMeter controller still serializes moved view field: " + field);
            }

            string[] bindings =
            {
                "head: {fileID: 1330785236}", "maskImg: {fileID: 1082318308}",
                "sizeMark1: {fileID: 4858}", "sizeMark2: {fileID: 3894}", "sizeMark3: {fileID: 4321}",
                "name1: {fileID: 795245468}", "name2: {fileID: 912737642}", "name3: {fileID: 1235774095}",
                "lvSpText1: {fileID: 1431906639}", "lvSpText2: {fileID: 1213788410}",
                "lvSpText3: {fileID: 4150}", "nextSubLvText: {fileID: 945275252}"
            };
            foreach (string binding in bindings)
            {
                if (!adapter.Contains(binding))
                    throw new InvalidOperationException("FlagMeter adapter lost an original scene binding: " + binding);
            }
        }

        private static void ValidateLoadedScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for FlagMeter presentation validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Canvas");
            if (canvas == null || LocalFileId(canvas) != CanvasId)
                throw new InvalidOperationException("GameplayUI Canvas root identity changed.");

            FlagMeter[] meters = canvas.GetComponentsInChildren<FlagMeter>(true);
            FlagMeterViewAdapter[] adapters = canvas.GetComponentsInChildren<FlagMeterViewAdapter>(true);
            if (meters.Length != 1 || LocalFileId(meters[0]) != FlagMeterComponentId ||
                LocalFileId(meters[0].gameObject) != FlagMeterGameObjectId || !meters[0].gameObject.activeSelf || meters[0].gameObject.activeInHierarchy ||
                adapters.Length != 1 || LocalFileId(adapters[0]) != AdapterComponentId ||
                LocalFileId(adapters[0].gameObject) != FlagMeterGameObjectId)
                throw new InvalidOperationException("Reopened GameplayUI must retain one hierarchy-inactive FlagMeter and one same-object view adapter.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            AssertReference(serialized, "head", 1330785236);
            AssertReference(serialized, "maskImg", 1082318308);
            AssertReference(serialized, "sizeMark1", 4858);
            AssertReference(serialized, "sizeMark2", 3894);
            AssertReference(serialized, "sizeMark3", 4321);
            AssertReference(serialized, "name1", 795245468);
            AssertReference(serialized, "name2", 912737642);
            AssertReference(serialized, "name3", 1235774095);
            AssertReference(serialized, "lvSpText1", 1431906639);
            AssertReference(serialized, "lvSpText2", 1213788410);
            AssertReference(serialized, "lvSpText3", 4150);
            AssertReference(serialized, "nextSubLvText", 945275252);

            SerializedObject controller = new SerializedObject(meters[0]);
            SerializedProperty prefab = controller.FindProperty("lvFlagPrefab");
            if (prefab == null || prefab.objectReferenceValue == null ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.objectReferenceValue, out string guid, out long localId) ||
                guid != FlagPrefabGuid || localId != FlagPrefabLocalId)
                throw new InvalidOperationException("FlagMeter controller must retain the original LVFlag prefab asset binding.");

            if (CapturePersistentEvents(canvas, meters[0]) != 0)
                throw new InvalidOperationException("FlagMeter unexpectedly owns a persistent Button/Slider event target.");
        }

        private static int CapturePersistentEvents(GameObject canvas, FlagMeter meter)
        {
            int count = 0;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                count += CountTarget(button.onClick, meter);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                count += CountTarget(slider.onValueChanged, meter);
            return count;
        }

        private static int CountTarget(UnityEventBase unityEvent, FlagMeter meter)
        {
            int count = 0;
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (ReferenceEquals(unityEvent.GetPersistentTarget(i), meter))
                    count++;
            }
            return count;
        }

        private static T CreateComponent<T>(string name, Transform parent) where T : Component
        {
            GameObject target = typeof(T) == typeof(RectTransform)
                ? new GameObject(name, typeof(RectTransform))
                : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            target.transform.SetParent(parent, false);
            return target.GetComponent<T>();
        }

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long fileId))
                throw new InvalidOperationException("Could not resolve a stable scene fileID for " + target.name + ".");
            return fileId;
        }

        private static void AssertReference(SerializedObject serialized, string propertyName, long expectedId)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null || LocalFileId(property.objectReferenceValue) != expectedId)
                throw new InvalidOperationException("FlagMeter adapter reference changed: " + propertyName);
        }

        private static string FindYamlBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(yaml, @"(?ms)^--- !u!" + classId + @" &" + fileId + @"\n.*?(?=^--- !u!|\z)");
            if (!match.Success)
                throw new InvalidOperationException("Could not find GameplayUI YAML block " + classId + "/" + fileId + ".");
            return match.Value;
        }
    }
}
