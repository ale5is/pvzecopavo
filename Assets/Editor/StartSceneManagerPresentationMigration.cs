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
    public static class StartSceneManagerPresentationMigration
    {
        private const string ScenePath = "Assets/Scenes/FrontendCatalog.unity";
        private const string AdapterGuid = "3a55c5a50d4841dcb7ad7b572ff4a85f";
        private const long GameObjectId = 1357;
        private const long ControllerId = 6182;
        private const long AdapterId = 1965799001;
        private const long ChangeUserId = 5893;
        private const long ChangeUserNameTextId = 2308;
        private static readonly string[] Fields =
        {
            "backLeft", "backCenter", "backRight", "almanacTransform", "storeTransform", "adventureText"
        };
        private static readonly long[] TargetIds = { 2291, 2285, 2276, 1867, 1751, 2303 };
        private static readonly string[] LegacyFields =
        {
            "BackLeft", "BackCenter", "BackRight", "AlmanacTransform", "StoreTransform", "adventureText"
        };

        public static void ValidateCurrentProject()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (string field in LegacyFields)
                if (typeof(StartSceneManager).GetField(field, flags) != null)
                    throw new InvalidOperationException("StartSceneManager still owns serialized view field " + field + ".");
            if (typeof(StartSceneManager).GetField("view", flags)?.FieldType != typeof(IStartSceneManagerView) ||
                !typeof(IStartSceneManagerView).IsAssignableFrom(typeof(StartSceneManagerPresentationAdapter)) ||
                typeof(StartSceneManager).GetField("Instance", BindingFlags.Public | BindingFlags.Static) == null)
                throw new InvalidOperationException("StartSceneManager view contract or singleton ownership changed.");
            FieldInfo changeUser = typeof(StartSceneManager).GetField("changeUser", BindingFlags.Instance | BindingFlags.Public);
            if (changeUser == null || changeUser.FieldType != typeof(ChangeUser))
                throw new InvalidOperationException("StartSceneManager must retain its public ChangeUser compatibility field.");
            foreach (string method in new[] { "LoadStartScence", "SetAdventureLevelText", "GoEndLess" })
                if (typeof(StartSceneManager).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                    .All(candidate => candidate.Name != method))
                    throw new InvalidOperationException("StartSceneManager public compatibility method disappeared: " + method + ".");

            string gameManagerSource = File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                File.ReadAllText("Assets/Scripts/00_Core/GameManager.Profile.cs");
            string editUserSource = File.ReadAllText("Assets/Scripts/00_Core/EditUser.cs");
            string levelSelectorSource = File.ReadAllText("Assets/Scripts/05_UI/LevelSelector.cs");
            if (!gameManagerSource.Contains("StartSceneManager.Instance.changeUser.NameText.text") ||
                !editUserSource.Contains("StartSceneManager.Instance.changeUser.NameText.text") ||
                !levelSelectorSource.Contains("StartSceneManager.Instance.SetAdventureLevelText"))
                throw new InvalidOperationException("StartSceneManager compatibility consumers changed during view extraction.");

            ValidateCompatibilityFixture();

            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasActive = wasLoaded && previous == scene;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("FrontendCatalog has unsaved changes; refusing to close it for StartSceneManager validation.");
            if (!wasLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Scene anchor = default(Scene);
            try
            {
                ValidateScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("StartSceneManager validation dirtied FrontendCatalog; refusing to serialize unrelated scene data.");
                if (SceneManager.sceneCount <= 1)
                    anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.CloseScene(scene, true))
                    throw new IOException("Could not close FrontendCatalog before StartSceneManager disk-reopen validation.");
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ValidateScene(scene);
                if (scene.isDirty)
                    throw new InvalidOperationException("StartSceneManager disk-reopen validation dirtied FrontendCatalog.");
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
            Debug.Log("[StartSceneManagerPresentationMigration] PASS: six visual bindings moved to the same-object adapter; ChangeUser compatibility and scene reopen preserved.");
        }

        private static void ValidateCompatibilityFixture()
        {
            StartSceneManager previousInstance = StartSceneManager.Instance;
            GameObject owner = new GameObject("StartSceneManager view fixture");
            owner.SetActive(false);
            try
            {
                StartSceneManagerPresentationAdapter adapter = owner.AddComponent<StartSceneManagerPresentationAdapter>();
                StartSceneManager controller = owner.AddComponent<StartSceneManager>();
                GameObject textObject = new GameObject("Adventure text fixture");
                textObject.transform.SetParent(owner.transform, false);
                TextMesh text = textObject.AddComponent<TextMesh>();
                SerializedObject serialized = new SerializedObject(adapter);
                serialized.FindProperty("adventureText").objectReferenceValue = text;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                owner.SetActive(true);
                MethodInfo awake = typeof(StartSceneManager).GetMethod(
                    "Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                if (awake == null)
                    throw new InvalidOperationException("StartSceneManager Awake method is unavailable for its compatibility fixture.");
                awake.Invoke(controller, null);
                FieldInfo viewField = typeof(StartSceneManager).GetField(
                    "view", BindingFlags.Instance | BindingFlags.NonPublic);
                if (StartSceneManager.Instance != controller || viewField == null ||
                    !ReferenceEquals(viewField.GetValue(controller), adapter))
                    throw new InvalidOperationException("StartSceneManager did not resolve its unique same-object view adapter in Awake.");
                controller.SetAdventureLevelText("Adapter fixture");
                if (text.text != "Adapter fixture")
                    throw new InvalidOperationException("StartSceneManager did not forward adventure text to the adapter.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                StartSceneManager.Instance = previousInstance;
            }
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("FrontendCatalog was not reopened for StartSceneManager validation.");
            StartSceneManager controller = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<StartSceneManager>(true))
                .SingleOrDefault(item => item.gameObject.scene == scene);
            StartSceneManagerPresentationAdapter[] adapters = controller != null
                ? controller.GetComponents<StartSceneManagerPresentationAdapter>()
                : Array.Empty<StartSceneManagerPresentationAdapter>();
            IStartSceneManagerView[] providers = controller != null
                ? controller.GetComponents<MonoBehaviour>().OfType<IStartSceneManagerView>().ToArray()
                : Array.Empty<IStartSceneManagerView>();
            if (controller == null || adapters.Length != 1 || providers.Length != 1 ||
                LocalId(controller.gameObject) != GameObjectId || LocalId(controller) != ControllerId ||
                LocalId(adapters[0]) != AdapterId || !ReferenceEquals(providers[0], adapters[0]))
                throw new InvalidOperationException("StartScenes does not have exactly one same-object view adapter with preserved component identities.");

            SerializedObject serialized = new SerializedObject(adapters[0]);
            for (int i = 0; i < Fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(Fields[i]);
                if (property == null || property.objectReferenceValue == null ||
                    LocalId(property.objectReferenceValue) != TargetIds[i])
                    throw new InvalidOperationException("StartSceneManager adapter binding " + Fields[i] + " no longer targets its original object.");
            }

            SerializedObject legacy = new SerializedObject(controller);
            foreach (string field in LegacyFields)
                if (legacy.FindProperty(field) != null)
                    throw new InvalidOperationException("StartScenes still serializes legacy visual field " + field + ".");
            SerializedProperty changeUser = legacy.FindProperty("changeUser");
            if (changeUser == null || changeUser.objectReferenceValue == null ||
                LocalId(changeUser.objectReferenceValue) != ChangeUserId)
                throw new InvalidOperationException("StartSceneManager ChangeUser binding was not preserved.");
            SerializedObject changeUserSerialized = new SerializedObject(changeUser.objectReferenceValue);
            SerializedProperty nameText = changeUserSerialized.FindProperty("NameText");
            if (nameText == null || nameText.objectReferenceValue == null ||
                LocalId(nameText.objectReferenceValue) != ChangeUserNameTextId)
                throw new InvalidOperationException("StartSceneManager ChangeUser.NameText binding was not preserved.");
            string adapterPath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(adapters[0]));
            if (AssetDatabase.AssetPathToGUID(adapterPath) != AdapterGuid)
                throw new InvalidOperationException("StartSceneManager adapter script GUID changed.");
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
