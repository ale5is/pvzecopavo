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
    /// Extracts the complete camera/world-presentation owner while keeping its HUD-facing
    /// dependencies behind runtime registries instead of serialized cross-scene references.
    /// </summary>
    public static class CameraPresentationSceneMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string CameraScenePath = "Assets/Scenes/CameraPresentation.unity";
        private const string GameplayEffectsScenePath = "Assets/Scenes/GameplayEffects.unity";
        private const string UiScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string WorldLightingScenePath = "Assets/Scenes/WorldLighting.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";
        private const string CameraVolumeProfileGuid = "8d866a5335341e7438145eaa1007ed61";
        private const string WorldLightingProfileGuid = "47f94f6665a7ec24ba0af7e94a6bb15f";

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
                EnsureCameraVolumeProvider(cameraRoot);
                RemoveCanvasCameraBindings(uiScene, cameraRoot);

                if (cameraInGameplay != null)
                {
                    SceneManager.MoveGameObjectToScene(cameraRoot, cameraScene);
                    EditorUtility.SetDirty(cameraRoot);
                }

                EnsureBuildSettingsEntry();
                if (gameplay.isDirty && !EditorSceneManager.SaveScene(gameplay))
                    throw new IOException("Could not save level0 after removing Camera presentation bindings.");
                if (cameraScene.isDirty && !EditorSceneManager.SaveScene(cameraScene))
                    throw new IOException("Could not save CameraPresentation after moving Main Camera.");
                if (uiScene.isDirty && !EditorSceneManager.SaveScene(uiScene))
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
            Scene worldLightingScene = GetOrOpenScene(WorldLightingScenePath, out bool openedWorldLighting);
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
                CameraVolumePresentationAdapter volumeProvider = cameraRoot.GetComponent<CameraVolumePresentationAdapter>();
                UniversalAdditionalCameraData cameraData = cameraRoot.GetComponent<UniversalAdditionalCameraData>();
                Volume worldLightingVolume = worldLightingScene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Volume>(true))
                    .FirstOrDefault(candidate => LocalFileId(candidate) == 1401087722);
                SerializedProperty rendererIndex = cameraData != null
                    ? new SerializedObject(cameraData).FindProperty("m_RendererIndex")
                    : null;
                string cameraVolumeDiagnostics = "camera=" + (camera == null ? "null" : camera.tag) +
                    ", control=" + (control != null) + ", weatherProvider=" + (provider != null && provider.IsReady) +
                    ", volumeProvider=" + (volumeProvider != null && volumeProvider.IsReady) +
                    ", providerMatches=" + (volumeProvider != null && volumeProvider.Volume == volume) +
                    ", cameraVolumeId=" + (volume == null ? -1 : LocalFileId(volume)) +
                    ", worldLighting=" + (worldLightingVolume == null ? "null" : LocalFileId(worldLightingVolume).ToString()) +
                    ", worldGlobal=" + (worldLightingVolume != null && worldLightingVolume.isGlobal) +
                    ", worldPriority=" + (worldLightingVolume == null ? -1 : worldLightingVolume.priority) +
                    ", worldWeight=" + (worldLightingVolume == null ? -1 : worldLightingVolume.weight) +
                    ", worldProfileGuid=" + (worldLightingVolume == null || worldLightingVolume.sharedProfile == null ? "null" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(worldLightingVolume.sharedProfile))) +
                    ", pp=" + (cameraData != null && cameraData.renderPostProcessing) +
                    ", renderer=" + (rendererIndex == null ? -1 : rendererIndex.intValue) +
                    ", mask=" + (cameraData == null ? -1 : cameraData.volumeLayerMask.value) +
                    ", volumeEnabled=" + (volume != null && volume.enabled) +
                    ", volumeGlobal=" + (volume != null && volume.isGlobal) +
                    ", volumePriority=" + (volume == null ? -1 : volume.priority) +
                    ", volumeBlend=" + (volume == null ? -1 : volume.blendDistance) +
                    ", volumeWeight=" + (volume == null ? -1 : volume.weight) +
                    ", cameraProfileGuid=" + (volume == null || volume.sharedProfile == null ? "null" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(volume.sharedProfile)));
                if (camera == null || camera.tag != "MainCamera" || control == null || volume == null ||
                    provider == null || !provider.IsReady || volumeProvider == null || !volumeProvider.IsReady || volumeProvider.Volume != volume ||
                    LocalFileId(volume) != 5183 || worldLightingVolume == null || worldLightingVolume == volume ||
                    LocalFileId(worldLightingVolume) != 1401087722 || !worldLightingVolume.isGlobal ||
                    worldLightingVolume.priority != 0f || worldLightingVolume.weight != 1f ||
                    worldLightingVolume.sharedProfile == null || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(worldLightingVolume.sharedProfile)) != WorldLightingProfileGuid ||
                    cameraData == null || cameraData.renderPostProcessing || rendererIndex == null || rendererIndex.intValue != 1 ||
                    cameraData.volumeLayerMask.value != LayerMask.GetMask("Default") ||
                    !volume.enabled || !volume.isGlobal || volume.priority != 0f || volume.blendDistance != 0f || volume.weight != 1f ||
                    volume.sharedProfile == null || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(volume.sharedProfile)) != CameraVolumeProfileGuid)
                    throw new InvalidOperationException("Camera root must preserve its independent weather and Volume providers, original profile/renderer/layer settings, and disabled post-processing: " + cameraVolumeDiagnostics);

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
                    typeof(Timetable).GetField("volume", flags) != null ||
                    typeof(Timetable).GetField("boundVolume", flags) == null ||
                    typeof(Timetable).GetField("boundProfile", flags) == null ||
                    typeof(IWeatherWorldPresentation).GetProperty("Volume", flags) != null ||
                    typeof(WeatherWorldPresentationAdapter).GetField("volume", flags) != null ||
                    typeof(CameraVolumePresentationAdapter).GetField("volume", flags) == null)
                    throw new InvalidOperationException("Canvas presenters still contain serialized fields that point into CameraPresentation.");

                string timetableSource = File.ReadAllText("Assets/Scripts/01_Gameplay/World/Timetable.cs");
                if (!timetableSource.Contains("CameraVolumePresentationRegistry.Current") ||
                    timetableSource.Contains("WeatherWorldPresentationRegistry.Current.Volume"))
                    throw new InvalidOperationException("Timetable must bind WhiteBalance through the dedicated camera-volume registry, not the weather visual provider.");

                ValidateRegistryLifecycle();
                ValidateCameraVolumeRegistryLifecycle();
                ValidateTimetableVolumeBinding(volumeProvider, timetable, volume);
                ValidateNoCrossSceneReferences(gameplay, cameraScene, uiScene);
                ValidateBootstrapAndBuildSettings();
            }
            finally
            {
                if (openedCamera && cameraScene.IsValid() && cameraScene.isLoaded)
                    EditorSceneManager.CloseScene(cameraScene, true);
                if (openedUi && uiScene.IsValid() && uiScene.isLoaded)
                    EditorSceneManager.CloseScene(uiScene, true);
                if (openedWorldLighting && worldLightingScene.IsValid() && worldLightingScene.isLoaded)
                    EditorSceneManager.CloseScene(worldLightingScene, true);
                if (openedGameplay && gameplay.IsValid() && gameplay.isLoaded)
                    EditorSceneManager.CloseScene(gameplay, true);
            }
        }

        private static void EnsureCameraProvider(GameObject cameraRoot)
        {
            GameObject normalLightning = cameraRoot.transform.Find("NormalLightning")?.gameObject;
            SpriteRenderer scrollFog = cameraRoot.transform.Find("ScrollFog")?.GetComponent<SpriteRenderer>();
            ParticleSystem rain = cameraRoot.transform.Find("Rain")?.GetComponent<ParticleSystem>();
            ParticleSystem snow = cameraRoot.transform.Find("Snow")?.GetComponent<ParticleSystem>();
            ParticleSystem hail = cameraRoot.transform.Find("Hail")?.GetComponent<ParticleSystem>();
            if (normalLightning == null || scrollFog == null || rain == null || snow == null || hail == null)
                throw new InvalidOperationException("Main Camera is missing one of the five weather presentation children.");

            WeatherWorldPresentationAdapter provider = cameraRoot.GetComponent<WeatherWorldPresentationAdapter>();
            if (provider == null)
                provider = Undo.AddComponent<WeatherWorldPresentationAdapter>(cameraRoot);
            SerializedObject serialized = new SerializedObject(provider);
            SetExpectedReference(serialized, "normalLightning", normalLightning);
            SetExpectedReference(serialized, "scrollFog", scrollFog);
            SetExpectedReference(serialized, "rainParticle", rain);
            SetExpectedReference(serialized, "snowParticle", snow);
            SetExpectedReference(serialized, "hailParticle", hail);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(provider);
        }

        private static void EnsureCameraVolumeProvider(GameObject cameraRoot)
        {
            Volume volume = cameraRoot.GetComponent<Volume>();
            if (volume == null || volume.sharedProfile == null)
                throw new InvalidOperationException("Main Camera is missing its verified URP Volume/shared profile.");

            CameraVolumePresentationAdapter provider = cameraRoot.GetComponent<CameraVolumePresentationAdapter>();
            if (provider == null)
                provider = Undo.AddComponent<CameraVolumePresentationAdapter>(cameraRoot);
            SerializedObject serialized = new SerializedObject(provider);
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

        }

        private static void SetExpectedReference(SerializedObject serialized, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("Camera presentation adapter is missing " + propertyName + ".");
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

        private static void ValidateCameraVolumeRegistryLifecycle()
        {
            ICameraVolumePresentation previous = CameraVolumePresentationRegistry.Current;
            if (previous != null)
                CameraVolumePresentationRegistry.Unregister(previous);
            FakeCameraVolumePresentation first = new FakeCameraVolumePresentation();
            FakeCameraVolumePresentation second = new FakeCameraVolumePresentation();
            try
            {
                if (!CameraVolumePresentationRegistry.Register(first) || CameraVolumePresentationRegistry.Register(second))
                    throw new InvalidOperationException("CameraVolumePresentationRegistry must reject a second simultaneous Volume provider.");
                CameraVolumePresentationRegistry.Unregister(second);
                if (!ReferenceEquals(CameraVolumePresentationRegistry.Current, first))
                    throw new InvalidOperationException("Unregistering a non-current Volume provider must not clear the active provider.");
                CameraVolumePresentationRegistry.Unregister(first);
                if (CameraVolumePresentationRegistry.Current != null)
                    throw new InvalidOperationException("CameraVolumePresentationRegistry did not clear its active provider.");
            }
            finally
            {
                if (previous != null)
                    CameraVolumePresentationRegistry.Register(previous);
            }
        }

        private static void ValidateTimetableVolumeBinding(
            CameraVolumePresentationAdapter provider,
            Timetable timetable,
            Volume volume)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            FieldInfo whiteBalanceField = typeof(Timetable).GetField("whiteBalance", flags);
            FieldInfo boundVolumeField = typeof(Timetable).GetField("boundVolume", flags);
            FieldInfo boundProfileField = typeof(Timetable).GetField("boundProfile", flags);
            MethodInfo bindMethod = typeof(Timetable).GetMethod("TryBindCameraVolume", flags);
            if (whiteBalanceField == null || boundVolumeField == null || boundProfileField == null || bindMethod == null)
                throw new InvalidOperationException("Timetable camera-volume runtime binding fields/method are missing.");

            ICameraVolumePresentation previousProvider = CameraVolumePresentationRegistry.Current;
            object previousWhiteBalance = whiteBalanceField.GetValue(timetable);
            object previousBoundVolume = boundVolumeField.GetValue(timetable);
            object previousBoundProfile = boundProfileField.GetValue(timetable);
            WhiteBalance runtimeWhiteBalance = null;
            float runtimeValue = 0f;
            bool runtimeOverride = false;
            bool runtimeStateCaptured = false;
            try
            {
                if (previousProvider != null)
                    CameraVolumePresentationRegistry.Unregister(previousProvider);
                if (!CameraVolumePresentationRegistry.Register(provider))
                    throw new InvalidOperationException("Could not register the scene CameraVolumePresentationAdapter for Timetable validation.");

                whiteBalanceField.SetValue(timetable, null);
                boundVolumeField.SetValue(timetable, null);
                boundProfileField.SetValue(timetable, null);
                bindMethod.Invoke(timetable, null);

                runtimeWhiteBalance = whiteBalanceField.GetValue(timetable) as WhiteBalance;
                VolumeProfile runtimeProfile = volume.profile;
                VolumeProfile sharedProfile = volume.sharedProfile;
                WhiteBalance runtimeProfileWhiteBalance;
                WhiteBalance sharedWhiteBalance;
                if (runtimeWhiteBalance == null || runtimeProfile == null || sharedProfile == null || runtimeProfile == sharedProfile ||
                    !ReferenceEquals(boundVolumeField.GetValue(timetable), volume) || !ReferenceEquals(boundProfileField.GetValue(timetable), runtimeProfile) ||
                    !runtimeProfile.TryGet(out runtimeProfileWhiteBalance) || !ReferenceEquals(runtimeWhiteBalance, runtimeProfileWhiteBalance) ||
                    !sharedProfile.TryGet(out sharedWhiteBalance) || ReferenceEquals(runtimeWhiteBalance, sharedWhiteBalance))
                    throw new InvalidOperationException("Timetable must bind WhiteBalance from the Volume runtime profile instance, not the shared asset.");

                float sharedValue = sharedWhiteBalance.temperature.value;
                bool sharedOverride = sharedWhiteBalance.temperature.overrideState;
                runtimeValue = runtimeWhiteBalance.temperature.value;
                runtimeOverride = runtimeWhiteBalance.temperature.overrideState;
                runtimeStateCaptured = true;
                runtimeWhiteBalance.temperature.overrideState = true;
                runtimeWhiteBalance.temperature.value = 17f;
                timetable.LvReset();
                if (!runtimeWhiteBalance.temperature.overrideState || runtimeWhiteBalance.temperature.value != 0f ||
                    sharedWhiteBalance.temperature.value != sharedValue || sharedWhiteBalance.temperature.overrideState != sharedOverride)
                    throw new InvalidOperationException("Timetable.LvReset must reset the runtime WhiteBalance without mutating the shared Volume profile.");
            }
            finally
            {
                if (runtimeStateCaptured && runtimeWhiteBalance != null)
                {
                    runtimeWhiteBalance.temperature.value = runtimeValue;
                    runtimeWhiteBalance.temperature.overrideState = runtimeOverride;
                }
                CameraVolumePresentationRegistry.Unregister(provider);
                if (previousProvider != null)
                    CameraVolumePresentationRegistry.Register(previousProvider);
                whiteBalanceField.SetValue(timetable, previousWhiteBalance);
                boundVolumeField.SetValue(timetable, previousBoundVolume);
                boundProfileField.SetValue(timetable, previousBoundProfile);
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

        private static long LocalFileId(UnityEngine.Object target)
        {
            string[] parts = GlobalObjectId.GetGlobalObjectIdSlow(target).ToString().Split('-');
            if (parts.Length < 3 || !long.TryParse(parts[parts.Length - 2], out long id))
                throw new InvalidOperationException("Could not resolve a stable local fileID for " + target.name + ".");
            return id;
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
            public bool IsReady => false;
        }

        private sealed class FakeCameraVolumePresentation : ICameraVolumePresentation
        {
            public Volume Volume => null;
            public bool IsReady => false;
        }
    }
}
