using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Extracts the complete self-contained gameplay HUD from level0 into GameplayUI.
    /// The Canvas subtree is moved intact; serialized internal references and event listeners
    /// remain within the same owner and all service dependencies resolve through runtime ports.
    /// </summary>
    public static class GameplayUISceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string UiScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";

        [MenuItem("Tools/PvZ/Migrations/Move Canvas into GameplayUI")]
        public static void RunBatch()
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene uiScene = GetOrCreateUiScene();
            Scene gameplay = GetOrOpenScene(GameplayScenePath);
            try
            {
                GameObject canvasInGameplay = FindRootOptional(gameplay, "Canvas");
                GameObject canvasInUi = FindRootOptional(uiScene, "Canvas");
                if (canvasInGameplay != null && canvasInUi != null)
                    throw new InvalidOperationException("Canvas exists in both level0 and GameplayUI; refusing to duplicate the HUD.");
                if (canvasInGameplay == null && canvasInUi == null)
                    throw new InvalidOperationException("Canvas was not found in level0 or GameplayUI.");

                GameObject canvasRoot = canvasInUi ?? canvasInGameplay;
                ValidateCanvasOwner(canvasRoot);
                ValidateNoExternalSceneReferences(canvasRoot);

                if (canvasInGameplay != null)
                {
                    SceneManager.MoveGameObjectToScene(canvasRoot, uiScene);
                    EditorUtility.SetDirty(canvasRoot);
                }

                EnsureBuildSettingsEntry();
                EditorSceneManager.MarkSceneDirty(gameplay);
                EditorSceneManager.MarkSceneDirty(uiScene);
                if (!EditorSceneManager.SaveScene(gameplay))
                    throw new IOException("Could not save level0 after extracting Canvas.");
                if (!EditorSceneManager.SaveScene(uiScene))
                    throw new IOException("Could not save GameplayUI after moving Canvas.");

                AssetDatabase.Refresh();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] GameplayUISceneMigration: PASS");
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
                else if (uiScene.IsValid() && uiScene.isLoaded)
                    SceneManager.SetActiveScene(uiScene);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplay = GetOrOpenScene(GameplayScenePath, out bool openedGameplay);
            Scene uiScene = GetOrOpenScene(UiScenePath, out bool openedUi);
            try
            {
                GameObject canvasRoot = FindRoot(uiScene, "Canvas");
                if (FindRootOptional(gameplay, "Canvas") != null)
                    throw new InvalidOperationException("Canvas must no longer be a root in level0.");
                ValidateCanvasOwner(canvasRoot);
                ValidateNoExternalSceneReferences(canvasRoot);

                string globalId = GlobalObjectId.GetGlobalObjectIdSlow(canvasRoot).ToString();
                if (!globalId.EndsWith("-914-0", StringComparison.Ordinal))
                    throw new InvalidOperationException("Canvas root local fileID changed during extraction: " + globalId);

                EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == UiScenePath);
                if (entry == null || !entry.enabled)
                    throw new InvalidOperationException("GameplayUI must remain enabled in Build Settings.");

                string bootstrap = File.ReadAllText(BootstrapPath);
                int camera = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CameraPresentationSceneName", StringComparison.Ordinal);
                int ui = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayUISceneName", StringComparison.Ordinal);
                int catalog = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CatalogSceneName)", StringComparison.Ordinal);
                if (camera < 0 || ui <= camera || catalog <= ui ||
                    !bootstrap.Contains("gameplayUI.IsValid() && gameplayUI.isLoaded"))
                    throw new InvalidOperationException("Bootstrap must load GameplayUI after CameraPresentation and before FrontendCatalog, and include it in readiness.");

                Debug.Log("[PvZ Audit] GameplayUISceneMigration validation: PASS");
            }
            finally
            {
                if (openedUi && uiScene.IsValid() && uiScene.isLoaded)
                    EditorSceneManager.CloseScene(uiScene, true);
                if (openedGameplay && gameplay.IsValid() && gameplay.isLoaded)
                    EditorSceneManager.CloseScene(gameplay, true);
            }
        }

        private static void ValidateCanvasOwner(GameObject canvasRoot)
        {
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
            GraphicRaycaster raycaster = canvasRoot.GetComponent<GraphicRaycaster>();
            UIManager uiManager = canvasRoot.GetComponent<UIManager>();
            EventSystem eventSystem = canvasRoot.GetComponentInChildren<EventSystem>(true);
            if (!canvasRoot.activeSelf || canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
                canvas.worldCamera != null || scaler == null || raycaster == null || uiManager == null || eventSystem == null)
                throw new InvalidOperationException("GameplayUI must preserve the active Overlay Canvas, CanvasScaler, GraphicRaycaster, UIManager and nested EventSystem.");

            if (canvasRoot.GetComponentsInChildren<SeedChooser>(true).Length != 1 ||
                canvasRoot.GetComponentsInChildren<Timetable>(true).Length != 1 ||
                canvasRoot.GetComponentsInChildren<ChooseSave>(true).Length != 1 ||
                canvasRoot.GetComponentsInChildren<BattlePlayerList>(true).Length != 1)
                throw new InvalidOperationException("GameplayUI lost a required gameplay HUD presenter or owner.");
        }

        private static void ValidateNoExternalSceneReferences(GameObject canvasRoot)
        {
            foreach (Component component in canvasRoot.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                    continue;
                SerializedObject serialized;
                try { serialized = new SerializedObject(component); }
                catch { continue; }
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
                    Scene targetScene = targetObject != null ? targetObject.scene :
                        targetComponent != null ? targetComponent.gameObject.scene : default(Scene);
                    GameObject referencedObject = targetObject != null ? targetObject :
                        targetComponent != null ? targetComponent.gameObject : null;
                    if (targetScene.IsValid() && !string.IsNullOrEmpty(targetScene.path) &&
                        (targetScene.path != canvasRoot.scene.path ||
                         (referencedObject != null && referencedObject != canvasRoot &&
                          !referencedObject.transform.IsChildOf(canvasRoot.transform))))
                        throw new InvalidOperationException(component.GetType().Name + "." + property.propertyPath +
                            " points outside the Canvas owner into " + targetScene.path + ".");
                }
            }
        }

        private static void EnsureBuildSettingsEntry()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Any(scene => scene.path == UiScenePath))
                return;
            int cameraIndex = Array.FindIndex(scenes, scene => scene.path == "Assets/Scenes/CameraPresentation.unity");
            if (cameraIndex < 0)
                throw new InvalidOperationException("CameraPresentation must be in Build Settings before GameplayUI.");
            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
            Array.Copy(scenes, 0, updated, 0, cameraIndex + 1);
            updated[cameraIndex + 1] = new EditorBuildSettingsScene(UiScenePath, true);
            Array.Copy(scenes, cameraIndex + 1, updated, cameraIndex + 2, scenes.Length - cameraIndex - 1);
            EditorBuildSettings.scenes = updated;
        }

        private static Scene GetOrCreateUiScene()
        {
            Scene scene = SceneManager.GetSceneByPath(UiScenePath);
            if (scene.IsValid() && scene.isLoaded)
                return scene;
            if (File.Exists(UiScenePath))
                return EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Additive);

            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path))
            {
                if (active.rootCount != 0)
                    throw new InvalidOperationException("Save the current untitled scene before creating GameplayUI; refusing to discard unsaved scene content.");
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }
            if (!EditorSceneManager.SaveScene(scene, UiScenePath))
                throw new IOException("Could not create GameplayUI scene.");
            return scene;
        }

        private static Scene GetOrOpenScene(string path, out bool opened)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            opened = !scene.IsValid() || !scene.isLoaded;
            return opened ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : scene;
        }

        private static Scene GetOrOpenScene(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            return scene.IsValid() && scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            return FindRootOptional(scene, name) ?? throw new InvalidOperationException("Could not find root " + name + " in " + scene.path + ".");
        }

        private static GameObject FindRootOptional(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        }
    }
}
