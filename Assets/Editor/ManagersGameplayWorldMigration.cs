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
    /// <summary>
    /// Moves the gameplay Managers owner into GameplayWorld, extracts PlayerManager
    /// to its own root and replaces serialized links to level0 presentation with
    /// scene-lifetime capabilities.
    /// </summary>
    public static class ManagersGameplayWorldMigration
    {
        private const string GameplayScenePath = "Assets/Scenes/level0.unity";
        private const string GameplayWorldScenePath = "Assets/Scenes/GameplayWorld.unity";
        private const string CoreServicesScenePath = "Assets/Scenes/CoreServices.unity";
        private const string WorldRuntimeScenePath = "Assets/Scenes/WorldRuntime.unity";
        private const string GameplayEffectsScenePath = "Assets/Scenes/GameplayEffects.unity";
        private const string GameplayUIScenePath = "Assets/Scenes/GameplayUI.unity";
        private const string CameraPresentationScenePath = "Assets/Scenes/CameraPresentation.unity";
        private const string BootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";

        [MenuItem("Tools/PvZ/Migrations/Move Managers into GameplayWorld")]
        public static void RunBatch()
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene gameplay = GetOrOpenScene(GameplayScenePath);
            Scene gameplayWorld = GetOrOpenScene(GameplayWorldScenePath);
            Scene cameraPresentation = GetOrOpenScene(CameraPresentationScenePath);
            try
            {
                GameObject managersInGameplay = FindRootOptional(gameplay, "Managers");
                GameObject managersInWorld = FindRootOptional(gameplayWorld, "Managers");
                if (managersInGameplay != null && managersInWorld != null)
                    throw new InvalidOperationException("Managers exists in both level0 and GameplayWorld; refusing to merge duplicate owners.");
                if (managersInGameplay == null && managersInWorld == null)
                    throw new InvalidOperationException("Managers root was not found in level0 or GameplayWorld.");

                GameObject cameraRoot = FindRoot(cameraPresentation, "Main Camera");
                EnsureCameraWeatherAdapter(cameraRoot);
                EnsureCameraVolumeAdapter(cameraRoot);

                if (managersInGameplay != null)
                {
                    SceneManager.MoveGameObjectToScene(managersInGameplay, gameplayWorld);
                    EditorUtility.SetDirty(managersInGameplay);
                }

                EditorSceneManager.MarkSceneDirty(cameraPresentation);
                EditorSceneManager.MarkSceneDirty(gameplayWorld);
                if (!EditorSceneManager.SaveScene(gameplay))
                    throw new IOException("Could not save level0 after removing cross-scene Manager bindings.");
                if (!EditorSceneManager.SaveScene(gameplayWorld))
                    throw new IOException("Could not save GameplayWorld after moving Managers.");
                if (!EditorSceneManager.SaveScene(cameraPresentation))
                    throw new IOException("Could not save CameraPresentation after binding weather presentation.");

                AssetDatabase.Refresh();
                ManagersServiceOwnershipSplitMigration.RunBatch();
                ValidateCurrentProject();
                Debug.Log("[PvZ Audit] ManagersGameplayWorldMigration: PASS");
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
            Scene gameplayWorld = GetOrOpenScene(GameplayWorldScenePath, out bool openedGameplayWorld);
            Scene coreServices = GetOrOpenScene(CoreServicesScenePath, out bool openedCoreServices);
            Scene worldRuntime = GetOrOpenScene(WorldRuntimeScenePath, out bool openedWorldRuntime);
            Scene cameraPresentation = GetOrOpenScene(CameraPresentationScenePath, out bool openedCameraPresentation);
            Scene gameplayUI = GetOrOpenScene(GameplayUIScenePath, out bool openedGameplayUI);
            try
            {
                GameObject managers = FindRoot(gameplayWorld, "Managers");
                if (FindRootOptional(gameplay, "Managers") != null)
                    throw new InvalidOperationException("Managers must no longer be a root in level0.");
                if (!managers.activeSelf || managers.GetComponents<Component>().Length != 1 ||
                    managers.transform.childCount != 6)
                    throw new InvalidOperationException("Managers must remain an active Transform-only composition root with five manager children and RuntimeObjects.");

                Type[] requiredTypes =
                {
                    typeof(PlantManager), typeof(ZombieManager), typeof(LV), typeof(LVManager), typeof(SkyManager)
                };
                foreach (Type type in requiredTypes)
                {
                    Component[] matches = managers.GetComponentsInChildren(type, true);
                    if (matches.Length != 1)
                        throw new InvalidOperationException("Managers must preserve exactly one Inspector-owned " + type.Name + " child component.");
                }

                GameObject playerManagerRoot = FindRoot(gameplayWorld, "PlayerManager");
                PlayerManager playerManager = playerManagerRoot.GetComponent<PlayerManager>();
                if (!playerManagerRoot.activeSelf || playerManagerRoot.transform.childCount != 0 ||
                    playerManager == null || !playerManager.enabled ||
                    Resources.FindObjectsOfTypeAll<PlayerManager>().Count(component =>
                        component != null && component.gameObject.scene == gameplayWorld) != 1 ||
                    managers.GetComponent<PlayerManager>() != null)
                    throw new InvalidOperationException("PlayerManager must have one active, independent root in GameplayWorld, outside Managers.");

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                SkyManager sky = managers.GetComponentInChildren<SkyManager>(true);
                PlantManager plants = managers.GetComponentInChildren<PlantManager>(true);
                ZombieManager zombies = managers.GetComponentInChildren<ZombieManager>(true);
                LV lv = managers.GetComponentInChildren<LV>(true);
                LVManager lvManager = managers.GetComponentInChildren<LVManager>(true);
                GameObject spriteRoot = FindRoot(coreServices, "NormalSprite");
                NormalSprite sprites = spriteRoot.GetComponent<NormalSprite>();
                GameObject itemsRoot = FindRoot(worldRuntime, "LvItemManager");
                LvItemManager items = itemsRoot.GetComponent<LvItemManager>();
                GameObject effectsRoot = FindRoot(gameplayWorld, "GlobalEffectStateService");
                GlobalEffectStateService effects = effectsRoot.GetComponent<GlobalEffectStateService>();
                if (!spriteRoot.activeSelf || spriteRoot.transform.childCount != 0 || sprites == null || sprites.Catalog == null)
                    throw new InvalidOperationException("CoreServices NormalSprite must remain an active independent facade with its assigned catalog.");
                if (!itemsRoot.activeSelf || itemsRoot.transform.childCount != 0 || items == null || !items.enabled)
                    throw new InvalidOperationException("WorldRuntime LvItemManager must remain an active independent service.");
                if (!effectsRoot.activeSelf || effectsRoot.transform.childCount != 0 || effects == null || !effects.enabled)
                    throw new InvalidOperationException("GameplayWorld GlobalEffectStateService must remain an active independent service.");

                RequireSameRootReference(effects, "plantManager", plants);
                RequireSameRootReference(effects, "zombieManager", zombies);

                RequireProperty(typeof(SkyManager), "lv", typeof(LV), flags);
                RequireProperty(typeof(SkyManager), "lvManager", typeof(LVManager), flags);
                RequireNoField(typeof(SkyManager), flags, "lv", "lvManager");

                PropertyInfo plantWeatherEffects = typeof(SkyManager).GetProperty("PlantWeatherEffects", flags);
                if (plantWeatherEffects == null || plantWeatherEffects.PropertyType != typeof(IPlantWeatherEffects) ||
                    typeof(SkyManager).GetField("plantManager", flags) != null ||
                    !typeof(IPlantWeatherEffects).IsAssignableFrom(typeof(PlantManager)))
                    throw new InvalidOperationException("SkyManager must consume the plant weather-effects capability without a serialized PlantManager reference.");

                FieldInfo rollingNutStorage = typeof(PlantManager).GetField("RollNuts", flags);
                PropertyInfo rollingNutView = typeof(PlantManager).GetProperty("RollingNuts", flags);
                if (rollingNutStorage == null || !rollingNutStorage.IsPrivate ||
                    rollingNutStorage.GetCustomAttributes(typeof(SerializeField), false).Length != 1 ||
                    rollingNutView == null || rollingNutView.PropertyType != typeof(System.Collections.Generic.IReadOnlyList<WallNut>) ||
                    typeof(PlantManager).GetField("RollNuts", BindingFlags.Instance | BindingFlags.Public) != null ||
                    typeof(PlantManager).GetMethod("RegisterRollingNut", flags) == null ||
                    typeof(PlantManager).GetMethod("UnregisterRollingNut", flags) == null)
                    throw new InvalidOperationException("PlantManager must encapsulate its existing serialized RollNuts list behind registration methods and a read-only view.");
                if (!SourceContains("Assets/Scripts/01_Gameplay/Plants/WallNut.cs", "RegisterRollingNut(this)") ||
                    !SourceContains("Assets/Scripts/01_Gameplay/Plants/WallNut.cs", "UnregisterRollingNut(this)") ||
                    !SourceContains("Assets/Scripts/01_Gameplay/Zombies/Polevaulter.cs", "PlantManager.Instance.RollingNuts") ||
                    !SourceContains("Assets/Scripts/01_Gameplay/Zombies/Polevaulter.cs", "if (rollingNut == null)") ||
                    SourceContains("Assets/Scripts/01_Gameplay/Plants/WallNut.cs", "PlantManager.Instance.RollNuts") ||
                    SourceContains("Assets/Scripts/01_Gameplay/Zombies/Polevaulter.cs", "PlantManager.Instance.RollNuts"))
                    throw new InvalidOperationException("WallNut and Polevaulter must use the encapsulated rolling-nut API.");
                SerializedProperty rollingNutSceneData = new SerializedObject(plants).FindProperty("RollNuts");
                if (rollingNutSceneData == null || !rollingNutSceneData.isArray || rollingNutSceneData.arraySize != 0)
                    throw new InvalidOperationException("GameplayWorld PlantManager component must retain its existing empty RollNuts serialized list.");

                PropertyInfo itemManagerProperty = typeof(SkyManager).GetProperty("lvItemManager", flags);
                if (itemManagerProperty == null || itemManagerProperty.PropertyType != typeof(LvItemManager) ||
                    typeof(SkyManager).GetField("lvItemManager", flags) != null)
                    throw new InvalidOperationException("SkyManager must resolve LvItemManager.Instance without a serialized field.");

                GameObject canvas = FindRoot(gameplayUI, "Canvas");
                GameObject camera = FindRoot(cameraPresentation, "Main Camera");
                WeatherPresentationAdapter weatherAdapter = canvas.GetComponent<WeatherPresentationAdapter>();
                SkyManagerGameplayPortsAdapter portsAdapter = canvas.GetComponent<SkyManagerGameplayPortsAdapter>();
                WeatherWorldPresentationAdapter cameraAdapter = camera.GetComponent<WeatherWorldPresentationAdapter>();
                CameraVolumePresentationAdapter cameraVolumeAdapter = camera.GetComponent<CameraVolumePresentationAdapter>();
                UnityEngine.Rendering.Volume cameraVolume = camera.GetComponent<UnityEngine.Rendering.Volume>();
                Timetable[] timetables = canvas.GetComponentsInChildren<Timetable>(true);
                if (weatherAdapter == null || portsAdapter == null || cameraAdapter == null ||
                    cameraVolumeAdapter == null || !cameraVolumeAdapter.IsReady || cameraVolumeAdapter.Volume != cameraVolume ||
                    timetables.Length != 1 || weatherAdapter.BoundTimetable != timetables[0] ||
                    !cameraAdapter.IsReady)
                    throw new InvalidOperationException("Canvas weather/PvP adapters, Timetable, camera weather provider or independent camera Volume provider are missing or unbound.");

                RequireReference(cameraAdapter, "normalLightning", camera.transform.Find("NormalLightning")?.gameObject);
                RequireReference(cameraAdapter, "scrollFog", camera.transform.Find("ScrollFog")?.GetComponent<SpriteRenderer>());
                RequireReference(cameraAdapter, "rainParticle", camera.transform.Find("Rain")?.GetComponent<ParticleSystem>());
                RequireReference(cameraAdapter, "snowParticle", camera.transform.Find("Snow")?.GetComponent<ParticleSystem>());
                RequireReference(cameraAdapter, "hailParticle", camera.transform.Find("Hail")?.GetComponent<ParticleSystem>());
                RequireReference(cameraVolumeAdapter, "volume", cameraVolume);

                RequireProperty(typeof(SkyManager), "WeatherPresentation", typeof(IWeatherPresentation), flags);
                RequireProperty(typeof(SkyManager), "PvpTeams", typeof(IPvpTeamResolver), flags);
                RequireProperty(typeof(SkyManager), "NormalLightning", typeof(GameObject), flags);
                RequireProperty(typeof(SkyManager), "ScrollFog", typeof(SpriteRenderer), flags);
                RequireProperty(typeof(SkyManager), "RainParticle", typeof(ParticleSystem), flags);
                RequireProperty(typeof(SkyManager), "SnowParticle", typeof(ParticleSystem), flags);
                RequireProperty(typeof(SkyManager), "HailParticle", typeof(ParticleSystem), flags);
                RequireNoField(typeof(SkyManager), flags, "weatherPresentationComponent", "gameplayPortsComponent",
                    "NormalLightning", "ScrollFog", "RainParticle", "SnowParticle", "HailParticle");

                RequireProperty(typeof(UIManager), "lvManager", typeof(LVManager), flags);
                RequireNoField(typeof(UIManager), flags, "lvManager");
                RequireProperty(typeof(SeedChooser), "lv", typeof(LV), flags);
                RequireProperty(typeof(SeedChooser), "lvManager", typeof(LVManager), flags);
                RequireNoField(typeof(SeedChooser), flags, "lv", "lvManager");
                RequireProperty(typeof(Timetable), "lv", typeof(LV), flags);
                RequireProperty(typeof(Timetable), "normalSprite", typeof(NormalSprite), flags);
                RequireNoField(typeof(Timetable), flags, "lv", "normalSprite");
                RequireProperty(typeof(FlagMeter), "gameManager", typeof(GameManager), flags);
                RequireProperty(typeof(FlagMeter), "lvManager", typeof(LVManager), flags);
                RequireProperty(typeof(FlagMeter), "lv", typeof(LV), flags);
                RequireProperty(typeof(FlagMeter), "socketServer", typeof(OnlineNetworkServer), flags);
                RequireNoField(typeof(FlagMeter), flags, "gameManager", "lvManager", "lv", "socketServer");

                RequireSingletonCleanup(typeof(PlayerManager), flags);
                RequireSingletonCleanup(typeof(PlantManager), flags);
                RequireSingletonCleanup(typeof(ZombieManager), flags);
                RequireSingletonCleanup(typeof(LV), flags);
                RequireSingletonCleanup(typeof(LVManager), flags);

                if (!SourceContains("Assets/Scripts/05_UI/CreatePanel.cs", "InitializeSelectionNamesWhenReady()") ||
                    !SourceContains("Assets/Scripts/05_UI/CreatePanel.cs", "PlantManager.Instance == null || ZombieManager.Instance == null"))
                    throw new InvalidOperationException("CreatePanel must defer its manager-dependent selection labels until both world managers are ready.");

                ValidateNoCrossSceneReferences(gameplay, coreServices, worldRuntime, gameplayWorld, cameraPresentation, gameplayUI);
                ValidateBootstrapAndBuildSettings();
            }
            finally
            {
                if (openedWorldRuntime && worldRuntime.IsValid() && worldRuntime.isLoaded)
                    EditorSceneManager.CloseScene(worldRuntime, true);
                if (openedCoreServices && coreServices.IsValid() && coreServices.isLoaded)
                    EditorSceneManager.CloseScene(coreServices, true);
                if (openedGameplayWorld && gameplayWorld.IsValid() && gameplayWorld.isLoaded)
                    EditorSceneManager.CloseScene(gameplayWorld, true);
                if (openedCameraPresentation && cameraPresentation.IsValid() && cameraPresentation.isLoaded)
                    EditorSceneManager.CloseScene(cameraPresentation, true);
                if (openedGameplayUI && gameplayUI.IsValid() && gameplayUI.isLoaded)
                    EditorSceneManager.CloseScene(gameplayUI, true);
                if (openedGameplay && gameplay.IsValid() && gameplay.isLoaded)
                    EditorSceneManager.CloseScene(gameplay, true);
            }
        }

        private static void EnsureCameraWeatherAdapter(GameObject cameraRoot)
        {
            Transform root = cameraRoot.transform;
            GameObject normalLightning = root.Find("NormalLightning")?.gameObject;
            SpriteRenderer scrollFog = root.Find("ScrollFog")?.GetComponent<SpriteRenderer>();
            ParticleSystem rain = root.Find("Rain")?.GetComponent<ParticleSystem>();
            ParticleSystem snow = root.Find("Snow")?.GetComponent<ParticleSystem>();
            ParticleSystem hail = root.Find("Hail")?.GetComponent<ParticleSystem>();
            if (normalLightning == null || scrollFog == null || rain == null || snow == null || hail == null)
                throw new InvalidOperationException("Main Camera is missing one of the five verified weather presentation children.");

            WeatherWorldPresentationAdapter adapter = cameraRoot.GetComponent<WeatherWorldPresentationAdapter>();
            if (adapter == null)
                adapter = Undo.AddComponent<WeatherWorldPresentationAdapter>(cameraRoot);
            SerializedObject serialized = new SerializedObject(adapter);
            SetExpectedReference(serialized, "normalLightning", normalLightning);
            SetExpectedReference(serialized, "scrollFog", scrollFog);
            SetExpectedReference(serialized, "rainParticle", rain);
            SetExpectedReference(serialized, "snowParticle", snow);
            SetExpectedReference(serialized, "hailParticle", hail);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adapter);
        }

        private static void EnsureCameraVolumeAdapter(GameObject cameraRoot)
        {
            UnityEngine.Rendering.Volume volume = cameraRoot.GetComponent<UnityEngine.Rendering.Volume>();
            if (volume == null || volume.sharedProfile == null)
                throw new InvalidOperationException("Main Camera is missing its original URP Volume/shared profile.");

            CameraVolumePresentationAdapter adapter = cameraRoot.GetComponent<CameraVolumePresentationAdapter>();
            if (adapter == null)
                adapter = Undo.AddComponent<CameraVolumePresentationAdapter>(cameraRoot);
            SerializedObject serialized = new SerializedObject(adapter);
            SetExpectedReference(serialized, "volume", volume);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adapter);
        }

        private static void RequireSameRootReference(Component owner, string propertyName, Component expected)
        {
            SerializedProperty property = new SerializedObject(owner).FindProperty(propertyName);
            if (property == null || property.objectReferenceValue != expected)
                throw new InvalidOperationException(owner.GetType().Name + "." + propertyName + " must retain its same-root component reference.");
        }

        private static void RequireReference(Component owner, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = new SerializedObject(owner).FindProperty(propertyName);
            if (expected == null || property == null || property.objectReferenceValue != expected)
                throw new InvalidOperationException(owner.GetType().Name + "." + propertyName + " does not point to its original camera child.");
        }

        private static void SetExpectedReference(SerializedObject serialized, string propertyName, UnityEngine.Object expected)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                throw new InvalidOperationException("Camera presentation adapter is missing " + propertyName + ".");
            if (property.objectReferenceValue != null && property.objectReferenceValue != expected)
                throw new InvalidOperationException("Refusing to overwrite a different camera weather binding: " + propertyName + ".");
            property.objectReferenceValue = expected;
        }

        private static void RequireProperty(Type owner, string name, Type expectedType, BindingFlags flags)
        {
            PropertyInfo property = owner.GetProperty(name, flags);
            if (property == null || property.PropertyType != expectedType || property.GetIndexParameters().Length != 0)
                throw new InvalidOperationException(owner.Name + "." + name + " must expose a runtime " + expectedType.Name + " property.");
        }

        private static void RequireNoField(Type owner, BindingFlags flags, params string[] names)
        {
            foreach (string name in names)
            {
                if (owner.GetField(name, flags) != null)
                    throw new InvalidOperationException(owner.Name + " still contains serialized cross-scene field " + name + ".");
            }
        }

        private static void RequireSingletonCleanup(Type owner, BindingFlags flags)
        {
            MethodInfo method = owner.GetMethod("OnDestroy", flags);
            string scriptPath = AssetDatabase.FindAssets(owner.Name + " t:MonoScript", new[] { "Assets/Scripts" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(path => AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass() == owner);
            if (method == null || string.IsNullOrEmpty(scriptPath) || !File.ReadAllText(scriptPath).Contains("if (Instance == this)"))
                throw new InvalidOperationException(owner.Name + " must clear its static Instance only when destroying its current owner.");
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
                                    " retains a cross-scene reference from " + scene.path + " to " + targetScene.path + ".");
                        }
                    }
                }
            }
        }

        private static void ValidateBootstrapAndBuildSettings()
        {
            string bootstrap = File.ReadAllText(BootstrapPath);
            int worldRuntime = bootstrap.IndexOf("EnsureRequiredSceneLoaded(WorldRuntimeSceneName", StringComparison.Ordinal);
            int gameplayWorld = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayWorldSceneName", StringComparison.Ordinal);
            int gameplayEffects = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayEffectsSceneName", StringComparison.Ordinal);
            int cameraPresentation = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CameraPresentationSceneName", StringComparison.Ordinal);
            int gameplayUI = bootstrap.IndexOf("EnsureRequiredSceneLoaded(GameplayUISceneName", StringComparison.Ordinal);
            int catalog = bootstrap.IndexOf("EnsureRequiredSceneLoaded(CatalogSceneName)", StringComparison.Ordinal);
            if (worldRuntime < 0 || gameplayWorld <= worldRuntime || gameplayEffects <= gameplayWorld || cameraPresentation <= gameplayEffects || gameplayUI <= cameraPresentation || catalog <= gameplayUI ||
                !bootstrap.Contains("gameplayWorld.IsValid() && gameplayWorld.isLoaded") ||
                !bootstrap.Contains("gameplayEffects.IsValid() && gameplayEffects.isLoaded") ||
                !bootstrap.Contains("cameraPresentation.IsValid() && cameraPresentation.isLoaded") ||
                !bootstrap.Contains("gameplayUI.IsValid() && gameplayUI.isLoaded"))
                throw new InvalidOperationException("Bootstrap must load GameplayWorld, CameraPresentation and GameplayUI before FrontendCatalog and include them in readiness.");

            EditorBuildSettingsScene entry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == GameplayWorldScenePath);
            if (entry == null || !entry.enabled)
                throw new InvalidOperationException("GameplayWorld must remain enabled in Build Settings.");

            EditorBuildSettingsScene cameraEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == "Assets/Scenes/CameraPresentation.unity");
            if (cameraEntry == null || !cameraEntry.enabled)
                throw new InvalidOperationException("CameraPresentation must remain enabled in Build Settings.");
            EditorBuildSettingsScene uiEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == GameplayUIScenePath);
            if (uiEntry == null || !uiEntry.enabled)
                throw new InvalidOperationException("GameplayUI must remain enabled in Build Settings.");
            EditorBuildSettingsScene effectsEntry = EditorBuildSettings.scenes.FirstOrDefault(scene => scene.path == GameplayEffectsScenePath);
            if (effectsEntry == null || !effectsEntry.enabled)
                throw new InvalidOperationException("GameplayEffects must remain enabled in Build Settings.");
        }

        private static bool SourceContains(string path, string value)
        {
            return File.Exists(path) && File.ReadAllText(path).Contains(value);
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
            if (scene.IsValid() && scene.isLoaded)
                return scene;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject root = FindRootOptional(scene, name);
            if (root == null)
                throw new InvalidOperationException("Could not find " + name + " in " + scene.path + ".");
            return root;
        }

        private static GameObject FindRootOptional(Scene scene, string name)
        {
            return scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        }
    }
}
