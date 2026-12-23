using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Moves the last four level0 roots without discarding prototypes or disabling the
    /// active Hammer visual. Runtime content goes to GameplayEffects; unowned prototypes
    /// and inactive input tooling are kept in non-build scenes.
    /// </summary>
    public static class ResidualSceneRootsMigration
    {
        private const string LevelScenePath = "Assets/Scenes/level0.unity";
        private const string EffectsScenePath = "Assets/Scenes/GameplayEffects.unity";
        private const string PrototypeScenePath = "Assets/Scenes/PrototypeStaging.unity";
        private const string ToolsScenePath = "Assets/Scenes/InputDebugTools.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";
        private const string MissingSwfGuid = "e30b2d486f58dfc4f80a90d78687a533";

        [MenuItem("Tools/PvZ/Migrations/Move Remaining level0 Roots")]
        public static void RunBatch()
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene effects = GetOrCreateScene(EffectsScenePath);
            Scene prototypes = GetOrCreateScene(PrototypeScenePath);
            Scene tools = GetOrCreateScene(ToolsScenePath);
            Scene level = GetOrOpenScene(LevelScenePath);
            try
            {
                string originalYaml = File.ReadAllText(LevelScenePath);
                string stagedYaml = File.Exists(PrototypeScenePath) ? File.ReadAllText(PrototypeScenePath) : string.Empty;
                if (!originalYaml.Contains("guid: " + MissingSwfGuid) && !stagedYaml.Contains("guid: " + MissingSwfGuid))
                    throw new InvalidOperationException("The known missing Zombie_boss SWF reference changed; refusing to stage a different asset state.");

                MoveRoot(level, effects, "Hammer", 1245, 4, 10);
                MoveRoot(level, prototypes, "New", 1219, 35, 76);
                MoveRoot(level, prototypes, "TallNut_1", 1173, 1, 2);
                MoveRoot(level, tools, "debug", 173019035, 1, 2);

                EnsureGameplayEffectsBuildEntry();
                EditorSceneManager.MarkSceneDirty(level);
                EditorSceneManager.MarkSceneDirty(effects);
                EditorSceneManager.MarkSceneDirty(prototypes);
                EditorSceneManager.MarkSceneDirty(tools);
                if (!EditorSceneManager.SaveScene(level))
                    throw new IOException("Could not save level0 after extracting its remaining roots.");
                if (!EditorSceneManager.SaveScene(effects))
                    throw new IOException("Could not save GameplayEffects.");
                if (!EditorSceneManager.SaveScene(prototypes))
                    throw new IOException("Could not save PrototypeStaging.");
                if (!EditorSceneManager.SaveScene(tools))
                    throw new IOException("Could not save InputDebugTools.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                ValidateCurrentProject();
                WriteReport();
                Debug.Log("[PvZ Audit] ResidualSceneRootsMigration: PASS (29/29 original level0 roots extracted; level0 retained as empty entry scene).");
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
                else if (level.IsValid() && level.isLoaded)
                    SceneManager.SetActiveScene(level);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene level = GetOrOpenScene(LevelScenePath, out bool openedLevel);
            Scene effects = GetOrOpenScene(EffectsScenePath, out bool openedEffects);
            Scene prototypes = GetOrOpenScene(PrototypeScenePath, out bool openedPrototypes);
            Scene tools = GetOrOpenScene(ToolsScenePath, out bool openedTools);
            try
            {
                if (level.GetRootGameObjects().Length != 0)
                    throw new InvalidOperationException("level0 must remain an empty compatibility/entry scene after all 29 original roots have been extracted.");

                GameObject hammer = FindRoot(effects, "Hammer");
                GameObject newRoot = FindRoot(prototypes, "New");
                GameObject tallNut = FindRoot(prototypes, "TallNut_1");
                GameObject debug = FindRoot(tools, "debug");

                ValidateRootIdentity(hammer, 1245, 4, 10, "Hammer");
                ValidateRootIdentity(newRoot, 1219, 35, 76, "New");
                ValidateRootIdentity(tallNut, 1173, 1, 2, "TallNut_1");
                ValidateRootIdentity(debug, 173019035, 1, 2, "debug");

                Animator hammerAnimator = hammer.GetComponent<Animator>();
                if (!hammer.activeSelf || hammerAnimator == null ||
                    hammerAnimator.cullingMode != AnimatorCullingMode.CullUpdateTransforms ||
                    hammer.GetComponent<Reanim2UnityAnim.UniqueMaterialController>() == null ||
                    hammer.GetComponentsInChildren<SpriteRenderer>(true).Length != 3)
                    throw new InvalidOperationException("GameplayEffects must preserve the active Hammer animator with CullUpdateTransforms culling and its three sprite renderers.");

                SerializedObject materialController = new SerializedObject(hammer.GetComponent<Reanim2UnityAnim.UniqueMaterialController>());
                SerializedProperty renderers = materialController.FindProperty("spriteRenderers");
                if (renderers == null || !renderers.isArray || renderers.arraySize != 3)
                    throw new InvalidOperationException("Hammer UniqueMaterialController must retain all three SpriteRenderer bindings.");

                Transform zombieBoss = newRoot.transform.Find("Zombie_boss");
                Transform icecone = newRoot.transform.Find("Icecone");
                Transform stage = newRoot.transform.Find("Zombie_boss.fla._Stage_");
                if (zombieBoss == null || zombieBoss.GetComponent<Animator>() == null ||
                    icecone == null || icecone.GetComponent("Icecone") == null ||
                    stage == null || stage.GetComponent("SwfClip") == null ||
                    stage.GetComponent<MeshFilter>() == null || stage.GetComponent<MeshFilter>().sharedMesh != null)
                    throw new InvalidOperationException("PrototypeStaging must preserve the Zombie_boss rig, Icecone prototype and original unresolved SWF stage.");

                SpriteRenderer tallNutRenderer = tallNut.GetComponent<SpriteRenderer>();
                if (tallNutRenderer == null || tallNutRenderer.sprite != null)
                    throw new InvalidOperationException("TallNut_1 must retain its original unassigned sprite state in PrototypeStaging.");
                if (debug.activeSelf || debug.GetComponent<GuestInputDebug>() == null)
                    throw new InvalidOperationException("InputDebugTools must preserve the inactive GuestInputDebug tooling root.");

                string prototypeYaml = File.ReadAllText(PrototypeScenePath);
                if (!prototypeYaml.Contains("guid: " + MissingSwfGuid))
                    throw new InvalidOperationException("PrototypeStaging did not preserve the exact unresolved SWF GUID.");

                ValidateRootHasNoExternalSceneReferences(hammer);
                ValidateRootHasNoExternalSceneReferences(newRoot);
                ValidateRootHasNoExternalSceneReferences(tallNut);
                ValidateRootHasNoExternalSceneReferences(debug);

                EditorBuildSettingsScene effectsEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == EffectsScenePath);
                if (effectsEntry == null || !effectsEntry.enabled)
                    throw new InvalidOperationException("GameplayEffects must be enabled in Build Settings.");
                if (EditorBuildSettings.scenes.Any(scene => scene.path == PrototypeScenePath || scene.path == ToolsScenePath))
                    throw new InvalidOperationException("PrototypeStaging and InputDebugTools must remain outside player Build Settings.");

                string bootstrap = File.ReadAllText(BootstrapPath);
                int gameplayWorld = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayWorldSceneName", StringComparison.Ordinal);
                int gameplayEffects = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayEffectsSceneName", StringComparison.Ordinal);
                int camera = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CameraPresentationSceneName", StringComparison.Ordinal);
                if (gameplayWorld < 0 || gameplayEffects <= gameplayWorld || camera <= gameplayEffects ||
                    !bootstrap.Contains("gameplayEffects.IsValid() && gameplayEffects.isLoaded"))
                    throw new InvalidOperationException("GameplayEffects must load after GameplayWorld and before CameraPresentation, and participate in readiness.");

                ValidateUniqueMaterialCleanup();
            }
            finally
            {
                if (openedTools && tools.IsValid() && tools.isLoaded) EditorSceneManager.CloseScene(tools, true);
                if (openedPrototypes && prototypes.IsValid() && prototypes.isLoaded) EditorSceneManager.CloseScene(prototypes, true);
                if (openedEffects && effects.IsValid() && effects.isLoaded) EditorSceneManager.CloseScene(effects, true);
                if (openedLevel && level.IsValid() && level.isLoaded) EditorSceneManager.CloseScene(level, true);
            }
        }

        private static void ValidateRootIdentity(GameObject root, long localFileId, int gameObjectCount, int componentCount, string label)
        {
            string globalId = GlobalObjectId.GetGlobalObjectIdSlow(root).ToString();
            if (!globalId.EndsWith("-" + localFileId + "-0", StringComparison.Ordinal))
                throw new InvalidOperationException(label + " root identity changed: " + globalId);
            int actualObjects = root.GetComponentsInChildren<Transform>(true).Length;
            int actualComponents = root.GetComponentsInChildren<Component>(true).Count(component => component != null);
            if (actualObjects != gameObjectCount || actualComponents != componentCount)
                throw new InvalidOperationException(label + " hierarchy/component counts changed: " + actualObjects + "/" + actualComponents + ".");
        }

        private static void ValidateRootHasNoExternalSceneReferences(GameObject root)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                    continue;
                SerializedObject serialized = new SerializedObject(component);
                SerializedProperty property = serialized.GetIterator();
                bool enterChildren = true;
                while (property.Next(enterChildren))
                {
                    enterChildren = true;
                    if (property.propertyType != SerializedPropertyType.ObjectReference)
                        continue;
                    UnityEngine.Object target = property.objectReferenceValue;
                    GameObject targetObject = target as GameObject;
                    Component targetComponent = target as Component;
                    GameObject targetGameObject = targetObject != null ? targetObject :
                        targetComponent != null ? targetComponent.gameObject : null;
                    if (targetGameObject == null)
                        continue;
                    Scene targetScene = targetGameObject.scene;
                    if (!targetScene.IsValid() || targetScene.path != root.scene.path ||
                        (targetGameObject != root && !targetGameObject.transform.IsChildOf(root.transform)))
                        throw new InvalidOperationException(component.GetType().Name + "." + property.propertyPath +
                            " references a scene object outside the " + root.name + " owner.");
                }
            }
        }

        private static void ValidateUniqueMaterialCleanup()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                throw new InvalidOperationException("Could not load the built-in Sprite shader for the material-lifetime preview.");
            Material source = new Material(shader);
            GameObject owner = new GameObject("__UniqueMaterialControllerAudit");
            try
            {
                SpriteRenderer renderer = owner.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = source;
                Reanim2UnityAnim.UniqueMaterialController controller = owner.AddComponent<Reanim2UnityAnim.UniqueMaterialController>();
                SerializedObject serialized = new SerializedObject(controller);
                SerializedProperty renderers = serialized.FindProperty("spriteRenderers");
                renderers.arraySize = 1;
                renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                MethodInfo awake = typeof(Reanim2UnityAnim.UniqueMaterialController).GetMethod(
                    "Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo onDestroy = typeof(Reanim2UnityAnim.UniqueMaterialController).GetMethod(
                    "OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic);
                if (awake == null || onDestroy == null)
                    throw new InvalidOperationException("UniqueMaterialController must retain its Awake and OnDestroy lifecycle methods.");
                awake.Invoke(controller, null);
                Material clone = renderer.sharedMaterial;
                if (clone == null || clone == source)
                    throw new InvalidOperationException("UniqueMaterialController did not create an isolated runtime material.");
                onDestroy.Invoke(controller, null);
                if (clone != null || source == null)
                    throw new InvalidOperationException("UniqueMaterialController did not destroy its clone while preserving the source material.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(source);
            }
        }

        private static void MoveRoot(Scene source, Scene destination, string rootName, long localFileId, int gameObjectCount, int componentCount)
        {
            GameObject sourceRoot = FindRootOptional(source, rootName);
            GameObject destinationRoot = FindRootOptional(destination, rootName);
            if (sourceRoot != null && destinationRoot != null)
                throw new InvalidOperationException(rootName + " exists in both level0 and " + destination.path + ".");
            GameObject root = sourceRoot ?? destinationRoot;
            if (root == null)
                throw new InvalidOperationException("Could not find " + rootName + " in level0 or " + destination.path + ".");
            ValidateRootIdentity(root, localFileId, gameObjectCount, componentCount, rootName);
            ValidateRootHasNoExternalSceneReferences(root);
            if (sourceRoot != null)
            {
                SceneManager.MoveGameObjectToScene(sourceRoot, destination);
                EditorUtility.SetDirty(sourceRoot);
            }
        }

        private static void EnsureGameplayEffectsBuildEntry()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            int index = Array.FindIndex(scenes, scene => scene.path == EffectsScenePath);
            if (index < 0)
            {
                int gameplayWorldIndex = Array.FindIndex(scenes, scene => scene.path == "Assets/Scenes/GameplayWorld.unity");
                if (gameplayWorldIndex < 0)
                    throw new InvalidOperationException("GameplayWorld must be enabled before GameplayEffects.");
                EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
                Array.Copy(scenes, 0, updated, 0, gameplayWorldIndex + 1);
                updated[gameplayWorldIndex + 1] = new EditorBuildSettingsScene(EffectsScenePath, true);
                Array.Copy(scenes, gameplayWorldIndex + 1, updated, gameplayWorldIndex + 2, scenes.Length - gameplayWorldIndex - 1);
                EditorBuildSettings.scenes = updated;
            }
            else if (!scenes[index].enabled)
            {
                scenes[index] = new EditorBuildSettingsScene(EffectsScenePath, true);
                EditorBuildSettings.scenes = scenes;
            }
        }

        private static Scene GetOrCreateScene(string path)
        {
            Scene existing = SceneManager.GetSceneByPath(path);
            if (existing.IsValid() && existing.isLoaded)
                return existing;
            if (File.Exists(path))
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            Scene active = SceneManager.GetActiveScene();
            Scene scene;
            if (!active.IsValid() || string.IsNullOrEmpty(active.path))
            {
                if (active.IsValid() && active.rootCount != 0)
                    throw new InvalidOperationException("Save the active untitled scene before creating " + path + ".");
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Could not create scene " + path + ".");
            return scene;
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static Scene GetOrOpenScene(string path, out bool opened)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            opened = !scene.IsValid() || !scene.isLoaded;
            return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            return FindRootOptional(scene, name) ?? throw new InvalidOperationException("Could not find root " + name + " in " + scene.path + ".");
        }

        private static GameObject FindRootOptional(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        }

        private static void WriteReport()
        {
            Directory.CreateDirectory("AuditReports/UnityEditor");
            string summary =
                "# Residual level0 root migration\n\n" +
                "- `Hammer` (4 GameObjects / 10 components) moved intact to runtime `GameplayEffects`; animator and all three SpriteRenderers remain active.\n" +
                "- `UniqueMaterialController` now clones from `sharedMaterial` once and destroys only its owned clone on teardown; an isolated preview verified the source material survives.\n" +
                "- `New` (35 GameObjects / 76 components) moved intact to non-build `PrototypeStaging`; Zombie_boss, Icecone and the unresolved original SWF GUID `" + MissingSwfGuid + "` are preserved.\n" +
                "- `TallNut_1` (1 GameObject / 2 components) moved intact to `PrototypeStaging`; its missing sprite assignment is unchanged.\n" +
                "- `debug` (1 GameObject / 2 components) moved intact to non-build `InputDebugTools`; GuestInputDebug remains inactive.\n" +
                "- `level0` remains the empty compatibility/entry scene loaded by Boot; all 29 original level0 roots are now extracted.\n" +
                "- PrototypeStaging and InputDebugTools are not in Build Settings or the runtime bootstrap.\n";
            File.WriteAllText("AuditReports/UnityEditor/ResidualSceneRootsMigration.md", summary, new UTF8Encoding(false));
        }
    }
}
