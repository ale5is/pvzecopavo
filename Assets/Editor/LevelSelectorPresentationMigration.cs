using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class LevelSelectorPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string IconPrefabPath = "Assets/GameObject/MapInfoIcon.prefab";
        private const string IconPrefabGuid = "09d34825c25c90148a9d70dfca0f1995";
        private const long IconPrefabLocalId = 1709254077376921;
        private const long GameObjectId = 753;
        private const long ControllerId = 5607;
        private const long AdapterId = 196579850;
        private static readonly long[] TargetIds =
        {
            1026763547, 1087629495, 826822903, 999496150, 1746606177,
            4319, 1630269340, 1007000320, 305257085
        };
        private static readonly string[] Fields =
        {
            "title", "weatherContent", "passNumContent", "passTimeContent", "difficulty",
            "iconGroup", "adventureButton", "miniGameButton", "puzzleButton"
        };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in new[] { "Title", "WeatherContent", "PassNumContent", "PassTimeContent", "Difficulty", "IconGroup", "AdvcBtn", "MiniGBtn", "PuzzBtn" })
                if (typeof(LevelSelector).GetField(field, flags) != null)
                    throw new InvalidOperationException("LevelSelector still owns serialized presentation field " + field + ".");
            if (typeof(LevelSelector).GetField("presentation", flags)?.FieldType != typeof(ILevelSelectorPresentation))
                throw new InvalidOperationException("LevelSelector does not use ILevelSelectorPresentation.");
            PropertyInfo iconPrefab = typeof(LevelSelector).GetProperty("IconPrefab", flags);
            PropertyInfo contractPrefab = typeof(ILevelSelectorPresentation).GetProperty("IconPrefab", flags);
            if (typeof(LevelSelector).GetField("IconPrefab", flags) != null ||
                iconPrefab == null || iconPrefab.PropertyType != typeof(GameObject) || !iconPrefab.CanRead || !iconPrefab.CanWrite ||
                contractPrefab == null || contractPrefab.PropertyType != typeof(GameObject) || !contractPrefab.CanRead || !contractPrefab.CanWrite)
                throw new InvalidOperationException("IconPrefab must be a writable compatibility property owned by the presentation adapter.");
            if (!typeof(ILevelSelectorPresentation).IsAssignableFrom(typeof(LevelSelectorPresentationAdapter)))
                throw new InvalidOperationException("LevelSelectorPresentationAdapter does not implement the contract.");

            ValidateCompatibilityFixture();

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("GameplayUI has unsaved changes; refusing to close it for LevelSelector validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Scene anchor = default(Scene);
            try
            {
                ValidateScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("LevelSelectorPresentationMigration validation dirtied GameplayUI; refusing to serialize unrelated scene data during a read-only audit.");
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close GameplayUI before LevelSelector disk-reopen validation.");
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
            Debug.Log("[LevelSelectorPresentationMigration] PASS: nine existing LevelSelector view bindings plus MapInfoIcon prefab are owned by its same-object adapter and survive scene reopen.");
        }

        private static void ValidateCompatibilityFixture()
        {
            LevelSelector previousInstance = LevelSelector.Instance;
            GameObject expectedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(IconPrefabPath);
            GameObject owner = new GameObject("LevelSelector icon prefab fixture");
            owner.SetActive(false);
            try
            {
                LevelSelectorPresentationAdapter adapter = owner.AddComponent<LevelSelectorPresentationAdapter>();
                LevelSelector controller = owner.AddComponent<LevelSelector>();
                if (LevelSelector.Instance != previousInstance)
                    throw new InvalidOperationException("Inactive LevelSelector fixture must not run Awake before its lazy view access.");

                adapter.IconPrefab = expectedPrefab;
                if (controller.IconPrefab != expectedPrefab)
                    throw new InvalidOperationException("LevelSelector must lazily read the adapter IconPrefab before Awake.");

                controller.IconPrefab = null;
                if (adapter.IconPrefab != null)
                    throw new InvalidOperationException("LevelSelector compatibility setter must update the adapter-owned IconPrefab.");

                controller.IconPrefab = expectedPrefab;
                if (adapter.IconPrefab != expectedPrefab)
                    throw new InvalidOperationException("LevelSelector compatibility setter did not restore the original prefab reference.");
                if (LevelSelector.Instance != previousInstance)
                    throw new InvalidOperationException("Inactive LevelSelector fixture must remain before Awake throughout lazy view access.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                LevelSelector.Instance = previousInstance;
            }
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("GameplayUI was not reopened for LevelSelector validation.");
            GameObject canvas = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Canvas");
            Transform root = canvas != null ? canvas.transform.Find("LevelSelect") : null;
            LevelSelector controller = root != null ? root.GetComponent<LevelSelector>() : null;
            LevelSelectorPresentationAdapter[] adapters = root != null
                ? root.GetComponents<LevelSelectorPresentationAdapter>() : Array.Empty<LevelSelectorPresentationAdapter>();
            ILevelSelectorPresentation[] providers = root != null
                ? root.GetComponents<MonoBehaviour>().OfType<ILevelSelectorPresentation>().ToArray() : Array.Empty<ILevelSelectorPresentation>();
            if (root == null || controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(root.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("LevelSelect does not have exactly one same-object presentation adapter with preserved identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            for (int i = 0; i < Fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(Fields[i]);
                if (property == null || property.objectReferenceValue == null || LocalId(property.objectReferenceValue) != TargetIds[i])
                    throw new InvalidOperationException("LevelSelector adapter binding " + Fields[i] + " no longer targets its original component.");
            }
            SerializedProperty iconPrefab = serialized.FindProperty("iconPrefab");
            GameObject expectedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(IconPrefabPath);
            string prefabGuid;
            long prefabLocalId;
            if (iconPrefab == null || iconPrefab.objectReferenceValue != expectedPrefab || expectedPrefab == null ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(expectedPrefab, out prefabGuid, out prefabLocalId) ||
                prefabGuid != IconPrefabGuid || prefabLocalId != IconPrefabLocalId)
                throw new InvalidOperationException("LevelSelector adapter iconPrefab no longer targets the original MapInfoIcon prefab asset.");
            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in new[] { "Title", "WeatherContent", "PassNumContent", "PassTimeContent", "Difficulty", "IconGroup", "AdvcBtn", "MiniGBtn", "PuzzBtn", "IconPrefab" })
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("LevelSelector scene still serializes legacy presentation field " + field + ".");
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
