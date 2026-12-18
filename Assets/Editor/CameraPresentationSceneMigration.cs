using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Extracts the complete camera/world-presentation owner while keeping its HUD-facing
    /// dependencies behind runtime registries instead of serialized cross-scene references.
    /// </summary>
    public static class CameraPresentationSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string CameraScenePath = "Assets/Scenes/CameraPresentation.unity";
        private const string GameplayEffectsScenePath = "Assets/Scenes/GameplayEffects.unity";
        private const string UiScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";

        [MenuItem("Tools/PvZ/Migrations/Move Main Camera into CameraPresentation")]
        public static void RunBatch()
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene cameraScene = GetOrCreateCameraScene();
            Scene gameplay = GetOrOpenScene(GameplayScenePath);
            Scene uiScene = GetOrOpenScene(UiScenePath);
            try
            {
                GameObject cameraInGameplay = FindRootOptional(gameplay, "Main Camera");
                GameObject cameraInPresentation = FindRootOptional(cameraScene, "Main Camera");
                if (cameraInGameplay != null && cameraInPresentation != null)
                    throw new InvalidOperationException("Main Camera exists in both level0 and CameraPresentation; refusing to duplicate it.");
                if (cameraInGameplay == null && cameraInPresentation == null)
                    throw new InvalidOperationException("Main Camera was not found in level0 or CameraPresentation.");

                GameObject cameraRoot = cameraInPresentation ?? cameraInGameplay;
                EnsureCameraProvider(cameraRoot);
                RemoveCanvasCameraBindings(uiScene, cameraRoot);

                if (cameraInGameplay != null)
                {
                    SceneManager.MoveGameObjectToScene(cameraRoot, cameraScene);
                    EditorUtility.SetDirty(cameraRoot);
                }

                EnsureBuildSettingsEntry();
                EditorSceneManager.MarkSceneDirty(gameplay);
                EditorSceneManager.MarkSceneDirty(cameraScene);
                EditorSceneManager.MarkSceneDirty(uiScene);
                if (!EditorSceneManager.SaveScene(gameplay))
                    throw new IOException("Could not save level0 after removing Camera presentation bindings.");
                if (!EditorSceneManager.SaveScene(cameraScene))
                    throw new IOException("Could not save CameraPresentation after moving Main Camera.");
                if (!EditorSceneManager.SaveScene(uiScene))
                    throw new IOException("Could not save GameplayUI after removing Camera presentation bindings.");

                AssetDatabase.Refresh();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] CameraPresentationSceneMigration: PASS");
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded)
                    SceneManager.SetActiveScene(previousActive);
                else if (gameplay.IsValid() && gameplay.isLoaded)
                    SceneManager.SetActiveScene(gameplay);
            }
        }

        public static void ValidateCurrentProject()
        {
            Scene gameplay = GetOrOpenScene(GameplayScenePath, out bool openedGameplay);
            Scene cameraScene = GetOrOpenScene(CameraScenePath, out bool openedCamera);
            Scene uiScene = GetOrOpenScene(UiScenePath, out bool openedUi);
            try
            {
                GameObject cameraRoot = FindRoot(cameraScene, "Main Camera");
                if (FindRootOptional(gameplay, "Main Camera") != null)
                    throw new InvalidOperationException("Main Camera must no longer be a root in level0.");
                if (!cameraRoot.activeSelf || cameraRoot.transform.childCount != 11)
                    throw new InvalidOperationException("CameraPresentation must retain the active Main Camera and all eleven original direct children.");

                Camera camera = cameraRoot.GetComponent<Camera>();
                CameraControl control = cameraRoot.GetComponent<CameraControl>();
                Volume volume = cameraRoot.GetComponent<Volume>();
                WeatherWorldPresentationAdapter provider = cameraRoot.GetComponent<WeatherWorldPresentationAdapter>();
                if (camera == null || camera.tag != "MainCamera" || control == null || volume == null ||
                    provider == null || !provider.IsReady || provider.Volume != volume)
                    throw new InvalidOperationException("Camera root must preserve Camera, CameraControl, Volume and all weather/volume provider bindings.");

                Transform seedBankTransform = cameraRoot.transform.Find("SeedBankOffline");
                Transform conveyorTransform = cameraRoot.transform.Find("ConveyorBelt");
                Transform slotTransform = cameraRoot.transform.Find("SlotMachine");
                if (seedBankTransform == null || seedBankTransform.GetComponent<SeedBank>() == null ||
                    conveyorTransform == null || conveyorTransform.GetComponent<ConveyorBelt>() == null ||
                    slotTransform == null || slotTransform.GetComponent<SlotMachine>() == null)
                    throw new InvalidOperationException("SeedBankOffline, ConveyorBelt and SlotMachine must remain under Main Camera.");

                GameObject canvasRoot = FindRoot(uiScene, "Canvas");
                Canvas canvas = canvasRoot.GetComponent<Canvas>();
                SeedChooser chooser = canvasRoot.GetComponentInChildren<SeedChooser>(true);
                Timetable timetable = canvasRoot.GetComponentInChildren<Timetable>(true);
                if (FindRootOptional(gameplay, "Canvas") != null || canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.worldCamera != null ||
                    chooser == null || timetable == null)
                    throw new InvalidOperationException("Canvas must remain ScreenSpaceOverlay and must not serialize a camera-scene Camera reference.");

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                if (typeof(SeedChooser).GetField("seedBank", flags) != null ||
                    typeof(SeedChooser).GetField("cameraControl", flags) != null ||
                    typeof(Timetable).GetField("volume", flags) != null)
                    throw new InvalidOperationException("Canvas presenters still contain serialized fields that point into CameraPresentation.");

                ValidateRegistryLifecycle();
                ValidateNoCrossSceneReferences(gameplay, cameraScene, uiScene);
                ValidateBootstrapAndBuildSettings();
            }
            finally
            {
                if (openedCamera && cameraScene.IsValid() && cameraScene.isLoaded)
                    EditorSceneManager.CloseScene(cameraScene, true);
                if (openedUi && uiScene.IsValid() && uiScene.isLoaded)
                    EditorSceneManager.CloseScene(uiScene, true);
                if (openedGameplay && gameplay.IsValid() && gameplay.isLoaded)
                    EditorSceneManager.CloseScene(gameplay, true);
            }
        }

        private static void EnsureCameraProvider(GameObject cameraRoot)
        {
            Volume volume = cameraRoot.GetComponent<Volume>();
            GameObject normalLightning = cameraRoot.transform.Find("NormalLightning")?.gameObject;
            SpriteRenderer scrollFog = cameraRoot.transform.Find("ScrollFog")?.GetComponent<SpriteRenderer>();
            ParticleSystem rain = cameraRoot.transform.Find("Rain")?.GetComponent<ParticleSystem>();
            ParticleSystem snow = cameraRoot.transform.Find("Snow")?.GetComponent<ParticleSystem>();
            ParticleSystem hail = cameraRoot.transform.Find("Hail")?.GetComponent<ParticleSystem>();
            if (volume == null || normalLightning == null || scrollFog == null || rain == null || snow == null || hail == null)
                throw new InvalidOperationException("Main Camera is missing its verified Volume or one of the five weather presentation children.");

            WeatherWorldPresentationAdapter provider = cameraRoot.GetComponent<WeatherWorldPresentationAdapter>();
            if (provider == null)
                provider = Undo.AddComponent<WeatherWorldPresentationAdapter>(cameraRoot);
            SerializedObject serialized = new SerializedObject(provider);
            SetExpectedReference(serialized, "normalLightning", normalLightning);
            SetExpectedReference(serialized, "scrollFog", scrollFog);
            SetExpectedReference(serialized, "rainParticle", rain);
            SetExpectedReference(serialized, "snowParticle", snow);
            SetExpectedReference(serialized, "hailParticle", hail);
            SetExpectedReference(serialized, "volume", volume);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(provider);
        }

        private static void RemoveCanvasCameraBindings(Scene uiScene, GameObject cameraRoot)
        {
            GameObject canvasRoot = FindRoot(uiScene, "Canvas");
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                throw new InvalidOperationException("Canvas is not ScreenSpaceOverlay; refusing to clear its world camera binding.");
            if (canvas.worldCamera != null && canvas.worldCamera != cameraRoot.GetComponent<Camera>())
                throw new InvalidOperationException("Canvas references a camera other than the verified Main Camera.");
            canvas.worldCamera = null;

            SeedChooser chooser = canvasRoot.GetComponentInChildren<SeedChooser>(true);
            Timetable timetable = canvasRoot.GetComponentInChildren<Timetable>(true);
            if (chooser == null || timetable == null)
                throw new InvalidOperationException("Canvas SeedChooser or Timetable presenter is missing.");

            SerializedObject chooserSerialized = new SerializedObject(chooser);
            SerializedProperty seedBank = chooserSerialized.FindProperty("seedBank");
            SerializedProperty cameraControl = chooserSerialized.FindProperty("cameraControl");
            if (seedBank != null && seedBank.objectReferenceValue != null &&
                seedBank.objectReferenceValue != cameraRoot.transform.Find("SeedBankOffline")?.GetComponent<SeedBank>())
                throw new InvalidOperationException("SeedChooser.seedBank no longer points to the original SeedBank.");
            if (cameraControl != null && cameraControl.objectReferenceValue != null &&
                cameraControl.objectReferenceValue != cameraRoot.GetComponent<CameraControl>())
                throw new InvalidOperationException("SeedChooser.cameraControl no longer points to the original CameraControl.");
            if (seedBank != null)
                seedBank.objectReferenceValue = null;
            if (cameraControl != null)
                cameraControl.objectReferenceValue = null;
            chooserSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject timetableSerialized = new SerializedObject(timetable);
            SerializedProperty volume = timetableSerialized.FindProperty("volume");
            if (volume != null && volume.objectReferenceValue != null && volume.objectReferenceValue != cameraRoot.GetComponent<Volume>())
                throw new InvalidOperationException("Timetable.volume no longer points to the original Main Camera Volume.");
            if (volume != null)
                volume.objectReferenceValue = null;
            timetableSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetExpectedReference(SerializedObject serialized, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("WeatherWorldPresentationAdapter is missing " + propertyName + ".");
            if (property.objectReferenceValue != null && property.objectReferenceValue != expected)
                throw new InvalidOperationException("Refusing to overwrite a different camera presentation binding: " + propertyName + ".");
            property.objectReferenceValue = expected;
        }

        private static void ValidateRegistryLifecycle()
        {
            IWeatherWorldPresentation previous = WeatherWorldPresentationRegistry.Current;
            if (previous != null)
                WeatherWorldPresentationRegistry.Unregister(previous);
            FakeWeatherPresentation first = new FakeWeatherPresentation();
            FakeWeatherPresentation second = new FakeWeatherPresentation();
            try
            {
                if (!WeatherWorldPresentationRegistry.Register(first) || WeatherWorldPresentationRegistry.Register(second))
                    throw new InvalidOperationException("WeatherWorldPresentationRegistry must reject a second simultaneous camera provider.");
                WeatherWorldPresentationRegistry.Unregister(second);
                if (!ReferenceEquals(WeatherWorldPresentationRegistry.Current, first))
                    throw new InvalidOperationException("Unregistering a non-current camera provider must not clear the active provider.");
                WeatherWorldPresentationRegistry.Unregister(first);
                if (WeatherWorldPresentationRegistry.Current != null)
                    throw new InvalidOperationException("WeatherWorldPresentationRegistry did not clear its active provider.");
            }
            finally
            {
                if (previous != null)
                    WeatherWorldPresentationRegistry.Register(previous);
            }
        }

        private static void ValidateNoCrossSceneReferences(params Scene[] scenes)
        {
            foreach (Scene scene in scenes)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (component == null)
                            continue;
                        SerializedProperty property = new SerializedObject(component).GetIterator();
                        bool enterChildren = true;
                        while (property.Next(enterChildren))
                        {
                            enterChildren = false;
                            if (property.propertyType != SerializedPropertyType.ObjectReference)
                                continue;
                            UnityEngine.Object target = property.objectReferenceValue;
                            GameObject targetObject = target as GameObject;
                            Component targetComponent = target as Component;
                            Scene targetScene = targetObject != null ? targetObject.scene :
                                targetComponent != null ? targetComponent.gameObject.scene : default(Scene);
                            if (targetScene.IsValid() && !string.IsNullOrEmpty(targetScene.path) && targetScene.path != scene.path)
                                throw new InvalidOperationException(component.GetType().Name + "." + property.propertyPath +
                                    " retains a cross-scene reference from " + scene.path + " to " + targetScene.path + ".");
                        }
                    }
                }
            }
        }

        private static void ValidateBootstrapAndBuildSettings()
        {
            string bootstrap = File.ReadAllText(BootstrapPath);
            int gameplayWorld = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayWorldSceneName", StringComparison.Ordinal);
            int gameplayEffects = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayEffectsSceneName", StringComparison.Ordinal);
            int cameraPresentation = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CameraPresentationSceneName", StringComparison.Ordinal);
            int gameplayUI = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayUISceneName", StringComparison.Ordinal);
            int catalog = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CatalogSceneName)", StringComparison.Ordinal);
            if (gameplayWorld < 0 || gameplayEffects <= gameplayWorld || cameraPresentation <= gameplayEffects || gameplayUI <= cameraPresentation || catalog <= gameplayUI ||
                !bootstrap.Contains("gameplayEffects.IsValid() && gameplayEffects.isLoaded") ||
                !bootstrap.Contains("cameraPresentation.IsValid() && cameraPresentation.isLoaded") ||
                !bootstrap.Contains("gameplayUI.IsValid() && gameplayUI.isLoaded"))
                throw new InvalidOperationException("Bootstrap must load CameraPresentation and GameplayUI after GameplayWorld and include them in readiness.");

            EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == CameraScenePath);
            if (entry == null || !entry.enabled)
                throw new InvalidOperationException("CameraPresentation must remain enabled in Build Settings.");
            EditorBuildSettingsScene uiEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == UiScenePath);
            if (uiEntry == null || !uiEntry.enabled)
                throw new InvalidOperationException("GameplayUI must remain enabled in Build Settings.");
            EditorBuildSettingsScene effectsEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == GameplayEffectsScenePath);
            if (effectsEntry == null || !effectsEntry.enabled)
                throw new InvalidOperationException("GameplayEffects must remain enabled in Build Settings.");
        }

        private static void EnsureBuildSettingsEntry()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Any(scene => scene.path == CameraScenePath))
                return;

            int gameplayWorldIndex = Array.FindIndex(scenes, scene => scene.path == "Assets/Scenes/GameplayWorld.unity");
            if (gameplayWorldIndex < 0)
                throw new InvalidOperationException("GameplayWorld must be in Build Settings before CameraPresentation.");
            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
            Array.Copy(scenes, 0, updated, 0, gameplayWorldIndex + 1);
            updated[gameplayWorldIndex + 1] = new EditorBuildSettingsScene(CameraScenePath, true);
            Array.Copy(scenes, gameplayWorldIndex + 1, updated, gameplayWorldIndex + 2, scenes.Length - gameplayWorldIndex - 1);
            EditorBuildSettings.scenes = updated;
        }

        private static Scene GetOrCreateCameraScene()
        {
            Scene scene = SceneManager.GetSceneByPath(CameraScenePath);
            if (scene.IsValid() && scene.isLoaded)
                return scene;
            if (File.Exists(CameraScenePath))
                return EditorSceneManager.OpenScene(CameraScenePath, OpenSceneMode.Additive);
            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path))
            {
                if (active.rootCount != 0)
                    throw new InvalidOperationException("Save the current untitled scene before creating CameraPresentation; refusing to discard unsaved scene content.");
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }
            if (!EditorSceneManager.SaveScene(scene, CameraScenePath))
                throw new IOException("Could not create CameraPresentation scene.");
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

        private sealed class FakeWeatherPresentation : IWeatherWorldPresentation
        {
            public GameObject NormalLightning => null;
            public SpriteRenderer ScrollFog => null;
            public ParticleSystem RainParticle => null;
            public ParticleSystem SnowParticle => null;
            public ParticleSystem HailParticle => null;
            public Volume Volume => null;
            public bool IsReady => false;
        }
    }
}
