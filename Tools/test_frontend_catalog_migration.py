#!/usr/bin/env python3
"""Guard the first verified additive-scene migration batch."""
from pathlib import Path
import csv
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
ROOT_NAMES = {"AcvmentScence", "MoregameScene"}
ALL_FRONTEND_ROOT_NAMES = ROOT_NAMES | {"Mailbox_table", "StartScenes", "AlmanacScence", "StoreScence", "CustomScence", "AwardScene"}
TARGET_SCENE = ROOT / "Assets/Scenes/FrontendCatalog.unity"
START_SCENE = ROOT / "Assets/Scenes/FrontendStart.unity"
ALMANAC_SCENE = ROOT / "Assets/Scenes/FrontendAlmanac.unity"
STORE_SCENE = ROOT / "Assets/Scenes/FrontendStore.unity"
CUSTOM_SCENE = ROOT / "Assets/Scenes/FrontendCustom.unity"
AWARD_SCENE = ROOT / "Assets/Scenes/FrontendAward.unity"
SOURCE_SCENE = ROOT / "Assets/Scenes/level0.unity"
MAPPING = ROOT / "AuditReports/UnityEditor/FrontendCatalog-migration-map.csv"
MIGRATION_SUMMARY = ROOT / "AuditReports/UnityEditor/FrontendCatalog-migration-summary.md"
ROOT_EDGES = ROOT / "AuditReports/46-scene-root-dependency-summary.csv"
UNITY_EVENTS = ROOT / "AuditReports/44-scene-unityevent-exact-index.csv"


def meta_guid(path: Path) -> str:
    match = re.search(r"^guid: ([0-9a-f]{32})$", path.with_suffix(path.suffix + ".meta").read_text(encoding="utf-8"), re.M)
    if not match:
        raise AssertionError(f"Missing GUID in meta for {path}")
    return match.group(1)


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class FrontendCatalogMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.target_text = TARGET_SCENE.read_text(encoding="utf-8")
        cls.start_text = START_SCENE.read_text(encoding="utf-8")
        cls.almanac_text = ALMANAC_SCENE.read_text(encoding="utf-8")
        cls.store_text = STORE_SCENE.read_text(encoding="utf-8")
        cls.custom_text = CUSTOM_SCENE.read_text(encoding="utf-8")
        cls.award_text = AWARD_SCENE.read_text(encoding="utf-8")
        cls.source_text = SOURCE_SCENE.read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.optional_migration = (ROOT / "Assets/Editor/FrontendOptionalScenesMigration.cs").read_text(encoding="utf-8")
        cls.store_entry = (ROOT / "Assets/Scripts/02_StartScene/Store.cs").read_text(encoding="utf-8")
        cls.almanac_entry = (ROOT / "Assets/Scripts/02_StartScene/Almanac.cs").read_text(encoding="utf-8")
        cls.store_close = (ROOT / "Assets/Scripts/02_StartScene/StoreButton.cs").read_text(encoding="utf-8")
        cls.almanac_close = (ROOT / "Assets/Scripts/02_StartScene/AlmanacAllBtn.cs").read_text(encoding="utf-8")
        cls.custom_entry = (ROOT / "Assets/Scripts/02_StartScene/CustomBtn.cs").read_text(encoding="utf-8")
        cls.game_over = (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs").read_text(encoding="utf-8")
        cls.award_script = (ROOT / "Assets/Scripts/05_UI/AwardScence.cs").read_text(encoding="utf-8")
        cls.booty = (ROOT / "Assets/Scripts/00_Core/Booty.cs").read_text(encoding="utf-8")
        cls.level = (ROOT / "Assets/Scripts/01_Gameplay/World/LV.cs").read_text(encoding="utf-8")
        cls.level_manager = (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
        cls.lifecycle = (ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs").read_text(encoding="utf-8")
        cls.game_manager = (
            (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.game_manager_startup = (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        cls.change_user = (ROOT / "Assets/Scripts/00_Core/ChangeUser.cs").read_text(encoding="utf-8")
        cls.start_scene_manager = (ROOT / "Assets/Scripts/00_Core/StartSceneManager.cs").read_text(encoding="utf-8")
        cls.start_scene_adapter = (ROOT / "Assets/Scripts/00_Core/StartSceneManagerPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.level_selector = (ROOT / "Assets/Scripts/05_UI/LevelSelector.cs").read_text(encoding="utf-8")
        cls.custom_scene = (ROOT / "Assets/Scripts/02_StartScene/CustomScence.cs").read_text(encoding="utf-8")
        cls.custom_panels_adapter = (ROOT / "Assets/Scripts/05_UI/CustomContentPanelsAdapter.cs").read_text(encoding="utf-8")
        cls.custom_panels_registry = (ROOT / "Assets/Scripts/00_Core/CustomContentPanelRegistry.cs").read_text(encoding="utf-8")
        cls.custom_panels_migration = (ROOT / "Assets/Editor/CustomContentPanelsMigration.cs").read_text(encoding="utf-8")
        cls.project_audit = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_frontend_roots_are_split_between_start_catalog_and_lazy_scenes(self):
        for name in ROOT_NAMES:
            with self.subTest(root=name):
                self.assertIn("m_Name: " + name, self.target_text)
                self.assertNotIn("m_Name: " + name, self.source_text)
        self.assertEqual(2, self.target_text.count("m_Father: {fileID: 0}"))
        self.assertNotIn("m_Name: Mailbox_table", self.target_text)
        self.assertNotIn("m_Name: Mailbox_table", self.source_text)
        self.assertIn("m_Name: Mailbox_table", self.start_text)
        self.assertEqual(2, self.start_text.count("m_Father: {fileID: 0}"))
        self.assertNotIn("m_Name: AwardScene", self.target_text)
        self.assertNotIn("m_Name: AwardScene", self.source_text)
        self.assertIn("m_Name: AwardScene", self.award_text)
        self.assertEqual(1, self.award_text.count("m_Father: {fileID: 0}"))
        self.assertIn("m_Name: StartScenes", self.start_text)
        self.assertEqual(2, self.start_text.count("m_Father: {fileID: 0}"))
        self.assertNotIn("m_Name: StartScenes", self.target_text)
        self.assertIn("m_Name: AlmanacScence", self.almanac_text)
        self.assertEqual(1, self.almanac_text.count("m_Father: {fileID: 0}"))
        self.assertNotIn("m_Name: AlmanacScence", self.target_text)
        self.assertIn("m_Name: StoreScence", self.store_text)
        self.assertEqual(1, self.store_text.count("m_Father: {fileID: 0}"))
        self.assertNotIn("m_Name: StoreScence", self.target_text)
        self.assertIn("m_Name: CustomScence", self.custom_text)
        self.assertEqual(1, self.custom_text.count("m_Father: {fileID: 0}"))
        self.assertNotIn("m_Name: CustomScence", self.target_text)
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.assertIn("Assets/Scenes/FrontendCatalog.unity", build_settings)
        self.assertIn("Assets/Scenes/FrontendStart.unity", build_settings)
        self.assertIn("Assets/Scenes/FrontendAlmanac.unity", build_settings)
        self.assertIn("Assets/Scenes/FrontendStore.unity", build_settings)
        self.assertIn("Assets/Scenes/FrontendCustom.unity", build_settings)
        self.assertIn("Assets/Scenes/FrontendAward.unity", build_settings)

    def test_store_and_almanac_are_loaded_and_unloaded_on_demand(self):
        self.assertIn("EnsureOptionalSceneLoaded(", self.store_entry)
        self.assertIn("FrontendCatalogSceneBootstrap.StoreSceneName", self.store_entry)
        self.assertIn("EnsureOptionalSceneLoaded(", self.almanac_entry)
        self.assertIn("FrontendCatalogSceneBootstrap.AlmanacSceneName", self.almanac_entry)
        self.assertIn("OpenStoreAfterSceneStart", self.store_entry)
        self.assertIn("IsOpen", self.store_entry)
        self.assertIn("isOpening", self.almanac_entry)
        self.assertIn("UnloadOptionalScene(", self.store_close)
        self.assertIn("FrontendCatalogSceneBootstrap.StoreSceneName", self.store_close)
        self.assertIn("UnloadOptionalScene(", self.almanac_close)
        self.assertIn("FrontendCatalogSceneBootstrap.AlmanacSceneName", self.almanac_close)
        self.assertIn("EnsureOptionalSceneLoaded(", self.custom_entry)
        self.assertIn("FrontendCatalogSceneBootstrap.CustomSceneName", self.custom_entry)
        self.assertIn("UnloadOptionalScene(", self.custom_entry)
        self.assertIn("OpenCustomSceneAfterLoad", self.custom_entry)
        self.assertIn("yield return null", self.custom_entry)
        self.assertIn("CustomSceneName = \"FrontendCustom\"", self.bootstrap)
        self.assertIn("AwardSceneName = \"FrontendAward\"", self.bootstrap)
        self.assertIn("public static void EnsureOptionalSceneLoaded(", self.bootstrap)
        self.assertIn("public static void UnloadOptionalScene(", self.bootstrap)

    def test_award_scene_is_lazy_and_reward_state_survives_without_its_view(self):
        self.assertIn("EnsureOptionalSceneLoaded(", self.game_over)
        self.assertIn("FrontendCatalogSceneBootstrap.AwardSceneName", self.game_over)
        self.assertIn("LoadAwardAndPresent", self.game_over)
        self.assertIn("ContinueAfterAward", self.game_over)
        self.assertIn("CancelAwardPresentation", self.game_over)
        self.assertIn("AwardPresentationState.ApplyTo(this)", self.award_script)
        self.assertIn("AwardPresentationState.SetText(title, itemName, cont)", self.award_script)
        self.assertIn("UnloadOptionalScene(", self.lifecycle)
        self.assertIn("AwardPresentationState.SetText(", self.booty)
        self.assertIn("AwardPresentationState.SetText(title, name, description)", self.level)
        self.assertIn("AwardPresentationState.SetText(", self.level_manager)
        self.assertIn("AwardPresentationState.GetText(", self.level_manager)
        self.assertIn("awardPresentationVersion", self.game_over)

    def test_optional_scene_extraction_is_repeatable_after_roots_are_moved(self):
        self.assertIn("GameObject sourceRoot = FindRootOptional(source, rootName);", self.optional_migration)
        self.assertIn("if (sourceRoot == null && destinationRoot != null)", self.optional_migration)
        self.assertIn("NewSceneMode.Additive", self.optional_migration)
        self.assertIn('"CustomScence"', self.optional_migration)
        self.assertIn('"AwardScene"', self.optional_migration)
        self.assertIn('"Mailbox_table"', self.optional_migration)
        self.assertIn("UpdateRootMapping", self.optional_migration)
        self.assertIn("optionalSceneUnloadRequested", self.bootstrap)

    def test_additive_bootstrap_loads_before_profile_startup(self):
        self.assertIn("RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)", self.bootstrap)
        self.assertIn("SceneManager.sceneLoaded += OnSceneLoaded", self.bootstrap)
        self.assertIn("SceneManager.LoadSceneAsync(", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(CatalogSceneName)", self.bootstrap)
        self.assertIn("StartSceneName = \"FrontendStart\"", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(StartSceneName)", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(CameraPresentationSceneName,", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(GameplayEffectsSceneName,", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(MultiplayerSceneName)", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(WorldLightingSceneName)", self.bootstrap)
        self.assertIn("catalog.IsValid() && catalog.isLoaded", self.bootstrap)
        self.assertIn("startScene.IsValid() && startScene.isLoaded", self.bootstrap)
        self.assertIn("multiplayer.IsValid() && multiplayer.isLoaded", self.bootstrap)
        self.assertIn("worldLighting.IsValid() && worldLighting.isLoaded", self.bootstrap)
        self.assertIn("cameraPresentation.IsValid() && cameraPresentation.isLoaded", self.bootstrap)
        self.assertIn("gameplayEffects.IsValid() && gameplayEffects.isLoaded", self.bootstrap)
        self.assertIn("LoadSceneMode.Additive", self.bootstrap)
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.assertIn("Assets/Scenes/Multiplayer.unity", build_settings)
        self.assertIn("Assets/Scenes/WorldLighting.unity", build_settings)
        startup = method_body(self.game_manager_startup, "private IEnumerator InitializeStartup()")
        wait = startup.index("while (FrontendCatalogSceneBootstrap.IsRequired")
        load_settings = startup.index("LoadSetting()")
        self.assertLess(wait, load_settings)
        self.assertIn('IsSceneLoaded("Boot")', self.bootstrap)
        self.assertIn('isRequired || IsSceneLoaded("Boot")', self.bootstrap)

    def test_start_scenes_no_longer_serializes_unused_canvas_profile_reference(self):
        self.assertNotIn("ChooseSaveObject", self.change_user)
        self.assertNotIn("ChooseSaveObject", self.source_text)
        self.assertIn("ChooseSave.Instance", self.change_user)
        self.assertIn("if (Instance == this)", self.start_scene_manager)
        self.assertIn("Instance = null;", self.start_scene_manager)

    def test_adventure_label_is_owned_by_start_scene_manager(self):
        self.assertNotIn("public TextMesh AdventureText", self.level_selector)
        self.assertIn("SetAdventureLevelText", self.level_selector)
        self.assertNotIn("[SerializeField] private TextMesh adventureText", self.start_scene_manager)
        self.assertIn("StartSceneManagerPresentationAdapter : MonoBehaviour, IStartSceneManagerView", self.start_scene_adapter)
        self.assertIn("[SerializeField] private TextMesh adventureText", self.start_scene_adapter)
        self.assertIn("view.AdventureText.text = value", self.start_scene_manager)
        self.assertIn("SetAdventureLevelText(string value)", self.start_scene_manager)
        self.assertIn("adventureText: {fileID: 2303}", self.start_text)
        self.assertNotIn("AdventureText: {fileID: 2303}", self.source_text)
        self.assertNotIn("AdventureText: {fileID: 2303}", self.target_text)

    def test_custom_panels_are_owned_by_canvas_registry_adapter(self):
        self.assertNotIn("public CustomMapPanel mapPanel;", self.custom_scene)
        self.assertNotIn("public CustomLevelPanel levelPanel;", self.custom_scene)
        self.assertIn("CustomContentPanelRegistry.Current", self.custom_scene)
        self.assertIn("GetComponentsInChildren<CustomMapPanel>(true)", self.custom_panels_adapter)
        self.assertIn("GetComponentsInChildren<CustomLevelPanel>(true)", self.custom_panels_adapter)
        self.assertIn("CustomContentPanelRegistry.Register(this)", self.custom_panels_adapter)
        self.assertIn("CustomContentPanelRegistry.Unregister(this)", self.custom_panels_adapter)
        self.assertIn("ReferenceEquals(Current, panels)", self.custom_panels_registry)
        self.assertIn("CustomContentPanelsMigration.ValidateCurrentProject()", self.project_audit)
        self.assertIn("CustomContentPanelsMigration.RunBatch", self.custom_panels_migration)
        self.assertIn('CustomScenePath = "Assets/Scenes/FrontendCustom.unity"', self.custom_panels_migration)
        self.assertNotIn("mapPanel: {fileID: 5363}", self.source_text)
        self.assertNotIn("levelPanel: {fileID: 5158}", self.source_text)

    def test_migration_report_preserves_all_1315_persistent_fileids(self):
        with MAPPING.open(encoding="utf-8-sig", newline="") as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual(1315, len(rows))
        source_guid = meta_guid(SOURCE_SCENE)
        target_guid = meta_guid(TARGET_SCENE)
        start_guid = meta_guid(START_SCENE)
        almanac_guid = meta_guid(ROOT / "Assets/Scenes/FrontendAlmanac.unity")
        store_guid = meta_guid(ROOT / "Assets/Scenes/FrontendStore.unity")
        custom_guid = meta_guid(ROOT / "Assets/Scenes/FrontendCustom.unity")
        award_guid = meta_guid(AWARD_SCENE)
        for row in rows:
            old_id = row["old_global_object_id"]
            new_id = row["new_global_object_id"]
            destination_guid = {
                "StartScenes": start_guid,
                "Mailbox_table": start_guid,
                "AlmanacScence": almanac_guid,
                "StoreScence": store_guid,
                "CustomScence": custom_guid,
                "AwardScene": award_guid,
            }.get(row["root"], target_guid)
            self.assertEqual(new_id, old_id.replace(source_guid, destination_guid))
            old_asset_guid = row["old_asset_guid"]
            expected_asset_guid = destination_guid if old_asset_guid == source_guid else old_asset_guid
            self.assertEqual(expected_asset_guid, row["new_asset_guid"])
            self.assertEqual(row["old_local_file_id"], row["new_local_file_id"])
            old_owner = row["old_owner_gameobject_global_id"]
            new_owner = row["new_owner_gameobject_global_id"]
            if old_owner:
                self.assertEqual(new_owner, old_owner.replace(source_guid, destination_guid))

        adapters = [row for row in rows if row["object_type"] == "StartSceneManagerPresentationAdapter"]
        self.assertEqual(1, len(adapters))
        self.assertEqual("StartScenes", adapters[0]["root"])
        self.assertEqual("2", adapters[0]["component_order"])
        self.assertEqual("3a55c5a50d4841dcb7ad7b572ff4a85f", adapters[0]["script_guid"])
        self.assertEqual("1965799001", adapters[0]["old_local_file_id"])

    def test_1657_serialized_references_were_verified_and_no_external_root_edges_exist(self):
        summary = MIGRATION_SUMMARY.read_text(encoding="utf-8")
        self.assertIn("GameObjects/components mapped: 1315", summary)
        self.assertIn("Persistent asset GUID/local fileIDs checked and preserved: 1315", summary)
        self.assertIn("Transient non-persistent MeshFilter components skipped (not serialized): 3", summary)
        self.assertIn("serialized object references verified before and after disk reload: 1657", summary)
        self.assertIn("AwardScene root GlobalObjectIds now resolve to `FrontendAward.unity`", summary)
        self.assertIn("Mailbox_table root GlobalObjectIds now resolve to `FrontendStart.unity`", summary)
        with ROOT_EDGES.open(encoding="utf-8-sig", newline="") as stream:
            for row in csv.DictReader(stream):
                source = row["source_root"]
                target = row["target_root"]
                if source != target:
                    self.assertFalse(source in ALL_FRONTEND_ROOT_NAMES or target in ALL_FRONTEND_ROOT_NAMES, row)
        with UNITY_EVENTS.open(encoding="utf-8-sig", newline="") as stream:
            for row in csv.DictReader(stream):
                source_root = row["source_gameobject_path"].split("/")[0]
                target_root = row["target_gameobject_path"].split("/")[0]
                self.assertFalse(target_root in ALL_FRONTEND_ROOT_NAMES and source_root not in ALL_FRONTEND_ROOT_NAMES, row)


if __name__ == "__main__":
    unittest.main()
