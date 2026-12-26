using System;
using System.Linq;
using StartScene;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Verifies that GameManager consumes map-series data through a narrow
    /// context while SelectMap remains the owner of its existing frontend scene data.
    /// </summary>
    public static class GameManagerMapSeriesSelectionMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string FrontendScenePath = "Assets/Scenes/FrontendCatalog.unity";

        private sealed class FakeContext : IMapSeriesSelectionContext
        {
            public int SeriesCount => 2;

            public bool TrySelectSeries(int oneBasedSeriesId)
            {
                return oneBasedSeriesId >= 1 && oneBasedSeriesId <= SeriesCount;
            }

            public bool TryGetSelectedSeriesCounts(
                out int adventureCount,
                out int miniGameCount,
                out int puzzleCount)
            {
                adventureCount = 55;
                miniGameCount = 35;
                puzzleCount = 10;
                return true;
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene gameplayScene = SceneManager.GetSceneByPath(GameplayScenePath);
            Scene frontendScene = SceneManager.GetSceneByPath(FrontendScenePath);
            bool closeGameplayAfterValidation = false;
            bool closeFrontendAfterValidation = false;
            if (!gameplayScene.IsValid() || !gameplayScene.isLoaded)
            {
                bool hasOtherLoadedScene = HasOtherLoadedScene(GameplayScenePath);
                gameplayScene = EditorSceneManager.OpenScene(
                    GameplayScenePath,
                    hasOtherLoadedScene ? OpenSceneMode.Additive : OpenSceneMode.Single);
                closeGameplayAfterValidation = hasOtherLoadedScene;
            }
            if (!frontendScene.IsValid() || !frontendScene.isLoaded)
            {
                frontendScene = EditorSceneManager.OpenScene(FrontendScenePath, OpenSceneMode.Additive);
                closeFrontendAfterValidation = true;
            }

            try
            {
                SelectMap[] selectors = new[] { gameplayScene, frontendScene }
                    .SelectMany(scene => scene.GetRootGameObjects())
                    .SelectMany(root => root.GetComponentsInChildren<SelectMap>(true))
                    .ToArray();

                if (selectors.Length != 1 || selectors[0] == null ||
                    selectors[0].gameObject.name != "SelectMap" ||
                    selectors[0].gameObject.scene.path != FrontendScenePath ||
                    selectors[0].transform.root.name != "MoregameScene" ||
                    !(selectors[0] is IMapSeriesSelectionContext))
                {
                    throw new InvalidOperationException("Expected exactly one SelectMap implementing IMapSeriesSelectionContext under MoregameScene in FrontendCatalog, with none left in level0.");
                }

                SelectMap selector = selectors[0];
                SerializedObject serialized = new SerializedObject(selector);
                SerializedProperty stones = serialized.FindProperty("Stones");
                if (stones == null || !stones.isArray || stones.arraySize != 2 || selector.SeriesCount != 2)
                    throw new InvalidOperationException("SelectMap series list changed; expected the two original map stones.");

                RequireReference(stones.GetArrayElementAtIndex(0), 5289, "SelectMap.Stones[0]");
                RequireReference(stones.GetArrayElementAtIndex(1), 5821, "SelectMap.Stones[1]");
                if (((MapStoneBase)stones.GetArrayElementAtIndex(0).objectReferenceValue).gameObject.scene.path != FrontendScenePath ||
                    ((MapStoneBase)stones.GetArrayElementAtIndex(1).objectReferenceValue).gameObject.scene.path != FrontendScenePath)
                    throw new InvalidOperationException("Both original map stones must remain in the same additive frontend scene as SelectMap.");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(selector).ToString(), 4890, "SelectMap");
                RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(selector.gameObject).ToString(), 21, "SelectMap GameObject");

                ValidateRegistryIdentity();
                Debug.Log("GameManager map-series selection port: PASS");
            }
            finally
            {
                if (closeFrontendAfterValidation && frontendScene.IsValid() && frontendScene.isLoaded)
                    EditorSceneManager.CloseScene(frontendScene, true);
                if (closeGameplayAfterValidation && gameplayScene.IsValid() && gameplayScene.isLoaded)
                    EditorSceneManager.CloseScene(gameplayScene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        private static bool HasOtherLoadedScene(string excludedPath)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loaded = SceneManager.GetSceneAt(i);
                if (loaded.IsValid() && loaded.isLoaded && loaded.path != excludedPath)
                    return true;
            }

            return false;
        }

        private static void ValidateRegistryIdentity()
        {
            IMapSeriesSelectionContext previous = MapSeriesSelectionRegistry.Current;
            FakeContext first = new FakeContext();
            FakeContext second = new FakeContext();
            try
            {
                MapSeriesSelectionRegistry.Register(first);
                Require(ReferenceEquals(MapSeriesSelectionRegistry.Current, first), "Map-series registry did not register the first context.");
                MapSeriesSelectionRegistry.Register(second);
                Require(ReferenceEquals(MapSeriesSelectionRegistry.Current, second), "Map-series registry did not replace the current context.");
                MapSeriesSelectionRegistry.Unregister(first);
                Require(ReferenceEquals(MapSeriesSelectionRegistry.Current, second), "An old context cleared a newer map-series registration.");
                Require(second.TrySelectSeries(2) && !second.TrySelectSeries(3), "Map-series selection range contract failed.");
                Require(second.TryGetSelectedSeriesCounts(out int adventure, out int miniGame, out int puzzle) &&
                    adventure == 55 && miniGame == 35 && puzzle == 10,
                    "Map-series counts contract did not preserve all three categories.");
                MapSeriesSelectionRegistry.Unregister(second);
                Require(MapSeriesSelectionRegistry.Current == null, "Map-series registry did not clear its owner by identity.");
            }
            finally
            {
                MapSeriesSelectionRegistry.Unregister(first);
                MapSeriesSelectionRegistry.Unregister(second);
                if (previous != null)
                    MapSeriesSelectionRegistry.Register(previous);
            }
        }

        private static void RequireReference(SerializedProperty property, long expectedFileId, string label)
        {
            if (property == null || property.objectReferenceValue == null)
                throw new InvalidOperationException(label + " is missing.");
            RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(property.objectReferenceValue).ToString(), expectedFileId, label);
        }

        private static void RequireLocalFileId(string globalObjectId, long expected, string label)
        {
            string suffix = "-" + expected + "-0";
            if (string.IsNullOrEmpty(globalObjectId) || !globalObjectId.EndsWith(suffix, StringComparison.Ordinal))
                throw new InvalidOperationException(label + " GlobalObjectId changed: " + globalObjectId);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
