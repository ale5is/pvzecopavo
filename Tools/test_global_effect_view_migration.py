import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
IMAGE_IDS = (1596335093, 1857098537, 1948989190, 4600, 1196264698, 1170117393)


class GlobalEffectViewMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IGlobalEffectView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/00_Core/GlobalEffectViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/GlobalEffectViewMigration.cs").read_text(encoding="utf-8")
        cls.state_migration = (ROOT / "Assets/Editor/GlobalEffectStateServiceMigration.cs").read_text(encoding="utf-8")
        cls.report_generator = (ROOT / "Tools/generate_global_effect_state_service_report.py").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))

    def test_adapter_owns_six_original_image_slots_as_a_read_only_list(self):
        self.assertIn("IReadOnlyList<Image> EffImages { get; }", self.contract)
        self.assertIn("[SerializeField] private List<Image> effImages = new List<Image>();", self.adapter)
        self.assertIn("IReadOnlyList<Image> IGlobalEffectView.EffImages => effImages;", self.adapter)
        self.assertIn("MonoBehaviour, IGlobalEffectView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_retains_registry_contract_and_lifecycle_subscriptions(self):
        self.assertIn("public static GobalEffManager Instance;", self.controller)
        self.assertIn("private IReadOnlyList<Image> EffImages", self.controller)
        self.assertIn("OfType<IGlobalEffectView>()", self.controller)
        self.assertIn("IGlobalEffectPresentation", self.controller)
        self.assertIn("GlobalEffectStateRegistry.StateChanged += RefreshPresentation;", self.controller)
        self.assertIn("GlobalEffectStateRegistry.StateChanged -= RefreshPresentation;", self.controller)
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+List<Image>\s+EffImages\b")

    def test_scene_moves_all_six_exact_images_to_same_object_adapter(self):
        game_object = self._block(1, 231)
        controller = self._block(114, 5086)
        adapter = self._block(114, 196579864)
        self.assertIn("- component: {fileID: 196579864}", game_object)
        self.assertIn("m_Name: EffPanel", game_object)
        self.assertIn("m_IsActive: 1", game_object)
        self.assertIn("guid: 01d4154f0c635b0b7d76dccadd35a3c4", controller)
        self.assertIn("m_GameObject: {fileID: 231}", controller)
        self.assertNotRegex(controller, r"(?m)^  EffImages:")
        self.assertIn("guid: 5a8c0e2f4b6d4197a3c5e8f0214b6d79", adapter)
        self.assertIn("m_GameObject: {fileID: 231}", adapter)
        for image_id in IMAGE_IDS:
            with self.subTest(image_id=image_id):
                self.assertIn(f"- {{fileID: {image_id}}}", adapter)

    def test_no_external_effimages_consumers_or_persistent_unityevents(self):
        pattern = re.compile(r"\bGobalEffManager\.Instance\.EffImages\b")
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path.name == "GobalEffManager.cs":
                continue
            self.assertIsNone(pattern.search(path.read_text(encoding="utf-8", errors="replace")), str(path))
        self.assertNotRegex(self.scene, r"(?m)^\s*m_Target: \{fileID: 5086\}$")

    def test_editor_validator_is_registered_and_checks_clear_icons_and_reopen(self):
        self.assertIn("GlobalEffectViewMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateControllerBindingFixture()", self.editor)
        self.assertIn("images.Any(image => image.color.a != 0f)", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)

    def test_existing_state_service_audit_reads_the_new_adapter_owned_icon_list(self):
        self.assertIn("presenter.GetComponent<GlobalEffectViewAdapter>()", self.state_migration)
        self.assertIn("FindProperty(\"effImages\")", self.state_migration)
        self.assertIn("GlobalEffectViewAdapter.cs", self.state_migration)
        self.assertNotIn('FindProperty("EffImages")', self.state_migration)
        self.assertIn('source_component_type"] == "GlobalEffectViewAdapter"', self.report_generator)

    def test_canvas_field_inventory_tracks_all_six_image_bindings_under_the_adapter(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "GlobalEffectViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "GobalEffManager" and row["source_property"].startswith("EffImages")]
        self.assertEqual(6, len(adapter_rows))
        self.assertEqual([], stale_rows)
        self.assertEqual({"same Canvas subtree"}, {row["dependency_class"] for row in adapter_rows})

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.scene,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
