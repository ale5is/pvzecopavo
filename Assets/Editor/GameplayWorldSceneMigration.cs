using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class GameplayWorldSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string GameplayWorldScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string GameplayEffectsScenePath = "Assets/Scenes/GameplayEffects.unity";
        private const string BlockSpriteAssetPath = "Assets/Sprite/BlockSprite.asset";

        [MenuItem("Tools/PvZ/Migrations/Create GameplayWorld And Move BlockSprite")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            Scene gameplayWorldScene = SceneManager.GetSceneByPath(GameplayWorldScenePath);
            try
            {
                if (!SceneManager.SetActiveScene(gameplayScene))
                    throw new InvalidOperationException("Could not make the saved level0 scene active before creating GameplayWorld.");
                CloseEmptyUntitledScenes();

                bool createScene = !gameplayWorldScene.IsValid() || !gameplayWorldScene.isLoaded;
                if (createScene && !AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayWorldScenePath))
                    gameplayWorldScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                else if (createScene)
                    gameplayWorldScene = EditorSceneManager.OpenScene(GameplayWorldScenePath, OpenSceneMode.Additive);

                MoveRoot(gameplayScene, gameplayWorldScene, "BlockSprite");

                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(gameplayWorldScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after moving BlockSprite to GameplayWorld.");

                bool saved = createScene
                    ? EditorSceneManager.SaveScene(gameplayWorldScene, GameplayWorldScenePath)
                    : EditorSceneManager.SaveScene(gameplayWorldScene);
                if (!saved)
                    throw new InvalidOperationException("Could not save GameplayWorld after moving BlockSprite.");

                AssetDatabase.Refresh();
                EnsureBuildSettingsScene();
                AssetDatabase.SaveAssets();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] GameplayWorldSceneMigration.RunBatch: PASS");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
                else if (gameplayScene.IsValid() && gameplayScene.isLoaded)
                    SceneManager.SetActiveScene(gameplayScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            Scene gameplayWorldScene = GetOrOpenScene(GameplayWorldScenePath);
            GameObject blockRoot = FindRoot(gameplayWorldScene, "BlockSprite");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "BlockSprite"))
                throw new InvalidOperationException("BlockSprite must be absent from level0 after moving into GameplayWorld.");

            GameObject[] roots = gameplayWorldScene.GetRootGameObjects();
            if (!roots.Contains(blockRoot) || roots.Any(root => root.name != "BlockSprite" && root.name != "Managers" &&
                root.name != "GlobalEffectStateService" && root.name != "PlayerManager") ||
                roots.Select(root => root.name).Distinct().Count() != roots.Length ||
                !blockRoot.activeSelf || blockRoot.transform.childCount != 0 || blockRoot.GetComponents<Component>().Length != 2)
            {
                throw new InvalidOperationException("GameplayWorld may own BlockSprite, Managers, GlobalEffectStateService and PlayerManager roots; BlockSprite must remain active and independent.");
            }

            SpriteRenderer renderer = blockRoot.GetComponent<SpriteRenderer>();
            if (renderer == null || !renderer.enabled ||
                AssetDatabase.GetAssetPath(renderer.sprite) != BlockSpriteAssetPath)
            {
                throw new InvalidOperationException("BlockSprite must preserve its enabled SpriteRenderer and BlockSprite asset.");
            }

            string scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
            string[] runtimeScripts = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            if (runtimeScripts.Any(path => File.ReadAllText(path).Contains("BlockSprite")))
                throw new InvalidOperationException("BlockSprite must have no direct runtime code callers before scene extraction.");

            if (Vector3.Distance(blockRoot.transform.localPosition, new Vector3(-43.5742f, -9.5647f, 1f)) > 0.0001f ||
                Vector3.Distance(blockRoot.transform.localScale, new Vector3(10f, 8.601f, 1f)) > 0.0001f)
            {
                throw new InvalidOperationException("BlockSprite must preserve its original world position and scale.");
            }

            EditorBuildSettingsScene buildEntry = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == GameplayWorldScenePath);
            if (buildEntry == null || !buildEntry.enabled)
                throw new InvalidOperationException("GameplayWorld must be enabled in Build Settings.");

            EditorBuildSettingsScene effectsEntry = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == GameplayEffectsScenePath);
            if (effectsEntry == null || !effectsEntry.enabled)
                throw new InvalidOperationException("GameplayEffects must be enabled in Build Settings.");

            string bootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";
            string bootstrap = System.IO.File.ReadAllText(bootstrapPath);
            int worldRuntimeLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(WorldRuntimeSceneName", StringComparison.Ordinal);
            int gameplayWorldLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayWorldSceneName", StringComparison.Ordinal);
            int gameplayEffectsLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayEffectsSceneName", StringComparison.Ordinal);
            int cameraPresentationLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CameraPresentationSceneName", StringComparison.Ordinal);
            int catalogLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CatalogSceneName)", StringComparison.Ordinal);
            if (worldRuntimeLoad < 0 || gameplayWorldLoad <= worldRuntimeLoad || gameplayEffectsLoad <= gameplayWorldLoad ||
                cameraPresentationLoad <= gameplayEffectsLoad || catalogLoad <= cameraPresentationLoad ||
                !bootstrap.Contains("gameplayWorld.IsValid() && gameplayWorld.isLoaded") ||
                !bootstrap.Contains("gameplayEffects.IsValid() && gameplayEffects.isLoaded") ||
                !bootstrap.Contains("scene.name == GameplayWorldSceneName"))
            {
                throw new InvalidOperationException("GameplayWorld and GameplayEffects must load after WorldRuntime and before CameraPresentation/FrontendCatalog, and participate in the readiness/unload gate.");
            }

            string gameManager = System.IO.File.ReadAllText("Assets/Scripts/00_Core/GameManager.cs") +
                System.IO.File.ReadAllText("Assets/Scripts/00_Core/GameManager.Startup.cs");
            if (!gameManager.Contains("while (FrontendCatalogSceneBootstrap.IsRequired") ||
                !gameManager.Contains("!FrontendCatalogSceneBootstrap.IsReady"))
                throw new InvalidOperationException("GameManager startup must wait for the expanded required-scene readiness barrier.");

            EditorBuildSettingsScene bootEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == "Assets/Scenes/Boot.unity");
            if (bootEntry == null || !bootEntry.enabled || EditorBuildSettings.scenes.Length == 0 ||
                EditorBuildSettings.scenes[0].path != "Assets/Scenes/Boot.unity")
            {
                throw new InvalidOperationException("Boot must remain the first enabled Build Settings scene.");
            }

            Debug.Log("[PvZ Audit] GameplayWorldSceneMigration: PASS");
        }

        private static void EnsureBuildSettingsScene()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            int index = Array.FindIndex(scenes, scene => scene.path == GameplayWorldScenePath);
            if (index < 0)
            {
                scenes = scenes.Concat(new[] { new EditorBuildSettingsScene(GameplayWorldScenePath, true) }).ToArray();
            }
            else if (!scenes[index].enabled)
            {
                scenes[index] = new EditorBuildSettingsScene(GameplayWorldScenePath, true);
            }

            EditorBuildSettings.scenes = scenes;
        }

        private static void CloseEmptyUntitledScenes()
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded || !string.IsNullOrEmpty(scene.path))
                    continue;

                if (scene.rootCount != 0)
                    throw new InvalidOperationException("Save the open untitled scene before creating GameplayWorld; it contains scene objects.");

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException(rootName + " exists in both level0 and GameplayWorld.");
            if (sourceRoot == null && destinationRoot != null)
                return;
            if (sourceRoot == null)
                throw new InvalidOperationException("Could not find " + rootName + " in either scene.");

            SceneManager.MoveGameObjectToScene(sourceRoot, destination);
            EditorUtility.SetDirty(sourceRoot);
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
    }
}
