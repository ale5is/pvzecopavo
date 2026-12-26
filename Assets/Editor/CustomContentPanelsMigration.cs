using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    public static class CustomContentPanelsMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string LevelScenePath = "Assets/Scenes/level0.unity";
        private const string FrontendScenePath = "Assets/Scenes/FrontendCatalog.unity";

        [MenuItem("Tools/PvZ/Migrations/Bind Custom Content Panels Adapter")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath, out bool closeAfterValidation);
            try
            {
                GameObject canvasRoot = FindRoot(gameplayScene, "Canvas");
                CustomContentPanelsAdapter adapter = canvasRoot.GetComponent<CustomContentPanelsAdapter>();
                if (adapter == null)
                    adapter = canvasRoot.AddComponent<CustomContentPanelsAdapter>();

                EditorUtility.SetDirty(adapter);
                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.SaveScene(gameplayScene);
                ValidateCanvasAdapter(gameplayScene, adapter);
                Debug.Log("[PvZ Audit] CustomContentPanelsMigration.RunBatch: PASS");
            }
            finally
            {
                if (closeAfterValidation && gameplayScene.IsValid() && gameplayScene.isLoaded)
                    EditorSceneManager.CloseScene(gameplayScene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath, out bool closeGameplayAfterValidation);
            Scene levelScene = GetOrOpenScene(LevelScenePath, out bool closeLevelAfterValidation);
            Scene frontendScene = GetOrOpenScene(FrontendScenePath, out bool closeFrontendAfterValidation);
            try
            {
                GameObject canvasRoot = FindRoot(gameplayScene, "Canvas");
                CustomContentPanelsAdapter adapter = canvasRoot.GetComponent<CustomContentPanelsAdapter>();
                if (adapter == null)
                    throw new InvalidOperationException("Canvas is missing CustomContentPanelsAdapter.");
                ValidateCanvasAdapter(gameplayScene, adapter);

                CustomScence[] gameplayCustomScenes = GetComponentsInScene<CustomScence>(gameplayScene);
                CustomScence[] levelCustomScenes = GetComponentsInScene<CustomScence>(levelScene);
                CustomScence[] frontendCustomScenes = GetComponentsInScene<CustomScence>(frontendScene);
                if (gameplayCustomScenes.Length != 0 || levelCustomScenes.Length != 0 || frontendCustomScenes.Length != 1)
                    throw new InvalidOperationException("Expected exactly one CustomScence component in FrontendCatalog and none in GameplayUI or level0.");

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type customSceneType = typeof(CustomScence);
                if (customSceneType.GetField("mapPanel", flags) != null ||
                    customSceneType.GetField("levelPanel", flags) != null ||
                    customSceneType.GetProperty("mapPanel", flags) == null ||
                    customSceneType.GetProperty("levelPanel", flags) == null)
                {
                    throw new InvalidOperationException("CustomScence must expose mapPanel/levelPanel through the presentation registry, not serialized fields.");
                }

                ValidateRegistryOwnership();
                Debug.Log("[PvZ Audit] CustomContentPanelsMigration: PASS");
            }
            finally
            {
                if (closeFrontendAfterValidation && frontendScene.IsValid() && frontendScene.isLoaded)
                    EditorSceneManager.CloseScene(frontendScene, true);
                if (closeLevelAfterValidation && levelScene.IsValid() && levelScene.isLoaded)
                    EditorSceneManager.CloseScene(levelScene, true);
                if (closeGameplayAfterValidation && gameplayScene.IsValid() && gameplayScene.isLoaded)
                    EditorSceneManager.CloseScene(gameplayScene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        private static void ValidateCanvasAdapter(Scene scene, CustomContentPanelsAdapter adapter)
        {
            GameObject canvasRoot = FindRoot(scene, "Canvas");
            if (adapter == null || adapter.gameObject != canvasRoot)
                throw new InvalidOperationException("CustomContentPanelsAdapter must be attached to the Canvas root.");

            CustomMapPanel[] mapPanels = canvasRoot.GetComponentsInChildren<CustomMapPanel>(true);
            CustomLevelPanel[] levelPanels = canvasRoot.GetComponentsInChildren<CustomLevelPanel>(true);
            if (mapPanels.Length != 1 || levelPanels.Length != 1 ||
                adapter.MapPanel != mapPanels[0] || adapter.LevelPanel != levelPanels[0])
            {
                throw new InvalidOperationException("Canvas must contain exactly one correctly resolved CustomMapPanel and CustomLevelPanel.");
            }
        }

        private static void ValidateRegistryOwnership()
        {
            ICustomContentPanels previous = CustomContentPanelRegistry.Current;
            FakePanels first = new FakePanels();
            FakePanels second = new FakePanels();
            try
            {
                CustomContentPanelRegistry.Unregister(previous);
                CustomContentPanelRegistry.Register(first);
                if (!ReferenceEquals(CustomContentPanelRegistry.Current, first))
                    throw new InvalidOperationException("Custom content panel provider did not register.");

                CustomContentPanelRegistry.Register(second);
                CustomContentPanelRegistry.Unregister(first);
                if (!ReferenceEquals(CustomContentPanelRegistry.Current, second))
                    throw new InvalidOperationException("Destroying an older custom panel provider cleared its replacement.");

                CustomContentPanelRegistry.Unregister(second);
                if (CustomContentPanelRegistry.Current != null)
                    throw new InvalidOperationException("Destroying the current custom panel provider did not clear the registry.");
            }
            finally
            {
                CustomContentPanelRegistry.Unregister(CustomContentPanelRegistry.Current);
                if (previous != null)
                    CustomContentPanelRegistry.Register(previous);
            }
        }

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .ToArray();
        }

        private static GameObject FindRoot(Scene scene, string rootName)
        {
            GameObject[] matches = scene.GetRootGameObjects()
                .Where(root => root.name == rootName)
                .ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one " + rootName + " root in " + scene.path + ".");
            return matches[0];
        }

        private static Scene GetOrOpenScene(string path, out bool closeAfter)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isLoaded)
            {
                closeAfter = false;
                return scene;
            }

            bool hasOtherLoadedScene = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.IsValid() && loaded.isLoaded && loaded.path != path)
                {
                    hasOtherLoadedScene = true;
                    break;
                }
            }

            closeAfter = hasOtherLoadedScene;
            return EditorSceneManager.OpenScene(
                path,
                hasOtherLoadedScene ? OpenSceneMode.Additive : OpenSceneMode.Single);
        }

        private sealed class FakePanels : ICustomContentPanels
        {
            public CustomMapPanel MapPanel => null;
            public CustomLevelPanel LevelPanel => null;
        }
    }
}
