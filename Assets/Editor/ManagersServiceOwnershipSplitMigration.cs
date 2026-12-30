using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Gives the shared sprite catalog, world item spawner, global-effect state
    /// service and player resource manager explicit scene/root owners instead of
    /// attaching them to Managers.
    /// Serialized object references are copied unchanged before the old components
    /// are removed; the gameplay composition root remains as an organizational
    /// parent for independently editable manager objects and RuntimeObjects.
    /// </summary>
    public static class ManagersServiceOwnershipSplitMigration
    {
        private const string CoreServicesPath = "Assets/Scenes/CoreServices.unity";
        private const string WorldRuntimePath = "Assets/Scenes/WorldRuntime.unity";
        private const string GameplayWorldPath = "Assets/Scenes/GameplayWorld.unity";
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";

        [MenuItem("Tools/PvZ/Migrations/Split Shared Managers Services By Scene Owner")]
        public static void RunBatch()
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene coreServices = GetOrOpenScene(CoreServicesPath);
            Scene worldRuntime = GetOrOpenScene(WorldRuntimePath);
            Scene gameplayWorld = GetOrOpenScene(GameplayWorldPath);
            try
            {
                GameObject managers = FindRoot(gameplayWorld, "Managers");
                MoveComponentToRoot<NormalSprite>(managers, coreServices, "NormalSprite", true);
                MoveComponentToRoot<LvItemManager>(managers, worldRuntime, "LvItemManager", true);
                MoveComponentToRoot<GlobalEffectStateService>(managers, gameplayWorld, "GlobalEffectStateService", true);
                MoveComponentToRoot<PlayerManager>(managers, gameplayWorld, "PlayerManager", true);

                foreach (Scene scene in new[] { coreServices, worldRuntime, gameplayWorld })
                    EditorSceneManager.MarkSceneDirty(scene);

                if (!EditorSceneManager.SaveScene(coreServices))
                    throw new InvalidOperationException("Could not save CoreServices after extracting NormalSprite.");
                if (!EditorSceneManager.SaveScene(worldRuntime))
                    throw new InvalidOperationException("Could not save WorldRuntime after extracting LvItemManager.");
                if (!EditorSceneManager.SaveScene(gameplayWorld))
                    throw new InvalidOperationException("Could not save GameplayWorld after extracting scene-owned gameplay services.");

                AssetDatabase.SaveAssets();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] ManagersServiceOwnershipSplitMigration.RunBatch: PASS");
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene coreServices = GetOrOpenScene(CoreServicesPath);
            Scene worldRuntime = GetOrOpenScene(WorldRuntimePath);
            Scene gameplayWorld = GetOrOpenScene(GameplayWorldPath);
            Scene gameplay = GetOrOpenScene(GameplayScenePath);

            GameObject managers = FindRoot(gameplayWorld, "Managers");
            if (managers.GetComponent<NormalSprite>() != null ||
                managers.GetComponent<LvItemManager>() != null ||
                managers.GetComponent<GlobalEffectStateService>() != null ||
                managers.GetComponent<PlayerManager>() != null)
                throw new InvalidOperationException("Managers must not retain NormalSprite, LvItemManager, GlobalEffectStateService or PlayerManager after ownership splitting.");

            Type[] gameplayManagerTypes =
            {
                typeof(PlantManager), typeof(ZombieManager), typeof(LV), typeof(LVManager), typeof(SkyManager)
            };
            if (managers.GetComponents<Component>().Length != 1 || managers.transform.childCount != 6 ||
                gameplayManagerTypes.Any(type => managers.GetComponentsInChildren(type, true).Length != 1))
                throw new InvalidOperationException("Managers must be a Transform-only composition root with five individually editable manager children and RuntimeObjects.");

            GameObject playerRoot = FindRoot(gameplayWorld, "PlayerManager");
            PlayerManager playerManager = playerRoot.GetComponent<PlayerManager>();
            if (!playerRoot.activeSelf || playerRoot.transform.childCount != 0 || playerManager == null ||
                !playerManager.enabled || playerRoot.transform.localPosition != Vector3.zero ||
                playerRoot.transform.localRotation != Quaternion.identity || playerRoot.transform.localScale != Vector3.one ||
                GetComponentsInScene<PlayerManager>(gameplayWorld).Length != 1 ||
                GetComponentsInScene<PlayerManager>(gameplay).Length != 0)
                throw new InvalidOperationException("GameplayWorld must own exactly one active, independent PlayerManager root.");

            GameObject normalSpriteRoot = FindRoot(coreServices, "NormalSprite");
            NormalSprite normalSprite = normalSpriteRoot.GetComponent<NormalSprite>();
            if (!normalSpriteRoot.activeSelf || normalSpriteRoot.transform.childCount != 0 ||
                normalSprite == null || !normalSprite.enabled || normalSprite.Catalog == null ||
                GetComponentsInScene<NormalSprite>(coreServices).Length != 1)
                throw new InvalidOperationException("CoreServices must own one active, independent NormalSprite facade with its original catalog asset.");

            GameObject itemsRoot = FindRoot(worldRuntime, "LvItemManager");
            LvItemManager items = itemsRoot.GetComponent<LvItemManager>();
            if (!itemsRoot.activeSelf || itemsRoot.transform.childCount != 0 || items == null || !items.enabled ||
                GetComponentsInScene<LvItemManager>(worldRuntime).Length != 1)
                throw new InvalidOperationException("WorldRuntime must own one active, independent LvItemManager.");

            GameObject effectsRoot = FindRoot(gameplayWorld, "GlobalEffectStateService");
            GlobalEffectStateService effects = effectsRoot.GetComponent<GlobalEffectStateService>();
            PlantManager plants = managers.GetComponentInChildren<PlantManager>(true);
            ZombieManager zombies = managers.GetComponentInChildren<ZombieManager>(true);
            if (!effectsRoot.activeSelf || effectsRoot.transform.childCount != 0 || effects == null || !effects.enabled ||
                GetComponentsInScene<GlobalEffectStateService>(gameplayWorld).Length != 1)
                throw new InvalidOperationException("GameplayWorld must own one active, independent GlobalEffectStateService.");

            RequireReference(effects, "plantManager", plants);
            RequireReference(effects, "zombieManager", zombies);

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo itemManagerProperty = typeof(SkyManager).GetProperty("lvItemManager", flags);
            if (itemManagerProperty == null || itemManagerProperty.PropertyType != typeof(LvItemManager) ||
                typeof(SkyManager).GetField("lvItemManager", flags) != null)
                throw new InvalidOperationException("SkyManager must resolve LvItemManager.Instance without a serialized cross-scene field.");

            if (gameplay.GetRootGameObjects().Any(root => root.name == "Managers" || root.name == "NormalSprite" ||
                root.name == "LvItemManager" || root.name == "GlobalEffectStateService" || root.name == "PlayerManager"))
                throw new InvalidOperationException("The extracted manager services must not remain in level0.");

            ValidateSceneReferenceBoundaries(coreServices, worldRuntime, gameplayWorld, gameplay);
            ValidateBootstrapOrder();
            ValidateBuildSettings();
            Debug.Log("[PvZ Audit] ManagersServiceOwnershipSplitMigration: PASS");
        }

        private static void MoveComponentToRoot<T>(GameObject sourceRoot, Scene destinationScene, string destinationName, bool requireIdentityTransform)
            where T : Behaviour
        {
            T source = sourceRoot.GetComponent<T>();
            GameObject destinationRoot = FindRootOptional(destinationScene, destinationName);
            T destination = destinationRoot != null ? destinationRoot.GetComponent<T>() : null;

            if (source != null && destination != null)
                throw new InvalidOperationException(typeof(T).Name + " exists on both Managers and " + destinationName + ".");
            if (source == null && destination != null)
                return;
            if (source == null)
                throw new InvalidOperationException("Could not find " + typeof(T).Name + " on Managers or its destination root.");
            if (destinationRoot != null)
                throw new InvalidOperationException(destinationName + " exists without its expected " + typeof(T).Name + " component.");

            if (!source.enabled || !sourceRoot.activeSelf)
                throw new InvalidOperationException("Refusing to move disabled service " + typeof(T).Name + ".");
            if (requireIdentityTransform &&
                (sourceRoot.transform.localPosition != Vector3.zero ||
                 sourceRoot.transform.localRotation != Quaternion.identity ||
                 sourceRoot.transform.localScale != Vector3.one))
                throw new InvalidOperationException("Managers must have an identity transform before extracting " + typeof(T).Name + ".");

            if (source is NormalSprite sprites && sprites.Catalog == null)
                throw new InvalidOperationException("NormalSprite must retain its catalog before moving to CoreServices.");
            if (source is LvItemManager items && items.AllVase != null && items.AllVase.Count != 0)
                throw new InvalidOperationException("LvItemManager contains live vase state; refusing to move its owner during an active level.");

            GameObject newRoot = new GameObject(destinationName);
            SceneManager.MoveGameObjectToScene(newRoot, destinationScene);
            destination = newRoot.AddComponent<T>();
            EditorUtility.CopySerialized(source, destination);
            EditorUtility.SetDirty(destination);

            if (!destination.enabled || newRoot.transform.localPosition != Vector3.zero ||
                newRoot.transform.localRotation != Quaternion.identity || newRoot.transform.localScale != Vector3.one)
                throw new InvalidOperationException("The extracted " + typeof(T).Name + " did not preserve its enabled state and identity transform.");

            UnityEngine.Object.DestroyImmediate(source, true);
            EditorUtility.SetDirty(sourceRoot);
            EditorUtility.SetDirty(newRoot);
        }

        private static void RequireReference(Component owner, string propertyName, Component expected)
        {
            SerializedProperty property = new SerializedObject(owner).FindProperty(propertyName);
            if (expected == null || property == null || property.objectReferenceValue != expected)
                throw new InvalidOperationException(owner.GetType().Name + "." + propertyName + " did not preserve its original component reference.");
        }

        private static void ValidateSceneReferenceBoundaries(params Scene[] scenes)
        {
            foreach (Scene scene in scenes)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (component == null)
                            continue;
                        SerializedObject serialized = new SerializedObject(component);
                        SerializedProperty property = serialized.GetIterator();
                        bool enterChildren = true;
                        while (property.Next(enterChildren))
                        {
                            enterChildren = false;
                            if (property.propertyType != SerializedPropertyType.ObjectReference)
                                continue;
                            UnityEngine.Object target = property.objectReferenceValue;
                            Scene targetScene = target is Component targetComponent
                                ? targetComponent.gameObject.scene
                                : target is GameObject targetObject ? targetObject.scene : default(Scene);
                            if (targetScene.IsValid() && !string.IsNullOrEmpty(targetScene.path) && targetScene.path != scene.path)
                                throw new InvalidOperationException(component.GetType().Name + "." + property.propertyPath +
                                    " retains a cross-scene serialized reference from " + scene.path + " to " + targetScene.path + ".");
                        }
                    }
                }
            }
        }

        private static void ValidateBootstrapOrder()
        {
            string bootstrap = System.IO.File.ReadAllText("Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs");
            int core = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CoreServicesSceneName", StringComparison.Ordinal);
            int world = bootstrap.IndexOf("EnsureRequiredSceneLoaded(WorldRuntimeSceneName", StringComparison.Ordinal);
            int gameplay = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayWorldSceneName", StringComparison.Ordinal);
            if (core < 0 || world <= core || gameplay <= world)
                throw new InvalidOperationException("CoreServices and WorldRuntime must initialize before GameplayWorld consumers resolve their singleton services.");
        }

        private static void ValidateBuildSettings()
        {
            foreach (string path in new[] { CoreServicesPath, WorldRuntimePath, GameplayWorldPath })
            {
                EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == path);
                if (entry == null || !entry.enabled)
                    throw new InvalidOperationException(path + " must remain enabled in Build Settings.");
            }
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject root = FindRootOptional(scene, name);
            if (root == null)
                throw new InvalidOperationException("Could not find root " + name + " in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        }

        private static T[] GetComponentsInScene<T>(Scene scene) where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>().Where(component => component != null && component.gameObject.scene == scene).ToArray();
        }
    }
}
