from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def read(relative_path):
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
        cls.editor = read("Assets/Editor/GlobalLightContextMigration.cs")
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
        for path in (
            "Assets/Scripts/00_Core/GameManager.cs",
            "Assets/Scripts/01_Gameplay/World/LVManager.cs",
            "Assets/Scripts/05_UI/SetPanel.cs",
        ):
            source = read(path)
            self.assertNotIn("GobalLight.Instance", source)
            self.assertIn("GlobalLightContextRegistry.Current", source)

    def test_level0_sky_manager_has_no_serialized_global_light_reference(self):
        block = component_block(self.scene, "9cc84f2eaa7700f6eabf17343878d242")
        self.assertNotIn("gobalLight:", block)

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
