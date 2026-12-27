from pathlib import Path
from skymanager_source import read_sky_manager_source
import unittest


ROOT = Path(__file__).resolve().parents[1]


def read(relative_path):
    if relative_path == "Assets/Scripts/01_Gameplay/World/SkyManager.cs":
        return read_sky_manager_source(ROOT)
    return (ROOT / relative_path).read_text(encoding="utf-8")


def component_block(scene, script_guid):
    marker = f"guid: {script_guid}"
    script_index = scene.index(marker)
    block_start = scene.rfind("--- !u!", 0, script_index)
    block_end = scene.find("--- !u!", script_index)
    if block_end < 0:
        block_end = len(scene)
    return scene[block_start:block_end]


class GlobalLightContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/IGlobalLightContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/GlobalLightContextRegistry.cs")
        cls.global_light = read("Assets/Scripts/01_Gameplay/World/GobalLight.cs")
        cls.sky_manager = read("Assets/Scripts/01_Gameplay/World/SkyManager.cs")
        cls.scene = read("Assets/Scenes/level0.unity")
        cls.managers_scene = read("Assets/Scenes/GameplayWorld.unity")
        cls.world_lighting_scene = read("Assets/Scenes/WorldLighting.unity")
        cls.map_base = read("Assets/Scripts/01_Gameplay/World/MapBase.cs")
        cls.editor = read("Assets/Editor/GlobalLightContextMigration.cs")
        cls.world_lighting_migration = read("Assets/Editor/WorldLightingSceneMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.ownership = read("AuditReports/36-script-migration-ownership-review.csv")

    def test_contract_contains_only_global_light_operations_used_by_sky_manager(self):
        self.assertIn("bool LightingNotDark { get; set; }", self.contract)
        self.assertIn("bool HasLight { get; }", self.contract)
        self.assertIn("float Intensity { get; set; }", self.contract)
        for method in (
            "ResetAll", "InitIntensity", "TimeChange", "ThunderChange",
            "RainScaleChange(bool fade)", "SnowScaleChange(bool fade)", "HailScaleChange(bool fade)",
        ):
            self.assertIn(method, self.contract)

    def test_registry_is_identity_safe_and_resets_on_subsystem_registration(self):
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)

    def test_gobal_light_owns_registration_and_sky_manager_uses_only_the_capability(self):
        self.assertIn("MonoBehaviour, IGlobalLightContext", self.global_light)
        self.assertIn("GlobalLightContextRegistry.Register(this)", self.global_light)
        self.assertIn("GlobalLightContextRegistry.Unregister(this)", self.global_light)
        self.assertNotIn("GobalLight gobalLight", self.sky_manager)
        self.assertNotIn("gobalLight.", self.sky_manager)
        self.assertEqual(7, self.sky_manager.count("GlobalLightContextRegistry.Current?."))

    def test_game_manager_level_manager_and_settings_panel_use_the_registry(self):
        lv_manager = (
            read("Assets/Scripts/01_Gameplay/World/LVManager.cs")
            + read("Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs")
            + read("Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs")
        )
        for path, source in (
            ("LVManager partial type", lv_manager),
            ("SetPanel partial type", read("Assets/Scripts/05_UI/SetPanel.cs") + read("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs") + read("Assets/Scripts/05_UI/SetPanel.MoreOptions.cs")),
        ):
            self.assertNotIn("GobalLight.Instance", source)
            self.assertIn("GlobalLightContextRegistry.Current", source, path)
        game_manager = (
            read("Assets/Scripts/00_Core/GameManager.cs")
            + read("Assets/Scripts/00_Core/GameManager.Profile.cs")
        )
        self.assertNotIn("GobalLight.Instance", game_manager)
        self.assertIn("GlobalLightContextRegistry.Current", game_manager)

    def test_gameplay_world_sky_manager_has_no_serialized_global_light_reference(self):
        block = component_block(self.managers_scene, "9cc84f2eaa7700f6eabf17343878d242")
        self.assertNotIn("gobalLight:", block)

    def test_global_light_root_moves_with_its_light2d_binding_to_world_lighting(self):
        self.assertNotIn("m_Name: GobalLight", self.scene)
        self.assertIn("m_Name: GobalLight", self.world_lighting_scene)
        self.assertIn("--- !u!1 &1484", self.world_lighting_scene)
        self.assertIn("--- !u!114 &6312", self.world_lighting_scene)
        self.assertIn("gobalLight: {fileID: 718916993}", self.world_lighting_scene)
        light_start = self.world_lighting_scene.index("--- !u!114 &718916993")
        light_end = self.world_lighting_scene.find("--- !u!", light_start + 1)
        light_block = self.world_lighting_scene[light_start:light_end]
        self.assertIn("m_LightType: 4", light_block)
        self.assertIn("Light2D.LightType.Global", self.world_lighting_migration)
        self.assertIn("Assets/Scenes/WorldLighting.unity", read("ProjectSettings/EditorBuildSettings.asset"))

    def test_map_base_uses_the_global_light_capability_without_a_scene_field(self):
        self.assertNotIn("GobalLight gobalLight", self.map_base)
        self.assertIn("GlobalLightContextRegistry.Current", self.map_base)
        self.assertIn("globalLightContext.HasLight", self.map_base)
        self.assertIn("MapLightPresenter.UpdateLights(MapLights, globalLightContext, GetIsDay())", self.map_base)
        presenter = read("Assets/Scripts/01_Gameplay/World/MapLightPresenter.cs")
        self.assertIn("globalLightContext.Intensity", presenter)
        self.assertIn("public static void ValidateCurrentProject()", self.world_lighting_migration)
        self.assertIn("WorldLightingSceneMigration.ValidateCurrentProject()", self.runner)

    def test_editor_validation_is_part_of_the_project_audit(self):
        self.assertIn("GlobalLightContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GlobalLightContextRegistry.Current", self.editor)
        self.assertIn("Destroying a stale GobalLight", self.editor)

    def test_new_contract_registry_and_editor_validator_have_ownership_rows(self):
        for path in (
            "Assets/Scripts/00_Core/IGlobalLightContext.cs",
            "Assets/Scripts/00_Core/GlobalLightContextRegistry.cs",
            "Assets/Editor/GlobalLightContextMigration.cs",
        ):
            self.assertIn(path, self.ownership)


if __name__ == "__main__":
    unittest.main()
