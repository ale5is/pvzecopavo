using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pavo.EditorAudit
{
    public static class GlobalEffectStateServiceMigration
    {
        private const string ScenePath = "Assets/Scenes/level0.unity";
        private const string MapPath = "AuditReports/UnityEditor/GlobalEffectStateService-migration-map.csv";
        private const string SummaryPath = "AuditReports/UnityEditor/GlobalEffectStateService-migration-summary.md";

        [MenuItem("Tools/PvZ/Migrate Global Effect State Ownership")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            try
            {
                Run();
                Debug.Log("GlobalEffectStateServiceMigration: PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static void Run()
        {
            const string extractedManagersPath = "Assets/Scenes/GameplayWorld.unity";
            Scene extractedManagersScene = SceneManager.GetSceneByPath(extractedManagersPath);
            bool openedExtractedManagersScene = !extractedManagersScene.IsValid() || !extractedManagersScene.isLoaded;
            if (openedExtractedManagersScene && File.Exists(extractedManagersPath))
                extractedManagersScene = EditorSceneManager.OpenScene(extractedManagersPath, OpenSceneMode.Additive);
            bool managersAlreadyExtracted = false;
            if (extractedManagersScene.IsValid() && extractedManagersScene.isLoaded)
            {
                foreach (GameObject root in extractedManagersScene.GetRootGameObjects())
                {
                    if (root.name == "Managers")
                    {
                        managersAlreadyExtracted = true;
                        break;
                    }
                }
            }
            if (openedExtractedManagersScene && extractedManagersScene.IsValid() && extractedManagersScene.isLoaded)
                EditorSceneManager.CloseScene(extractedManagersScene, true);
            if (managersAlreadyExtracted)
            {
                ValidateCurrentProject();
                return;
            }
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Level scene is missing.", ScenePath);

            string sourceYaml = File.ReadAllText(ScenePath);
            List<GobalEffect> legacyEffects = ReadLegacyEffects(sourceYaml);
            string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject managers = FindRoot(scene, "Managers");
            GameObject canvas = FindRoot(scene, "Canvas");
            SkyManager skyManager = managers.GetComponentInChildren<SkyManager>(true);
            PlantManager plantManager = managers.GetComponentInChildren<PlantManager>(true);
            ZombieManager zombieManager = managers.GetComponentInChildren<ZombieManager>(true);
            SkyManagerGameplayPortsAdapter portsAdapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
            GobalEffManager presenter = FindSinglePresenter(scene);
            PvPSelector pvpSelector = portsAdapter != null
                ? new SerializedObject(portsAdapter).FindProperty("pvpSelector")?.objectReferenceValue as PvPSelector
                : null;

            if (skyManager == null || plantManager == null || zombieManager == null || portsAdapter == null || presenter == null || pvpSelector == null)
                throw new InvalidOperationException("Expected the existing Managers, plant/zombie owners, Canvas PvP port, EffPanel presenter and PvPSelector bindings.");
            if (managers.GetComponents<GlobalEffectStateService>().Length > 1)
                throw new InvalidOperationException("Managers already contains duplicate GlobalEffectStateService components.");

            GlobalEffectStateService[] sceneServices = FindAllStateServices(scene);
            if (sceneServices.Length > 1)
                throw new InvalidOperationException("The scene contains more than one GlobalEffectStateService.");
            if (sceneServices.Length == 1 && sceneServices[0].gameObject != managers)
                throw new InvalidOperationException("GlobalEffectStateService already exists outside the Managers owner.");

            string managersId = GetGameObjectGlobalId(sourceYaml, "Managers", sceneGuid);
            string skyManagerId = GetComponentGlobalId(sourceYaml, "Assets/Scripts/01_Gameplay/World/SkyManager.cs", sceneGuid);
            string canvasId = GetGameObjectGlobalId(sourceYaml, "Canvas", sceneGuid);
            string adapterId = GetComponentGlobalId(sourceYaml, "Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs", sceneGuid);
            string presenterId = GetComponentGlobalId(sourceYaml, "Assets/Scripts/00_Core/GobalEffManager.cs", sceneGuid);
            string pvpSelectorId = GetComponentGlobalId(sourceYaml, "Assets/Scripts/03_Multiplayer/PvPSelector.cs", sceneGuid);
            string plantManagerId = GetComponentGlobalId(sourceYaml, "Assets/Scripts/00_Core/PlantManager.cs", sceneGuid);
            string zombieManagerId = GetComponentGlobalId(sourceYaml, "Assets/Scripts/00_Core/ZombieManager.cs", sceneGuid);
            List<string> imageStates = CaptureImageStates(presenter, sourceYaml, sceneGuid);

            GlobalEffectStateService service = sceneServices.Length == 1
                ? sceneServices[0]
                : Undo.AddComponent<GlobalEffectStateService>(managers);
            SerializedObject serviceSerialized = new SerializedObject(service);
            SerializedProperty effectsProperty = serviceSerialized.FindProperty("activeEffects");
            if (effectsProperty == null || !effectsProperty.isArray)
                throw new InvalidOperationException("GlobalEffectStateService.activeEffects is not serialized as a list.");
            SerializedProperty plantManagerProperty = serviceSerialized.FindProperty("plantManager");
            SerializedProperty zombieManagerProperty = serviceSerialized.FindProperty("zombieManager");
            if (plantManagerProperty == null || zombieManagerProperty == null)
                throw new InvalidOperationException("GlobalEffectStateService must expose explicit PlantManager and ZombieManager Inspector bindings.");
            if ((plantManagerProperty.objectReferenceValue != null && plantManagerProperty.objectReferenceValue != plantManager) ||
                (zombieManagerProperty.objectReferenceValue != null && zombieManagerProperty.objectReferenceValue != zombieManager))
                throw new InvalidOperationException("GlobalEffectStateService already references different plant/zombie owners; refusing to overwrite them.");
            plantManagerProperty.objectReferenceValue = plantManager;
            zombieManagerProperty.objectReferenceValue = zombieManager;

            List<GobalEffect> currentEffects = ReadEffects(effectsProperty);
            if (sceneServices.Length == 0 || (currentEffects.Count == 0 && legacyEffects.Count > 0))
                WriteEffects(effectsProperty, legacyEffects);
            else if (legacyEffects.Count > 0 && !SameEffects(currentEffects, legacyEffects))
                throw new InvalidOperationException("Legacy CurrEffects differs from the existing state service; refusing to overwrite either state.");
            serviceSerialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject adapterSerialized = new SerializedObject(portsAdapter);
            SerializedProperty pvpProperty = adapterSerialized.FindProperty("pvpSelector");
            if (pvpProperty == null || pvpProperty.objectReferenceValue != pvpSelector)
                throw new InvalidOperationException("The Canvas PvP adapter no longer owns its original PvPSelector target.");
            if (adapterSerialized.FindProperty("globalEffectManager") != null)
                throw new InvalidOperationException("Canvas adapter still serializes the former GobalEffManager dependency.");

            SerializedObject skySerialized = new SerializedObject(skyManager);
            SerializedProperty gameplayPortsProperty = skySerialized.FindProperty("gameplayPortsComponent");
            const BindingFlags skyFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo mapManagerProperty = typeof(SkyManager).GetProperty("mapManager", skyFlags);
            if (gameplayPortsProperty == null || gameplayPortsProperty.objectReferenceValue != portsAdapter)
                throw new InvalidOperationException("SkyManager no longer points to its original PvP resolver adapter.");
            if (mapManagerProperty == null || mapManagerProperty.PropertyType != typeof(MapManager) ||
                typeof(SkyManager).GetField("mapManager", skyFlags) != null || !(skyManager is IWeatherStateProvider))
                throw new InvalidOperationException("SkyManager must provide weather state and current temperature through its WorldRuntime MapManager singleton.");

            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save level0 after extracting global effect state ownership.");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            scene = SceneManager.GetActiveScene();
            ValidateSceneBindings(scene, managersId, skyManagerId, canvasId, adapterId, presenterId, pvpSelectorId, plantManagerId, zombieManagerId, imageStates);
            ValidatePreviewSceneBehavior();
            managers = FindRoot(scene, "Managers");
            canvas = FindRoot(scene, "Canvas");
            service = managers.GetComponent<GlobalEffectStateService>();
            presenter = FindSinglePresenter(scene);
            portsAdapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
            Directory.CreateDirectory("AuditReports/UnityEditor");
            WriteReports(scene, service, presenter, portsAdapter, legacyEffects, imageStates);
        }

        /// <summary>
        /// Read-only validation called by ProjectAuditRunner after scene and reference inspection.
        /// </summary>
        public static void ValidateCurrentProject()
        {
            const string gameplayPath = "Assets/Scenes/level0.unity";
            const string uiPath = "Assets/Scenes/GameplayUI.unity";
            const string managersPath = "Assets/Scenes/GameplayWorld.unity";
            Scene gameplay = SceneManager.GetSceneByPath(gameplayPath);
            Scene gameplayUI = SceneManager.GetSceneByPath(uiPath);
            Scene managersScene = SceneManager.GetSceneByPath(managersPath);
            bool openedGameplay = false;
            bool openedGameplayUI = false;
            bool openedManagers = false;
            if (!gameplay.IsValid() || !gameplay.isLoaded)
            {
                gameplay = EditorSceneManager.OpenScene(gameplayPath, OpenSceneMode.Additive);
                openedGameplay = true;
            }
            if (!gameplayUI.IsValid() || !gameplayUI.isLoaded)
            {
                gameplayUI = EditorSceneManager.OpenScene(uiPath, OpenSceneMode.Additive);
                openedGameplayUI = true;
            }
            if (!managersScene.IsValid() || !managersScene.isLoaded)
            {
                managersScene = EditorSceneManager.OpenScene(managersPath, OpenSceneMode.Additive);
                openedManagers = true;
            }

            try
            {
                GameObject managers = FindRootInScene(managersScene, "Managers");
                GameObject canvas = FindRootInScene(gameplayUI, "Canvas");
                SkyManager skyManager = managers.GetComponentInChildren<SkyManager>(true);
                PlantManager plantManager = managers.GetComponentInChildren<PlantManager>(true);
                ZombieManager zombieManager = managers.GetComponentInChildren<ZombieManager>(true);
                SkyManagerGameplayPortsAdapter adapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
                WeatherPresentationAdapter weatherAdapter = canvas.GetComponent<WeatherPresentationAdapter>();
                GobalEffManager presenter = FindSinglePresenter(gameplayUI);
                GlobalEffectStateService[] services = FindAllStateServices(managersScene);
                if (skyManager == null || plantManager == null || zombieManager == null || adapter == null ||
                    weatherAdapter == null || presenter == null || services.Length != 1)
                    throw new InvalidOperationException("Expected GameplayWorld Managers owners, level0 Canvas ports and one EffPanel presenter.");

                GlobalEffectStateService service = services[0];
                if (service.gameObject.name != "GlobalEffectStateService" || service.gameObject.scene != managersScene ||
                    service.transform.parent != null || service.transform.childCount != 0 || !service.gameObject.activeSelf || !service.enabled ||
                    managers.GetComponents<GlobalEffectStateService>().Length != 0)
                    throw new InvalidOperationException("GlobalEffectStateService must have its own active root in GameplayWorld, separate from Managers.");

                SerializedObject serviceSerialized = new SerializedObject(service);
                SerializedProperty plantProperty = serviceSerialized.FindProperty("plantManager");
                SerializedProperty zombieProperty = serviceSerialized.FindProperty("zombieManager");
                if (plantProperty == null || zombieProperty == null ||
                    plantProperty.objectReferenceValue != plantManager || zombieProperty.objectReferenceValue != zombieManager)
                    throw new InvalidOperationException("GlobalEffectStateService must retain its same-scene PlantManager and ZombieManager bindings.");

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                PropertyInfo pvpTeams = typeof(SkyManager).GetProperty("PvpTeams", flags);
                if (pvpTeams == null || pvpTeams.PropertyType != typeof(IPvpTeamResolver) ||
                    typeof(SkyManager).GetField("gameplayPortsComponent", flags) != null ||
                    typeof(SkyManager).GetField("globalEffectPresentationComponent", flags) != null ||
                    typeof(SkyManager).GetField("gobalEffManager", flags) != null)
                    throw new InvalidOperationException("SkyManager must resolve PvP and global-effect state without serialized Canvas references.");

                SerializedObject adapterSerialized = new SerializedObject(adapter);
                SerializedProperty pvp = adapterSerialized.FindProperty("pvpSelector");
                if (pvp == null || pvp.objectReferenceValue == null || adapterSerialized.FindProperty("globalEffectManager") != null)
                    throw new InvalidOperationException("Canvas adapter must retain its PvPSelector and must not own global-effect state.");

                GlobalEffectViewAdapter presenterView = presenter.GetComponent<GlobalEffectViewAdapter>();
                SerializedObject presenterViewSerialized = presenterView != null ? new SerializedObject(presenterView) : null;
                SerializedProperty images = presenterViewSerialized != null ? presenterViewSerialized.FindProperty("effImages") : null;
                if (images == null || !images.isArray || images.arraySize != 6)
                    throw new InvalidOperationException("EffPanel GlobalEffectViewAdapter must preserve its six original icon Image bindings.");
                for (int i = 0; i < images.arraySize; i++)
                {
                    if (images.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        throw new InvalidOperationException("EffPanel icon Image binding " + i + " is missing.");
                }

                string uiYaml = File.ReadAllText(uiPath);
                string managersYaml = File.ReadAllText(managersPath);
                if (uiYaml.Contains("  CurrEffects:") || uiYaml.Contains("  globalEffectManager:") ||
                    managersYaml.Contains("  gameplayPortsComponent:") || managersYaml.Contains("  weatherPresentationComponent:"))
                    throw new InvalidOperationException("Legacy global-effect state or cross-scene presentation fields remain in serialized scenes.");

                if (!SourceContains("Assets/Scripts/01_Gameplay/World/SkyManager.Weather.cs", "GlobalEffectStateRegistry.RefreshFromWeather(this)") ||
                    SourceContains("Assets/Scripts/01_Gameplay/World/SkyManager.cs", "IGlobalEffectPresentation") ||
                    SourceContains("Assets/Scripts/01_Gameplay/World/SkyManager.Weather.cs", "IGlobalEffectPresentation") ||
                    SourceContains("Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs", "GobalEffManager"))
                    throw new InvalidOperationException("Gameplay still depends on the Canvas global-effect presenter.");

                ValidatePreviewSceneBehavior();
            }
            finally
            {
                if (openedManagers && managersScene.IsValid() && managersScene.isLoaded)
                    EditorSceneManager.CloseScene(managersScene, true);
                if (openedGameplayUI && gameplayUI.IsValid() && gameplayUI.isLoaded)
                    EditorSceneManager.CloseScene(gameplayUI, true);
                if (openedGameplay && gameplay.IsValid() && gameplay.isLoaded)
                    EditorSceneManager.CloseScene(gameplay, true);
            }
        }

        private static void ValidateSceneBindings(
            Scene scene,
            string expectedManagersId,
            string expectedSkyManagerId,
            string expectedCanvasId,
            string expectedAdapterId,
            string expectedPresenterId,
            string expectedPvpSelectorId,
            string expectedPlantManagerId,
            string expectedZombieManagerId,
            List<string> expectedImageStates)
        {
            GameObject managers = FindRoot(scene, "Managers");
            GameObject canvas = FindRoot(scene, "Canvas");
            SkyManager skyManager = managers.GetComponentInChildren<SkyManager>(true);
            SkyManagerGameplayPortsAdapter adapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
            GobalEffManager presenter = FindSinglePresenter(scene);
            GlobalEffectStateService[] services = FindAllStateServices(scene);
            if (skyManager == null || adapter == null || presenter == null || services.Length != 1)
                throw new InvalidOperationException("Expected exactly one Managers-owned state service, one Canvas PvP adapter and one EffPanel presenter.");

            GlobalEffectStateService service = services[0];
            if (service.gameObject != managers || managers.GetComponents<GlobalEffectStateService>().Length != 1)
                throw new InvalidOperationException("GlobalEffectStateService must have exactly one owner on the Managers root.");

            SerializedObject serviceSerialized = new SerializedObject(service);
            SerializedProperty plantManagerProperty = serviceSerialized.FindProperty("plantManager");
            SerializedProperty zombieManagerProperty = serviceSerialized.FindProperty("zombieManager");
            if (plantManagerProperty == null || zombieManagerProperty == null ||
                plantManagerProperty.objectReferenceValue != managers.GetComponentInChildren<PlantManager>(true) ||
                zombieManagerProperty.objectReferenceValue != managers.GetComponentInChildren<ZombieManager>(true))
                throw new InvalidOperationException("GlobalEffectStateService must serialize the existing Managers-owned PlantManager and ZombieManager dependencies.");
            if (managers.GetComponentInChildren<PlantManager>(true) == null || managers.GetComponentInChildren<ZombieManager>(true) == null)
                throw new InvalidOperationException("Managers is missing a plant or zombie speed-reset owner.");

            SerializedObject skySerialized = new SerializedObject(skyManager);
            SerializedProperty portsProperty = skySerialized.FindProperty("gameplayPortsComponent");
            const BindingFlags skyFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo mapManagerProperty = typeof(SkyManager).GetProperty("mapManager", skyFlags);
            if (portsProperty == null || portsProperty.objectReferenceValue != adapter)
                throw new InvalidOperationException("SkyManager gameplayPortsComponent must retain the existing Canvas adapter.");
            if (mapManagerProperty == null || mapManagerProperty.PropertyType != typeof(MapManager) ||
                typeof(SkyManager).GetField("mapManager", skyFlags) != null || !(skyManager is IWeatherStateProvider))
                throw new InvalidOperationException("SkyManager must expose current temperature through the WorldRuntime MapManager singleton.");
            if (skySerialized.FindProperty("globalEffectPresentationComponent") != null ||
                skySerialized.FindProperty("gobalEffManager") != null)
                throw new InvalidOperationException("SkyManager retains a legacy global-effect presentation field.");

            SerializedObject adapterSerialized = new SerializedObject(adapter);
            SerializedProperty pvpProperty = adapterSerialized.FindProperty("pvpSelector");
            if (pvpProperty == null || pvpProperty.objectReferenceValue == null ||
                adapterSerialized.FindProperty("globalEffectManager") != null)
                throw new InvalidOperationException("Canvas adapter must own only the PvP selector, not global effect state or presentation.");

            GlobalEffectViewAdapter presenterView = presenter.GetComponent<GlobalEffectViewAdapter>();
            SerializedObject presenterViewSerialized = presenterView != null ? new SerializedObject(presenterView) : null;
            SerializedProperty imagesProperty = presenterViewSerialized != null ? presenterViewSerialized.FindProperty("effImages") : null;
            if (imagesProperty == null || !imagesProperty.isArray || imagesProperty.arraySize != 6)
                throw new InvalidOperationException("EffPanel GlobalEffectViewAdapter must preserve its six original icon Image bindings.");
            for (int i = 0; i < imagesProperty.arraySize; i++)
            {
                if (imagesProperty.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    throw new InvalidOperationException("EffPanel icon Image binding " + i + " is missing.");
            }

            string sceneYaml = File.ReadAllText(ScenePath);
            string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            if (expectedManagersId != null && GetGameObjectGlobalId(sceneYaml, "Managers", sceneGuid) != expectedManagersId)
                throw new InvalidOperationException("Managers root identity changed.");
            if (expectedSkyManagerId != null && GetComponentGlobalId(sceneYaml, "Assets/Scripts/01_Gameplay/World/SkyManager.cs", sceneGuid) != expectedSkyManagerId)
                throw new InvalidOperationException("SkyManager identity changed.");
            if (expectedCanvasId != null && GetGameObjectGlobalId(sceneYaml, "Canvas", sceneGuid) != expectedCanvasId)
                throw new InvalidOperationException("Canvas root identity changed.");
            if (expectedAdapterId != null && GetComponentGlobalId(sceneYaml, "Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs", sceneGuid) != expectedAdapterId)
                throw new InvalidOperationException("SkyManager gameplay adapter identity changed.");
            if (expectedPresenterId != null && GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/GobalEffManager.cs", sceneGuid) != expectedPresenterId)
                throw new InvalidOperationException("EffPanel presenter identity changed.");
            if (expectedPvpSelectorId != null && GetComponentGlobalId(sceneYaml, "Assets/Scripts/03_Multiplayer/PvPSelector.cs", sceneGuid) != expectedPvpSelectorId)
                throw new InvalidOperationException("PvPSelector identity changed.");
            if (expectedPlantManagerId != null && GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/PlantManager.cs", sceneGuid) != expectedPlantManagerId)
                throw new InvalidOperationException("PlantManager identity changed.");
            if (expectedZombieManagerId != null && GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/ZombieManager.cs", sceneGuid) != expectedZombieManagerId)
                throw new InvalidOperationException("ZombieManager identity changed.");
            if (expectedImageStates != null && !SameStrings(expectedImageStates, CaptureImageStates(presenter, sceneYaml, sceneGuid)))
                throw new InvalidOperationException("One or more EffPanel icon Image identities or visual bindings changed.");

            if (sceneYaml.Contains("  CurrEffects:") || sceneYaml.Contains("  globalEffectManager:"))
                throw new InvalidOperationException("Legacy state/presentation serialized fields remain in level0.");

            if (!SourceContains("Assets/Scripts/01_Gameplay/World/SkyManager.Weather.cs", "GlobalEffectStateRegistry.RefreshFromWeather(this)") ||
                SourceContains("Assets/Scripts/01_Gameplay/World/SkyManager.cs", "IGlobalEffectPresentation") ||
                SourceContains("Assets/Scripts/01_Gameplay/World/SkyManager.Weather.cs", "IGlobalEffectPresentation") ||
                SourceContains("Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs", "GobalEffManager"))
                throw new InvalidOperationException("Gameplay still depends on the Canvas global-effect presenter.");
        }

        private static void ValidatePreviewSceneBehavior()
        {
            Scene preview = EditorSceneManager.NewPreviewScene();
            IGlobalEffectState previousState = GlobalEffectStateRegistry.Current;
            GobalEffManager previousPresenter = GobalEffManager.Instance;
            NormalSprite previousNormalSprite = NormalSprite.Instance;
            PlantManager previousPlantManager = PlantManager.Instance;
            ZombieManager previousZombieManager = ZombieManager.Instance;
            GlobalEffectStateService service = null;
            GobalEffManager presenter = null;
            Action observer = null;
            int notifications = 0;

            try
            {
                if (previousState != null)
                    GlobalEffectStateRegistry.Unregister(previousState);
                PlantManager.Instance = null;
                ZombieManager.Instance = null;
                NormalSprite.Instance = null;

                GameObject serviceObject = new GameObject("GlobalEffectStateService Preview Test");
                SceneManager.MoveGameObjectToScene(serviceObject, preview);
                serviceObject.SetActive(false);
                service = serviceObject.AddComponent<GlobalEffectStateService>();
                if (GlobalEffectStateRegistry.Current != null)
                    GlobalEffectStateRegistry.Unregister(GlobalEffectStateRegistry.Current);
                InvokeLifecycle(service, "OnEnable");
                if (!ReferenceEquals(GlobalEffectStateRegistry.Current, service))
                    throw new InvalidOperationException("Preview state service could not register as the unique owner. Current=" +
                        (GlobalEffectStateRegistry.Current == null ? "null" : GlobalEffectStateRegistry.Current.GetType().FullName) +
                        "; enabled=" + service.enabled + ".");

                GameObject duplicateObject = new GameObject("Duplicate GlobalEffectStateService Preview Test");
                SceneManager.MoveGameObjectToScene(duplicateObject, preview);
                duplicateObject.SetActive(false);
                GlobalEffectStateService duplicate = duplicateObject.AddComponent<GlobalEffectStateService>();
                if (GlobalEffectStateRegistry.Register(duplicate) || !ReferenceEquals(GlobalEffectStateRegistry.Current, service))
                    throw new InvalidOperationException("Registry accepted a second global effect-state owner.");

                GameObject presenterObject = new GameObject("Global Effect Icon Presenter Preview Test");
                SceneManager.MoveGameObjectToScene(presenterObject, preview);
                presenterObject.SetActive(false);
                List<Image> images = new List<Image>();
                for (int i = 0; i < 6; i++)
                {
                    GameObject imageObject = new GameObject("Effect Icon " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    imageObject.transform.SetParent(presenterObject.transform, false);
                    images.Add(imageObject.GetComponent<Image>());
                }

                GlobalEffectViewAdapter presenterView = presenterObject.AddComponent<GlobalEffectViewAdapter>();
                SerializedObject presenterViewSerialized = new SerializedObject(presenterView);
                SerializedProperty imagesProperty = presenterViewSerialized.FindProperty("effImages");
                imagesProperty.arraySize = images.Count;
                for (int i = 0; i < images.Count; i++)
                    imagesProperty.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
                presenterViewSerialized.ApplyModifiedPropertiesWithoutUndo();

                presenter = presenterObject.AddComponent<GobalEffManager>();

                InvokeLifecycle(presenter, "Awake");
                InvokeLifecycle(presenter, "OnEnable");
                observer = () => notifications++;
                GlobalEffectStateRegistry.StateChanged += observer;

                WeatherStateTestDouble weather = new WeatherStateTestDouble
                {
                    RainScale = 1,
                    SnowScale = 0,
                    Time = 700,
                    Temperature = 15f
                };
                service.RefreshFromWeather(weather);
                if (service.ActiveEffects.Count != 2)
                    throw new InvalidOperationException("Rain/day conditions did not change the effect state.");
                AssertVisibleIcons(images, 2, "RainCool + SunTypeIncrease");
                if (service.ActiveEffects.Count != 2 ||
                    service.ActiveEffects[0] != GobalEffect.RainCool ||
                    service.ActiveEffects[1] != GobalEffect.SunTypeIncrease)
                    throw new InvalidOperationException("Rain/day effect ordering differs from the original CurrEffects ordering.");

                if (service.ApplyWeatherConditions(1, 0, 700, 15f) || notifications != 1)
                    throw new InvalidOperationException("An unchanged weather sample caused a duplicate state notification.");

                weather.HasTemperature = false;
                service.RefreshFromWeather(weather);
                if (notifications != 1 || service.ActiveEffects.Count != 2)
                    throw new InvalidOperationException("A weather provider without a current map temperature changed the active effects.");

                if (!service.ApplyWeatherConditions(0, 4, 900, 25f))
                    throw new InvalidOperationException("Clear/night conditions did not remove the previous effects.");
                AssertVisibleIcons(images, 0, "effect removal");

                if (!service.ApplyWeatherConditions(0, 0, 30, 35f))
                    throw new InvalidOperationException("Moon/hot conditions did not change the effect state.");
                AssertVisibleIcons(images, 2, "MoonTypeIncrease + ZombieHotRestless");
                if (service.ActiveEffects[0] != GobalEffect.MoonTypeIncrease ||
                    service.ActiveEffects[1] != GobalEffect.ZombieHotRestless || notifications != 3)
                    throw new InvalidOperationException("Moon/hot effects or change notification count is incorrect.");

                InvokeLifecycle(service, "OnDisable");
                AssertVisibleIcons(images, 0, "state owner unregister");
                if (notifications != 4)
                    throw new InvalidOperationException("Unregistering the state owner did not notify the presenter exactly once.");
            }
            finally
            {
                if (observer != null)
                    GlobalEffectStateRegistry.StateChanged -= observer;
                if (presenter != null)
                    InvokeLifecycle(presenter, "OnDisable");
                if (service != null)
                    InvokeLifecycle(service, "OnDisable");
                if (previousState != null)
                    GlobalEffectStateRegistry.Register(previousState);
                GobalEffManager.Instance = previousPresenter;
                NormalSprite.Instance = previousNormalSprite;
                PlantManager.Instance = previousPlantManager;
                ZombieManager.Instance = previousZombieManager;
                if (preview.IsValid())
                    EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void AssertVisibleIcons(List<Image> images, int visibleCount, string phase)
        {
            for (int i = 0; i < images.Count; i++)
            {
                float expectedAlpha = i < visibleCount ? 1f : 0f;
                if (images[i] == null || !Mathf.Approximately(images[i].color.a, expectedAlpha))
                    throw new InvalidOperationException("Icon visibility mismatch during " + phase + " at index " + i + ".");
            }
        }

        private static void InvokeLifecycle(MonoBehaviour target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
                throw new MissingMethodException(target.GetType().Name, methodName);
            method.Invoke(target, null);
        }

        private static List<GobalEffect> ReadLegacyEffects(string sceneYaml)
        {
            Match component = Regex.Match(sceneYaml,
                @"(?ms)^--- !u!114 &5086\r?\n(?<body>.*?)(?=^--- !u!|\z)");
            if (!component.Success)
                throw new InvalidOperationException("Could not locate the existing GobalEffManager component block (&5086).");

            string[] lines = component.Groups["body"].Value.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            List<GobalEffect> result = new List<GobalEffect>();
            int propertyIndex = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("  CurrEffects:", StringComparison.Ordinal))
                {
                    if (propertyIndex >= 0)
                        throw new InvalidOperationException("GobalEffManager contains duplicate CurrEffects YAML properties.");
                    propertyIndex = i;
                    string inline = lines[i].Substring("  CurrEffects:".Length).Trim();
                    if (inline.Length > 0 && inline != "[]")
                        throw new InvalidOperationException("Unsupported inline CurrEffects YAML value: " + inline);
                }
            }

            if (propertyIndex < 0)
                return result;

            for (int i = propertyIndex + 1; i < lines.Length && lines[i].StartsWith("  - ", StringComparison.Ordinal); i++)
            {
                int rawValue;
                if (!int.TryParse(lines[i].Substring(4).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out rawValue) ||
                    !Enum.IsDefined(typeof(GobalEffect), rawValue))
                    throw new InvalidOperationException("Invalid serialized GobalEffect enum value in CurrEffects: " + lines[i]);
                result.Add((GobalEffect)rawValue);
            }
            return result;
        }

        private static List<GobalEffect> ReadEffects(SerializedProperty property)
        {
            List<GobalEffect> result = new List<GobalEffect>();
            for (int i = 0; i < property.arraySize; i++)
                result.Add((GobalEffect)property.GetArrayElementAtIndex(i).intValue);
            return result;
        }

        private static void WriteEffects(SerializedProperty property, List<GobalEffect> effects)
        {
            property.arraySize = effects.Count;
            for (int i = 0; i < effects.Count; i++)
                property.GetArrayElementAtIndex(i).intValue = (int)effects[i];
        }

        private static bool SameEffects(List<GobalEffect> left, List<GobalEffect> right)
        {
            if (left.Count != right.Count)
                return false;
            for (int i = 0; i < left.Count; i++)
            {
                if (left[i] != right[i])
                    return false;
            }
            return true;
        }

        private static List<string> CaptureImageStates(GobalEffManager presenter, string sceneYaml, string sceneGuid)
        {
            GlobalEffectViewAdapter viewAdapter = presenter != null ? presenter.GetComponent<GlobalEffectViewAdapter>() : null;
            if (viewAdapter == null)
                throw new InvalidOperationException("GobalEffManager is missing its same-object GlobalEffectViewAdapter.");
            SerializedObject serialized = new SerializedObject(viewAdapter);
            SerializedProperty images = serialized.FindProperty("effImages");
            if (images == null || !images.isArray)
                throw new InvalidOperationException("GlobalEffectViewAdapter.effImages is missing.");
            List<string> imageIds = ReadImageFileIds(sceneYaml, sceneGuid);
            if (imageIds.Count != images.arraySize)
                throw new InvalidOperationException("GlobalEffectViewAdapter.effImages YAML and SerializedObject array sizes differ.");
            List<string> result = new List<string>();
            for (int i = 0; i < images.arraySize; i++)
            {
                Image image = images.GetArrayElementAtIndex(i).objectReferenceValue as Image;
                if (image == null)
                    throw new InvalidOperationException("GlobalEffectViewAdapter.effImages contains a missing Image at index " + i + ".");
                RectTransform rect = image.rectTransform;
                string spriteId = image.sprite == null ? "0" : GlobalObjectId.GetGlobalObjectIdSlow(image.sprite).ToString();
                result.Add(string.Join("|", new[] {
                    imageIds[i],
                    spriteId,
                    image.color.r.ToString("R", CultureInfo.InvariantCulture),
                    image.color.g.ToString("R", CultureInfo.InvariantCulture),
                    image.color.b.ToString("R", CultureInfo.InvariantCulture),
                    image.color.a.ToString("R", CultureInfo.InvariantCulture),
                    image.enabled.ToString(), image.raycastTarget.ToString(), image.type.ToString(),
                    image.preserveAspect.ToString(), image.maskable.ToString(),
                    rect.anchoredPosition.ToString("R"), rect.sizeDelta.ToString("R"),
                    rect.anchorMin.ToString("R"), rect.anchorMax.ToString("R"), rect.pivot.ToString("R"),
                    rect.localPosition.ToString("R"), rect.localRotation.ToString("R"), rect.localScale.ToString("R"),
                    image.gameObject.activeSelf.ToString()
                }));
            }
            return result;
        }

        private static bool SameStrings(List<string> left, List<string> right)
        {
            if (left.Count != right.Count)
                return false;
            for (int i = 0; i < left.Count; i++)
            {
                if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        private static GlobalEffectStateService[] FindAllStateServices(Scene scene)
        {
            List<GlobalEffectStateService> result = new List<GlobalEffectStateService>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                result.AddRange(roots[i].GetComponentsInChildren<GlobalEffectStateService>(true));
            return result.ToArray();
        }

        private static GobalEffManager FindSinglePresenter(Scene scene)
        {
            List<GobalEffManager> result = new List<GobalEffManager>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                result.AddRange(roots[i].GetComponentsInChildren<GobalEffManager>(true));
            if (result.Count != 1)
                throw new InvalidOperationException("Expected exactly one GobalEffManager icon presenter in the scene; found " + result.Count + ".");
            return result[0];
        }

        private static GameObject FindRootInScene(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException("Expected a loaded scene while resolving " + name + ".");
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                    return roots[i];
            }
            throw new InvalidOperationException("Scene root not found: " + name + " in " + scene.path + ".");
        }
        private static GameObject FindRoot(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != ScenePath)
                throw new InvalidOperationException("Expected loaded scene " + ScenePath + ".");
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                    return roots[i];
            }
            throw new InvalidOperationException("Scene root not found: " + name);
        }

        private static bool SourceContains(string relativePath, string value)
        {
            return File.ReadAllText(relativePath).Contains(value);
        }

        private static string GetGameObjectGlobalId(string sceneYaml, string gameObjectName, string sceneGuid)
        {
            MatchCollection blocks = Regex.Matches(sceneYaml, @"(?ms)^--- !u!1 &(?<id>\d+)\r?\nGameObject:\r?\n(?<body>.*?)(?=^--- !u!|\z)");
            string expected = "  m_Name: " + gameObjectName;
            List<string> matches = new List<string>();
            foreach (Match block in blocks)
            {
                if (Regex.IsMatch(block.Groups["body"].Value, "(?m)^" + Regex.Escape(expected) + "\\s*$"))
                    matches.Add(block.Groups["id"].Value);
            }
            if (matches.Count != 1)
                throw new InvalidOperationException("Expected one scene GameObject named " + gameObjectName + "; found " + matches.Count + ".");
            return BuildSceneGlobalId(sceneGuid, matches[0]);
        }

        private static string GetComponentGlobalId(string sceneYaml, string scriptPath, string sceneGuid)
        {
            string scriptGuid = AssetDatabase.AssetPathToGUID(scriptPath);
            if (string.IsNullOrEmpty(scriptGuid))
                throw new InvalidOperationException("Script GUID is missing for " + scriptPath);
            MatchCollection blocks = Regex.Matches(sceneYaml, @"(?ms)^--- !u!114 &(?<id>\d+)\r?\nMonoBehaviour:\r?\n(?<body>.*?)(?=^--- !u!|\z)");
            List<string> matches = new List<string>();
            foreach (Match block in blocks)
            {
                if (block.Groups["body"].Value.Contains("guid: " + scriptGuid + ", type: 3}"))
                    matches.Add(block.Groups["id"].Value);
            }
            if (matches.Count != 1)
                throw new InvalidOperationException("Expected one scene component for " + scriptPath + "; found " + matches.Count + ".");
            return BuildSceneGlobalId(sceneGuid, matches[0]);
        }

        private static List<string> ReadImageFileIds(string sceneYaml, string sceneGuid)
        {
            string presenterGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/00_Core/GlobalEffectViewAdapter.cs");
            MatchCollection blocks = Regex.Matches(sceneYaml, @"(?ms)^--- !u!114 &(?<id>\d+)\r?\nMonoBehaviour:\r?\n(?<body>.*?)(?=^--- !u!|\z)");
            string body = null;
            foreach (Match block in blocks)
            {
                if (block.Groups["body"].Value.Contains("guid: " + presenterGuid + ", type: 3}"))
                {
                    body = block.Groups["body"].Value;
                    break;
                }
            }
            if (body == null)
                throw new InvalidOperationException("Could not locate the serialized GlobalEffectViewAdapter.effImages list.");

            string[] lines = body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            int listIndex = Array.FindIndex(lines, line => line.StartsWith("  effImages:", StringComparison.Ordinal));
            if (listIndex < 0)
                throw new InvalidOperationException("GlobalEffectViewAdapter.effImages is missing from scene YAML.");

            List<string> result = new List<string>();
            for (int i = listIndex + 1; i < lines.Length && lines[i].StartsWith("  - ", StringComparison.Ordinal); i++)
            {
                Match id = Regex.Match(lines[i], @"\{fileID: (\d+)\}");
                if (!id.Success)
                    throw new InvalidOperationException("Unsupported EffImages YAML reference: " + lines[i]);
                result.Add(BuildSceneGlobalId(sceneGuid, id.Groups[1].Value));
            }
            return result;
        }

        private static string BuildSceneGlobalId(string sceneGuid, string localFileId)
        {
            if (string.IsNullOrEmpty(sceneGuid) || string.IsNullOrEmpty(localFileId))
                throw new InvalidOperationException("Cannot build a scene GlobalObjectId without scene GUID and local fileID.");
            return "GlobalObjectId_V1-2-" + sceneGuid + "-" + localFileId + "-0";
        }

        private static void WriteReports(
            Scene scene,
            GlobalEffectStateService service,
            GobalEffManager presenter,
            SkyManagerGameplayPortsAdapter adapter,
            List<GobalEffect> migratedEffects,
            List<string> imageStates)
        {
            string sceneYaml = File.ReadAllText(ScenePath);
            string sceneGuid = AssetDatabase.AssetPathToGUID(ScenePath);
            string serviceId = GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/GlobalEffectStateService.cs", sceneGuid);
            string presenterId = GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/GobalEffManager.cs", sceneGuid);
            string viewAdapterId = GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/GlobalEffectViewAdapter.cs", sceneGuid);
            string adapterId = GetComponentGlobalId(sceneYaml, "Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs", sceneGuid);
            string skyId = GetComponentGlobalId(sceneYaml, "Assets/Scripts/01_Gameplay/World/SkyManager.cs", sceneGuid);
            StringBuilder map = new StringBuilder();
            map.AppendLine("source_owner,source_component_global_object_id,source_field,target_owner,target_component_global_object_id,target_field,contract_or_relationship");
            map.AppendLine(Csv("Canvas/Battle/EffPanel") + "," + Csv(presenterId) + "," + Csv("CurrEffects (serialized legacy state)") + "," + Csv("Managers") + "," + Csv(serviceId) + "," + Csv("activeEffects") + "," + Csv("IGlobalEffectState + IGlobalEffectStateUpdater"));
            List<string> imageIds = ReadImageFileIds(sceneYaml, sceneGuid);
            for (int i = 0; i < imageIds.Count; i++)
                map.AppendLine(Csv("Canvas/Battle/EffPanel") + "," + Csv(viewAdapterId) + "," + Csv("effImages[" + i + "]") + "," + Csv("Canvas/Battle/EffPanel") + "," + Csv(imageIds[i]) + "," + Csv("UnityEngine.UI.Image") + "," + Csv("same-object GlobalEffectViewAdapter; original icon target preserved"));
            map.AppendLine(Csv("SkyManager") + "," + Csv(skyId) + "," + Csv("RefreshGlobalEffects") + "," + Csv("GlobalEffectStateRegistry") + "," + Csv("static registry") + "," + Csv("RefreshFromWeather") + "," + Csv("world state command; no Canvas dependency"));
            map.AppendLine(Csv("Canvas") + "," + Csv(adapterId) + "," + Csv("globalEffectManager") + "," + Csv("GlobalEffectStateRegistry") + "," + Csv("static event") + "," + Csv("StateChanged") + "," + Csv("event-driven icon presentation; no serialized UI-to-state reference"));
            map.AppendLine(Csv("Managers") + "," + Csv(serviceId) + "," + Csv("plantManager") + "," + Csv("Managers") + "," + Csv(GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/PlantManager.cs", sceneGuid)) + "," + Csv("PlantManager") + "," + Csv("explicit Inspector dependency for RainCool speed reset"));
            map.AppendLine(Csv("Managers") + "," + Csv(serviceId) + "," + Csv("zombieManager") + "," + Csv("Managers") + "," + Csv(GetComponentGlobalId(sceneYaml, "Assets/Scripts/00_Core/ZombieManager.cs", sceneGuid)) + "," + Csv("ZombieManager") + "," + Csv("explicit Inspector dependency for ZombieHotRestless speed reset"));
            File.WriteAllText(MapPath, map.ToString(), new UTF8Encoding(false));

            StringBuilder summary = new StringBuilder();
            summary.AppendLine("# Global effect state ownership migration");
            summary.AppendLine();
            summary.AppendLine("- Managers root identity preserved: `" + GetGameObjectGlobalId(sceneYaml, "Managers", sceneGuid) + "`.");
            summary.AppendLine("- New state service identity: `" + serviceId + "`.");
            summary.AppendLine("- Existing GobalEffManager presenter identity preserved: `" + presenterId + "`.");
            summary.AppendLine("- Existing Canvas PvP adapter identity preserved: `" + adapterId + "`.");
            summary.AppendLine("- Serialized legacy effects transferred in original order: " + migratedEffects.Count + ".");
            summary.AppendLine("- Existing GlobalEffectViewAdapter.effImages bindings preserved: " + imageStates.Count + "/6.");
            summary.AppendLine("- `GlobalEffectStateService` now owns weather-derived active state and the PlantManager/ZombieManager speed-reset consequences.");
            summary.AppendLine("- PlantManager and ZombieManager are explicit serialized Inspector dependencies; state evaluation no longer looks up those owners through static singletons.");
            summary.AppendLine("- `GobalEffManager` remains the state-change subscriber and compatibility query/refresh facade; its same-object `GlobalEffectViewAdapter` owns the six original Image references.");
            summary.AppendLine("- Gameplay has no Canvas dependency for global effect state; `SkyManager.RefreshGlobalEffects` calls `GlobalEffectStateRegistry` directly.");
            summary.AppendLine("- `SkyManagerGameplayPortsAdapter` now owns only `PvPSelector` and `IPvpTeamResolver`.");
            summary.AppendLine("- Preview Scene state-transition, duplicate-owner, event notification and icon-visibility checks: PASS.");
            summary.AppendLine("- Scene save/reopen, existing GlobalObjectIds, six Image visual bindings and removal of legacy YAML fields: PASS.");
            File.WriteAllText(SummaryPath, summary.ToString(), new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private sealed class WeatherStateTestDouble : IWeatherStateProvider
        {
            public int Time { get; set; }
            public int RainScale { get; set; }
            public int SnowScale { get; set; }
            public int HailScale { get; set; }
            public int WindScale { get; set; }
            public bool WindTowardRight { get; set; }
            public bool IsThunder { get; set; }
            public float Temperature { get; set; }
            public bool HasTemperature { get; set; } = true;

            public bool TryGetCurrentTemperature(out float temperature)
            {
                temperature = Temperature;
                return HasTemperature;
            }
        }
    }
}
