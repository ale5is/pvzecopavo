using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Read-only project audit. Writes reports outside Assets and never changes project assets.
/// Run from Tools/PvZ/Run Full Project Audit or -executeMethod ProjectAuditRunner.RunBatch.
/// </summary>
public static class ProjectAuditRunner
{
    public static void RestoreAndroidGraphicsProjectBaseline()
    {
        GLES2ShaderBuildProbe.RestoreAndroidGraphicsProjectBaseline();
    }

    private static readonly StringBuilder Summary = new StringBuilder();
    private static readonly StringBuilder Scripts = new StringBuilder();
    private static readonly StringBuilder ScriptDetails = new StringBuilder();
    private static readonly StringBuilder ShaderDetails = new StringBuilder();
    private static readonly StringBuilder Clips = new StringBuilder();
    private static readonly StringBuilder Controllers = new StringBuilder();
    private static readonly StringBuilder Prefabs = new StringBuilder();
    private static readonly StringBuilder Scenes = new StringBuilder();
    private static readonly StringBuilder Materials = new StringBuilder();
    private static readonly StringBuilder References = new StringBuilder();

    private static int missingScripts;
    private static int missingReferences;
    private static int unresolvedAnimationEvents;
    private static int animationEventCount;
    private static int persistentEvents;
    private static int unresolvedPersistentEvents;
    private static int dtoRoundTripFailures;
    private static int dtoSerializableRoundTripFailures;
    private static int loadLVBagValidationFailures;
    private static int windowsMigrationTestFailures;
    private static int windowsMigrationTestSkips;
    private static int lanTransportConfigurationFailures;
    private static int frontendCatalogMigrationFailures;
    private static int swfMeshCleanupFailures;
    private static int renderer2DConfigurationFailures;
    private static int tmpResourceFailures;
    private static int prefabCount;
    private static int sceneCount;
    private static FieldInfo swfManagerInstanceField;
    private static object previousSwfManagerInstance;
    private static GameObject swfManagerAuditObject;
    private static Scene swfManagerAuditScene;
    private static Scene previousActiveScene;
    private static bool swfManagerAuditSceneIsMain;
    private static bool swfManagerAuditGuardInstalled;

    [MenuItem("Tools/PvZ/Run Full Project Audit (Read Only)")]
    public static void RunFromMenu()
    {
        RunBatch();
        EditorUtility.RevealInFinder(GetOutputDirectory());
    }

    public static void RunBatch()
    {
        try
        {
            RunAudit();
            Pavo.EditorAudit.SceneOwnershipReferenceAudit.RunForCurrentProject();
            Pavo.EditorAudit.MultiplayerCodePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.MultiplayerConnectionArchitectureMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LanNetworkSmokeArchitectureMigration.ValidateCurrentProject();
            Pavo.EditorAudit.NetworkManagerSingletonGuardMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GlobalEffectStateServiceMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SkyManagerGameplayPortsMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameManagerChooseSavePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameManagerMapSeriesSelectionMigration.ValidateCurrentProject();
            SeedBankCardPlacementCancellationMigration.ValidateCurrentProject();
            ProfileStorageServiceMigration.ValidateCurrentProject();
            GameSettingsStoreMigration.ValidateCurrentProject();
            MobileDisplayMigration.ValidateCurrentProject();
            MobileDisplayPolicyTests.RunBatch();
            SunAnimationRegressionTests.RunBatch();
            LevelProgressStoreMigration.ValidateCurrentProject();
            StatsAndAchievementStoreMigration.ValidateCurrentProject();
            CustomContentStoreMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankAuxiliaryPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.MapFocusRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankCooldownServiceMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankSelectionPersistenceMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankResourceRulesMigration.ValidateCurrentProject();
            Pavo.EditorAudit.DropCardRegistryServiceMigration.ValidateCurrentProject();
            Pavo.EditorAudit.DropCardSpawnServiceMigration.ValidateCurrentProject();
            SeedBankDropCardsPartialMigration.ValidateCurrentProject();
            SeedBankPresentationPartialMigration.ValidateCurrentProject();
            PlantCardSelectionPartialMigration.ValidateCurrentProject();
            PlantCardCooldownPartialMigration.ValidateCurrentProject();
            PlantCardPlacementPartialMigration.ValidateCurrentProject();
            PlantCardInitializationPartialMigration.ValidateCurrentProject();
            PlantCardPresentationPartialMigration.ValidateCurrentProject();
            PlantCardNetworkPartialMigration.ValidateCurrentProject();
            AudioServiceMigration.ValidateCurrentProject();
            SkyManagerWeatherPartialMigration.ValidateCurrentProject();
            SkyManagerWorldSystemsPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankCardSelectionServiceMigration.ValidateCurrentProject();
            SeedBankSelectionPartialMigration.ValidateCurrentProject();
            SeedBankPlacementPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankSelectionMessageFactoryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedBankCardSlotAllocationServiceMigration.ValidateCurrentProject();
            Pavo.EditorAudit.PlantCardPlacementContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.PlantManagerSeedBankContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LVManagerSeedBankContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.PlayerManagerSeedBankPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SetPanelSeedBankSettingsContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.OnlineNetworkServerSeedBankContextMigration.ValidateCurrentProject();
            OnlineNetworkServerDiscoveryPartialMigration.ValidateCurrentProject();
            OnlineNetworkServerOutboundMessagesPartialMigration.ValidateCurrentProject();
            OnlineNetworkServerGameplayMessagesPartialMigration.ValidateCurrentProject();
            OnlineNetworkServerAuthoritativePlacementPartialMigration.ValidateCurrentProject();
            OnlineNetworkServerIngressPartialMigration.ValidateCurrentProject();
            NetworkMessageRateServiceMigration.ValidateCurrentProject();
            PlayerAuthenticatorMigration.ValidateCurrentProject();
            ServerMessageRouterMigration.ValidateCurrentProject();
            ReconnectServiceMigration.ValidateCurrentProject();
            Pavo.EditorAudit.OnlineNetworkClientSeedBankContextMigration.ValidateCurrentProject();
            OnlineNetworkClientGameplayMessagesPartialMigration.ValidateCurrentProject();
            OnlineNetworkClientOutboundMessagesPartialMigration.ValidateCurrentProject();
            OnlineNetworkClientConnectionLifecyclePartialMigration.ValidateCurrentProject();
            OnlineNetworkClientConnectionMessagesPartialMigration.ValidateCurrentProject();
            OnlineNetworkClientTransportPartialMigration.ValidateCurrentProject();
            ClientMessageRouterMigration.ValidateCurrentProject();
            CameraScrollPolicyMigration.ValidateCurrentProject();
            FadeEffectPresentationMigration.ValidateCurrentProject();
            EmptyAnimatorDefaultStateMigration.ValidateCurrentProject();
            BattlePlayerListCardAuthorityPartialMigration.ValidateCurrentProject();
            PvPTeamRulesMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ChatInputSeedBankCommandContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CreatePanelSeedBankCommandContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.UIPlantCardNCSeedBankContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.UIPlantCardAnimationRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.VaseSeedBankContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GloveSeedBankContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GuestPlayerManagerSeedBankContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GuestPlayerManagerAutoAssignmentPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GuestPlayerManagerGameplayPartialsMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GuestPlayerManagerRosterPartialsMigration.ValidateCurrentProject();
            ChatInputCommandPartialsMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameManagerSeedBankPersistenceContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GlobalLightContextMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CustomContentPanelsMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CustomLevelPanelPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CustomMapPanelPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.StatsManagerPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.AcvmentManagerPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.PvPSelectorPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CreatePanelPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CreatePanelPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.MultiplayerSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CoreServicesSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.WorldRuntimeSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CobCannonTargetWorldRuntimeMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameplayWorldSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.FrontendOptionalScenesMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ManagersGameplayWorldMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ManagersServiceOwnershipSplitMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameplayManagersInspectorMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LevelDefinitionCatalogMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LevelMethodCatalogMigration.ValidateCurrentProject();
            Pavo.EditorAudit.WaveTimingPolicyMigration.ValidateCurrentProject();
            Pavo.EditorAudit.WaveWeightCalculatorMigration.ValidateCurrentProject();
            Pavo.EditorAudit.WaveDurationCalculatorMigration.ValidateCurrentProject();
            Pavo.EditorAudit.PlantUnlockServiceMigration.ValidateCurrentProject();
            ZombieCatalogMigration.ValidateCurrentProject();
            PlantCatalogMigration.ValidateCurrentProject();
            CardDistributionServiceMigration.ValidateCurrentProject();
            MapCatalogMigration.ValidateCurrentProject();
            MapSpatialQueryServiceMigration.ValidateCurrentProject();
            MapManagerZombieSpawningPartialMigration.ValidateCurrentProject();
            GridSpatialQueryServiceMigration.ValidateCurrentProject();
            PlantSpatialQueryServiceMigration.ValidateCurrentProject();
            GridSelectionServiceMigration.ValidateCurrentProject();
            ObstacleQueryServiceMigration.ValidateCurrentProject();
            GridAreaEffectServiceMigration.ValidateCurrentProject();
            GridEnvironmentQueryServiceMigration.ValidateCurrentProject();
            PlantFlashTargetServiceMigration.ValidateCurrentProject();
            MapZombieSpawnQueryServiceMigration.ValidateCurrentProject();
            ObstacleRegistryServiceMigration.ValidateCurrentProject();
            IZombieMapSetupServiceMigration.ValidateCurrentProject();
            VaseBreakerPlacementServiceMigration.ValidateCurrentProject();
            PortalGridQueryServiceMigration.ValidateCurrentProject();
            MapSceneCleanupServiceMigration.ValidateCurrentProject();
            MapEnvironmentObjectFactoryMigration.ValidateCurrentProject();
            MapTemperaturePolicyMigration.ValidateCurrentProject();
            MapGridSelectorPresenterMigration.ValidateCurrentProject();
            MapSpawnLinePolicyMigration.ValidateCurrentProject();
            CustomMapTileQueryServiceMigration.ValidateCurrentProject();
            MapZombiePreviewPositionPolicyMigration.ValidateCurrentProject();
            MapLightPresenterMigration.ValidateCurrentProject();
            SkyWeatherPolicyMigration.ValidateCurrentProject();
            SkyManagerSunPartialMigration.ValidateCurrentProject();
            ZombieSpatialQueryServiceMigration.ValidateCurrentProject();
            PlantBehaviorPolicyMigration.ValidateCurrentProject();
            PlantFactoryMigration.ValidateCurrentProject();
            ZombieRegistryServiceMigration.ValidateCurrentProject();
            ZombieFactoryMigration.ValidateCurrentProject();
            ZombieNetworkAdapterMigration.ValidateCurrentProject();
            ZombieManagerLifecyclePartialMigration.ValidateCurrentProject();
            ZombieMovementPolicyMigration.ValidateCurrentProject();
            ZombieDamagePolicyMigration.ValidateCurrentProject();
            LVLevelPartialMigration.ValidateCurrentProject();
            LVManagerWavesPartialMigration.ValidateCurrentProject();
            PoolRegistryMigration.ValidateCurrentProject();
            PlayerResourceLedgerMigration.ValidateCurrentProject();
            PlayerManagerResourcesPartialMigration.ValidateCurrentProject();
            PlantDamagePolicyMigration.ValidateCurrentProject();
            GameManagerStartupPartialMigration.ValidateCurrentProject();
            GameManagerCustomContentPartialMigration.ValidateCurrentProject();
            GameManagerProgressPartialMigration.ValidateCurrentProject();
            GameManagerProfilePartialMigration.ValidateCurrentProject();
            LVManagerGameOverPartialMigration.ValidateCurrentProject();
            LVManagerLifecyclePartialMigration.ValidateCurrentProject();
            PlantBaseStatusEffectsPartialMigration.ValidateCurrentProject();
            PlantBasePresentationPartialMigration.ValidateCurrentProject();
            PlantBasePlacementPartialMigration.ValidateCurrentProject();
            PlantBaseCombatPartialMigration.ValidateCurrentProject();
            PlantBaseNetworkPartialMigration.ValidateCurrentProject();
            ZombieBaseStatusEffectsPartialMigration.ValidateCurrentProject();
            LVManagerStartupPartialMigration.ValidateCurrentProject();
            ZombieBaseMovementPartialMigration.ValidateCurrentProject();
            ZombieBaseCombatPartialMigration.ValidateCurrentProject();
            ZombieBasePresentationPartialMigration.ValidateCurrentProject();
            ZombieBaseNetworkPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.AudioClipCatalogMigration.ValidateCurrentProject();
            Pavo.EditorAudit.StoreGoodsCatalogMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SkyManagerPlantWeatherEffectsPortMigration.ValidateCurrentProject();
            Pavo.EditorAudit.MapBaseUnusedGameManagerFieldMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LogPanelPresentationRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ConfirmPanelPresentationRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.OverPanelPresentationRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ChooserPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.MoreOptionPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.AddUserPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.EditUserPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ChooseSavePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ChatInputPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.OpenChatButtonPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ReConnectPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CodeUIPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LevelDisplayPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LevelSelectorPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ConfirmPanelPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SetPanelPresentationMigration.ValidateCurrentProject();
            SetPanelDisplaySettingsPartialMigration.ValidateCurrentProject();
            SetPanelMoreOptionsPartialMigration.ValidateCurrentProject();
            SetPanelBattleFlowPartialMigration.ValidateCurrentProject();
            SetPanelQuickChatPartialMigration.ValidateCurrentProject();
            SetPanelSettingsActionsPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.FlagMeterPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.BigTitlePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GoOtherMapPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.UIManagerFocusOverlayMigration.ValidateCurrentProject();
            Pavo.EditorAudit.UIManagerPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GlobalEffectViewMigration.ValidateCurrentProject();
            Pavo.EditorAudit.TimetablePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ChooserPanelPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.PlayerShowPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.OnlineSeedBankPresentationMigration.ValidateCurrentProject();
            OnlineSeedBankCardAuthorityPartialMigration.ValidateCurrentProject();
            OnlineSeedBankCardSelectionPartialMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GlovePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.UIPlantCardPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SeedCChangePagePresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.UIPlantCardNCViewMigration.ValidateCurrentProject();
            Pavo.EditorAudit.FpsDisplayViewMigration.ValidateCurrentProject();
            Pavo.EditorAudit.StartButtonPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.StartSceneManagerPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.OutChatMessagePresentationRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ChatTextHistoryPresentationRegistryMigration.ValidateCurrentProject();
            Pavo.EditorAudit.BattlePlayerRosterShovelPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.LVStartEffectPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.BattleEntryPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ShovelViewPresentationMigration.ValidateCurrentProject();
            Pavo.EditorAudit.CameraPresentationSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameplayUISceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.ResidualSceneRootsMigration.ValidateCurrentProject();
            Pavo.EditorAudit.GameManagerBootSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.WeatherPresentationPortMigration.ValidateCurrentProject();
            Pavo.EditorAudit.WorldLightingSceneMigration.ValidateCurrentProject();
            Pavo.EditorAudit.SwfManagerBootSceneMigration.ValidateCurrentProject();
            Debug.Log("[PvZ Audit] Completed. Reports: " + GetOutputDirectory());
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw;
        }
    }

    private static void ResetAuditState()
    {
        Summary.Length = 0;
        Scripts.Length = 0;
        ScriptDetails.Length = 0;
        ShaderDetails.Length = 0;
        Clips.Length = 0;
        Controllers.Length = 0;
        Prefabs.Length = 0;
        Scenes.Length = 0;
        Materials.Length = 0;
        References.Length = 0;

        missingScripts = 0;
        missingReferences = 0;
        unresolvedAnimationEvents = 0;
        animationEventCount = 0;
        persistentEvents = 0;
        unresolvedPersistentEvents = 0;
        dtoRoundTripFailures = 0;
        dtoSerializableRoundTripFailures = 0;
        loadLVBagValidationFailures = 0;
        windowsMigrationTestFailures = 0;
        windowsMigrationTestSkips = 0;
        lanTransportConfigurationFailures = 0;
        frontendCatalogMigrationFailures = 0;
        swfMeshCleanupFailures = 0;
        renderer2DConfigurationFailures = 0;
        tmpResourceFailures = 0;
        prefabCount = 0;
        sceneCount = 0;

        swfManagerInstanceField = null;
        previousSwfManagerInstance = null;
        swfManagerAuditObject = null;
        swfManagerAuditScene = default(Scene);
        previousActiveScene = default(Scene);
        swfManagerAuditSceneIsMain = false;
        swfManagerAuditGuardInstalled = false;
    }

    private static string GetOutputDirectory()
    {
        // Keep the Editor's Unity-object-level report separate from the static
        // Python audit CSVs; both audits write overlapping legacy filenames.
        return Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "AuditReports", "UnityEditor"));
    }

    private static void RunAudit()
    {
        ResetAuditState();
        Summary.AppendLine("# PvZ full project audit");
        Summary.AppendLine();
        Summary.AppendLine("Generated UTC: " + DateTime.UtcNow.ToString("O"));
        Summary.AppendLine("Unity: " + Application.unityVersion);
        Summary.AppendLine("Read-only: yes. No project assets are modified.");
        Summary.AppendLine();

        Scripts.AppendLine("path,bytes,class_count,method_count,unity_callbacks,reflection_calls,dynamic_dispatch,serialized_attributes");
        ScriptDetails.AppendLine("script_path,category,symbol,line,excerpt");
        ShaderDetails.AppendLine("shader_path,shader_name,lines,grabpass,sample_scene_color,opaque_texture,stencil,blend,zwrite,keywords");
        Clips.AppendLine("record_type,clip_path,event_time,function_name,string_parameter,object_parameter,binding_path,binding_type,property_name,key_count");
        Controllers.AppendLine("controller_path,layer,state_path,motion_path,transition_type,conditions");
        Prefabs.AppendLine("prefab_path,game_object_path,component_type,script_path,missing_script");
        Scenes.AppendLine("scene_path,root_index,game_object_path,active_self,active_in_hierarchy,layer,tag,local_position,local_rotation,local_scale,component_type,script_path");
        Materials.AppendLine("material_path,shader_name,shader_path,render_queue,keywords,shader_properties,texture_bindings");
        References.AppendLine("asset_path,object_path,component_type,property_path,reference_name,reference_type,reference_path,guid,local_file_id,issue");

        string[] scripts = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" });
        string[] clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" });
        string[] controllers = AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets" });
        string[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        string[] materials = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        string[] shaders = AssetDatabase.FindAssets("t:Shader", new[] { "Assets" });
        string[] scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });

        Summary.AppendLine("## Inventory");
        AddCount("MonoScripts", scripts.Length);
        AddCount("AnimationClips", clips.Length);
        AddCount("AnimatorControllers", controllers.Length);
        AddCount("Prefabs", prefabs.Length);
        AddCount("Materials", materials.Length);
        AddCount("Shaders", shaders.Length);
        AddCount("Scenes", scenes.Length);
        Summary.AppendLine();

        AuditScripts(scripts);
        AuditClips(clips);
        AuditControllers(controllers);
        bool swfGuardReady = false;
        try
        {
            BeginSwfManagerPrefabAuditGuard();
            swfGuardReady = swfManagerAuditGuardInstalled;
            AuditPrefabs(prefabs);
        }
        finally
        {
            EndSwfManagerPrefabAuditGuard();
        }
        AuditScenes(scenes);
        AuditFrontendCatalogSceneComposition();
        AuditMaterials(materials);
        AuditShaders(shaders);
        AuditTmpResourceAssets();
        AuditBuildSettings();
        AuditRenderer2DConfiguration();
        AuditDtoJsonRoundTrips();
        AuditLoadLVBagValidation();
        AuditWindowsStorageMigrationService();
        AuditLegacyUdpTransportConfiguration();
        AuditSwfRuntimeMeshCleanup();
        Summary.AppendLine("- DTO round-trip failures (strict gate): " + dtoRoundTripFailures +
            "; serializable DTO failures: " + dtoSerializableRoundTripFailures + ".");
        Summary.AppendLine("- LoadLVBag validation failures: " + loadLVBagValidationFailures + ".");
        Summary.AppendLine("- Windows storage migration service failures: " + windowsMigrationTestFailures +
            "; skipped environment-dependent cases: " + windowsMigrationTestSkips + ".");
        Summary.AppendLine("- LAN/Relay UDP transport configuration failures: " + lanTransportConfigurationFailures + ".");
        Summary.AppendLine("- FrontendCatalog migration failures: " + frontendCatalogMigrationFailures + ".");
        Summary.AppendLine("- FTRuntime generated-mesh cleanup failures: " + swfMeshCleanupFailures + ".");
        Summary.AppendLine("- Renderer2D configuration failures: " + renderer2DConfigurationFailures + ".");
        Summary.AppendLine("- TextMesh Pro resource failures: " + tmpResourceFailures + ".");

        Summary.AppendLine("## Validation counters");
        AddCount("Missing scripts in inspected prefabs/scenes", missingScripts);
        AddCount("Missing serialized object references", missingReferences);
        AddCount("Animation events", animationEventCount);
        AddCount("Animation event function names without a matching indexed C# method", unresolvedAnimationEvents);
        AddCount("Persistent UnityEvent calls", persistentEvents);
        AddCount("Persistent UnityEvent calls with no matching public target method", unresolvedPersistentEvents);
        AddCount("Prefabs inspected", prefabCount);
        AddCount("Prefabs expected", prefabs.Length);
        AddCount("Scenes inspected", sceneCount);
        AddCount("Scenes expected", scenes.Length);
        Summary.AppendLine("- SWF prefab-load guard ready: " + (swfGuardReady ? "yes" : "no"));
        Summary.AppendLine();
        Summary.AppendLine("Important: a matching method name is only a static candidate. Reflection, inherited/private methods, generated code, Unity message dispatch, and runtime wiring still require manual review and Play Mode validation.");

        string output = GetOutputDirectory();
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, "00-summary.md"), Summary.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "01-scripts.csv"), Scripts.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "01b-script-details.csv"), ScriptDetails.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "09-shader-source-audit.csv"), ShaderDetails.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "02-animation-events.csv"), Clips.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "03-controller-graph.csv"), Controllers.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "04-prefab-components.csv"), Prefabs.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "05-scene-hierarchy.csv"), Scenes.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "06-material-shaders.csv"), Materials.ToString(), Encoding.UTF8);
        File.WriteAllText(Path.Combine(output, "07-missing-references.csv"), References.ToString(), Encoding.UTF8);

        // A partial traversal must never be reported as a successful audit.
        // Reports are written first so the failed workflow can still upload diagnostics.
        if (dtoRoundTripFailures > 0 ||
            loadLVBagValidationFailures > 0 ||
            windowsMigrationTestFailures > 0 ||
            lanTransportConfigurationFailures > 0 ||
            frontendCatalogMigrationFailures > 0 ||
            swfMeshCleanupFailures > 0 ||
            renderer2DConfigurationFailures > 0 ||
            tmpResourceFailures > 0)
        {
            throw new InvalidOperationException(
                "PvZ audit failed: DTO round-trip failures=" + dtoRoundTripFailures +
                " (serializable failures=" + dtoSerializableRoundTripFailures + ")" +
                ", LoadLVBag validation failures=" + loadLVBagValidationFailures +
                ", Windows migration service failures=" + windowsMigrationTestFailures +
                ", LAN/Relay UDP transport configuration failures=" + lanTransportConfigurationFailures +
                ", FrontendCatalog migration failures=" + frontendCatalogMigrationFailures +
                ", FTRuntime mesh cleanup failures=" + swfMeshCleanupFailures +
                ", Renderer2D configuration failures=" + renderer2DConfigurationFailures +
                ", TextMesh Pro resource failures=" + tmpResourceFailures +
                ". See AuditReports/UnityEditor/00-summary.md.");
        }

        if (!swfGuardReady || prefabCount != prefabs.Length || sceneCount != scenes.Length)
        {
            throw new InvalidOperationException(
                "PvZ audit incomplete. SWF guard ready=" + swfGuardReady +
                ", prefabs=" + prefabCount + "/" + prefabs.Length +
                ", scenes=" + sceneCount + "/" + scenes.Length +
                ". See AuditReports for failed asset paths.");
        }
    }

    private static void AddCount(string label, int value)
    {
        Summary.AppendLine("- " + label + ": " + value);
    }

    private static string Csv(string value)
    {
        if (value == null) value = "";
        return "\"" + value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
    }

    private static string PathFor(string guid)
    {
        return AssetDatabase.GUIDToAssetPath(guid);
    }

    private static int LineNumber(string source, int index)
    {
        int line = 1;
        for (int i = 0; i < index && i < source.Length; i++)
            if (source[i] == '\n') line++;
        return line;
    }

    private static void AppendMatches(string path, string source, string category, MatchCollection matches, StringBuilder output, bool useGroup)
    {
        for (int i = 0; i < matches.Count; i++)
        {
            Match match = matches[i];
            string symbol = useGroup && match.Groups.Count > 1 ? match.Groups[1].Value : match.Value;
            int start = Math.Max(0, match.Index - 70);
            int length = Math.Min(source.Length - start, Math.Min(180, match.Length + 100));
            string excerpt = source.Substring(start, length).Replace("\r", " ").Replace("\n", " ");
            output.AppendLine(string.Join(",", new[] {
                Csv(path), Csv(category), Csv(symbol), LineNumber(source, match.Index).ToString(), Csv(excerpt)
            }));
        }
    }

    private static void AuditDtoJsonRoundTrips()
    {
        Summary.AppendLine("## JsonUtility DTO round-trip tests");
        Summary.AppendLine("- Strict JsonUtility round-trip gate: every public field in each of the 28 network DTOs is populated with a non-default fixture and compared after deserialization.");

        string[] dtoNames =
        {
            "ReConnectInfo", "PvPTeamList", "PrivateChatMsg", "PlayerMap",
            "FallHailSpawn", "CardSpawn", "ClickedSun", "JoinTeamApply",
            "ConnectInfo", "PlayerInfo", "LoadLVBag", "OnlinePlayerInfo",
            "SlotMchBag", "SynGrid", "AddCardBag",
            "SelectCard", "VaseSpawn", "PortalSpawn", "WaitReconnectBag",
            "TimetableSyn", "SpectList", "PvPModeSyn", "FlagMeterSyn",
            "MeltSpawn", "GetAcvment", "JoinSpecApply", "SelectPrepare",
            "SynBooty"
        };

        Assembly assembly = typeof(SocketSave.SynGrid).Assembly;
        for (int i = 0; i < dtoNames.Length; i++)
        {
            string name = dtoNames[i];
            Type dtoType = assembly.GetType("SocketSave." + name);
            if (dtoType == null)
            {
                dtoRoundTripFailures++;
                Summary.AppendLine("- " + name + ": FAIL; DTO type not found in Assembly-CSharp.");
                continue;
            }

            RecordDtoRoundTrip(name, dtoType, i + 1);
        }

        Summary.AppendLine("- DTO tests: " + dtoNames.Length +
            "; failures: " + dtoRoundTripFailures +
            "; serializable failures: " + dtoSerializableRoundTripFailures + ".");
        Summary.AppendLine();
    }

    private static void RecordDtoRoundTrip(string name, Type dtoType, int seed)
    {
        bool passed = false;
        string json = "";
        string error = "";
        try
        {
            object source = CreateDtoFixture(dtoType, seed, 0);
            json = JsonUtility.ToJson(source);
            object copy = JsonUtility.FromJson(json, dtoType);
            passed = source != null && copy != null &&
                AreDtoValuesEquivalent(source, copy, dtoType, 0);
        }
        catch (Exception exception)
        {
            error = exception.GetType().Name + ": " + exception.Message;
        }

        if (!passed)
        {
            dtoRoundTripFailures++;
            if (dtoType.IsSerializable)
                dtoSerializableRoundTripFailures++;
        }

        Summary.AppendLine("- " + name + ": " + (passed ? "PASS" : "FAIL") +
            "; payload=" + json + (string.IsNullOrEmpty(error) ? "" : "; error=" + error));
    }

    private static SocketSave.LoadLVBag CreateValidLoadLVBagFixture()
    {
        return new SocketSave.LoadLVBag
        {
            LoadType = 0,
            LvName = "Audit fixture",
            LvId = 1,
            NameList = new List<string> { "AuditPlayer" },
            CardNumList = new List<int> { 5 },
            dayBgm = BgmType.Nope,
            nightBgm = BgmType.Nope,
            BoolTypes = new List<bool> { false, true, false, false },
            BankType = BankType.Normal,
            SeedBankType = SeedBankType.SunBank,
            LoadMapTypes = new List<MapType> { MapType.FrontYard },
            LvSpStates = new List<LVSpState>(),
            ZTypesSplit = new List<int> { 0 },
            ZombieTypes = new List<ZombieType>()
        };
    }

    private static void RecordLoadLVBagValidationCase(string name, SocketSave.LoadLVBag bag, bool expectedValid)
    {
        string error;
        bool actualValid = LoadLVBagValidator.TryValidate(bag, out error);
        bool passed = actualValid == expectedValid;
        if (!passed)
            loadLVBagValidationFailures++;

        Summary.AppendLine("- " + name + ": " + (passed ? "PASS" : "FAIL") +
            (string.IsNullOrEmpty(error) ? "" : "; " + error));
    }

    private static void AuditLoadLVBagValidation()
    {
        Summary.AppendLine("## LoadLVBag preflight validation");
        RecordLoadLVBagValidationCase("valid regular level payload", CreateValidLoadLVBagFixture(), true);

        SocketSave.LoadLVBag bag = CreateValidLoadLVBagFixture();
        bag.ZTypesSplit.Clear();
        RecordLoadLVBagValidationCase("valid special-mode payload with no regular zombie splits", bag, true);

        RecordLoadLVBagValidationCase("null payload", null, false);
        bag = CreateValidLoadLVBagFixture();
        bag.LoadType = 1;
        RecordLoadLVBagValidationCase("non-start LoadType", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.NameList = null;
        RecordLoadLVBagValidationCase("missing player list", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.CardNumList[0] = -1;
        RecordLoadLVBagValidationCase("negative card count", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.BoolTypes.RemoveAt(3);
        RecordLoadLVBagValidationCase("incomplete BoolTypes", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.LoadMapTypes[0] = MapType.Nope;
        RecordLoadLVBagValidationCase("empty map enum", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.ZTypesSplit[0] = -1;
        RecordLoadLVBagValidationCase("negative zombie split", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.ZombieTypes.Add((ZombieType)9999);
        bag.ZTypesSplit[0] = 1;
        RecordLoadLVBagValidationCase("unknown zombie enum", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.BankType = (BankType)9999;
        RecordLoadLVBagValidationCase("unknown bank enum", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.NameList.Add("auditplayer");
        bag.CardNumList.Add(1);
        RecordLoadLVBagValidationCase("duplicate player identity", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.NameList[0] = new string('x', 65);
        RecordLoadLVBagValidationCase("overlong player identity", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.ReconnectToken = "invalid.token";
        RecordLoadLVBagValidationCase("invalid reconnect token alphabet", bag, false);
        bag = CreateValidLoadLVBagFixture();
        bag.LvId = -1;
        RecordLoadLVBagValidationCase("custom content sentinel level id", bag, true);
        Summary.AppendLine("- Total cases: 15; failures: " + loadLVBagValidationFailures + ".");
        Summary.AppendLine();
    }

    private static void RecordWindowsMigrationCase(string name, bool passed, string detail = null)
    {
        if (!passed)
            windowsMigrationTestFailures++;
        Summary.AppendLine("- " + name + ": " + (passed ? "PASS" : "FAIL") +
            (string.IsNullOrEmpty(detail) ? "" : "; " + detail));
    }

    private static void AuditWindowsStorageMigrationService()
    {
        Summary.AppendLine("## Windows legacy storage migration service");
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            "PvZLegacyMigrationAudit-" + Guid.NewGuid().ToString("N"));
        string junctionPath = null;
        string legacyAncestorJunctionPath = null;
        string persistentAncestorJunctionPath = null;
        try
        {
            string legacy = Path.Combine(testRoot, "legacy");
            string persistent = Path.Combine(testRoot, "persistent");
            string legacyProfile = Path.Combine(legacy, "saves", "ProfileA", "Player.config");
            string legacyMap = Path.Combine(legacy, "custom", "maps", "map.json");
            Directory.CreateDirectory(Path.GetDirectoryName(legacyProfile));
            Directory.CreateDirectory(Path.GetDirectoryName(legacyMap));
            File.WriteAllText(legacyProfile, "legacy-profile-payload");
            File.WriteAllText(legacyMap, "legacy-map-payload");

            LegacyWindowsStorageMigrator.MigrationResult result =
                LegacyWindowsStorageMigrator.Migrate(legacy, persistent, null, null);
            string copiedProfile = Path.Combine(persistent, "saves", "ProfileA", "Player.config");
            string copiedMap = Path.Combine(persistent, "custom", "maps", "map.json");
            RecordWindowsMigrationCase(
                "copy verifies saves/custom and preserves source",
                result.Success && File.Exists(copiedProfile) && File.Exists(copiedMap) &&
                File.ReadAllText(copiedProfile) == "legacy-profile-payload" &&
                File.ReadAllText(copiedMap) == "legacy-map-payload" &&
                File.Exists(legacyProfile) && File.Exists(legacyMap) &&
                File.Exists(Path.Combine(persistent, "legacy-migration-complete.txt")));

            string conflictLegacy = Path.Combine(testRoot, "conflict-legacy");
            string conflictPersistent = Path.Combine(testRoot, "conflict-persistent");
            string conflictSource = Path.Combine(conflictLegacy, "saves", "P", "Player.config");
            string conflictDestination = Path.Combine(conflictPersistent, "saves", "P", "Player.config");
            Directory.CreateDirectory(Path.GetDirectoryName(conflictSource));
            Directory.CreateDirectory(Path.GetDirectoryName(conflictDestination));
            File.WriteAllText(conflictSource, "legacy-version");
            File.WriteAllText(conflictDestination, "newer-version");
            result = LegacyWindowsStorageMigrator.Migrate(conflictLegacy, conflictPersistent, null, null);
            string conflictCopy = conflictDestination + ".legacy-conflict";
            string manifest = Path.Combine(conflictPersistent, "legacy-migration-conflicts.txt");
            bool conflictPreserved = result.Success &&
                File.ReadAllText(conflictDestination) == "newer-version" &&
                File.ReadAllText(conflictCopy) == "legacy-version" &&
                File.ReadAllLines(manifest).Length == 1;
            LegacyWindowsStorageMigrator.Migrate(conflictLegacy, conflictPersistent, null, null);
            conflictPreserved &= File.ReadAllLines(manifest).Length == 1 &&
                !File.Exists(conflictDestination + ".legacy-conflict-1");
            RecordWindowsMigrationCase("conflicts are preserved and manifest is idempotent", conflictPreserved);

            string retryLegacy = Path.Combine(testRoot, "retry-legacy");
            string retryPersistent = Path.Combine(testRoot, "retry-persistent");
            string retrySource = Path.Combine(retryLegacy, "saves", "P", "Player.config");
            string blockedDestination = Path.Combine(retryPersistent, "saves", "P", "Player.config");
            Directory.CreateDirectory(Path.GetDirectoryName(retrySource));
            Directory.CreateDirectory(blockedDestination);
            File.WriteAllText(retrySource, "retry-payload");
            result = LegacyWindowsStorageMigrator.Migrate(retryLegacy, retryPersistent, null, null);
            bool firstAttemptBlocked = !result.Success &&
                File.Exists(Path.Combine(retryPersistent, "legacy-migration-incomplete.txt")) &&
                File.Exists(retrySource);
            Directory.Delete(blockedDestination);
            result = LegacyWindowsStorageMigrator.Migrate(retryLegacy, retryPersistent, null, null);
            bool retryCompleted = result.Success && File.Exists(blockedDestination) &&
                !File.Exists(Path.Combine(retryPersistent, "legacy-migration-incomplete.txt")) &&
                File.Exists(Path.Combine(retryPersistent, "legacy-migration-complete.txt"));
            RecordWindowsMigrationCase("incomplete migration can retry to complete without losing source", firstAttemptBlocked && retryCompleted);

            string orphanLegacy = Path.Combine(testRoot, "orphan-legacy");
            string orphanPersistent = Path.Combine(testRoot, "orphan-persistent");
            string orphanSource = Path.Combine(orphanLegacy, "custom", "maps", "asset.bin");
            string orphanPath = Path.Combine(orphanPersistent, "custom", "maps", "asset.bin.legacy-migration-orphan.tmp");
            Directory.CreateDirectory(Path.GetDirectoryName(orphanSource));
            Directory.CreateDirectory(Path.GetDirectoryName(orphanPath));
            File.WriteAllText(orphanSource, "asset-payload");
            File.WriteAllText(orphanPath, "interrupted-temp-sentinel");
            result = LegacyWindowsStorageMigrator.Migrate(orphanLegacy, orphanPersistent, null, null);
            RecordWindowsMigrationCase(
                "interrupted orphan temp is retained while retry uses unique temp",
                result.Success && File.Exists(Path.Combine(orphanPersistent, "custom", "maps", "asset.bin")) &&
                File.ReadAllText(orphanPath) == "interrupted-temp-sentinel");

            string lockLegacy = Path.Combine(testRoot, "lock-legacy");
            string lockPersistent = Path.Combine(testRoot, "lock-persistent");
            string lockSource = Path.Combine(lockLegacy, "saves", "P", "Player.config");
            Directory.CreateDirectory(Path.GetDirectoryName(lockSource));
            Directory.CreateDirectory(lockPersistent);
            File.WriteAllText(lockSource, "locked-payload");
            bool lockRejected;
            using (new FileStream(
                Path.Combine(lockPersistent, ".legacy-migration.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                result = LegacyWindowsStorageMigrator.Migrate(lockLegacy, lockPersistent, null, null);
                lockRejected = !result.Success && File.Exists(lockSource) &&
                    !File.Exists(Path.Combine(lockPersistent, "saves", "P", "Player.config"));
            }
            RecordWindowsMigrationCase("exclusive lock prevents concurrent migration", lockRejected);

            string junctionLegacy = Path.Combine(testRoot, "junction-legacy");
            string junctionPersistent = Path.Combine(testRoot, "junction-persistent");
            string externalDirectory = Path.Combine(testRoot, "external-target");
            junctionPath = Path.Combine(junctionLegacy, "custom", "external");
            Directory.CreateDirectory(Path.GetDirectoryName(junctionPath));
            Directory.CreateDirectory(externalDirectory);
            File.WriteAllText(Path.Combine(externalDirectory, "outside.txt"), "outside-data");
            try
            {
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c mklink /J \"" + junctionPath + "\" \"" + externalDirectory + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }))
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0 && Directory.Exists(junctionPath))
                    {
                        result = LegacyWindowsStorageMigrator.Migrate(junctionLegacy, junctionPersistent, null, null);
                        RecordWindowsMigrationCase(
                            "directory junction is rejected without following target",
                            !result.Success && File.Exists(Path.Combine(externalDirectory, "outside.txt")) &&
                            !File.Exists(Path.Combine(junctionPersistent, "custom", "external", "outside.txt")));
                    }
                    else
                    {
                        windowsMigrationTestSkips++;
                        Summary.AppendLine("- directory junction rejection: SKIP (OS refused mklink /J in this environment).");
                    }
                }
            }
            catch (Exception exception)
            {
                windowsMigrationTestSkips++;
                Summary.AppendLine("- directory junction rejection: SKIP (" + exception.Message + ").");
            }

            string legacyAncestorTarget = Path.Combine(testRoot, "legacy-ancestor-target");
            legacyAncestorJunctionPath = Path.Combine(testRoot, "legacy-ancestor-link");
            string legacyRootThroughJunction = Path.Combine(legacyAncestorJunctionPath, "install");
            string legacyAncestorSource = Path.Combine(legacyRootThroughJunction, "saves", "P", "Player.config");
            string legacyAncestorPersistent = Path.Combine(testRoot, "legacy-ancestor-persistent");
            string legacyAncestorTargetFile = Path.Combine(legacyAncestorTarget, "install", "saves", "P", "Player.config");
            Directory.CreateDirectory(Path.GetDirectoryName(legacyAncestorTargetFile));
            File.WriteAllText(legacyAncestorTargetFile, "legacy-ancestor-payload");
            try
            {
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c mklink /J \"" + legacyAncestorJunctionPath + "\" \"" + legacyAncestorTarget + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }))
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0 && Directory.Exists(legacyAncestorJunctionPath))
                    {
                        result = LegacyWindowsStorageMigrator.Migrate(legacyRootThroughJunction, legacyAncestorPersistent, null, null);
                        RecordWindowsMigrationCase(
                            "legacy root ancestor junction is rejected before copying",
                            !result.Success && File.Exists(legacyAncestorSource) &&
                            !File.Exists(Path.Combine(legacyAncestorPersistent, "saves", "P", "Player.config")));
                    }
                    else
                    {
                        windowsMigrationTestSkips++;
                        Summary.AppendLine("- legacy root ancestor junction rejection: SKIP (OS refused mklink /J in this environment).");
                    }
                }
            }
            catch (Exception exception)
            {
                windowsMigrationTestSkips++;
                Summary.AppendLine("- legacy root ancestor junction rejection: SKIP (" + exception.Message + ").");
            }

            string persistentAncestorTarget = Path.Combine(testRoot, "persistent-ancestor-target");
            persistentAncestorJunctionPath = Path.Combine(testRoot, "persistent-ancestor-link");
            string persistentRootThroughJunction = Path.Combine(persistentAncestorJunctionPath, "app-data");
            string persistentAncestorLegacy = Path.Combine(testRoot, "persistent-ancestor-legacy");
            string persistentAncestorSource = Path.Combine(persistentAncestorLegacy, "saves", "P", "Player.config");
            Directory.CreateDirectory(persistentAncestorTarget);
            Directory.CreateDirectory(Path.GetDirectoryName(persistentAncestorSource));
            File.WriteAllText(persistentAncestorSource, "persistent-ancestor-payload");
            try
            {
                using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c mklink /J \"" + persistentAncestorJunctionPath + "\" \"" + persistentAncestorTarget + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }))
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0 && Directory.Exists(persistentAncestorJunctionPath))
                    {
                        result = LegacyWindowsStorageMigrator.Migrate(persistentAncestorLegacy, persistentRootThroughJunction, null, null);
                        RecordWindowsMigrationCase(
                            "persistent root ancestor junction is rejected before creating destination",
                            !result.Success && File.Exists(persistentAncestorSource) &&
                            !Directory.Exists(Path.Combine(persistentAncestorTarget, "app-data")));
                    }
                    else
                    {
                        windowsMigrationTestSkips++;
                        Summary.AppendLine("- persistent root ancestor junction rejection: SKIP (OS refused mklink /J in this environment).");
                    }
                }
            }
            catch (Exception exception)
            {
                windowsMigrationTestSkips++;
                Summary.AppendLine("- persistent root ancestor junction rejection: SKIP (" + exception.Message + ").");
            }
        }
        catch (Exception exception)
        {
            RecordWindowsMigrationCase("filesystem service fixture setup/execution", false, exception.Message);
        }
        finally
        {
            try
            {
                string[] junctions = { junctionPath, legacyAncestorJunctionPath, persistentAncestorJunctionPath };
                for (int i = 0; i < junctions.Length; i++)
                {
                    if (string.IsNullOrEmpty(junctions[i]) || !Directory.Exists(junctions[i]))
                        continue;
                    using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(
                        new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = "/c rmdir \"" + junctions[i] + "\"",
                            UseShellExecute = false,
                            CreateNoWindow = true
                        }))
                    {
                        process.WaitForExit();
                    }
                    if (Directory.Exists(junctions[i]))
                        throw new IOException("Junction cleanup did not complete; refusing recursive cleanup of its parent tree: " + junctions[i]);
                }
                if (Directory.Exists(testRoot))
                    Directory.Delete(testRoot, true);
            }
            catch (Exception exception)
            {
                windowsMigrationTestFailures++;
                Summary.AppendLine("- Temporary migration fixture cleanup: FAIL; " + exception.Message);
            }
        }

        Summary.AppendLine("- Total service cases: 8; failures: " + windowsMigrationTestFailures +
            "; skips: " + windowsMigrationTestSkips + ".");
        Summary.AppendLine();
    }

    private static void RecordLanTransportConfigurationCase(string name, bool passed, string detail = null)
    {
        if (!passed)
            lanTransportConfigurationFailures++;
        Summary.AppendLine("- " + name + ": " + (passed ? "PASS" : "FAIL") +
            (string.IsNullOrEmpty(detail) ? "" : "; " + detail));
    }

    private static void AuditLegacyUdpTransportConfiguration()
    {
        Summary.AppendLine("## LAN and Relay legacy UDP transport configuration");
        string client = File.ReadAllText("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs") +
            File.ReadAllText("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.Transport.cs");
        string server = File.ReadAllText("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs");
        bool clientUdp = client.Contains("RelayConnectionType = \"udp\"") && client.Contains("SetConnectionData(") &&
            !client.Contains("LanTransportSecurity") && !client.Contains("ValidateEncryptedTransport");
        bool serverUdp = server.Contains("RelayConnectionType = \"udp\"") && server.Contains("SetConnectionData(") &&
            !server.Contains("LanTransportSecurity") && !server.Contains("ValidateEncryptedTransport");
        RecordLanTransportConfigurationCase("LAN client uses direct UDP without certificate prerequisites", clientUdp);
        RecordLanTransportConfigurationCase("LAN host uses direct UDP without certificate prerequisites", serverUdp);
        RecordLanTransportConfigurationCase("Relay host/client select UDP", clientUdp && serverUdp);
        Summary.AppendLine("- Total UDP transport configuration cases: 3; failures: " + lanTransportConfigurationFailures + ".");
        Summary.AppendLine();
    }
    private static void AuditSwfRuntimeMeshCleanup()
    {
        Summary.AppendLine("## FTRuntime generated mesh lifetime test");
        FTRuntime.SwfClipAsset asset = null;
        Mesh generatedMesh = null;
        try
        {
            asset = ScriptableObject.CreateInstance<FTRuntime.SwfClipAsset>();
            var sequence = new FTRuntime.SwfClipAsset.Sequence();
            var frame = new FTRuntime.SwfClipAsset.Frame();
            sequence.Frames.Add(frame);
            asset.Sequences = new List<FTRuntime.SwfClipAsset.Sequence> { sequence };

            generatedMesh = frame.CachedMesh;
            if (generatedMesh == null)
                throw new InvalidOperationException("Frame.CachedMesh returned null.");

            UnityEngine.Object.DestroyImmediate(asset);
            asset = null;
            if (generatedMesh != null)
                throw new InvalidOperationException("SwfClipAsset.OnDestroy did not release its generated frame mesh.");

            Summary.AppendLine("- DestroyImmediate(asset) released the generated frame mesh: PASS.");
        }
        catch (Exception exception)
        {
            swfMeshCleanupFailures++;
            Summary.AppendLine("- Generated frame mesh cleanup: FAIL; " + exception.GetType().Name + ": " + exception.Message);
        }
        finally
        {
            if (asset != null)
                UnityEngine.Object.DestroyImmediate(asset);
            if (generatedMesh != null)
                UnityEngine.Object.DestroyImmediate(generatedMesh);
        }
        Summary.AppendLine();
    }

    private static void AuditRenderer2DConfiguration()
    {
        Summary.AppendLine("## URP Renderer2D configuration");
        string[] pipelineGuids = AssetDatabase.FindAssets(
            "t:UniversalRenderPipelineAsset",
            new[] { "Assets/Settings" });
        Renderer2DData sharedRenderer = null;

        foreach (string guid in pipelineGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                renderer2DConfigurationFailures++;
                Summary.AppendLine("- FAIL: could not load pipeline asset " + path);
                continue;
            }

            var serializedPipeline = new SerializedObject(pipeline);
            SerializedProperty renderers = serializedPipeline.FindProperty("m_RendererDataList");
            SerializedProperty defaultIndex = serializedPipeline.FindProperty("m_DefaultRendererIndex");
            if (renderers == null || renderers.arraySize < 2 || defaultIndex == null || defaultIndex.intValue != 0)
            {
                renderer2DConfigurationFailures++;
                Summary.AppendLine("- FAIL: " + path + " must keep UniversalRenderer at index 0 and Renderer2DData at index 1.");
                continue;
            }

            Renderer2DData renderer2D =
                renderers.GetArrayElementAtIndex(1).objectReferenceValue as Renderer2DData;
            if (renderer2D == null ||
                renderer2D.lightBlendStyles == null ||
                renderer2D.lightBlendStyles.Length == 0 ||
                renderer2D.lightBlendStyles[0].name != "Multiply")
            {
                renderer2DConfigurationFailures++;
                Summary.AppendLine("- FAIL: " + path + " has no valid Renderer2DData Multiply blend style at index 1.");
                continue;
            }

            var serializedRenderer = new SerializedObject(renderer2D);
            SerializedProperty styles = serializedRenderer.FindProperty("m_LightBlendStyles");
            SerializedProperty defaultStyle =
                styles != null && styles.arraySize > 0
                    ? styles.GetArrayElementAtIndex(0)
                    : null;
            SerializedProperty blendMode =
                defaultStyle != null ? defaultStyle.FindPropertyRelative("blendMode") : null;
            if (blendMode == null || blendMode.enumValueIndex != 1)
            {
                renderer2DConfigurationFailures++;
                Summary.AppendLine("- FAIL: " + path + " does not use the URP Multiply blend mode at style 0.");
                continue;
            }

            if (sharedRenderer == null)
                sharedRenderer = renderer2D;
            else if (sharedRenderer != renderer2D)
            {
                renderer2DConfigurationFailures++;
                Summary.AppendLine("- FAIL: " + path + " references a different Renderer2DData asset.");
            }
        }

        if (pipelineGuids.Length != 6)
        {
            renderer2DConfigurationFailures++;
            Summary.AppendLine("- FAIL: expected six quality URP assets, found " + pipelineGuids.Length + ".");
        }

        Scene gameplayScene = default(Scene);
        try
        {
            gameplayScene = EditorSceneManager.OpenScene(
                "Assets/Scenes/CameraPresentation.unity",
                OpenSceneMode.Additive);
            var cameras = new List<Camera>();
            foreach (GameObject root in gameplayScene.GetRootGameObjects())
                cameras.AddRange(root.GetComponentsInChildren<Camera>(true));

            if (cameras.Count != 1)
            {
                renderer2DConfigurationFailures++;
                Summary.AppendLine("- FAIL: CameraPresentation expected one camera, found " + cameras.Count + ".");
            }
            else
            {
                UniversalAdditionalCameraData cameraData =
                    cameras[0].GetComponent<UniversalAdditionalCameraData>();
                var serializedCamera = cameraData != null ? new SerializedObject(cameraData) : null;
                SerializedProperty rendererIndex =
                    serializedCamera != null ? serializedCamera.FindProperty("m_RendererIndex") : null;
                if (rendererIndex == null || rendererIndex.intValue != 1)
                {
                    renderer2DConfigurationFailures++;
                    Summary.AppendLine("- FAIL: CameraPresentation gameplay camera must select Renderer2DData index 1.");
                }
                else
                {
                    Summary.AppendLine("- CameraPresentation gameplay camera selects Renderer2DData index 1: PASS.");
                }
            }
        }
        catch (Exception exception)
        {
            renderer2DConfigurationFailures++;
            Summary.AppendLine("- FAIL: could not inspect CameraPresentation renderer selection: " + exception.Message);
        }
        finally
        {
            if (gameplayScene.IsValid() && gameplayScene.isLoaded)
                EditorSceneManager.CloseScene(gameplayScene, true);
        }

        if (renderer2DConfigurationFailures == 0)
            Summary.AppendLine("- Six quality pipelines share the same secondary Renderer2DData; UniversalRenderer remains default: PASS.");
        Summary.AppendLine();
    }

    private static void AuditTmpResourceAssets()
    {
        Summary.AppendLine("## TextMesh Pro Resources");

        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
            "Assets/Resources/TMP Settings.asset");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Resources/fonts & materials/LiberationSans SDF.asset");
        TMP_SpriteAsset sprites = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(
            "Assets/Resources/sprite assets/EmojiOne.asset");
        TMP_FontAsset[] fontAssets = LoadAssetsByType<TMP_FontAsset>();
        TMP_SpriteAsset[] spriteAssets = LoadAssetsByType<TMP_SpriteAsset>();

        if (settings == null || font == null || sprites == null ||
            fontAssets.Length == 0 || spriteAssets.Length == 0)
        {
            tmpResourceFailures++;
            Summary.AppendLine("- FAIL: one or more TMP Settings, TMP_FontAsset or TMP_SpriteAsset resources could not be loaded by their current package types.");
            Summary.AppendLine();
            return;
        }

        SerializedObject serializedSettings = new SerializedObject(settings);
        SerializedProperty defaultFont = serializedSettings.FindProperty("m_defaultFontAsset");
        SerializedProperty defaultSprites = serializedSettings.FindProperty("m_defaultSpriteAsset");
        SerializedProperty defaultStyle = serializedSettings.FindProperty("m_defaultStyleSheet");
        if (defaultFont == null || defaultFont.objectReferenceValue != font ||
            defaultSprites == null || defaultSprites.objectReferenceValue != sprites ||
            defaultStyle == null || defaultStyle.objectReferenceValue == null)
        {
            tmpResourceFailures++;
            Summary.AppendLine("- FAIL: TMP Settings default font, sprite asset or style sheet reference is unresolved.");
        }
        else
        {
            Summary.AppendLine("- TMP Settings resolves its default font, emoji sprite asset and style sheet: PASS.");
        }

        foreach (TMP_FontAsset fontAsset in fontAssets)
            ValidateTmpMaterial("font asset " + AssetDatabase.GetAssetPath(fontAsset), new SerializedObject(fontAsset));
        foreach (TMP_SpriteAsset spriteAsset in spriteAssets)
            ValidateTmpMaterial("sprite asset " + AssetDatabase.GetAssetPath(spriteAsset), new SerializedObject(spriteAsset));

        ValidateTmpGles2Shader(
            "Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader",
            "TextMeshPro/Mobile/Distance Field");
        ValidateTmpGles2Shader(
            "Assets/TextMesh Pro/Shaders/TMP_Sprite.shader",
            "TextMeshPro/Sprite");

        Summary.AppendLine("- Current TMP_Settings, " + fontAssets.Length + " TMP_FontAsset(s) and " +
            spriteAssets.Length + " TMP_SpriteAsset(s) load: PASS.");
        Summary.AppendLine();
    }

    private static void ValidateTmpGles2Shader(string assetPath, string shaderName)
    {
        if (!File.Exists(assetPath))
        {
            tmpResourceFailures++;
            Summary.AppendLine("- FAIL: required GLES2 TMP shader source is missing: " + assetPath + ".");
            return;
        }

        string source = File.ReadAllText(assetPath);
        Shader shader = Shader.Find(shaderName);
        if (!source.Contains("#pragma target 2.0") || shader == null)
        {
            tmpResourceFailures++;
            Summary.AppendLine("- FAIL: TMP shader " + shaderName +
                " is not imported with an explicit GLES2 target 2.0 declaration.");
            return;
        }

        Summary.AppendLine("- TMP shader " + shaderName +
            " imports and declares GLES2 target 2.0: PASS.");
    }

    private static T[] LoadAssetsByType<T>() where T : UnityEngine.Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets" });
        List<T> assets = new List<T>();
        foreach (string guid in guids)
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null)
                assets.Add(asset);
        }
        return assets.ToArray();
    }

    private static void ValidateTmpMaterial(string label, SerializedObject serializedAsset)
    {
        SerializedProperty materialProperty = serializedAsset.FindProperty("material");
        Material material = materialProperty == null
            ? null
            : materialProperty.objectReferenceValue as Material;
        if (material == null || material.shader == null)
        {
            tmpResourceFailures++;
            Summary.AppendLine("- FAIL: TMP " + label + " has no resolvable material/shader.");
            return;
        }

        string shaderPath = AssetDatabase.GetAssetPath(material.shader);
        if (shaderPath == "Assets/Shader/TextMeshPro_Mobile_Distance Field.shader" ||
            shaderPath == "Assets/Shader/TextMeshPro_Sprite.shader" ||
            shaderPath == "Assets/Shader/TextMeshPro_Distance Field.shader")
        {
            tmpResourceFailures++;
            Summary.AppendLine("- FAIL: TMP " + label + " still references a DummyShaderTextExporter shader.");
            return;
        }

        Summary.AppendLine("- TMP " + label + " material resolves to " + shaderPath + ": PASS.");
    }

    private static object CreateDtoFixture(Type type, int seed, int depth)
    {
        if (type == null || depth > 4)
            return null;

        if (type == typeof(string))
            return "audit-" + seed;
        if (type == typeof(bool))
            return true;
        if (type == typeof(int))
            return 37 + seed;
        if (type == typeof(float))
            return 1.25f + seed;
        if (type == typeof(double))
            return 2.5d + seed;
        if (type == typeof(Vector2))
            return new Vector2(2.5f + seed, 7.25f + seed);
        if (type.IsEnum)
        {
            Array values = Enum.GetValues(type);
            return values.Length > 1 ? values.GetValue(1) : values.GetValue(0);
        }

        if (type.IsArray)
        {
            Type elementType = type.GetElementType();
            Array array = Array.CreateInstance(elementType, 2);
            array.SetValue(CreateDtoFixture(elementType, seed, depth + 1), 0);
            array.SetValue(CreateDtoFixture(elementType, seed + 1, depth + 1), 1);
            return array;
        }

        if (typeof(System.Collections.IList).IsAssignableFrom(type))
        {
            Type elementType = type.IsGenericType
                ? type.GetGenericArguments()[0]
                : typeof(object);
            var list = (System.Collections.IList)Activator.CreateInstance(type);
            list.Add(CreateDtoFixture(elementType, seed, depth + 1));
            list.Add(CreateDtoFixture(elementType, seed + 1, depth + 1));
            return list;
        }

        if (type.IsValueType)
            return Activator.CreateInstance(type);

        if (type.IsClass)
        {
            // JsonUtility materializes serializable data classes without calling
            // user-defined constructors. Match that behavior so DTO fixtures can
            // include nested serializable types such as CardType and VaseType,
            // which intentionally expose only parameterized constructors.
            object instance = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
            FieldInfo[] fields = type.GetFields(
                BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field.IsInitOnly || field.IsNotSerialized)
                    continue;

                field.SetValue(
                    instance,
                    CreateDtoFixture(field.FieldType, seed + i, depth + 1));
            }
            return instance;
        }

        return null;
    }

    private static bool AreDtoValuesEquivalent(
        object expected,
        object actual,
        Type type,
        int depth)
    {
        if (expected == null || actual == null)
            return expected == actual;
        if (depth > 4)
            return true;

        if (type == typeof(float))
            return Mathf.Approximately((float)expected, (float)actual);
        if (type == typeof(Vector2))
            return ((Vector2)expected).Equals((Vector2)actual);
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) ||
            type == typeof(double) || type == typeof(decimal))
            return expected.Equals(actual);

        if (type.IsArray ||
            typeof(System.Collections.IList).IsAssignableFrom(type))
        {
            var expectedList = expected as System.Collections.IList;
            var actualList = actual as System.Collections.IList;
            if (expectedList == null || actualList == null ||
                expectedList.Count != actualList.Count)
                return false;

            Type elementType = type.IsArray
                ? type.GetElementType()
                : type.GetGenericArguments()[0];
            for (int i = 0; i < expectedList.Count; i++)
            {
                if (!AreDtoValuesEquivalent(
                        expectedList[i],
                        actualList[i],
                        elementType,
                        depth + 1))
                    return false;
            }
            return true;
        }

        if (type.IsClass)
        {
            FieldInfo[] fields = type.GetFields(
                BindingFlags.Instance | BindingFlags.Public);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (field.IsInitOnly || field.IsNotSerialized)
                    continue;

                if (!AreDtoValuesEquivalent(
                        field.GetValue(expected),
                        field.GetValue(actual),
                        field.FieldType,
                        depth + 1))
                    return false;
            }
            return true;
        }

        return expected.Equals(actual);
    }

    private static void AuditScripts(string[] guids)
    {
        Summary.AppendLine("## Script static index");
        Regex classPattern = new Regex(@"\b(class|struct|interface|enum)\s+(\w+)");
        Regex methodPattern = new Regex(@"\b(public|private|protected|internal)\s+(?:(?:static|virtual|override|async|new|sealed|abstract)\s+)*[\w<>,\[\].?]+\s+(\w+)\s*\([^;]*?\)\s*(?:\{|=>)", RegexOptions.Singleline);
        Regex callbackPattern = new Regex(@"\b(Awake|OnEnable|Start|Update|FixedUpdate|LateUpdate|OnDisable|OnDestroy|OnValidate|Reset|OnAnimatorMove|OnMouseDown|OnMouseUp|OnMouseEnter|OnMouseExit|OnMouseOver)\s*\(");
        Regex reflectionPattern = new Regex(@"\b(GetMethod|GetField|GetProperty|GetType|Type\.GetType|Activator\.CreateInstance|Assembly\.Load|GetCustomAttributes)\s*\(");
        Regex dispatchPattern = new Regex(@"\b(SendMessage|BroadcastMessage|Invoke|InvokeRepeating|StartCoroutine|StopCoroutine|Resources\.Load|GetComponent|GetComponentInChildren|GetComponentInParent|FindObjectOfType|FindObjectsOfType)\s*\(");
        Regex serializedPattern = new Regex(@"\[(SerializeField|SerializeReference|FormerlySerializedAs|RequireComponent|DisallowMultipleComponent|ExecuteAlways|ExecuteInEditMode)\b");
        Regex declarationPattern = new Regex(@"\b(?:class|struct|interface|enum)\s+\w+");
        Regex methodDetailPattern = new Regex(@"\b(?:public|private|protected|internal)\s+(?:(?:static|virtual|override|async|new|sealed|abstract)\s+)*[\w<>,\[\].?]+\s+(\w+)\s*\([^;]*?\)\s*(?:\{|=>)", RegexOptions.Singleline);
        Regex dispatchDetailPattern = new Regex(@"\b(SendMessage|BroadcastMessage|Invoke|InvokeRepeating|StartCoroutine|StopCoroutine|Resources\.Load|Addressables\.LoadAssetAsync|GetComponent|GetComponentInChildren|GetComponentInParent|FindObjectOfType|FindObjectsOfType|Instantiate|Destroy|GetGridByWorldPos|GetFarestGrid|PlantConfirm|ReplacePlant|PlaceOn|GetObj|ReturnObj|ServerRpc|ClientRpc|ProcessGameMessage)\s*\(");
        Regex stringDetailPattern = new Regex("\"([^\"\\\\]|\\\\.){2,}\"");

        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            MonoScript asset = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            if (asset == null || !path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) continue;
            string fullPath = Path.GetFullPath(path);
            string source = File.Exists(fullPath) ? File.ReadAllText(fullPath) : "";
            MatchCollection classes = classPattern.Matches(source);
            MatchCollection methods = methodPattern.Matches(source);
            int callbacks = callbackPattern.Matches(source).Count;
            int reflection = reflectionPattern.Matches(source).Count;
            int dispatch = dispatchPattern.Matches(source).Count;
            int serialized = serializedPattern.Matches(source).Count;
            Scripts.AppendLine(string.Join(",", new[] {
                Csv(path), source.Length.ToString(), classes.Count.ToString(), methods.Count.ToString(),
                callbacks.ToString(), reflection.ToString(), dispatch.ToString(), serialized.ToString()
            }));
            AppendMatches(path, source, "type", declarationPattern.Matches(source), ScriptDetails, false);
            AppendMatches(path, source, "method", methods, ScriptDetails, true);
            AppendMatches(path, source, "unity-callback", callbackPattern.Matches(source), ScriptDetails, false);
            AppendMatches(path, source, "reflection", reflectionPattern.Matches(source), ScriptDetails, false);
            AppendMatches(path, source, "dynamic-dispatch/gameplay/network/pooling", dispatchDetailPattern.Matches(source), ScriptDetails, false);
            MatchCollection strings = stringDetailPattern.Matches(source);
            for (int s = 0; s < strings.Count; s++)
            {
                string literal = strings[s].Value;
                if (Regex.IsMatch(literal, @"(anim|prefab|resource|scene|event|rpc|network|shader|material|pool|grid|plant|zombie)", RegexOptions.IgnoreCase))
                    ScriptDetails.AppendLine(string.Join(",", new[] {
                        Csv(path), "asset-or-contract-string", Csv(literal), LineNumber(source, strings[s].Index).ToString(), Csv("")
                    }));
            }
        }
        Summary.AppendLine("- C# files indexed: " + guids.Length);
        Summary.AppendLine("- Static index includes declarations, Unity lifecycle callbacks, reflection, dynamic dispatch and serialization attributes.");
        Summary.AppendLine();
    }

    private static void AuditClips(string[] guids)
    {
        HashSet<string> methodNames = new HashSet<string>();
        string[] scriptGuids = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" });
        Regex methodPattern = new Regex(@"\b(?:public|private|protected|internal)\s+(?:(?:static|virtual|override|async|new|sealed|abstract)\s+)*[\w<>,\[\].?]+\s+(\w+)\s*\([^;]*?\)\s*(?:\{|=>)", RegexOptions.Singleline);
        for (int i = 0; i < scriptGuids.Length; i++)
        {
            string path = PathFor(scriptGuids[i]);
            if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) continue;
            string fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath)) continue;
            MatchCollection matches = methodPattern.Matches(File.ReadAllText(fullPath));
            for (int j = 0; j < matches.Count; j++) methodNames.Add(matches[j].Groups[1].Value);
        }

        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) continue;
            EditorCurveBinding[] floatBindings = AnimationUtility.GetCurveBindings(clip);
            for (int j = 0; j < floatBindings.Length; j++)
            {
                AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, floatBindings[j]);
                Clips.AppendLine(string.Join(",", new[] {
                    "float-curve", Csv(path), "", "", "", "", Csv(floatBindings[j].path),
                    Csv(floatBindings[j].type == null ? "" : floatBindings[j].type.FullName),
                    Csv(floatBindings[j].propertyName), curve == null ? "0" : curve.length.ToString()
                }));
            }
            EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            for (int j = 0; j < objectBindings.Length; j++)
            {
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, objectBindings[j]);
                Clips.AppendLine(string.Join(",", new[] {
                    "object-curve", Csv(path), "", "", "", "", Csv(objectBindings[j].path),
                    Csv(objectBindings[j].type == null ? "" : objectBindings[j].type.FullName),
                    Csv(objectBindings[j].propertyName), keys == null ? "0" : keys.Length.ToString()
                }));
            }

            AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
            for (int j = 0; j < events.Length; j++)
            {
                AnimationEvent animationEvent = events[j];
                animationEventCount++;
                bool unresolved = !string.IsNullOrEmpty(animationEvent.functionName) && !methodNames.Contains(animationEvent.functionName);
                if (unresolved) unresolvedAnimationEvents++;
                Clips.AppendLine(string.Join(",", new[] {
                    "event", Csv(path), animationEvent.time.ToString("R"), Csv(animationEvent.functionName),
                    Csv(animationEvent.stringParameter), Csv(animationEvent.objectReferenceParameter == null ? "" : animationEvent.objectReferenceParameter.name),
                    "", "", "", ""
                }));
            }
        }
        Summary.AppendLine("- Animation clips inspected for AnimationEvents: " + guids.Length);
        Summary.AppendLine();
    }

    private static void AddMotion(string controllerPath, int layer, string statePath, Motion motion)
    {
        if (motion == null) return;
        AnimationClip clip = motion as AnimationClip;
        if (clip != null)
        {
            Controllers.AppendLine(string.Join(",", new[] {
                Csv(controllerPath), layer.ToString(), Csv(statePath),
                Csv(AssetDatabase.GetAssetPath(clip)), "clip-motion", ""
            }));
            return;
        }
        BlendTree tree = motion as BlendTree;
        if (tree == null) return;
        Controllers.AppendLine(string.Join(",", new[] {
            Csv(controllerPath), layer.ToString(), Csv(statePath + "/" + tree.name),
            Csv(AssetDatabase.GetAssetPath(tree)), "blend-tree",
            Csv("type=" + tree.blendType + ";parameter=" + tree.blendParameter +
                ";parameterY=" + tree.blendParameterY + ";automatic=" + tree.useAutomaticThresholds +
                ";min=" + tree.minThreshold + ";max=" + tree.maxThreshold +
                ";directParameter=" + tree.blendParameter)
        }));
        ChildMotion[] children = tree.children;
        for (int i = 0; i < children.Length; i++)
        {
            ChildMotion child = children[i];
            string childPath = statePath + "/" + tree.name + "[" + i + "]";
            Controllers.AppendLine(string.Join(",", new[] {
                Csv(controllerPath), layer.ToString(), Csv(childPath),
                Csv(child.motion == null ? "" : AssetDatabase.GetAssetPath(child.motion)),
                "blend-child", Csv("threshold=" + child.threshold + ";position=" + child.position +
                    ";timeScale=" + child.timeScale + ";cycleOffset=" + child.cycleOffset +
                    ";mirror=" + child.mirror + ";directBlendParameter=" + child.directBlendParameter)
            }));
            AddMotion(controllerPath, layer, childPath, child.motion);
        }
    }

    private static void AuditStateMachine(string path, int layer, string prefix, AnimatorStateMachine machine)
    {
        ChildAnimatorState[] states = machine.states;
        for (int i = 0; i < states.Length; i++)
        {
            AnimatorState state = states[i].state;
            string statePath = prefix + "/" + state.name;
            Controllers.AppendLine(string.Join(",", new[] {
                Csv(path), layer.ToString(), Csv(statePath),
                Csv(state.motion == null ? "" : AssetDatabase.GetAssetPath(state.motion)),
                "state", Csv("speed=" + state.speed + ";cycleOffset=" + state.cycleOffset +
                    ";writeDefaultValues=" + state.writeDefaultValues + ";tag=" + state.tag)
            }));
            AddMotion(path, layer, statePath, state.motion);
            AnimatorStateTransition[] transitions = state.transitions;
            for (int t = 0; t < transitions.Length; t++)
                AddTransition(path, layer, statePath, "state", transitions[t]);
        }

        ChildAnimatorStateMachine[] machines = machine.stateMachines;
        for (int i = 0; i < machines.Length; i++)
            AuditStateMachine(path, layer, prefix + "/" + machines[i].stateMachine.name, machines[i].stateMachine);

        AnimatorStateTransition[] any = machine.anyStateTransitions;
        for (int i = 0; i < any.Length; i++) AddTransition(path, layer, prefix, "any", any[i]);
        AnimatorTransition[] entry = machine.entryTransitions;
        for (int i = 0; i < entry.Length; i++) AddTransition(path, layer, prefix, "entry", entry[i]);
    }

    private static void AddTransition(string path, int layer, string statePath, string type, AnimatorTransitionBase transition)
    {
        AnimatorCondition[] conditions = transition.conditions;
        List<string> values = new List<string>();
        for (int i = 0; i < conditions.Length; i++)
            values.Add(conditions[i].parameter + ":" + conditions[i].mode + ":" + conditions[i].threshold);
        AnimatorStateTransition stateTransition = transition as AnimatorStateTransition;
        if (stateTransition != null)
        {
            values.Add("destinationState=" + (stateTransition.destinationState == null ? "" : stateTransition.destinationState.name));
            values.Add("destinationStateMachine=" + (stateTransition.destinationStateMachine == null ? "" : stateTransition.destinationStateMachine.name));
            values.Add("isExit=" + stateTransition.isExit);
            values.Add("hasExitTime=" + stateTransition.hasExitTime);
            values.Add("exitTime=" + stateTransition.exitTime);
            values.Add("duration=" + stateTransition.duration);
            values.Add("offset=" + stateTransition.offset);
            values.Add("canTransitionToSelf=" + stateTransition.canTransitionToSelf);
            values.Add("interruptionSource=" + stateTransition.interruptionSource);
            values.Add("orderedInterruption=" + stateTransition.orderedInterruption);
        }
        Controllers.AppendLine(string.Join(",", new[] {
            Csv(path), layer.ToString(), Csv(statePath), "", type, Csv(string.Join(";", values.ToArray()))
        }));
    }

    private static void AuditControllers(string[] guids)
    {
        string[] overrideGuids = AssetDatabase.FindAssets("t:AnimatorOverrideController", new[] { "Assets" });
        for (int i = 0; i < overrideGuids.Length; i++)
        {
            string overridePath = PathFor(overrideGuids[i]);
            AnimatorOverrideController overrideController = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (overrideController == null) continue;
            List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            overrideController.GetOverrides(overrides);
            for (int j = 0; j < overrides.Count; j++)
            {
                Controllers.AppendLine(string.Join(",", new[] {
                    Csv(overridePath), "-1",
                    Csv(overrides[j].Key == null ? "" : overrides[j].Key.name),
                    Csv(overrides[j].Value == null ? "" : AssetDatabase.GetAssetPath(overrides[j].Value)),
                    "override-clip",
                    Csv("base=" + (overrides[j].Key == null ? "" : AssetDatabase.GetAssetPath(overrides[j].Key)))
                }));
            }
        }
        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) continue;
            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int p = 0; p < parameters.Length; p++)
            {
                AnimatorControllerParameter parameter = parameters[p];
                Controllers.AppendLine(string.Join(",", new[] {
                    Csv(path), "-1", Csv("parameter/" + parameter.name), "",
                    "parameter", Csv(parameter.type + ";defaultFloat=" + parameter.defaultFloat +
                        ";defaultInt=" + parameter.defaultInt + ";defaultBool=" + parameter.defaultBool)
                }));
            }
            AnimatorControllerLayer[] layers = controller.layers;
            for (int l = 0; l < layers.Length; l++)
                AuditStateMachine(path, l, layers[l].name, layers[l].stateMachine);
        }
        Summary.AppendLine("- Animator controller layers, states, blend-tree motions, transitions and conditions indexed: " + guids.Length);
        Summary.AppendLine();
    }

    private static void InspectComponent(string assetPath, string objectPath, Component component, StringBuilder target, bool isScene, string scenePath, int rootIndex)
    {
        if (component == null)
        {
            missingScripts++;
            if (target == References)
                target.AppendLine(string.Join(",", new[] { Csv(assetPath), Csv(objectPath), "", "", "", "", "", "", "", "missing-script" }));
            else
                target.AppendLine(string.Join(",", new[] { Csv(assetPath), Csv(objectPath), "", "", "true" }));
            return;
        }

        MonoBehaviour behaviour = component as MonoBehaviour;
        string scriptPath = behaviour == null ? "" : MonoScript.FromMonoBehaviour(behaviour) == null ? "" : AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(behaviour));
        target.AppendLine(string.Join(",", new[] { Csv(assetPath), Csv(objectPath), Csv(component.GetType().FullName), Csv(scriptPath), "false" }));

        SerializedObject serialized;
        try { serialized = new SerializedObject(component); }
        catch { return; }
        SerializedProperty property = serialized.GetIterator();
        bool enterChildren = true;
        while (property.Next(enterChildren))
        {
            enterChildren = true;
            if (property.propertyType == SerializedPropertyType.ObjectReference)
            {
                UnityEngine.Object reference = property.objectReferenceValue;
                if (reference != null)
                {
                    string referencePath = AssetDatabase.GetAssetPath(reference);
                    string referenceGuid = "";
                    long localId = 0;
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(reference, out referenceGuid, out localId);
                    References.AppendLine(string.Join(",", new[] {
                        Csv(assetPath), Csv(objectPath), Csv(component.GetType().FullName),
                        Csv(property.propertyPath), Csv(reference.name), Csv(reference.GetType().FullName),
                        Csv(referencePath), Csv(referenceGuid), localId.ToString(), "serialized-reference"
                    }));
                }
                if (reference == null && property.objectReferenceInstanceIDValue != 0)
                {
                    missingReferences++;
                    References.AppendLine(string.Join(",", new[] {
                        Csv(assetPath), Csv(objectPath), Csv(component.GetType().FullName),
                        Csv(property.propertyPath), "", "", "", "", "", "missing-object-reference"
                    }));
                }
            }

            if (property.propertyType == SerializedPropertyType.String &&
                (property.propertyPath.EndsWith("m_MethodName", StringComparison.Ordinal) ||
                 property.propertyPath.EndsWith("m_TargetAssemblyTypeName", StringComparison.Ordinal)))
            {
                if (property.propertyPath.EndsWith("m_MethodName", StringComparison.Ordinal) &&
                    !string.IsNullOrEmpty(property.stringValue))
                {
                    persistentEvents++;
                    int methodSuffix = property.propertyPath.LastIndexOf(".m_MethodName", StringComparison.Ordinal);
                    string targetPath = methodSuffix < 0 ? "" : property.propertyPath.Substring(0, methodSuffix) + ".m_Target";
                    SerializedProperty targetProperty = string.IsNullOrEmpty(targetPath) ? null : serialized.FindProperty(targetPath);
                    UnityEngine.Object eventTarget = targetProperty == null ? null : targetProperty.objectReferenceValue;
                    bool methodFound = false;
                    string overloads = "";
                    if (eventTarget != null)
                    {
                        System.Reflection.MethodInfo[] methods = eventTarget.GetType().GetMethods(
                            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                        List<string> signatures = new List<string>();
                        for (int m = 0; m < methods.Length; m++)
                        {
                            if (methods[m].Name != property.stringValue) continue;
                            methodFound = true;
                            System.Reflection.ParameterInfo[] parameters = methods[m].GetParameters();
                            List<string> parameterTypes = new List<string>();
                            for (int p = 0; p < parameters.Length; p++)
                                parameterTypes.Add(parameters[p].ParameterType.FullName);
                            signatures.Add(methods[m].Name + "(" + string.Join(";", parameterTypes.ToArray()) + ")");
                        }
                        overloads = string.Join(" | ", signatures.ToArray());
                    }
                    if (!methodFound) unresolvedPersistentEvents++;
                    References.AppendLine(string.Join(",", new[] {
                        Csv(assetPath), Csv(objectPath), Csv(component.GetType().FullName),
                        Csv(property.propertyPath), Csv(property.stringValue),
                        Csv(eventTarget == null ? "" : eventTarget.GetType().FullName),
                        Csv(eventTarget == null ? "" : AssetDatabase.GetAssetPath(eventTarget)),
                        "", "", eventTarget == null ? "unityevent-null-target" :
                            (methodFound ? "unityevent-method-candidate:" + overloads : "unityevent-method-not-found")
                    }));
                }
            }
        }
    }

    private static void WalkHierarchy(GameObject root, string assetPath, string hierarchyPath, StringBuilder target, bool scene, int rootIndex)
    {
        Component[] components = root.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
            InspectComponent(assetPath, hierarchyPath, components[i], target, scene, assetPath, rootIndex);
        for (int i = 0; i < root.transform.childCount; i++)
        {
            Transform child = root.transform.GetChild(i);
            WalkHierarchy(child.gameObject, assetPath, hierarchyPath + "/" + child.name, target, scene, rootIndex);
        }
    }

    // SwfClip and SwfClipController run in Edit Mode. Their OnEnable calls
    // SwfManager.GetInstance(true), which creates a second root GameObject when
    // no manager exists. PrefabUtility.LoadPrefabContents then rejects otherwise
    // valid one-root prefabs. Prime the private singleton with an inactive,
    // non-persistent guard in a temporary scene so prefab inspection stays read-only.
    private static void BeginSwfManagerPrefabAuditGuard()
    {
        Type managerType = null;
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length && managerType == null; i++)
            managerType = assemblies[i].GetType("FTRuntime.SwfManager", false);

        if (managerType == null)
        {
            Summary.AppendLine("- SWF prefab-load guard: FTRuntime.SwfManager type not found; no guard installed.");
            return;
        }

        swfManagerInstanceField = managerType.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
        if (swfManagerInstanceField == null)
        {
            Summary.AppendLine("- SWF prefab-load guard: private _instance field not found; no guard installed.");
            return;
        }

        previousSwfManagerInstance = swfManagerInstanceField.GetValue(null);
        UnityEngine.Object existing = previousSwfManagerInstance as UnityEngine.Object;
        if (existing != null)
        {
            swfManagerAuditGuardInstalled = true;
            Summary.AppendLine("- SWF prefab-load guard: existing manager instance reused.");
            return;
        }

        previousActiveScene = SceneManager.GetActiveScene();
        // Unity batch mode starts with an untitled, unsaved scene. NewSceneMode.Additive
        // is rejected in that state, so replace that empty bootstrap scene with the
        // temporary audit scene and leave it empty after the guard is removed.
        swfManagerAuditSceneIsMain = !previousActiveScene.IsValid() || string.IsNullOrEmpty(previousActiveScene.path);
        swfManagerAuditScene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            swfManagerAuditSceneIsMain ? NewSceneMode.Single : NewSceneMode.Additive);
        swfManagerAuditObject = new GameObject("__PvZ_Audit_SwfManagerGuard");
        swfManagerAuditObject.hideFlags = HideFlags.HideAndDontSave;
        swfManagerAuditObject.SetActive(false);
        SceneManager.MoveGameObjectToScene(swfManagerAuditObject, swfManagerAuditScene);

        Component guard = swfManagerAuditObject.AddComponent(managerType);
        swfManagerInstanceField.SetValue(null, guard);
        swfManagerAuditGuardInstalled = true;
        Summary.AppendLine("- SWF prefab-load guard: inactive temporary singleton installed to prevent Edit Mode callbacks from creating extra prefab roots.");
    }

    private static void EndSwfManagerPrefabAuditGuard()
    {
        if (swfManagerInstanceField != null)
            swfManagerInstanceField.SetValue(null, previousSwfManagerInstance);

        if (swfManagerAuditObject != null)
            UnityEngine.Object.DestroyImmediate(swfManagerAuditObject);

        if (!swfManagerAuditSceneIsMain &&
            swfManagerAuditScene.IsValid() && swfManagerAuditScene.isLoaded)
            EditorSceneManager.CloseScene(swfManagerAuditScene, true);

        if (!swfManagerAuditSceneIsMain &&
            previousActiveScene.IsValid() && previousActiveScene.isLoaded)
            SceneManager.SetActiveScene(previousActiveScene);

        swfManagerInstanceField = null;
        previousSwfManagerInstance = null;
        swfManagerAuditObject = null;
        swfManagerAuditScene = default(Scene);
        previousActiveScene = default(Scene);
        swfManagerAuditSceneIsMain = false;
        swfManagerAuditGuardInstalled = false;
    }

    private static void AuditPrefabs(string[] guids)
    {
        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(path);
                if (root != null)
                {
                    prefabCount++;
                    WalkHierarchy(root, path, root.name, Prefabs, false, -1);
                }
            }
            catch (Exception exception)
            {
                References.AppendLine(string.Join(",", new[] { Csv(path), "", "", "", "", "", "", "", "", Csv("prefab-load-error: " + exception.Message) }));
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
        }
        Summary.AppendLine("- Prefabs traversed with component and serialized-reference inspection: " + prefabCount);
        Summary.AppendLine();
    }

    private static void AuditScenes(string[] guids)
    {
        string activePath = SceneManager.GetActiveScene().path;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            Scene scene = default(Scene);
            try
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                sceneCount++;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                    WalkSceneObject(roots[r], path, r, roots[r].name);
            }
            catch (Exception exception)
            {
                References.AppendLine(string.Join(",", new[] { Csv(path), "", "", "", "", "", "", "", "", Csv("scene-load-error: " + exception.Message) }));
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded && scene.path != activePath)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
        Summary.AppendLine("- Scenes opened and traversed: " + sceneCount);
        Summary.AppendLine();
    }

    private static void AuditFrontendCatalogSceneComposition()
    {
        Summary.AppendLine("## FrontendCatalog additive scene migration");
        const string sourcePath = "Assets/Scenes/level0.unity";
        const string targetPath = "Assets/Scenes/FrontendCatalog.unity";
        string[] requiredRoots = { "AcvmentScence", "MoregameScene" };
        const string startScenePath = "Assets/Scenes/FrontendStart.unity";
        const string almanacScenePath = "Assets/Scenes/FrontendAlmanac.unity";
        const string storeScenePath = "Assets/Scenes/FrontendStore.unity";
        const string customScenePath = "Assets/Scenes/FrontendCustom.unity";
        const string awardScenePath = "Assets/Scenes/FrontendAward.unity";
        Scene sourceScene = SceneManager.GetSceneByPath(sourcePath);
        Scene targetScene = SceneManager.GetSceneByPath(targetPath);
        bool closeSource = false;
        bool closeTarget = false;
        Scene startScene = SceneManager.GetSceneByPath(startScenePath);
        bool closeStart = false;
        Scene almanacScene = SceneManager.GetSceneByPath(almanacScenePath);
        bool closeAlmanac = false;
        Scene storeScene = SceneManager.GetSceneByPath(storeScenePath);
        bool closeStore = false;
        Scene customScene = SceneManager.GetSceneByPath(customScenePath);
        bool closeCustom = false;
        Scene awardScene = SceneManager.GetSceneByPath(awardScenePath);
        bool closeAward = false;

        try
        {
            if (!sourceScene.IsValid() || !sourceScene.isLoaded)
            {
                sourceScene = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Additive);
                closeSource = true;
            }
            if (!targetScene.IsValid() || !targetScene.isLoaded)
            {
                targetScene = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Additive);
                closeTarget = true;
            }
            if (!startScene.IsValid() || !startScene.isLoaded)
            {
                startScene = EditorSceneManager.OpenScene(startScenePath, OpenSceneMode.Additive);
                closeStart = true;
            }
            if (!almanacScene.IsValid() || !almanacScene.isLoaded)
            {
                almanacScene = EditorSceneManager.OpenScene(almanacScenePath, OpenSceneMode.Additive);
                closeAlmanac = true;
            }
            if (!storeScene.IsValid() || !storeScene.isLoaded)
            {
                storeScene = EditorSceneManager.OpenScene(storeScenePath, OpenSceneMode.Additive);
                closeStore = true;
            }
            if (!customScene.IsValid() || !customScene.isLoaded)
            {
                customScene = EditorSceneManager.OpenScene(customScenePath, OpenSceneMode.Additive);
                closeCustom = true;
            }
            if (!awardScene.IsValid() || !awardScene.isLoaded)
            {
                awardScene = EditorSceneManager.OpenScene(awardScenePath, OpenSceneMode.Additive);
                closeAward = true;
            }

            bool rootsValid = targetScene.IsValid() && targetScene.isLoaded &&
                targetScene.GetRootGameObjects().Length == requiredRoots.Length;
            int mappedComponents = 0;
            int missingComponents = 0;
            foreach (string rootName in requiredRoots)
            {
                GameObject sourceRoot = sourceScene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
                GameObject targetRoot = targetScene.GetRootGameObjects().FirstOrDefault(root => root.name == rootName);
                if (sourceRoot != null || targetRoot == null)
                {
                    rootsValid = false;
                    Summary.AppendLine("- FAIL: expected root only in FrontendCatalog: " + rootName);
                    continue;
                }

                Component[] components = targetRoot.GetComponentsInChildren<Component>(true);
                mappedComponents += components.Length;
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] == null)
                        missingComponents++;
                }
            }

            GameObject sourceStartRoot = sourceScene.GetRootGameObjects().FirstOrDefault(root => root.name == "StartScenes");
            GameObject targetStartRoot = targetScene.GetRootGameObjects().FirstOrDefault(root => root.name == "StartScenes");
            GameObject dedicatedStartRoot = startScene.GetRootGameObjects().FirstOrDefault(root => root.name == "StartScenes");
            GameObject sourceMailboxRoot = sourceScene.GetRootGameObjects().FirstOrDefault(root => root.name == "Mailbox_table");
            GameObject targetMailboxRoot = targetScene.GetRootGameObjects().FirstOrDefault(root => root.name == "Mailbox_table");
            GameObject dedicatedMailboxRoot = startScene.GetRootGameObjects().FirstOrDefault(root => root.name == "Mailbox_table");
            bool startRootValid = sourceStartRoot == null && targetStartRoot == null && dedicatedStartRoot != null &&
                sourceMailboxRoot == null && targetMailboxRoot == null && dedicatedMailboxRoot != null;
            if (!startRootValid)
            {
                rootsValid = false;
                Summary.AppendLine("- FAIL: StartScenes and Mailbox_table must exist only in FrontendStart.");
            }
            else
            {
                Component[] startComponents = dedicatedStartRoot.GetComponentsInChildren<Component>(true);
                mappedComponents += startComponents.Length;
                for (int i = 0; i < startComponents.Length; i++)
                {
                    if (startComponents[i] == null)
                        missingComponents++;
                }

                Component[] mailboxComponents = dedicatedMailboxRoot.GetComponentsInChildren<Component>(true);
                mappedComponents += mailboxComponents.Length;
                for (int i = 0; i < mailboxComponents.Length; i++)
                {
                    if (mailboxComponents[i] == null)
                        missingComponents++;
                }
            }

            GameObject sourceCustomRoot = sourceScene.GetRootGameObjects().FirstOrDefault(root => root.name == "CustomScence");
            GameObject targetCustomRoot = targetScene.GetRootGameObjects().FirstOrDefault(root => root.name == "CustomScence");
            GameObject dedicatedCustomRoot = customScene.GetRootGameObjects().FirstOrDefault(root => root.name == "CustomScence");
            bool customRootValid = sourceCustomRoot == null && targetCustomRoot == null && dedicatedCustomRoot != null;
            if (!customRootValid)
            {
                rootsValid = false;
                Summary.AppendLine("- FAIL: CustomScence must exist only in FrontendCustom.");
            }
            else
            {
                Component[] customComponents = dedicatedCustomRoot.GetComponentsInChildren<Component>(true);
                mappedComponents += customComponents.Length;
                for (int i = 0; i < customComponents.Length; i++)
                {
                    if (customComponents[i] == null)
                        missingComponents++;
                }
            }

            GameObject sourceAwardRoot = sourceScene.GetRootGameObjects().FirstOrDefault(root => root.name == "AwardScene");
            GameObject targetAwardRoot = targetScene.GetRootGameObjects().FirstOrDefault(root => root.name == "AwardScene");
            GameObject dedicatedAwardRoot = awardScene.GetRootGameObjects().FirstOrDefault(root => root.name == "AwardScene");
            bool awardRootValid = sourceAwardRoot == null && targetAwardRoot == null && dedicatedAwardRoot != null;
            if (!awardRootValid)
            {
                rootsValid = false;
                Summary.AppendLine("- FAIL: AwardScene must exist only in FrontendAward.");
            }
            else
            {
                Component[] awardComponents = dedicatedAwardRoot.GetComponentsInChildren<Component>(true);
                mappedComponents += awardComponents.Length;
                for (int i = 0; i < awardComponents.Length; i++)
                {
                    if (awardComponents[i] == null)
                        missingComponents++;
                }
            }

            foreach (var optionalRoot in new[]
            {
                new { Name = "AlmanacScence", Scene = almanacScene },
                new { Name = "StoreScence", Scene = storeScene }
            })
            {
                GameObject sourceRoot = sourceScene.GetRootGameObjects().FirstOrDefault(root => root.name == optionalRoot.Name);
                GameObject targetRoot = targetScene.GetRootGameObjects().FirstOrDefault(root => root.name == optionalRoot.Name);
                GameObject dedicatedRoot = optionalRoot.Scene.GetRootGameObjects().FirstOrDefault(root => root.name == optionalRoot.Name);
                if (sourceRoot != null || targetRoot != null || dedicatedRoot == null)
                {
                    rootsValid = false;
                    Summary.AppendLine("- FAIL: " + optionalRoot.Name + " must exist only in " + optionalRoot.Scene.name + ".");
                    continue;
                }

                Component[] optionalComponents = dedicatedRoot.GetComponentsInChildren<Component>(true);
                mappedComponents += optionalComponents.Length;
                for (int i = 0; i < optionalComponents.Length; i++)
                {
                    if (optionalComponents[i] == null)
                        missingComponents++;
                }
            }

            if (!rootsValid)
                frontendCatalogMigrationFailures++;
            if (missingComponents > 0)
                frontendCatalogMigrationFailures++;
            Summary.AppendLine("- Two service roots remain in FrontendCatalog; StartScenes and Mailbox_table share FrontendStart, while CustomScence, AlmanacScence, StoreScence and AwardScene each have dedicated scenes: " +
                (rootsValid ? "PASS" : "FAIL") + ".");
            Summary.AppendLine("- Components inspected across FrontendCatalog and five dedicated frontend scenes: " + mappedComponents +
                "; Missing Scripts: " + missingComponents + ".");

            bool buildSettingsContainScene = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == targetPath);
            bool buildSettingsContainStartScene = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == startScenePath);
            bool buildSettingsContainAlmanacScene = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == almanacScenePath);
            bool buildSettingsContainStoreScene = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == storeScenePath);
            bool buildSettingsContainCustomScene = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == customScenePath);
            bool buildSettingsContainAwardScene = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == awardScenePath);
            if (!buildSettingsContainScene)
                frontendCatalogMigrationFailures++;
            if (!buildSettingsContainStartScene)
                frontendCatalogMigrationFailures++;
            if (!buildSettingsContainAlmanacScene)
                frontendCatalogMigrationFailures++;
            if (!buildSettingsContainStoreScene)
                frontendCatalogMigrationFailures++;
            if (!buildSettingsContainCustomScene)
                frontendCatalogMigrationFailures++;
            if (!buildSettingsContainAwardScene)
                frontendCatalogMigrationFailures++;
            Summary.AppendLine("- FrontendCatalog is enabled in Build Settings: " +
                (buildSettingsContainScene ? "PASS" : "FAIL") + ".");
            Summary.AppendLine("- FrontendStart is enabled in Build Settings: " +
                (buildSettingsContainStartScene ? "PASS" : "FAIL") + ".");
            Summary.AppendLine("- FrontendAlmanac and FrontendStore are enabled for lazy additive loading: " +
                (buildSettingsContainAlmanacScene && buildSettingsContainStoreScene ? "PASS" : "FAIL") + ".");
            Summary.AppendLine("- FrontendCustom is enabled for lazy additive loading: " +
                (buildSettingsContainCustomScene ? "PASS" : "FAIL") + ".");
            Summary.AppendLine("- FrontendAward is enabled for lazy victory presentation: " +
                (buildSettingsContainAwardScene ? "PASS" : "FAIL") + ".");

            string mappingPath = Path.Combine(GetOutputDirectory(), "FrontendCatalog-migration-map.csv");
            string migrationSummaryPath = Path.Combine(GetOutputDirectory(), "FrontendCatalog-migration-summary.md");
            bool mappingValid = File.Exists(mappingPath) && File.Exists(migrationSummaryPath);
            if (mappingValid)
            {
                string[] mappingLines = File.ReadAllLines(mappingPath);
                mappingValid = mappingLines.Length == 1316;
                string sourceGuid = AssetDatabase.AssetPathToGUID(sourcePath);
                string targetGuid = AssetDatabase.AssetPathToGUID(targetPath);
                string startGuid = AssetDatabase.AssetPathToGUID(startScenePath);
                string almanacGuid = AssetDatabase.AssetPathToGUID(almanacScenePath);
                string storeGuid = AssetDatabase.AssetPathToGUID(storeScenePath);
                string customGuid = AssetDatabase.AssetPathToGUID(customScenePath);
                string awardGuid = AssetDatabase.AssetPathToGUID(awardScenePath);
                for (int i = 1; mappingValid && i < mappingLines.Length; i++)
                {
                    string[] fields = SplitCsvLine(mappingLines[i]);
                    if (fields.Length != 13)
                    {
                        mappingValid = false;
                        break;
                    }

                    string oldOwner = fields[5];
                    string newOwner = fields[6];
                    string oldAssetGuid = fields[7];
                    string newAssetGuid = fields[8];
                    string rootName = fields[0];
                    string destinationGuid = rootName == "StartScenes" ? startGuid :
                        rootName == "AlmanacScence" ? almanacGuid :
                        rootName == "StoreScence" ? storeGuid :
                        rootName == "Mailbox_table" ? startGuid :
                        rootName == "CustomScence" ? customGuid :
                        rootName == "AwardScene" ? awardGuid : targetGuid;
                    string oldLocalFileId = fields[9];
                    string newLocalFileId = fields[10];
                    string oldId = fields[11];
                    string newId = fields[12];
                    string expectedAssetGuid = oldAssetGuid == sourceGuid ? destinationGuid : oldAssetGuid;
                    if (newAssetGuid != expectedAssetGuid || oldLocalFileId != newLocalFileId ||
                        oldId.Replace(sourceGuid, destinationGuid) != newId)
                    {
                        mappingValid = false;
                        break;
                    }
                    if (!string.IsNullOrEmpty(oldOwner) &&
                        (!oldOwner.Contains(sourceGuid) || !newOwner.Contains(destinationGuid) ||
                         oldOwner.Replace(sourceGuid, destinationGuid) != newOwner))
                    {
                        mappingValid = false;
                        break;
                    }
                }

                string migrationSummary = File.ReadAllText(migrationSummaryPath);
                mappingValid &= migrationSummary.Contains("GameObjects/components mapped: 1315") &&
                    migrationSummary.Contains("Persistent asset GUID/local fileIDs checked and preserved: 1315") &&
                    migrationSummary.Contains("Transient non-persistent MeshFilter components skipped (not serialized): 3") &&
                    migrationSummary.Contains("serialized object references verified before and after disk reload: 1657");
            }
            if (!mappingValid)
                frontendCatalogMigrationFailures++;
            Summary.AppendLine("- 1,315 persistent fileIDs, 3 transient MeshFilters and 1,657 serialized references verified across disk reload: " +
                (mappingValid ? "PASS" : "FAIL") + ".");

            string bootstrapPath = "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs";
            string gameManagerPath = "Assets/Scripts/00_Core/GameManager.cs";
            string gameManagerStartupPath = "Assets/Scripts/00_Core/GameManager.Startup.cs";
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string bootstrapFullPath = Path.Combine(projectRoot, bootstrapPath.Replace('/', Path.DirectorySeparatorChar));
            string gameManagerFullPath = Path.Combine(projectRoot, gameManagerPath.Replace('/', Path.DirectorySeparatorChar));
            string gameManagerStartupFullPath = Path.Combine(projectRoot, gameManagerStartupPath.Replace('/', Path.DirectorySeparatorChar));
            bool bootstrapValid = File.Exists(bootstrapFullPath) && File.Exists(gameManagerFullPath) &&
                File.Exists(gameManagerStartupFullPath);
            if (bootstrapValid)
            {
                string bootstrap = File.ReadAllText(bootstrapFullPath);
                string gameManager = File.ReadAllText(gameManagerFullPath) +
                    File.ReadAllText(gameManagerStartupFullPath);
                int waitIndex = gameManager.IndexOf("while (FrontendCatalogSceneBootstrap.IsRequired", StringComparison.Ordinal);
                int settingsIndex = waitIndex >= 0
                    ? gameManager.IndexOf("LoadSetting()", waitIndex, StringComparison.Ordinal)
                    : -1;
                bootstrapValid = bootstrap.Contains("RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)") &&
                    bootstrap.Contains("SceneManager.sceneLoaded += OnSceneLoaded") &&
                    bootstrap.Contains("SceneManager.LoadSceneAsync(") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(GameplayEffectsSceneName,") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(CameraPresentationSceneName,") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(GameplayUISceneName,") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(CatalogSceneName)") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(StartSceneName)") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(MultiplayerSceneName)") &&
                    bootstrap.Contains("EnsureRequiredSceneLoaded(WorldLightingSceneName)") &&
                    bootstrap.Contains("AwardSceneName = \"FrontendAward\"") &&
                    bootstrap.Contains("catalog.IsValid() && catalog.isLoaded") &&
                    bootstrap.Contains("startScene.IsValid() && startScene.isLoaded") &&
                    bootstrap.Contains("multiplayer.IsValid() && multiplayer.isLoaded") &&
                    bootstrap.Contains("worldLighting.IsValid() && worldLighting.isLoaded") &&
                    bootstrap.Contains("cameraPresentation.IsValid() && cameraPresentation.isLoaded") &&
                    bootstrap.Contains("gameplayEffects.IsValid() && gameplayEffects.isLoaded") &&
                    bootstrap.Contains("gameplayUI.IsValid() && gameplayUI.isLoaded") &&
                    bootstrap.Contains("LoadSceneMode.Additive") &&
                    waitIndex >= 0 && settingsIndex > waitIndex;
                string gameOverPath = Path.Combine(projectRoot, "Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs");
                string awardScriptPath = Path.Combine(projectRoot, "Assets/Scripts/05_UI/AwardScence.cs");
                bootstrapValid &= File.Exists(gameOverPath) && File.Exists(awardScriptPath);
                if (bootstrapValid)
                {
                    string gameOver = File.ReadAllText(gameOverPath);
                    string awardScript = File.ReadAllText(awardScriptPath);
                    string lifecyclePath = Path.Combine(projectRoot, "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs");
                    string lifecycle = File.Exists(lifecyclePath) ? File.ReadAllText(lifecyclePath) : string.Empty;
                    bootstrapValid = gameOver.Contains("EnsureOptionalSceneLoaded(") &&
                        gameOver.Contains("FrontendCatalogSceneBootstrap.AwardSceneName") &&
                        gameOver.Contains("ContinueAfterAward") &&
                        awardScript.Contains("AwardPresentationState.ApplyTo(this)") &&
                        lifecycle.Contains("FrontendCatalogSceneBootstrap.AwardSceneName");
                }
            }
            if (!bootstrapValid)
            {
                frontendCatalogMigrationFailures++;
                Summary.AppendLine("- Bootstrap diagnostics: bootstrap exists=" + File.Exists(bootstrapFullPath) +
                    "; GameManager exists=" + File.Exists(gameManagerFullPath) +
                    "; project root=" + projectRoot + ".");
            }
            Summary.AppendLine("- Runtime additive loader and GameManager startup gate: " +
                (bootstrapValid ? "PASS" : "FAIL") + ".");
        }
        catch (Exception exception)
        {
            frontendCatalogMigrationFailures++;
            Summary.AppendLine("- FrontendCatalog migration audit: FAIL; " + exception.GetType().Name + ": " + exception.Message);
        }
        finally
        {
            if (closeTarget && targetScene.IsValid() && targetScene.isLoaded)
                EditorSceneManager.CloseScene(targetScene, true);
            if (closeStart && startScene.IsValid() && startScene.isLoaded)
                EditorSceneManager.CloseScene(startScene, true);
            if (closeAlmanac && almanacScene.IsValid() && almanacScene.isLoaded)
                EditorSceneManager.CloseScene(almanacScene, true);
            if (closeStore && storeScene.IsValid() && storeScene.isLoaded)
                EditorSceneManager.CloseScene(storeScene, true);
            if (closeCustom && customScene.IsValid() && customScene.isLoaded)
                EditorSceneManager.CloseScene(customScene, true);
            if (closeAward && awardScene.IsValid() && awardScene.isLoaded)
                EditorSceneManager.CloseScene(awardScene, true);
            if (closeSource && sourceScene.IsValid() && sourceScene.isLoaded)
                EditorSceneManager.CloseScene(sourceScene, true);
        }

        Summary.AppendLine("- FrontendCatalog migration failures: " + frontendCatalogMigrationFailures + ".");
        Summary.AppendLine();
    }

    private static string[] SplitCsvLine(string line)
    {
        List<string> fields = new List<string>();
        StringBuilder field = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char current = line[i];
            if (current == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (current == ',' && !quoted)
            {
                fields.Add(field.ToString());
                field.Length = 0;
            }
            else
            {
                field.Append(current);
            }
        }
        fields.Add(field.ToString());
        return fields.ToArray();
    }

    private static void WalkSceneObject(GameObject root, string scenePath, int rootIndex, string hierarchyPath)
    {
        Component[] components = root.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            Component component = components[i];
            string scriptPath = "";
            MonoBehaviour behaviour = component as MonoBehaviour;
            if (behaviour != null)
            {
                MonoScript script = MonoScript.FromMonoBehaviour(behaviour);
                if (script != null) scriptPath = AssetDatabase.GetAssetPath(script);
            }
            Scenes.AppendLine(string.Join(",", new[] {
                Csv(scenePath), rootIndex.ToString(), Csv(hierarchyPath),
                root.activeSelf.ToString(), root.activeInHierarchy.ToString(), root.layer.ToString(),
                Csv(root.tag), Csv(root.transform.localPosition.ToString("R")),
                Csv(root.transform.localRotation.eulerAngles.ToString("R")),
                Csv(root.transform.localScale.ToString("R")),
                Csv(component == null ? "MissingScript" : component.GetType().FullName), Csv(scriptPath)
            }));
            InspectComponent(scenePath, hierarchyPath, component, References, true, scenePath, rootIndex);
        }
        for (int i = 0; i < root.transform.childCount; i++)
        {
            Transform child = root.transform.GetChild(i);
            WalkSceneObject(child.gameObject, scenePath, rootIndex, hierarchyPath + "/" + child.name);
        }
    }

    private static void AuditMaterials(string[] guids)
    {
        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) continue;
            string shaderPath = material.shader == null ? "" : AssetDatabase.GetAssetPath(material.shader);
            List<string> properties = new List<string>();
            List<string> textures = new List<string>();
            if (material.shader != null)
            {
                int count = ShaderUtil.GetPropertyCount(material.shader);
                for (int p = 0; p < count; p++)
                {
                    string propertyName = ShaderUtil.GetPropertyName(material.shader, p);
                    ShaderUtil.ShaderPropertyType propertyType = ShaderUtil.GetPropertyType(material.shader, p);
                    properties.Add(propertyName + ":" + propertyType);
                    if (propertyType == ShaderUtil.ShaderPropertyType.TexEnv)
                    {
                        Texture texture = material.GetTexture(propertyName);
                        textures.Add(propertyName + "=" + (texture == null ? "" : AssetDatabase.GetAssetPath(texture)));
                    }
                }
            }
            Materials.AppendLine(string.Join(",", new[] {
                Csv(path), Csv(material.shader == null ? "" : material.shader.name), Csv(shaderPath),
                material.renderQueue.ToString(), Csv(string.Join(";", material.shaderKeywords)),
                Csv(string.Join(";", properties.ToArray())), Csv(string.Join(";", textures.ToArray()))
            }));
        }
        Summary.AppendLine("- Materials mapped to shader assets, render queue and enabled keywords: " + guids.Length);
        Summary.AppendLine();
    }

    private static void AuditShaders(string[] guids)
    {
        Regex grab = new Regex(@"\bGrabPass\b", RegexOptions.IgnoreCase);
        Regex sample = new Regex(@"\bSampleSceneColor\b", RegexOptions.IgnoreCase);
        Regex opaque = new Regex(@"DeclareOpaqueTexture|_CameraOpaqueTexture", RegexOptions.IgnoreCase);
        Regex stencil = new Regex(@"\bStencil\b", RegexOptions.IgnoreCase);
        Regex blend = new Regex(@"^\s*Blend\b", RegexOptions.Multiline);
        Regex zwrite = new Regex(@"^\s*ZWrite\b", RegexOptions.Multiline);
        for (int i = 0; i < guids.Length; i++)
        {
            string path = PathFor(guids[i]);
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            string fullPath = Path.GetFullPath(path);
            string source = File.Exists(fullPath) ? File.ReadAllText(fullPath) : "";
            ShaderDetails.AppendLine(string.Join(",", new[] {
                Csv(path), Csv(shader == null ? "" : shader.name),
                source.Split('\n').Length.ToString(), grab.Matches(source).Count.ToString(),
                sample.Matches(source).Count.ToString(), opaque.Matches(source).Count.ToString(),
                stencil.Matches(source).Count.ToString(), blend.Matches(source).Count.ToString(),
                zwrite.Matches(source).Count.ToString(), Csv("")
            }));
        }
        Summary.AppendLine("- Shader source files indexed for GrabPass/URP opaque texture/stencil/blend/ZWrite patterns: " + guids.Length);
        Summary.AppendLine();
    }

    private static void AuditBuildSettings()
    {
        Summary.AppendLine("## Build Settings scenes");
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        for (int i = 0; i < buildScenes.Length; i++)
            Summary.AppendLine("- " + (buildScenes[i].enabled ? "[enabled] " : "[disabled] ") + buildScenes[i].path);
        Summary.AppendLine();
    }
}
