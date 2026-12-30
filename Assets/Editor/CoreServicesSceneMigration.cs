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
    public static class CoreServicesSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string CoreServicesScenePath = "Assets/Scenes/CoreServices.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";

        [MenuItem("Tools/PvZ/Migrations/Extract Core Services Scene")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene coreServicesScene = GetOrCreateCoreServicesScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, coreServicesScene, "AudioManager");

                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(coreServicesScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after extracting AudioManager.");
                if (!EditorSceneManager.SaveScene(coreServicesScene))
                    throw new InvalidOperationException("Could not save CoreServices.unity.");

                EnsureBuildSettingsEntry();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] CoreServicesSceneMigration.RunBatch: PASS");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            Scene coreServicesScene = GetOrOpenScene(CoreServicesScenePath);
            GameObject audioRoot = FindRoot(coreServicesScene, "AudioManager");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "AudioManager"))
                throw new InvalidOperationException("AudioManager must be absent from level0 after extraction.");
            if (coreServicesScene.GetRootGameObjects().Length != 2)
                throw new InvalidOperationException("CoreServices must own AudioManager and the shared NormalSprite catalog facade.");

            AudioManager audioManager = audioRoot.GetComponent<AudioManager>();
            if (!audioRoot.activeSelf || audioManager == null || !audioManager.enabled || audioRoot.GetComponent<AudioSource>() == null)
                throw new InvalidOperationException("CoreServices must contain one active AudioManager with its root AudioSource.");

            AudioSource[] ownedSources =
            {
                audioManager.windAudio,
                audioManager.windAudio2,
                audioManager.weatherAudio,
                audioManager.weatherAudio2
            };
            if (ownedSources.Any(source => source == null || source.transform.root != audioRoot.transform))
                throw new InvalidOperationException("AudioManager must retain its four serialized wind/weather AudioSource children.");

            if (GetComponentsInScene<AudioManager>(coreServicesScene).Length != 1)
                throw new InvalidOperationException("CoreServices must contain exactly one AudioManager component.");

            GameObject normalSpriteRoot = FindRoot(coreServicesScene, "NormalSprite");
            NormalSprite normalSprite = normalSpriteRoot.GetComponent<NormalSprite>();
            if (!normalSpriteRoot.activeSelf || normalSpriteRoot.transform.childCount != 0 ||
                normalSprite == null || !normalSprite.enabled || normalSprite.Catalog == null ||
                GetComponentsInScene<NormalSprite>(coreServicesScene).Length != 1)
                throw new InvalidOperationException("CoreServices must own one active, independent NormalSprite facade with its catalog assigned.");

            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            RequireRuntimeProperty(typeof(UIManager), "audioManager", typeof(AudioManager), instanceFlags);
            RequireRuntimeProperty(typeof(SkyManager), "WeatherAudio", typeof(ISkyWeatherAudioCommands), instanceFlags);
            if (typeof(UIManager).GetField("audioManager", instanceFlags) != null ||
                typeof(SkyManager).GetField("weatherAudioCommandsComponent", instanceFlags) != null)
                throw new InvalidOperationException("UIManager and SkyManager must resolve AudioManager through runtime properties, without serialized scene references.");

            const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
            if (typeof(AudioManager).GetMethod("ResetInstance", staticFlags) == null ||
                typeof(AudioManager).GetMethod("OnDestroy", instanceFlags) == null)
                throw new InvalidOperationException("AudioManager must reset and clear its singleton by identity across play sessions and destruction.");

            ValidateBootstrapAndBuildSettings();
            Debug.Log("[PvZ Audit] CoreServicesSceneMigration: PASS");
        }

        private static void RequireRuntimeProperty(Type type, string name, Type propertyType, BindingFlags flags)
        {
            PropertyInfo property = type.GetProperty(name, flags);
            if (property == null || property.PropertyType != propertyType)
                throw new InvalidOperationException(type.Name + "." + name + " must resolve the CoreServices runtime provider.");
        }

        private static void ValidateBootstrapAndBuildSettings()
        {
            string bootstrap = File.ReadAllText(BootstrapPath);
            if (!bootstrap.Contains("CoreServicesSceneName = \"CoreServices\"") ||
                !bootstrap.Contains("EnsureRequiredSceneLoaded(CoreServicesSceneName") ||
                !bootstrap.Contains("coreServices.IsValid() && coreServices.isLoaded"))
                throw new InvalidOperationException("FrontendCatalogSceneBootstrap must load CoreServices before the other required scenes and include it in readiness.");

            EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == CoreServicesScenePath);
            if (entry == null || !entry.enabled)
                throw new InvalidOperationException("CoreServices must be enabled in Build Settings for additive loading.");
        }

        private static void EnsureBuildSettingsEntry()
        {
            string guid = AssetDatabase.AssetPathToGUID(CoreServicesScenePath);
            if (string.IsNullOrEmpty(guid))
                throw new InvalidOperationException("CoreServices scene GUID is missing after saving the scene.");

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Any(scene => scene.path == CoreServicesScenePath))
                return;

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
            Array.Copy(scenes, updated, scenes.Length);
            updated[scenes.Length] = new EditorBuildSettingsScene(CoreServicesScenePath, true);
            EditorBuildSettings.scenes = updated;
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException(rootName + " exists in both level0 and CoreServices.");
            if (sourceRoot == null && destinationRoot != null)
                return;
            if (sourceRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " in either scene.");

            SceneManager.MoveGameObjectToScene(sourceRoot, destination);
            EditorUtility.SetDirty(sourceRoot);
        }

        private static Scene GetOrCreateCoreServicesScene()
        {
            Scene existing = SceneManager.GetSceneByPath(CoreServicesScenePath);
            if (existing.IsValid() && existing.isLoaded)
                return existing;

            if (File.Exists(CoreServicesScenePath))
                return EditorSceneManager.OpenScene(CoreServicesScenePath, OpenSceneMode.Additive);

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !string.IsNullOrEmpty(activeScene.path) || activeScene.GetRootGameObjects().Length != 0)
                throw new InvalidOperationException("Cannot create CoreServices while the active untitled scene contains unsaved objects.");

            if (!EditorSceneManager.SaveScene(activeScene, CoreServicesScenePath))
                throw new InvalidOperationException("Could not create CoreServices.unity.");
            AssetDatabase.Refresh();
            return SceneManager.GetSceneByPath(CoreServicesScenePath);
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene existing = SceneManager.GetSceneByPath(path);
            if (existing.IsValid() && existing.isLoaded)
                return existing;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject root = FindRootOptional(scene, rootName);
            if (root == null)
                throw new InvalidOperationException("Could not find root " + rootName + " in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string rootName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
        }

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>()
                .Where(component => component != null && component.gameObject.scene == scene)
                .ToArray();
        }
    }
}
