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
    public static class CustomMapPanelPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string AdapterGuid = "c7e9f1a3b5d74c6a8e0f2b4d6a8c1e43";
        private const string OptionPrefabGuid = "5fa958b97d0902d4282c3c42f37ad695";
        private const long GameObjectId = 515;
        private const long ControllerId = 5363;
        private const long AdapterId = 196579855;
        private static readonly string[] Fields =
        {
            "listContent", "mapNameText", "themeText", "horizontalText", "verticalText", "notesText", "optionPrefab"
        };
        private static readonly long[] TargetIds =
        {
            308557084, 2134449846, 1773168764, 1396667622, 295660529, 2041548127, 1709254077376921
        };
        private static readonly string[] LegacyFields =
        {
            "ListContent", "MapNameText", "ThemeText", "HorizontalText", "VerticalText", "NotesText", "OptionPrefab"
        };
        private static readonly string[] ExpectedButtonMethods =
        {
            "DeleteBtnEvent", "HorizontalUpBtnEvent", "EditBtnEvent", "VerticalDownBtnEvent",
            "VerticalUpBtnEvent", "CreateNewBtnEvent", "CloseBtn", "ChangeThemeBtnEvent", "HorizontalDownBtnEvent"
        };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in LegacyFields)
                if (typeof(CustomMapPanel).GetField(field, flags) != null)
                    throw new InvalidOperationException("CustomMapPanel still owns serialized view field " + field + ".");
            if (typeof(CustomMapPanel).GetField("view", flags)?.FieldType != typeof(ICustomMapPanelView) ||
                typeof(CustomMapPanel).GetProperty("View", flags) == null ||
                !typeof(ICustomMapPanelView).IsAssignableFrom(typeof(CustomMapPanelPresentationAdapter)) ||
                typeof(CustomMapPanel).GetField("CurrMapSave", flags) == null)
                throw new InvalidOperationException("CustomMapPanel view contract or serialized save-state ownership changed.");

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for CustomMapPanel validation.");
            Scene anchor = default(Scene);
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                ValidateScene(scene);
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before CustomMapPanel disk-reopen validation.");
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
            Debug.Log("[CustomMapPanelPresentationMigration] PASS: all seven view bindings and nine persistent panel actions survive scene reopen.");
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for CustomMapPanel validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("CustomMap") : null;
            CustomMapPanel controller = root != null ? root.GetComponent<CustomMapPanel>() : null;
            CustomMapPanelPresentationAdapter[] adapters = root != null
                ? root.GetComponents<CustomMapPanelPresentationAdapter>() : Array.Empty<CustomMapPanelPresentationAdapter>();
            ICustomMapPanelView[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<ICustomMapPanelView>().ToArray() : Array.Empty<ICustomMapPanelView>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("CustomMap does not have exactly one same-object presentation adapter with preserved component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            for (int i = 0; i < Fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(Fields[i]);
                if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != TargetIds[i])
                    throw new InvalidOperationException("CustomMapPanel adapter binding " + Fields[i] + " no longer targets its original component or asset.");
            }
            string prefabPath = AssetDatabase.GetAssetPath(adapters[0].OptionPrefab);
            if (prefabPath != "Assets/GameObject/CustomMapOption.prefab" || AssetDatabase.AssetPathToGUID(prefabPath) != OptionPrefabGuid)
                throw new InvalidOperationException("CustomMapPanel option prefab reference changed.");

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in LegacyFields)
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("CustomMapPanel scene still serializes legacy view field " + field + ".");
            if (legacy.FindProperty("CurrMapSave") == null)
                throw new InvalidOperationException("CustomMapPanel serialized CurrMapSave data was lost.");

            string[] eventMethods = root.GetComponentsInChildren<Button>(true)
                .SelectMany(button => Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                    .Where(index => button.onClick.GetPersistentTarget(index) == controller)
                    .Select(index => button.onClick.GetPersistentMethodName(index)))
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
            string[] expected = ExpectedButtonMethods.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            if (!eventMethods.SequenceEqual(expected))
                throw new InvalidOperationException("CustomMapPanel persistent Button actions changed: " + string.Join(", ", eventMethods));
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
