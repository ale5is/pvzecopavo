using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class CreatePanelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string AdapterGuid = "c9e1f3a5b7d94f6a8c0e2b4d6f8a1c35";
        private const long GameObjectId = 430;
        private const long ControllerId = 5274;
        private const long AdapterId = 196579858;
        private const int PersistentEventCount = 63;
        private static readonly string[] LegacyFields =
        {
            "OpenBtn", "BtnPage", "NormalPage", "TimePage", "MapPage", "EntityPage", "CustomBtnPage", "InfoPage", "TilePage", "DecorationPage",
            "NormalPageBoxList", "StopTimeBox", "WeatherSlider", "WindSlider", "WeatherScaleText", "WindScaleText", "WeatherBoxList",
            "SelectedGridText", "SelectedPlantText", "SelectedZombieText", "EntityNameText", "EntityHpText", "EntityHpInput", "EntitySpeedText",
            "SpeedSlider", "EntityAttackText", "AttackSlider", "MapNameInput", "MapBriefInput", "SelectedGridText2", "HouseTypeText", "FenceTypeText", "FenceBackTypeText"
        };
        private static readonly (string field, long id)[] ScalarTargets =
        {
            ("openBtn", 4581), ("btnPage", 4618), ("normalPage", 4490), ("timePage", 4593), ("mapPage", 4435),
            ("entityPage", 4296), ("customBtnPage", 4391), ("infoPage", 3971), ("tilePage", 4333), ("decorationPage", 4441),
            ("stopTimeBox", 971452368), ("weatherSlider", 1154229533), ("windSlider", 194762229),
            ("weatherScaleText", 2018545005), ("windScaleText", 4239), ("selectedGridText", 1183506835),
            ("selectedPlantText", 630221415), ("selectedZombieText", 4073), ("entityNameText", 1850347759),
            ("entityHpText", 1990977654), ("entityHpInput", 2114400728), ("entitySpeedText", 3850),
            ("speedSlider", 1991241122), ("entityAttackText", 3861), ("attackSlider", 1622776009),
            ("mapNameInput", 1886078027), ("mapBriefInput", 986700555), ("selectedGridText2", 1065518107),
            ("houseTypeText", 1296626223), ("fenceTypeText", 1774049812), ("fenceBackTypeText", 125443093)
        };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in LegacyFields)
                if (typeof(CreatePanel).GetField(field, flags) != null)
                    throw new InvalidOperationException("CreatePanel still owns serialized view field " + field + ".");
            FieldInfo contextField = typeof(CreatePanel).GetField("seedBankCommandContext", flags);
            if (typeof(CreatePanel).GetField("view", flags)?.FieldType != typeof(ICreatePanelView) ||
                typeof(CreatePanel).GetProperty("View", flags) == null ||
                !typeof(ICreatePanelView).IsAssignableFrom(typeof(CreatePanelPresentationAdapter)) ||
                typeof(CreatePanel).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null ||
                typeof(CreatePanel).GetProperty("IsCustomMode", flags) == null ||
                contextField == null || !Attribute.IsDefined(contextField, typeof(NonSerializedAttribute)))
                throw new InvalidOperationException("CreatePanel view contract, singleton, custom-mode state or SeedBank command-context ownership changed.");

            string source = File.ReadAllText("Assets/Scripts/05_UI/CreatePanel.cs");
            int awakeStart = source.IndexOf("private void Awake()", StringComparison.Ordinal);
            int bindIndex = awakeStart >= 0
                ? source.IndexOf("BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current)", awakeStart, StringComparison.Ordinal)
                : -1;
            int resolveIndex = bindIndex >= 0
                ? source.IndexOf("ResolveView();", bindIndex, StringComparison.Ordinal)
                : -1;
            if (bindIndex < 0 || resolveIndex <= bindIndex ||
                !source.Contains("if (ReferenceEquals(Instance, this))") ||
                !source.Contains("seedBankCommandContext = null;"))
                throw new InvalidOperationException("CreatePanel Awake/OnDestroy command-context lifecycle changed during view extraction.");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for CreatePanel validation.");
            Scene anchor = default(Scene);
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                string[] beforeEvents = ValidateScene(scene);
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before CreatePanel disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                string[] afterEvents = ValidateScene(scene);
                if (!beforeEvents.SequenceEqual(afterEvents))
                    throw new InvalidOperationException("CreatePanel persistent Button event signatures changed after GameplayUI disk reopen.");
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
            Debug.Log("[CreatePanelPresentationMigration] PASS: 31 object bindings, both original null image lists and all 63 persistent UnityEvent callbacks survive scene reopen.");
        }

        private static string[] ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for CreatePanel validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("CreatePanel") : null;
            CreatePanel controller = root != null ? root.GetComponent<CreatePanel>() : null;
            CreatePanelPresentationAdapter[] adapters = root != null
                ? root.GetComponents<CreatePanelPresentationAdapter>() : Array.Empty<CreatePanelPresentationAdapter>();
            ICreatePanelView[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<ICreatePanelView>().ToArray() : Array.Empty<ICreatePanelView>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("CreatePanel does not have exactly one same-object view adapter with preserved component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            foreach ((string field, long id) in ScalarTargets)
                RequireTarget(serialized.FindProperty(field), id, field);
            RequireNullArray(serialized.FindProperty("normalPageBoxList"), 8, "normalPageBoxList");
            RequireNullArray(serialized.FindProperty("weatherBoxList"), 5, "weatherBoxList");

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in LegacyFields)
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("CreatePanel scene still serializes legacy view field " + field + ".");

            List<string> events = new List<string>();
            foreach (MonoBehaviour source in scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                SerializedObject serializedSource = new SerializedObject(source);
                SerializedProperty iterator = serializedSource.GetIterator();
                while (iterator.Next(true))
                {
                    if (iterator.propertyType != SerializedPropertyType.ObjectReference ||
                        !iterator.propertyPath.EndsWith(".m_Target", StringComparison.Ordinal) ||
                        iterator.objectReferenceValue != controller)
                        continue;
                    SerializedProperty method = serializedSource.FindProperty(iterator.propertyPath.Substring(0, iterator.propertyPath.Length - ".m_Target".Length) + ".m_MethodName");
                    events.Add(LocalId(source) + ":" + iterator.propertyPath + ":" + (method != null ? method.stringValue : ""));
                }
            }
            if (events.Count != PersistentEventCount)
                throw new InvalidOperationException("CreatePanel persistent UnityEvent callback count changed: " + events.Count + ".");
            events.Sort(StringComparer.Ordinal);
            return events.ToArray();
        }

        private static void RequireNullArray(SerializedProperty property, int count, string field)
        {
            if (property == null || !property.isArray || property.arraySize != count)
                throw new InvalidOperationException("CreatePanel list " + field + " changed size.");
            for (int i = 0; i < count; i++)
                if (property.GetArrayElementAtIndex(i).objectReferenceValue != null)
                    throw new InvalidOperationException("CreatePanel list " + field + " null entry " + i + " was unexpectedly changed.");
        }

        private static void RequireTarget(SerializedProperty property, long id, string field)
        {
            if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != id)
                throw new InvalidOperationException("CreatePanel adapter binding " + field + " no longer targets its original object.");
        }

        private static long LocalId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve stable fileID for " + target.name + ".");
            return id;
        }
    }
}
