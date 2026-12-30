using System;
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
    public static class CustomLevelPanelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string AdapterGuid = "f3b5d7e9a1c24b6d8f0e2a4c6d8b9f31";
        private const string OptionPrefabGuid = "5fa958b97d0902d4282c3c42f37ad695";
        private const long GameObjectId = 306;
        private const long ControllerId = 5158;
        private const long AdapterId = 196579854;
        private static readonly string[] Fields =
        {
            "listContent", "mapList", "mapListContent", "lvNameText", "themeText",
            "mapText1", "mapText2", "mapText3", "lvTypeText", "briefText", "mapPreview", "optionPrefab"
        };
        private static readonly long[] TargetIds =
        {
            422254599, 4160, 1560642239, 2026442613, 51451779, 1388088706,
            293187620, 1643561955, 933543832, 946895634, 1936700308, 1709254077376921
        };
        private static readonly string[] LegacyFields =
        {
            "ListContent", "MapList", "MapListContent", "LvNameText", "ThemeText",
            "MapText1", "MapText2", "MapText3", "LvTypeText", "BriefText", "MapPreview", "OptionPrefab"
        };
        private static readonly string[] ExpectedButtonMethods =
        {
            "EditBtnEvent", "Map2Btn", "Map3Btn", "CreateNewBtnEvent", "ChangeLvTypeBtnEvent",
            "ChangeThemeBtnEvent", "ClearSelectedMap", "DeleteBtnEvent", "Map1Btn", "CloseBtn"
        };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in LegacyFields)
                if (typeof(CustomLevelPanel).GetField(field, flags) != null)
                    throw new InvalidOperationException("CustomLevelPanel still owns serialized view field " + field + ".");
            if (typeof(CustomLevelPanel).GetField("view", flags)?.FieldType != typeof(ICustomLevelPanelView) ||
                typeof(CustomLevelPanel).GetProperty("View", flags) == null ||
                !typeof(ICustomLevelPanelView).IsAssignableFrom(typeof(CustomLevelPanelPresentationAdapter)) ||
                typeof(CustomLevelPanel).GetField("CurrLvSave", flags) == null)
                throw new InvalidOperationException("CustomLevelPanel view contract or serialized save-state ownership changed.");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for CustomLevelPanel validation.");
            Scene anchor = default(Scene);
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateScene(scene);
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before CustomLevelPanel disk-reopen validation.");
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
            Debug.Log("[CustomLevelPanelPresentationMigration] PASS: all twelve view bindings and ten persistent panel actions survive scene reopen.");
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for CustomLevelPanel validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("CustomLevel") : null;
            CustomLevelPanel controller = root != null ? root.GetComponent<CustomLevelPanel>() : null;
            CustomLevelPanelPresentationAdapter[] adapters = root != null
                ? root.GetComponents<CustomLevelPanelPresentationAdapter>() : Array.Empty<CustomLevelPanelPresentationAdapter>();
            ICustomLevelPanelView[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<ICustomLevelPanelView>().ToArray() : Array.Empty<ICustomLevelPanelView>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("CustomLevel does not have exactly one same-object presentation adapter with preserved component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            for (int i = 0; i < Fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(Fields[i]);
                if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != TargetIds[i])
                    throw new InvalidOperationException("CustomLevelPanel adapter binding " + Fields[i] + " no longer targets its original component or asset.");
            }
            string prefabPath = AssetDatabase.GetAssetPath(adapters[0].OptionPrefab);
            if (prefabPath != "Assets/GameObject/CustomMapOption.prefab" || AssetDatabase.AssetPathToGUID(prefabPath) != OptionPrefabGuid)
                throw new InvalidOperationException("CustomLevelPanel option prefab reference changed.");

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in LegacyFields)
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("CustomLevelPanel scene still serializes legacy view field " + field + ".");
            if (legacy.FindProperty("CurrLvSave") == null)
                throw new InvalidOperationException("CustomLevelPanel serialized CurrLvSave data was lost.");

            string[] eventMethods = root.GetComponentsInChildren<Button>(true)
                .SelectMany(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                    .Where(index => button.onClick.GetPersistentTarget(index) == controller)
                    .Select(index => button.onClick.GetPersistentMethodName(index)))
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string[] expected = ExpectedButtonMethods.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            if (!eventMethods.SequenceEqual(expected))
                throw new InvalidOperationException("CustomLevelPanel persistent Button actions changed: " + string.Join(", ", eventMethods));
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
