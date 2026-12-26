using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Moves the global Light2D owner into its own additive scene and validates
    /// the runtime capability used by gameplay and settings.
    /// </summary>
    public static class WorldLightingSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string WorldLightingScenePath = "Assets/Scenes/WorldLighting.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";
        private const string MapBasePath = "Assets/Scripts/01_Gameplay/World/MapBase.cs";
        private const string SkyManagerPath = "Assets/Scripts/01_Gameplay/World/SkyManager.cs";

        [MenuItem("Tools/PvZ/Migrations/Extract World Lighting Scene")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene worldLightingScene = GetOrCreateWorldLightingScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, worldLightingScene, "GobalLight");
                MoveRoot(gameplayScene, worldLightingScene, "Lightning");
                MoveRoot(gameplayScene, worldLightingScene, "Global Volume");
                EnsurePresentationAdapter(worldLightingScene);

                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(worldLightingScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after extracting WorldLighting roots.");
                if (!EditorSceneManager.SaveScene(worldLightingScene))
                    throw new InvalidOperationException("Could not save WorldLighting.unity.");

                EnsureBuildSettingsEntry();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] WorldLightingSceneMigration.RunBatch: PASS");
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
            Scene worldLightingScene = GetOrOpenScene(WorldLightingScenePath);
            GameObject lightingRoot = FindRoot(worldLightingScene, "GobalLight");
            GameObject lightningRoot = FindRoot(worldLightingScene, "Lightning");
            GameObject volumeRoot = FindRoot(worldLightingScene, "Global Volume");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "GobalLight"))
                throw new InvalidOperationException("GobalLight must be absent from level0 after extraction.");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "Lightning"))
                throw new InvalidOperationException("Lightning must be absent from level0 after extraction.");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "Global Volume"))
                throw new InvalidOperationException("Global Volume must be absent from level0 after extraction.");

            GobalLight globalLight = lightingRoot.GetComponent<GobalLight>();
            Light2D light2D = lightingRoot.GetComponent<Light2D>();
            if (!lightingRoot.activeSelf || globalLight == null || light2D == null ||
                globalLight.gobalLight != light2D || globalLight.gobalLight.gameObject != lightingRoot ||
                !(globalLight is IGlobalLightContext) || light2D.lightType != Light2D.LightType.Global)
            {
                throw new InvalidOperationException("WorldLighting must preserve the active GobalLight root, its internal Light2D binding, and a Global (not Point) Light2D that illuminates the gameplay sorting layers.");
            }

            Lightning lightning = lightningRoot.GetComponent<Lightning>();
            WorldLightingPresentationAdapter presentationAdapter = lightingRoot.GetComponent<WorldLightingPresentationAdapter>();
            if (lightning == null || lightningRoot.activeSelf || !lightning.enabled ||
                lightning.MainLightning == null || lightning.SubLightning == null ||
                lightning.MainSpotLight == null || lightning.AllLight == null ||
                lightning.MainLightning.gameObject.scene != worldLightingScene ||
                lightning.SubLightning.gameObject.scene != worldLightingScene ||
                lightning.MainSpotLight.scene != worldLightingScene ||
                lightning.AllLight.scene != worldLightingScene ||
                presentationAdapter == null || presentationAdapter.Lightning != lightning)
            {
                throw new InvalidOperationException("WorldLighting must preserve the inactive Lightning root, all child references and its active-scene presentation adapter.");
            }

            Volume globalVolume = volumeRoot.GetComponent<Volume>();
            if (!volumeRoot.activeSelf || globalVolume == null || !globalVolume.isGlobal ||
                globalVolume.sharedProfile == null || !Mathf.Approximately(globalVolume.weight, 1f) ||
                !Mathf.Approximately(globalVolume.priority, 0f))
            {
                throw new InvalidOperationException("WorldLighting must preserve the active global Volume and its profile/weight/priority.");
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            if (typeof(MapBase).GetField("gobalLight", flags) != null)
                throw new InvalidOperationException("MapBase must resolve global lighting through GlobalLightContextRegistry.");
            if (typeof(SkyManager).GetField("lightning", flags) != null ||
                typeof(SkyManager).GetProperty("lightning", flags) == null)
            {
                throw new InvalidOperationException("SkyManager must expose Lightning through the runtime presentation registry, without a serialized field.");
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string mapBasePath = Path.Combine(projectRoot, MapBasePath.Replace('/', Path.DirectorySeparatorChar));
            string mapBaseSource = File.ReadAllText(mapBasePath);
            if (!mapBaseSource.Contains("GlobalLightContextRegistry.Current") ||
                !mapBaseSource.Contains("globalLightContext.HasLight") ||
                !mapBaseSource.Contains("MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay())"))
            {
                throw new InvalidOperationException("MapBase.LightOpenClose must pass the registered global-light capability to MapLightPresenter.");
            }

            string skyManagerPath = Path.Combine(projectRoot, SkyManagerPath.Replace('/', Path.DirectorySeparatorChar));
            string skyManagerSource = File.ReadAllText(skyManagerPath);
            if (!skyManagerSource.Contains("WorldLightingPresentationRegistry.Current?.Lightning"))
                throw new InvalidOperationException("SkyManager must resolve Lightning through WorldLightingPresentationRegistry.");

            ValidateBootstrapAndBuildSettings(projectRoot);
            ValidatePresentationRegistryLifecycle();
            Debug.Log("[PvZ Audit] WorldLightingSceneMigration: PASS");
        }

        private static void EnsurePresentationAdapter(Scene worldLightingScene)
        {
            GameObject lightingRoot = FindRoot(worldLightingScene, "GobalLight");
            Lightning lightning = FindRoot(worldLightingScene, "Lightning").GetComponent<Lightning>();
            if (lightning == null)
                throw new InvalidOperationException("WorldLighting Lightning root has no Lightning component.");

            WorldLightingPresentationAdapter adapter = lightingRoot.GetComponent<WorldLightingPresentationAdapter>();
            if (adapter == null)
                adapter = lightingRoot.AddComponent<WorldLightingPresentationAdapter>();

            SerializedObject serializedAdapter = new SerializedObject(adapter);
            SerializedProperty lightningProperty = serializedAdapter.FindProperty("lightning");
            if (lightningProperty == null)
                throw new InvalidOperationException("WorldLightingPresentationAdapter is missing its Lightning field.");
            lightningProperty.objectReferenceValue = lightning;
            serializedAdapter.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adapter);
        }

        private static void ValidatePresentationRegistryLifecycle()
        {
            IWorldLightingPresentation previous = WorldLightingPresentationRegistry.Current;
            FakeWorldLightingPresentation first = new FakeWorldLightingPresentation();
            FakeWorldLightingPresentation second = new FakeWorldLightingPresentation();
            try
            {
                WorldLightingPresentationRegistry.Register(first);
                WorldLightingPresentationRegistry.Register(second);
                WorldLightingPresentationRegistry.Unregister(first);
                if (!ReferenceEquals(WorldLightingPresentationRegistry.Current, second))
                    throw new InvalidOperationException("WorldLightingPresentationRegistry cleared a newer provider when an older provider unregistered.");
                WorldLightingPresentationRegistry.Unregister(second);
                if (WorldLightingPresentationRegistry.Current != null)
                    throw new InvalidOperationException("WorldLightingPresentationRegistry did not clear its current provider.");
            }
            finally
            {
                if (previous != null)
                    WorldLightingPresentationRegistry.Register(previous);
            }
        }

        private static void ValidateBootstrapAndBuildSettings(string projectRoot)
        {
            string bootstrapPath = Path.Combine(projectRoot, BootstrapPath.Replace('/', Path.DirectorySeparatorChar));
            string bootstrap = File.ReadAllText(bootstrapPath);
            if (!bootstrap.Contains("WorldLightingSceneName") ||
                !bootstrap.Contains("EnsureRequiredSceneLoaded(WorldLightingSceneName)") ||
                !bootstrap.Contains("worldLighting.IsValid() && worldLighting.isLoaded"))
            {
                throw new InvalidOperationException("FrontendCatalogSceneBootstrap must wait for WorldLighting before profile startup.");
            }

            EditorBuildSettingsScene lightingBuildScene = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == WorldLightingScenePath);
            if (lightingBuildScene == null || !lightingBuildScene.enabled)
                throw new InvalidOperationException("WorldLighting.unity must be enabled in Build Settings.");
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException("Duplicate " + rootName + " root exists in level0 and WorldLighting.");
            if (sourceRoot == null && destinationRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " root in either scene.");
            if (sourceRoot != null)
                SceneManager.MoveGameObjectToScene(sourceRoot, destination);
        }

        private static void EnsureBuildSettingsEntry()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            EditorBuildSettingsScene existing = scenes.FirstOrDefault(scene => scene.path == WorldLightingScenePath);
            if (existing != null)
            {
                existing.enabled = true;
                EditorBuildSettings.scenes = scenes;
                return;
            }

            EditorBuildSettings.scenes = scenes
                .Concat(new[] { new EditorBuildSettingsScene(WorldLightingScenePath, true) })
                .ToArray();
        }

        private static Scene GetOrCreateWorldLightingScene()
        {
            Scene existing = SceneManager.GetSceneByPath(WorldLightingScenePath);
            if (existing.IsValid() && existing.isLoaded)
                return existing;

            if (File.Exists(Path.GetFullPath(WorldLightingScenePath)))
                return EditorSceneManager.OpenScene(WorldLightingScenePath, OpenSceneMode.Additive);

            Scene activeScene = SceneManager.GetActiveScene();
            NewSceneMode mode = NewSceneMode.Additive;
            if (activeScene.IsValid() && string.IsNullOrEmpty(activeScene.path))
            {
                if (activeScene.GetRootGameObjects().Length != 0)
                    throw new InvalidOperationException("Refusing to replace an unsaved scene that contains objects.");
                mode = NewSceneMode.Single;
            }

            Scene created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            if (!EditorSceneManager.SaveScene(created, WorldLightingScenePath))
                throw new InvalidOperationException("Could not create WorldLighting.unity.");
            return created;
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded)
                return scene;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject root = FindRootOptional(scene, rootName);
            if (root == null)
                throw new InvalidOperationException("Missing " + rootName + " root in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string rootName)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
        }

        private sealed class FakeWorldLightingPresentation : IWorldLightingPresentation
        {
            public Lightning Lightning => null;
        }
    }
}
