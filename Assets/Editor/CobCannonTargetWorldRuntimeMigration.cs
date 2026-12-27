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
    public static class CobCannonTargetWorldRuntimeMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string WorldRuntimeScenePath = "Assets/Scenes/WorldRuntime.unity";
        private const string TargetSpritePath = "Assets/Sprite/CobCannon_target.asset";

        [MenuItem("Tools/PvZ/Migrations/Move Cob Cannon Target To World Runtime")]
        public static void RunBatch()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene worldRuntimeScene = GetOrOpenScene(WorldRuntimeScenePath);
            Scene gameplayScene = GetOrOpenScene(GameplayScenePath);
            try
            {
                MoveRoot(gameplayScene, worldRuntimeScene, "CobCannonTarget");

                EditorSceneManager.MarkSceneDirty(gameplayScene);
                EditorSceneManager.MarkSceneDirty(worldRuntimeScene);
                if (!EditorSceneManager.SaveScene(gameplayScene))
                    throw new InvalidOperationException("Could not save level0 after moving CobCannonTarget to WorldRuntime.");
                if (!EditorSceneManager.SaveScene(worldRuntimeScene))
                    throw new InvalidOperationException("Could not save WorldRuntime after moving CobCannonTarget.");

                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] CobCannonTargetWorldRuntimeMigration.RunBatch: PASS");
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
            Scene worldRuntimeScene = GetOrOpenScene(WorldRuntimeScenePath);
            GameObject targetRoot = FindRoot(worldRuntimeScene, "CobCannonTarget");
            if (gameplayScene.GetRootGameObjects().Any(root => root.name == "CobCannonTarget"))
                throw new InvalidOperationException("CobCannonTarget must be absent from level0 after moving to WorldRuntime.");

            string[] rootNames = worldRuntimeScene.GetRootGameObjects()
                .Select(root => root.name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            if (!rootNames.SequenceEqual(new[] { "CobCannonTarget", "LvItemManager", "MapManager" }))
                throw new InvalidOperationException("WorldRuntime must own exactly MapManager, CobCannonTarget and LvItemManager roots.");

            CobCannonTarget target = targetRoot.GetComponent<CobCannonTarget>();
            SpriteRenderer spriteRenderer = targetRoot.GetComponent<SpriteRenderer>();
            CapsuleCollider2D collider = targetRoot.GetComponent<CapsuleCollider2D>();
            if (!targetRoot.activeSelf || targetRoot.transform.childCount != 0 || target == null || !target.enabled ||
                GetComponentsInScene<CobCannonTarget>(worldRuntimeScene).Length != 1)
            {
                throw new InvalidOperationException("WorldRuntime must contain one active, enabled, independent CobCannonTarget root.");
            }

            if (spriteRenderer == null || !spriteRenderer.enabled || spriteRenderer.sortingOrder != 9999 ||
                AssetDatabase.GetAssetPath(spriteRenderer.sprite) != TargetSpritePath)
            {
                throw new InvalidOperationException("CobCannonTarget must preserve its enabled SpriteRenderer, sorting order and CobCannon_target sprite.");
            }

            if (collider == null || !collider.enabled || collider.isTrigger ||
                Vector2.Distance(collider.size, new Vector2(0.52833194f, 0.52833194f)) > 0.00001f ||
                Vector2.Distance(collider.offset, Vector2.zero) > 0.00001f)
            {
                throw new InvalidOperationException("CobCannonTarget must preserve its enabled non-trigger capsule collider and dimensions.");
            }

            if (Vector3.Distance(targetRoot.transform.localPosition, new Vector3(0f, 10f, 0f)) > 0.00001f ||
                Vector3.Distance(targetRoot.transform.localScale, new Vector3(1.6f, 1.6f, 1f)) > 0.00001f)
            {
                throw new InvalidOperationException("CobCannonTarget must preserve its initial off-screen position and scale.");
            }

            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic;
            if (typeof(CobCannonTarget).GetMethod("OnDestroy", instanceFlags) == null ||
                typeof(CobCannonTarget).GetMethod("ResetInstance", staticFlags) == null)
            {
                throw new InvalidOperationException("CobCannonTarget must clear its singleton by identity and reset it at SubsystemRegistration.");
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            RequireCallsite(projectRoot, "Assets/Scripts/01_Gameplay/Plants/CobCannon.cs", "CobCannonTarget.Instance.StartAim");
            RequireCallsite(projectRoot, "Assets/Scripts/01_Gameplay/Plants/Hepatica.cs", "CobCannonTarget.Instance.StartAim");
            RequireCallsite(projectRoot, "Assets/Scripts/05_UI/Glove.cs", "CobCannonTarget.Instance.StopAim");
            RequireCallsite(projectRoot, "Assets/Scripts/05_UI/Shovel.cs", "CobCannonTarget.Instance.StopAim");
            RequireCallsite(projectRoot, "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs", "CobCannonTarget.Instance.StopAim");

            string bootstrapPath = Path.Combine(projectRoot, "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs");
            string bootstrap = File.ReadAllText(bootstrapPath);
            int worldRuntimeLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(WorldRuntimeSceneName", StringComparison.Ordinal);
            int catalogLoad = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CatalogSceneName)", StringComparison.Ordinal);
            if (worldRuntimeLoad < 0 || catalogLoad <= worldRuntimeLoad ||
                !bootstrap.Contains("worldRuntime.IsValid() && worldRuntime.isLoaded"))
            {
                throw new InvalidOperationException("WorldRuntime must load before frontend readiness opens.");
            }

            EditorBuildSettingsScene entry = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene.path == WorldRuntimeScenePath);
            if (entry == null || !entry.enabled)
                throw new InvalidOperationException("WorldRuntime must remain enabled in Build Settings.");

            Debug.Log("[PvZ Audit] CobCannonTargetWorldRuntimeMigration: PASS");
        }

        private static void RequireCallsite(string projectRoot, string relativePath, string expected)
        {
            string path = Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.ReadAllText(path).Contains(expected))
                throw new InvalidOperationException(relativePath + " must retain its CobCannonTarget singleton call.");
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException(rootName + " exists in both level0 and WorldRuntime.");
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

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>()
                .Where(component => component != null && component.gameObject.scene == scene)
                .ToArray();
        }
    }
}
