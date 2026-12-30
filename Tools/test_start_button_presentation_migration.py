import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
BINDINGS = (
    ("SeedChooser", 1092, 5939, 196579877, 1390, 1654311557, 5330),
    ("ZombieChooser", 1415, 6243, 196579878, 1209, 2016211445, 4972),
)


class StartButtonPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/05_UI/StartButton.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IStartButtonView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/StartButtonViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/StartButtonPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.seed_chooser = (ROOT / "Assets/Scripts/05_UI/SeedChooser.cs").read_text(encoding="utf-8")
        cls.zombie_chooser = (ROOT / "Assets/Scripts/05_UI/ZombieChooser.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.events = list(csv.DictReader(stream))

    def _block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_contract_and_adapter_own_start_text_and_optional_light_image(self):
        self.assertIn("public interface IStartButtonView", self.contract)
        self.assertIn("Text StartText { get; set; }", self.contract)
        self.assertIn("Image LightImage { get; }", self.contract)
        self.assertIn("MonoBehaviour, IStartButtonView", self.adapter)
        self.assertIn("[SerializeField] private Text startText", self.adapter)
        self.assertIn('transform.Find("Light")', self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_controller_preserves_writable_start_text_api_and_pointer_handlers(self):
        self.assertRegex(self.controller, r"(?s)public\s+Text\s+StartText\s*\{.*?get\s*=>\s*View.*?set\s*\{.*?View\.StartText")
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+Text\s+StartText\s*;")
        self.assertIn("IPointerClickHandler", self.controller)
        self.assertIn("IPointerEnterHandler", self.controller)
        self.assertIn("IPointerExitHandler", self.controller)
        self.assertIn("View.LightImage", self.controller)
        self.assertIn("TrySaveSelectedCard", self.controller)

    def test_both_scene_start_buttons_keep_exact_same_object_text_targets(self):
        for chooser, go_id, controller_id, adapter_id, text_go_id, text_id, _ in BINDINGS:
            with self.subTest(chooser=chooser):
                go = self._block(1, go_id)
                controller = self._block(114, controller_id)
                adapter = self._block(114, adapter_id)
                text_go = self._block(1, text_go_id)
                text = self._block(114, text_id)
                self.assertIn(f"m_Name: StartButton", go)
                self.assertIn(f"- component: {{fileID: {controller_id}}}", go)
                self.assertIn(f"- component: {{fileID: {adapter_id}}}", go)
                self.assertIn(f"m_GameObject: {{fileID: {go_id}}}", adapter)
                self.assertNotRegex(controller, r"(?m)^  StartText:")
                self.assertIn(f"startText: {{fileID: {text_id}}}", adapter)
                self.assertIn(f"m_Name: StartText", text_go)
                self.assertIn(f"m_GameObject: {{fileID: {text_go_id}}}", text)

    def test_seed_and_zombie_choosers_keep_the_original_start_button_controllers(self):
        for source, component_id in ((self.seed_chooser, 5939), (self.zombie_chooser, 6243)):
            self.assertIn(f"startButton.StartText", source)
            self.assertIn(f"startButton", source)
        self.assertIn("startButton: {fileID: 5939}", self._block(114, 5330))
        self.assertIn("startButton: {fileID: 6243}", self._block(114, 4972))

    def test_editor_validator_is_registered_checks_compatibility_and_reopens_scene(self):
        self.assertIn("StartButtonPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)
        fixture = self.editor.split("private static void ValidateCompatibilityFixture()", 1)[1].split("private static void ValidateLoadedScene", 1)[0]
        self.assertLess(fixture.index("owner.SetActive(false);"), fixture.index("owner.AddComponent<StartButtonViewAdapter>()"))
        self.assertIn("lightObject.transform.localScale != Vector3.one", fixture)
        self.assertIn("controller.OnPointerEnter(null)", self.editor)
        self.assertIn("controller.OnPointerExit(null)", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertNotIn("EditorSceneManager.SaveScene", self.editor)

    def test_canvas_inventory_tracks_two_adapter_labels_and_no_legacy_start_text(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "StartButtonViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "StartButton" and row["source_property"] == "StartText"]
        self.assertEqual(2, len(adapter_rows))
        self.assertEqual([], stale_rows)

    def test_no_persistent_unity_events_target_the_new_view_adapters(self):
        moved_ids = ("196579877", "196579878")
        self.assertFalse(any(
            any(row.get("target_component_file_id", "").endswith("-" + file_id + "-0") for file_id in moved_ids)
            for row in self.events
        ))


if __name__ == "__main__":
    unittest.main()
