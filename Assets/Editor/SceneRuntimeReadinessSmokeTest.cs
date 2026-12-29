using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SaveClass;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// Exercises Boot and GameplayUI Canvas geometry and the level0 + additive-scene startup path from an
/// isolated project copy. The environment guard prevents accidental execution
/// against the developer's checkout and its saves directory.
/// </summary>
public sealed class SceneRuntimeReadinessSmokeTest
{
    private const string SandboxRootEnvironmentVariable = "PVZ_SCENE_RUNTIME_SMOKE_ROOT";
    private const float StartupTimeoutSeconds = 90f;

    [UnityTest]
    public IEnumerator BootAndGameplayWorldLoadRequiredScenesAndBothCanvasesHaveUsableGeometry()
    {
        AssertIsolatedSandbox();

        Scene bootScene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity", OpenSceneMode.Single);
        GameObject bootCanvasRoot = bootScene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "Canvas");
        BootLoader bootLoader = bootCanvasRoot != null ? bootCanvasRoot.GetComponent<BootLoader>() : null;
        if (bootLoader == null)
        {
            string bootRoots = string.Join("; ", bootScene.GetRootGameObjects().Select(root =>
                root.name + " [" + string.Join(",", root.GetComponents<Component>()
                    .Select(component => component == null ? "MissingScript" : component.GetType().FullName)) + "]"));
            MonoScript bootLoaderScript = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/00_Core/BootLoader/BootLoader.cs");
            Debug.LogError("[SceneRuntimeReadinessSmokeTest] BootLoader diagnostic; roots=" + bootRoots +
                "; scriptAsset=" + (bootLoaderScript == null ? "null" : bootLoaderScript.name) +
                "; scriptClass=" + (bootLoaderScript == null || bootLoaderScript.GetClass() == null ? "null" : bootLoaderScript.GetClass().FullName));
        }
        Assert.IsNotNull(bootLoader, "Boot scene Canvas root does not contain its BootLoader component.");
        bootLoader.enabled = false;
        yield return new EnterPlayMode();
        Debug.Log("[SceneRuntimeReadinessSmokeTest] After EnterPlayMode: isPlaying=" + Application.isPlaying +
            " GameManagerObjects=" + Resources.FindObjectsOfTypeAll<GameManager>().Length +
            " BootLoaderObjects=" + Resources.FindObjectsOfTypeAll<BootLoader>().Length +
            " CoreServicesBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/CoreServices.unity") +
            " WorldRuntimeBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/WorldRuntime.unity") +
            " GameplayWorldBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/GameplayWorld.unity") +
            " GameplayEffectsBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/GameplayEffects.unity") +
            " CameraPresentationBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/CameraPresentation.unity") +
            " GameplayUIBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/GameplayUI.unity") +
            " FrontendCatalogBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/FrontendCatalog.unity") +
            " FrontendStartBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/FrontendStart.unity") +
            " FrontendAwardBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/FrontendAward.unity") +
            " MultiplayerBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Multiplayer.unity") +
            " WorldLightingBuildIndex=" + SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/WorldLighting.unity") +
            " BuildSceneCount=" + SceneManager.sceneCountInBuildSettings);
        Assert.AreEqual(16, SceneManager.sceneCountInBuildSettings,
            "Build Settings must include Boot, level0 and all fourteen additive runtime/frontend scenes.");
        foreach (string scenePath in new[]
        {
            "Assets/Scenes/Boot.unity", "Assets/Scenes/level0.unity", "Assets/Scenes/CoreServices.unity",
            "Assets/Scenes/WorldRuntime.unity", "Assets/Scenes/GameplayWorld.unity", "Assets/Scenes/GameplayEffects.unity",
            "Assets/Scenes/CameraPresentation.unity", "Assets/Scenes/GameplayUI.unity", "Assets/Scenes/FrontendCatalog.unity",
            "Assets/Scenes/FrontendStart.unity",
            "Assets/Scenes/FrontendAlmanac.unity", "Assets/Scenes/FrontendStore.unity",
            "Assets/Scenes/FrontendCustom.unity",
            "Assets/Scenes/FrontendAward.unity",
            "Assets/Scenes/Multiplayer.unity", "Assets/Scenes/WorldLighting.unity"
        })
            Assert.GreaterOrEqual(SceneUtility.GetBuildIndexByScenePath(scenePath), 0,
                "Runtime scene is missing from Build Settings: " + scenePath);

        Canvas bootCanvas = null;
        for (int frame = 0; frame < 120 && bootCanvas == null; frame++)
        {
            bootCanvas = Resources.FindObjectsOfTypeAll<Canvas>()
                .FirstOrDefault(canvas =>
                    canvas != null &&
                    canvas.gameObject.scene.name == "Boot" &&
                    canvas.GetComponent<CanvasScaler>() != null);
            if (bootCanvas != null)
            {
                CanvasScaler scaler = bootCanvas.GetComponent<CanvasScaler>();
                RectTransform rect = bootCanvas.GetComponent<RectTransform>();
                if (scaler != null && scaler.scaleFactor > 0f && rect != null &&
                    rect.rect.width > 0f && rect.rect.height > 0f)
                    break;

                bootCanvas = null;
            }

            yield return null;
        }

        Assert.IsNotNull(bootCanvas, "Boot Canvas did not become available with valid runtime geometry.");
        AssertCanvasInfrastructure(bootCanvas, "Boot");
        for (int frame = 0; frame < 120 && GameManager.Instance == null; frame++)
            yield return null;
        Assert.IsNotNull(GameManager.Instance, "Boot did not initialize GameManager before the controlled transition.");

        Scene gameplayScene = SceneManager.GetSceneByName("level0");
        for (int frame = 0; frame < 120 && !gameplayScene.isLoaded; frame++)
        {
            gameplayScene = SceneManager.GetSceneByName("level0");
            if (gameplayScene.isLoaded)
                break;
            yield return null;
        }

        if (!gameplayScene.isLoaded)
        {
            AsyncOperation level0Load = SceneManager.LoadSceneAsync("level0", LoadSceneMode.Single);
            Assert.IsNotNull(level0Load, "The isolated smoke test could not transition from Boot to level0.");
            while (!level0Load.isDone)
                yield return null;
            gameplayScene = SceneManager.GetSceneByName("level0");
        }

        for (int frame = 0; frame < 120 && GameManager.Instance == null; frame++)
            yield return null;
        Assert.IsNotNull(GameManager.Instance, "GameManager was lost during the controlled Boot -> level0 transition.");
        Assert.AreEqual("DontDestroyOnLoad", GameManager.Instance.gameObject.scene.name,
            "GameManager did not persist across the Boot -> level0 transition.");

        Assert.IsTrue(gameplayScene.IsValid() && gameplayScene.isLoaded, "level0 is not loaded.");
        Assert.AreEqual("DontDestroyOnLoad", GameManager.Instance.gameObject.scene.name,
            "GameManager did not persist across Boot -> level0.");

        // Batchmode can advance thousands of frames in seconds; measure scene readiness
        // in wall-clock time so the timeout does not depend on the editor's frame rate.
        float startupDeadline = Time.realtimeSinceStartup + StartupTimeoutSeconds;
        while (Time.realtimeSinceStartup < startupDeadline &&
               (!FrontendCatalogSceneBootstrap.IsReady || !GameManager.Instance.IsStartupReady) &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError))
            yield return null;

        Debug.Log("[SceneRuntimeReadinessSmokeTest] Startup wait completed; ready=" +
            FrontendCatalogSceneBootstrap.IsReady +
            "; gameManagerReady=" + GameManager.Instance.IsStartupReady +
            "; loadError=" + FrontendCatalogSceneBootstrap.LoadError +
            "; loadedScenes=" + string.Join(", ", Enumerable.Range(0, SceneManager.sceneCount)
                .Select(index => SceneManager.GetSceneAt(index).name)));

        Assert.IsTrue(string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError),
            "Required additive scene loading failed: " + FrontendCatalogSceneBootstrap.LoadError);
        Assert.IsTrue(FrontendCatalogSceneBootstrap.IsReady, "FrontendCatalogSceneBootstrap did not become ready.");
        Assert.IsTrue(GameManager.Instance.IsStartupReady, "GameManager did not become startup-ready.");

        string[] requiredScenes =
        {
            "CoreServices", "WorldRuntime", "GameplayWorld", "GameplayEffects",
            "CameraPresentation", "GameplayUI", "FrontendCatalog", "FrontendStart", "Multiplayer", "WorldLighting"
        };
        foreach (string sceneName in requiredScenes)
        {
            Scene requiredScene = SceneManager.GetSceneByName(sceneName);
            Assert.IsTrue(requiredScene.IsValid() && requiredScene.isLoaded,
                "Required additive scene did not remain loaded: " + sceneName);
        }

        string sandboxRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        Assert.IsTrue(IsPathWithin(GameManager.Instance.SavePath, sandboxRoot),
            "GameManager.SavePath escaped the disposable project copy.");
        Assert.IsTrue(string.IsNullOrEmpty(GameManager.Instance.lastSavePath),
            "The readiness smoke test unexpectedly loaded a user profile.");
        if (Directory.Exists(GameManager.Instance.SavePath))
        {
            string[] profileDirectories = Directory.GetDirectories(GameManager.Instance.SavePath, "*", SearchOption.AllDirectories);
            string[] unexpectedSaveFiles = Directory.GetFiles(GameManager.Instance.SavePath, "*", SearchOption.TopDirectoryOnly)
                .Where(file => !string.Equals(Path.GetFileName(file), "Setting.smf", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            Assert.IsEmpty(profileDirectories, "The readiness smoke test unexpectedly created a user profile directory.");
            Assert.IsEmpty(unexpectedSaveFiles, "The readiness smoke test unexpectedly wrote user profile/save files.");
        }
        Assert.IsFalse(Directory.Exists(Path.Combine(sandboxRoot, "custom")),
            "The readiness smoke test unexpectedly created or imported custom content.");
        Debug.Log("[SceneRuntimeReadinessSmokeTest] Sandbox storage; SavePath=" + GameManager.Instance.SavePath +
            "; lastSavePath=" + GameManager.Instance.lastSavePath +
            "; persistentDataPath=" + Application.persistentDataPath);

        Assert.IsNotNull(AudioManager.Instance, "CoreServices did not initialize AudioManager.");
        Assert.IsNotNull(MapManager.Instance, "WorldRuntime did not initialize MapManager.");
        Assert.IsNotNull(CobCannonTarget.Instance, "WorldRuntime did not initialize CobCannonTarget.");
        Scene gameplayUiScene = SceneManager.GetSceneByName("GameplayUI");
        Assert.IsTrue(gameplayUiScene.IsValid() && gameplayUiScene.isLoaded, "GameplayUI is not loaded.");
        GameObject hudRoot = gameplayUiScene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "Canvas");
        Assert.IsNotNull(hudRoot, "GameplayUI Canvas root was not found.");
        Assert.IsFalse(gameplayScene.GetRootGameObjects().Any(root => root != null && root.name == "Canvas"),
            "Canvas must no longer be serialized in level0.");

        Scene gameplayWorldScene = SceneManager.GetSceneByName("GameplayWorld");
        Assert.IsTrue(gameplayWorldScene.IsValid() && gameplayWorldScene.isLoaded,
            "GameplayWorld must remain loaded before inspecting its manager hierarchy.");
        GameObject[] gameplayWorldRoots = gameplayWorldScene.GetRootGameObjects();
        string gameplayWorldRootNames = string.Join(", ", gameplayWorldRoots
            .Select(root => root == null ? "<null>" : root.name));
        Debug.Log("[SceneRuntimeReadinessSmokeTest] GameplayWorld roots=" + gameplayWorldRootNames);
        GameObject managersRoot = GameObject.Find("Managers");
        Assert.IsNotNull(managersRoot, "GameplayWorld Managers root is missing. Roots: " + gameplayWorldRootNames);
        Assert.AreEqual(gameplayWorldScene, managersRoot.scene, "Managers root must belong to GameplayWorld.");
        Assert.AreEqual(1, managersRoot.GetComponents<Component>().Length,
            "Managers must remain an organizational root without gameplay components.");
        GameObject runtimeObjectsObject = GameObject.Find("Managers/RuntimeObjects");
        GameObject plantManagerObject = GameObject.Find("Managers/PlantManager");
        GameObject zombieManagerObject = GameObject.Find("Managers/ZombieManager");
        GameObject levelManagerObject = GameObject.Find("Managers/LVManager");
        GameObject skyManagerObject = GameObject.Find("Managers/SkyManager");
        GameObject levelDefinitionObject = GameObject.Find("Managers/LV");
        foreach (GameObject managerObject in new[]
        {
            runtimeObjectsObject, plantManagerObject, zombieManagerObject,
            levelManagerObject, skyManagerObject, levelDefinitionObject
        })
        {
            Assert.IsNotNull(managerObject,
                "Managers must expose five individual manager objects and RuntimeObjects as named Hierarchy children.");
            Assert.AreEqual(gameplayWorldScene, managerObject.scene,
                "Manager child must remain in GameplayWorld: " + managerObject.name);
        }
        Assert.AreEqual(1, runtimeObjectsObject.GetComponents<Component>().Length,
            "RuntimeObjects must remain an empty Transform-only container.");
        PlantManager plantManager = plantManagerObject.GetComponent<PlantManager>();
        ZombieManager zombieManager = zombieManagerObject.GetComponent<ZombieManager>();
        LVManager levelManager = levelManagerObject.GetComponent<LVManager>();
        SkyManager skyManager = skyManagerObject.GetComponent<SkyManager>();
        if (plantManager == null || zombieManager == null || levelManager == null || skyManager == null)
            throw new InvalidOperationException("One or more manager child GameObjects are missing their expected components.");
        Assert.AreSame(runtimeObjectsObject, plantManager.RuntimeObjectsRoot.gameObject,
            "PlantManager must parent spawned world objects under RuntimeObjects.");
        Assert.AreSame(runtimeObjectsObject, zombieManager.RuntimeObjectsRoot.gameObject,
            "ZombieManager must parent spawned world objects under RuntimeObjects.");
        Assert.AreSame(runtimeObjectsObject, levelManager.RuntimeObjectsRoot.gameObject,
            "LVManager must clean the shared RuntimeObjects hierarchy during level reset.");
        Assert.AreSame(runtimeObjectsObject, skyManager.RuntimeObjectsRoot.gameObject,
            "SkyManager must parent spawned suns under RuntimeObjects.");
        foreach (string managerName in new[] { "PlantManager", "ZombieManager", "LV", "LVManager", "SkyManager" })
        {
            GameObject managerObject = GameObject.Find("Managers/" + managerName);
            Assert.IsNotNull(managerObject, "Managers/" + managerName + " must be independently selectable in the Inspector.");
            Assert.IsTrue(managerObject.activeSelf, "Managers/" + managerName + " must remain active.");
        }
        Assert.IsFalse(gameplayScene.GetRootGameObjects().Any(root => root != null && root.name == "Managers"),
            "Managers must no longer be serialized in level0.");
        Assert.IsNotNull(PlayerManager.Instance, "GameplayWorld did not initialize PlayerManager.");
        GameObject playerManagerRoot = gameplayWorldScene.GetRootGameObjects()
            .SingleOrDefault(root => root != null && root.name == "PlayerManager");
        Assert.IsNotNull(playerManagerRoot, "GameplayWorld did not take ownership of the dedicated PlayerManager root.");
        Assert.AreSame(PlayerManager.Instance, playerManagerRoot.GetComponent<PlayerManager>(),
            "PlayerManager.Instance must resolve to the component on its dedicated root.");
        Assert.AreEqual(gameplayWorldScene, PlayerManager.Instance.gameObject.scene,
            "PlayerManager must remain in GameplayWorld after the ownership split.");
        Assert.AreNotSame(managersRoot, PlayerManager.Instance.gameObject,
            "PlayerManager must not remain attached to the Managers composition root.");
        Assert.IsNotNull(PlantManager.Instance, "GameplayWorld did not initialize PlantManager.");
        Assert.IsNotNull(PlantWeatherEffectsRegistry.Current, "GameplayWorld did not register the PlantManager weather-effects capability.");
        Assert.IsNotNull(UIManager.Instance.MultiplayerCodePresentation,
            "GameplayUI UIManager did not cache the Relay code presentation capability.");
        Assert.IsNotNull(UIManager.Instance.LogPanel, "GameplayUI did not cache the inactive LogPanel presentation capability.");
        Assert.IsNotNull(UIManager.Instance.ConfirmPanelPresentation, "GameplayUI did not cache the inactive ConfirmPanel presentation capability.");
        Assert.IsNotNull(UIManager.Instance.OverPanelPresentation, "GameplayUI did not cache the inactive OverPanel presentation capability.");
        Assert.IsNotNull(UIManager.Instance.OutChatMessagePresentation, "GameplayUI did not cache the OutChat presentation capability.");
        Assert.IsNotNull(UIManager.Instance.ChatTextHistoryPresentation, "GameplayUI did not cache the ChatText history presentation capability.");
        Assert.IsNotNull(ZombieManager.Instance, "GameplayWorld did not initialize ZombieManager.");
        Assert.IsNotNull(LV.Instance, "GameplayWorld did not initialize LV.");
        Assert.AreEqual(2, LevelDefinitionCatalog.GetLvSubs().Count,
            "The level-definition catalog did not provide both conveyor sublevels.");
        Assert.IsNotNull(LVManager.Instance, "GameplayWorld did not initialize LVManager.");
        Assert.IsNotNull(SkyManager.Instance, "GameplayWorld did not initialize SkyManager.");
        Assert.IsNotNull(NormalSprite.Instance, "CoreServices did not initialize the shared NormalSprite catalog facade.");
        Assert.IsNotNull(LvItemManager.Instance, "WorldRuntime did not initialize LvItemManager.");
        Assert.IsNotNull(GlobalEffectStateRegistry.Current, "GameplayWorld did not register GlobalEffectStateService.");
        Scene gameplayEffectsScene = SceneManager.GetSceneByName("GameplayEffects");
        GameObject hammerRoot = gameplayEffectsScene.GetRootGameObjects()
            .SingleOrDefault(root => root != null && root.name == "Hammer");
        Assert.IsNotNull(hammerRoot, "GameplayEffects did not preserve the active Hammer animation root.");
        Assert.IsTrue(hammerRoot.activeInHierarchy, "GameplayEffects Hammer root must remain active at runtime.");
        Assert.IsNotNull(WeatherPresentationRegistry.Current, "GameplayUI Canvas did not register WeatherPresentationAdapter.");
        Assert.IsNotNull(SkyManagerGameplayPortsRegistry.Current, "GameplayUI Canvas did not register SkyManagerGameplayPortsAdapter.");
        Scene cameraPresentationScene = SceneManager.GetSceneByName("CameraPresentation");
        GameObject cameraRoot = cameraPresentationScene.GetRootGameObjects()
            .FirstOrDefault(root => root != null && root.name == "Main Camera");
        string cameraComponentNames = cameraRoot == null ? "cameraRoot=null" :
            string.Join(",", cameraRoot.GetComponents<Component>().Select(component => component == null ? "MissingScript" : component.GetType().FullName));
        WeatherWorldPresentationAdapter cameraWeatherProvider = Resources.FindObjectsOfTypeAll<WeatherWorldPresentationAdapter>()
            .FirstOrDefault(provider => provider != null && provider.gameObject.scene.path == "Assets/Scenes/CameraPresentation.unity");
        CameraVolumePresentationAdapter cameraVolumeProvider = Resources.FindObjectsOfTypeAll<CameraVolumePresentationAdapter>()
            .FirstOrDefault(provider => provider != null && provider.gameObject.scene.path == "Assets/Scenes/CameraPresentation.unity");
        string providerDiagnostics = "provider=" + (cameraWeatherProvider == null ? "null" :
            ("enabled=" + cameraWeatherProvider.enabled +
             ", active=" + cameraWeatherProvider.gameObject.activeInHierarchy +
             ", ready=" + cameraWeatherProvider.IsReady +
             ", scene=" + cameraWeatherProvider.gameObject.scene.path));
        if (cameraWeatherProvider != null)
        {
            SerializedObject providerSerialized = new SerializedObject(cameraWeatherProvider);
            foreach (string fieldName in new[] { "normalLightning", "scrollFog", "rainParticle", "snowParticle", "hailParticle" })
            {
                SerializedProperty field = providerSerialized.FindProperty(fieldName);
                providerDiagnostics += ", " + fieldName + "=" + (field == null || field.objectReferenceValue == null ? "null" : field.objectReferenceValue.name);
            }
        }
        string volumeDiagnostics = "cameraVolumeProvider=" + (cameraVolumeProvider == null ? "null" :
            ("enabled=" + cameraVolumeProvider.enabled +
             ", active=" + cameraVolumeProvider.gameObject.activeInHierarchy +
             ", ready=" + cameraVolumeProvider.IsReady +
             ", volume=" + (cameraVolumeProvider.Volume == null ? "null" : cameraVolumeProvider.Volume.name)));
        Debug.Log("[SceneRuntimeReadinessSmokeTest] CameraPresentation root components=" + cameraComponentNames +
            "; WeatherWorldPresentationRegistry current=" +
            (WeatherWorldPresentationRegistry.Current == null ? "null" : WeatherWorldPresentationRegistry.Current.GetType().Name) +
            "; CameraVolumePresentationRegistry current=" +
            (CameraVolumePresentationRegistry.Current == null ? "null" : CameraVolumePresentationRegistry.Current.GetType().Name) +
            "; " + providerDiagnostics + "; " + volumeDiagnostics);
        Assert.IsTrue(WeatherWorldPresentationRegistry.Current != null && WeatherWorldPresentationRegistry.Current.IsReady,
            "CameraPresentation did not register its five weather visuals: " + providerDiagnostics);
        Assert.IsTrue(CameraVolumePresentationRegistry.Current != null && CameraVolumePresentationRegistry.Current.IsReady,
            "CameraPresentation did not register its independent URP Volume provider: " + volumeDiagnostics);
        Assert.AreSame(cameraRoot.GetComponent<UnityEngine.Rendering.Volume>(), CameraVolumePresentationRegistry.Current.Volume,
            "CameraVolumePresentationRegistry did not expose the original Main Camera Volume.");
        Assert.IsNotNull(Camera.main, "CameraPresentation did not provide the active MainCamera-tagged camera.");
        Assert.IsNotNull(CameraControl.Instance, "CameraPresentation did not initialize CameraControl.");
        Assert.IsNotNull(SeedBank.Instance, "CameraPresentation did not initialize SeedBank.");
        Assert.IsNotNull(ConveyorBelt.Instance, "CameraPresentation did not initialize ConveyorBelt.");
        Assert.IsNotNull(SlotMachine.Instance, "CameraPresentation did not initialize SlotMachine.");

        UIManager uiManager = hudRoot.GetComponent<UIManager>();
        SeedChooser seedChooser = hudRoot.GetComponentInChildren<SeedChooser>(true);
        Timetable timetable = hudRoot.GetComponentInChildren<Timetable>(true);
        FlagMeter flagMeter = hudRoot.GetComponentInChildren<FlagMeter>(true);
        Assert.IsNotNull(uiManager, "GameplayUI UIManager is missing.");
        Assert.IsNotNull(uiManager.BattlePlayerRosterPresentation,
            "GameplayUI UIManager did not cache the Canvas-owned BattlePlayerList presentation provider.");
        Assert.IsNotNull(seedChooser, "GameplayUI SeedChooser is missing.");
        Assert.IsNotNull(timetable, "GameplayUI Timetable is missing.");
        Assert.IsNotNull(flagMeter, "GameplayUI FlagMeter is missing.");
        AssertRuntimeProperty(uiManager, "lvManager");
        AssertRuntimeProperty(seedChooser, "lv");
        AssertRuntimeProperty(seedChooser, "lvManager");
        AssertRuntimeProperty(timetable, "lv");
        AssertRuntimeProperty(timetable, "normalSprite");
        FieldInfo whiteBalanceField = typeof(Timetable).GetField("whiteBalance", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(whiteBalanceField, "Timetable white-balance runtime cache is missing.");
        Assert.IsNotNull(whiteBalanceField.GetValue(timetable), "Timetable did not bind the CameraPresentation Volume profile.");
        AssertRuntimeProperty(flagMeter, "gameManager");
        AssertRuntimeProperty(flagMeter, "lvManager");
        AssertRuntimeProperty(flagMeter, "lv");
        AssertRuntimeProperty(flagMeter, "socketServer");
        Canvas hudCanvas = hudRoot.GetComponent<Canvas>();
        Assert.IsNotNull(hudCanvas, "GameplayUI Canvas component is missing.");
        AssertCanvasInfrastructure(hudCanvas, "GameplayUI HUD");
        Canvas.ForceUpdateCanvases();
        yield return null;
        AssertVisibleGraphicGeometry(hudRoot.transform, "GameplayUI HUD");

        Assert.IsNotNull(PoolManager.Instance, "PoolManager did not initialize before the runtime-effect ownership check.");
        Assert.IsNotNull(GameManager.Instance.GameConf, "GameManager did not load GameConf before the runtime-effect ownership check.");
        Assert.IsNotNull(GameManager.Instance.GameConf.PeaParticle, "GameConf.PeaParticle is required for the runtime-effect ownership check.");
        GameObject pooledParticle = PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.PeaParticle);
        Assert.IsNotNull(pooledParticle, "PoolManager could not create the pooled runtime particle.");
        Assert.AreSame(runtimeObjectsObject, pooledParticle.transform.parent.gameObject,
            "Pooled transient particles must be parented to Managers/RuntimeObjects before activation.");
        Assert.AreEqual(gameplayWorldScene, pooledParticle.scene,
            "PoolManager.GetRuntimeObj must move pooled instances into the GameplayWorld scene that owns RuntimeObjects.");

        GameObject runtimeCleanupProbe = new GameObject("RuntimeObjectsCleanupProbe");
        runtimeCleanupProbe.transform.SetParent(runtimeObjectsObject.transform, false);
        PlayerManager playerManager = PlayerManager.Instance;
        LV levelDefinition = LV.Instance;
        MapManager mapManager = MapManager.Instance;
        Assert.AreEqual(0, mapManager.mapList.Count,
            "The startup smoke must begin without maps from an earlier test level.");
        Assert.AreEqual("level0", SceneManager.GetActiveScene().name,
            "The additive bootstrap intentionally keeps level0 active; runtime map ownership must not depend on changing it.");
        Assert.IsNotNull(GameManager.Instance.GameConf.FrontYard,
            "GameConf.FrontYard is required to verify runtime map scene ownership.");
        mapManager.CreateMap(new List<MapType> { MapType.FrontYard });
        Assert.AreEqual(1, mapManager.mapList.Count,
            "MapManager must create the requested runtime FrontYard map.");
        MapBase runtimeMap = mapManager.mapList[0];
        Assert.IsNotNull(runtimeMap, "MapManager created a null runtime map entry.");
        Scene mapOwnerScene = mapManager.gameObject.scene;
        Assert.AreEqual("WorldRuntime", mapOwnerScene.name,
            "MapManager must remain owned by the dedicated WorldRuntime scene.");
        Assert.AreEqual(mapOwnerScene, runtimeMap.gameObject.scene,
            "Runtime maps must be created in WorldRuntime, the scene that owns MapManager, not active level0.");
        Transform runtimeRoot = levelManager.RuntimeObjectsRoot;
        MethodInfo resetScene = typeof(LVManager).GetMethod(
            "ResetScence", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(resetScene, "LVManager must retain its level-reset operation.");
        resetScene.Invoke(levelManager, null);
        yield return null;
        Assert.IsTrue(runtimeCleanupProbe == null,
            "A full level reset must destroy runtime objects under RuntimeObjects.");
        Assert.IsTrue(pooledParticle == null,
            "A full level reset must destroy active pooled transient effects before returning to the level.");
        Assert.IsTrue(runtimeMap == null,
            "A full level reset must destroy the runtime map root from its WorldRuntime scene.");
        Assert.AreSame(plantManager, PlantManager.Instance, "A level reset must preserve PlantManager identity.");
        Assert.AreSame(zombieManager, ZombieManager.Instance, "A level reset must preserve ZombieManager identity.");
        Assert.AreSame(levelDefinition, LV.Instance, "A level reset must preserve the LV definition component.");
        Assert.AreSame(levelManager, LVManager.Instance, "A level reset must preserve LVManager identity.");
        Assert.AreSame(skyManager, SkyManager.Instance, "A level reset must preserve SkyManager identity.");
        Assert.AreSame(playerManager, PlayerManager.Instance, "A level reset must preserve PlayerManager identity.");
        Assert.AreSame(mapManager, MapManager.Instance, "A level reset must preserve MapManager identity.");
        Assert.AreSame(runtimeRoot, levelManager.RuntimeObjectsRoot,
            "A level reset must preserve the Inspector-owned RuntimeObjects container.");
        Assert.AreEqual(0, runtimeRoot.childCount,
            "A level reset must leave the shared RuntimeObjects container empty.");
        Assert.AreEqual(0, mapManager.mapList.Count,
            "A level reset must clear the runtime map registry.");
        foreach (string managerName in new[] { "PlantManager", "ZombieManager", "LV", "LVManager", "SkyManager" })
            Assert.IsNotNull(GameObject.Find("Managers/" + managerName),
                "A level reset destroyed the Inspector target " + managerName + ".");

        // Exercise the real LVManager.StartGame path with a disposable in-memory profile.
        // lastSavePath remains empty, so the test cannot write a real profile.
        Assert.IsTrue(string.IsNullOrEmpty(GameManager.Instance.lastSavePath),
            "The isolated smoke test must not have an active on-disk user profile.");
        UserSave originalProfile = GameManager.Instance.LocalPlayerSave;
        bool originalDebug = PlayerManager.Instance.IsDebug;
        bool originalDifficulty = LevelSelector.Instance.IsEasy;
        GameManager.Instance.LocalPlayerSave = new UserSave
        {
            playerName = "WorldRuntimeSmoke",
            CardSlotNum = 6
        };
        PlayerManager.Instance.IsDebug = false;
        LevelSelector.Instance.IsEasy = true;
        levelManager.StartGame(null, 10014);

        FieldInfo levelReadyField = typeof(LVManager).GetField("levelReady", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(levelReadyField, "The level readiness state is no longer available to the integration smoke test.");
        float levelStartDeadline = Time.realtimeSinceStartup + 25f;
        while (!(bool)levelReadyField.GetValue(levelManager) && Time.realtimeSinceStartup < levelStartDeadline)
            yield return null;

        Assert.IsTrue((bool)levelReadyField.GetValue(levelManager),
            "LVManager.StartGame did not complete the real level startup before the timeout.");
        Assert.IsTrue(levelManager.InGame, "A successful LVManager.StartGame must leave the world instantiated.");
        Assert.IsFalse(levelManager.GameIsStart, "The level must remain in seed-selection/start state until StartRunLv.");
        Assert.AreEqual(2, mapManager.mapList.Count,
            "LVManager.StartGame did not create both maps from the real level definition.");
        MapBase firstLevelMap = mapManager.mapList[0];
        MapBase secondLevelMap = mapManager.mapList[1];
        Assert.IsNotNull(firstLevelMap, "The first real-level map is missing.");
        Assert.IsNotNull(secondLevelMap, "The second real-level map is missing.");
        Assert.IsNotEmpty(firstLevelMap.GridList, "The first real-level map has no initialized grids.");
        Assert.IsNotEmpty(secondLevelMap.GridList, "The second real-level map has no initialized grids.");
        Assert.AreEqual(mapOwnerScene, firstLevelMap.gameObject.scene,
            "The first map created by LVManager.StartGame escaped WorldRuntime.");
        Assert.AreEqual(mapOwnerScene, secondLevelMap.gameObject.scene,
            "The second map created by LVManager.StartGame escaped WorldRuntime.");

        CameraControl cameraControl = CameraControl.Instance;
        Assert.IsNotNull(cameraControl, "CameraControl disappeared before the real-level camera check.");
        cameraControl.SetPosition(new Vector2(0f, firstLevelMap.transform.position.y));
        Assert.AreSame(firstLevelMap, cameraControl.CurrMap,
            "CameraControl.SetPosition did not focus the first real-level map.");
        Assert.IsTrue(cameraControl.GoOtherYard(1),
            "CameraControl rejected the transition to the second real-level map.");
        Assert.AreSame(secondLevelMap, cameraControl.CurrMap,
            "CameraControl did not update the focused map after changing yards.");
        Assert.AreEqual(secondLevelMap.transform.position.y, cameraControl.transform.position.y,
            "CameraControl did not move to the second map's vertical position.");
        cameraControl.SetPosition(new Vector2(0f, firstLevelMap.transform.position.y));

        GameObject returnedParticle = PoolManager.Instance.GetRuntimeObj(GameManager.Instance.GameConf.PeaParticle);
        Assert.IsNotNull(returnedParticle, "PoolManager could not create a runtime particle for the pool-return check.");
        Assert.AreEqual(gameplayWorldScene, returnedParticle.scene,
            "PoolManager.GetRuntimeObj must move pooled instances into the GameplayWorld scene that owns RuntimeObjects.");
        PoolManager.Instance.PushObj(GameManager.Instance.GameConf.PeaParticle, returnedParticle);
        Assert.IsFalse(returnedParticle.activeSelf,
            "Returning a transient effect to the pool must deactivate it.");
        Assert.IsNotNull(returnedParticle.transform.parent,
            "A pooled effect must be parented beneath its pool bucket.");
        GameObject poolRoot = returnedParticle.transform.parent.parent.gameObject;
        Assert.AreEqual("PoolObj", poolRoot.name,
            "Pooled effects must be grouped beneath the shared PoolObj root.");

        levelManager.StartRunLv();
        float cameraDeadline = Time.realtimeSinceStartup + 5f;
        while (Mathf.Abs(cameraControl.transform.position.x + 3.5f) > 0.02f &&
               Time.realtimeSinceStartup < cameraDeadline)
            yield return null;
        Assert.AreEqual(-3.5f, cameraControl.transform.position.x, 0.02f,
            "StartRunLv did not complete the production camera return transition.");
        LV.Instance.SetupTime = Vector2.zero;
        levelManager.LVStartEFOver(); // Same callback invoked by LVStartEF's animation event.
        Assert.IsTrue(levelManager.GameIsStart,
            "LVStartEFOver did not transition the initialized level into Fighting.");
        Assert.AreEqual(LVState.Fighting, levelManager.CurrLVState,
            "A completed start animation must set LVState.Fighting.");

        float firstWaveDeadline = Time.realtimeSinceStartup + 12f;
        while (ZombieManager.Instance.GetZombieNum() == 0 && Time.realtimeSinceStartup < firstWaveDeadline)
            yield return null;
        Assert.Greater(ZombieManager.Instance.GetZombieNum(), 0,
            "The first production wave did not spawn any zombies after Fighting began.");
        Scene zombieOwnerScene = ZombieManager.Instance.RuntimeObjectsRoot.gameObject.scene;
        Assert.AreEqual(ZombieManager.Instance.gameObject.scene, zombieOwnerScene,
            "ZombieManager.RuntimeObjectsRoot must belong to the scene that owns ZombieManager.");
        foreach (ZombieBase spawnedZombie in ZombieManager.Instance.GetAllZombies())
        {
            Assert.IsNotNull(spawnedZombie, "The first wave contains a null zombie registry entry.");
            Assert.IsTrue(spawnedZombie.transform.IsChildOf(ZombieManager.Instance.RuntimeObjectsRoot),
                "A zombie spawned by the first wave is not owned by Managers/RuntimeObjects.");
            Assert.AreEqual(zombieOwnerScene, spawnedZombie.gameObject.scene,
                "A zombie spawned by the first wave escaped its GameplayWorld runtime owner scene.");
        }

        resetScene.Invoke(levelManager, null);
        yield return null;
        Assert.AreEqual(0, mapManager.mapList.Count,
            "Reset after a started level must destroy all maps and clear their registry.");
        Assert.IsTrue(ReferenceEquals(cameraControl.CurrMap, null),
            "Reset after a started level must clear the camera's managed map reference.");
        Assert.IsTrue(ReferenceEquals(MapFocusRegistry.FocusedMap, null),
            "Reset after a started level must clear the map focus registry.");
        Assert.AreEqual(0, ZombieManager.Instance.GetZombieNum(),
            "Reset after a started level must clear all spawned zombies.");
        GameManager.Instance.LocalPlayerSave = originalProfile;
        PlayerManager.Instance.IsDebug = originalDebug;
        LevelSelector.Instance.IsEasy = originalDifficulty;
        float poolDestroyDeadline = Time.realtimeSinceStartup + 2f;
        while (poolRoot != null && Time.realtimeSinceStartup < poolDestroyDeadline)
            yield return null;
        Assert.IsTrue(poolRoot == null,
            "Reset after a real two-yard level must destroy the inactive pool root and its pooled objects.");
        Assert.IsTrue(returnedParticle == null,
            "Reset after a real two-yard level must destroy pooled instances even when their scene differs from PoolObj.");

        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator ExitPlayModeAfterFailure()
    {
        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }

    private static void AssertIsolatedSandbox()
    {
        string expectedRoot = Environment.GetEnvironmentVariable(SandboxRootEnvironmentVariable);
        Assert.IsFalse(string.IsNullOrWhiteSpace(expectedRoot),
            "Set " + SandboxRootEnvironmentVariable + " to the disposable project root before running this test.");

        string actualRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        expectedRoot = Path.GetFullPath(expectedRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        Assert.IsTrue(string.Equals(actualRoot, expectedRoot, StringComparison.OrdinalIgnoreCase),
            "Refusing to run outside the explicitly approved disposable project copy. Actual: " + actualRoot);
        Assert.AreEqual("PavoAuditSandbox", Application.companyName,
            "The disposable copy must use the isolated Company Name before entering Play Mode.");
        Assert.AreEqual("CanvasReadiness", Application.productName,
            "The disposable copy must use the isolated Product Name before entering Play Mode.");

        string saveRoot = Path.Combine(actualRoot, "saves");
        if (Directory.Exists(saveRoot))
        {
            string[] profileDirectories = Directory.GetDirectories(saveRoot, "*", SearchOption.AllDirectories);
            string[] unexpectedSaveFiles = Directory.GetFiles(saveRoot, "*", SearchOption.TopDirectoryOnly)
                .Where(file => !string.Equals(Path.GetFileName(file), "Setting.smf", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            Assert.IsEmpty(profileDirectories,
                "The sandbox must not contain user profile directories.");
            Assert.IsEmpty(unexpectedSaveFiles,
                "The sandbox may contain only the app's non-profile Setting.smf file, never user profile/save files.");
        }

        string customRoot = Path.Combine(actualRoot, "custom");
        Assert.IsFalse(Directory.Exists(customRoot),
            "The sandbox must not contain copied custom content or user data.");
    }

    private static void AssertRuntimeProperty(object owner, string propertyName)
    {
        PropertyInfo property = owner.GetType().GetProperty(
            propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(property, owner.GetType().Name + "." + propertyName + " runtime property is missing.");
        Assert.IsNotNull(property.GetValue(owner), owner.GetType().Name + "." + propertyName + " did not resolve its runtime owner.");
    }
    private static void AssertCanvasInfrastructure(Canvas canvas, string label)
    {
        Assert.IsTrue(canvas.isActiveAndEnabled, label + " Canvas is not active/enabled.");
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode,
            label + " Canvas render mode changed unexpectedly.");
        Assert.Greater(canvas.scaleFactor, 0f, label + " Canvas effective scale factor is zero.");
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        Assert.IsNotNull(scaler, label + " CanvasScaler is missing.");
        Assert.IsTrue(scaler.enabled, label + " CanvasScaler is disabled.");
        Assert.IsNotNull(canvas.GetComponent<GraphicRaycaster>(), label + " GraphicRaycaster is missing.");
        Debug.Log("[SceneRuntimeReadinessSmokeTest] " + label +
            "; pixelRect=" + canvas.pixelRect +
            "; scaleFactor=" + canvas.scaleFactor +
            "; localScale=" + canvas.transform.localScale +
            "; lossyScale=" + canvas.transform.lossyScale);
    }

    private static void AssertVisibleGraphicGeometry(Transform root, string label)
    {
        Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
        foreach (Graphic graphic in graphics)
        {
            if (graphic == null || !graphic.isActiveAndEnabled ||
                graphic.color.a <= 0.01f || graphic.canvasRenderer == null || graphic.canvasRenderer.cull)
                continue;

            RectTransform rect = graphic.transform as RectTransform;
            if (rect == null)
                continue;

            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float width = Vector3.Distance(corners[0], corners[3]);
            float height = Vector3.Distance(corners[0], corners[1]);
            if (width > 0.5f && height > 0.5f)
            {
                Debug.Log("[SceneRuntimeReadinessSmokeTest] " + label +
                    "; graphic=" + graphic.name +
                    "; bounds=" + width + "x" + height);
                return;
            }
        }

        Assert.Fail(label + " has no active, non-culled Graphic with non-degenerate world-corner bounds.");
    }

    private static bool IsPathWithin(string path, string root)
    {
        string normalizedPath = Path.GetFullPath(path)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string normalizedRoot = Path.GetFullPath(root)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return string.Equals(normalizedPath, normalizedRoot, StringComparison.OrdinalIgnoreCase) ||
               normalizedPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar,
                   StringComparison.OrdinalIgnoreCase);
    }
}
