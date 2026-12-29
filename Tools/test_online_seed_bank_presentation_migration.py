import csv
import re
import unittest
from pathlib import Path
from online_seed_bank_source import read_online_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]
BINDINGS = (
    ("PlayerShow", 995, 5841, 196579872, 1412, 4791, 6339),
    ("PlayerShow2", 71418993, 71418995, 196579873, 1437136680, 1437136681, 475705163),
    ("PlayerShow3", 953539084, 953539086, 196579874, 1607288482, 1607288483, 1549315575),
    ("PlayerShow4", 1341827510, 1341827512, 196579875, 345211204, 345211205, 968704167),
)


class OnlineSeedBankPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = read_online_seed_bank_source(ROOT)
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IOnlineSeedBankView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/OnlineSeedBankViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/OnlineSeedBankPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.events = list(csv.DictReader(stream))

    def _block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_contract_and_adapter_own_only_the_card_slot_parent_transform(self):
        self.assertIn("public interface IOnlineSeedBankView", self.contract)
        self.assertIn("Transform Group { get; set; }", self.contract)
        self.assertIn("MonoBehaviour, IOnlineSeedBankView", self.adapter)
        self.assertRegex(self.adapter, r"(?m)^\s*\[SerializeField\]\s+private\s+Transform\s+group;")
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_online_seed_bank_keeps_writable_group_compatibility_and_owner_show(self):
        self.assertRegex(self.controller, r"(?s)public\s+Transform\s+group\s*\{.*?get\s*=>\s*View.*?set\s*\{.*?View\.Group")
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+Transform\s+group\s*;")
        self.assertRegex(self.controller, r"(?m)^\s*public\s+PlayerShow\s+OwnerShow;")
        self.assertIn("GetComponents<MonoBehaviour>()", self.controller)
        self.assertIn("View.Group", self.controller)
        self.assertIn("component.transform.SetParent(\n                group,", self.controller)

    def test_all_four_card_panels_keep_exact_group_and_owner_targets(self):
        for name, go_id, controller_id, adapter_id, group_go_id, group_transform_id, owner_id in BINDINGS:
            with self.subTest(card_panel=name):
                go = self._block(1, go_id)
                controller = self._block(114, controller_id)
                adapter = self._block(114, adapter_id)
                self.assertIn("m_Name: CardPanel", go)
                self.assertIn(f"- component: {{fileID: {controller_id}}}", go)
                self.assertIn(f"- component: {{fileID: {adapter_id}}}", go)
                self.assertIn(f"m_GameObject: {{fileID: {go_id}}}", adapter)
                self.assertNotRegex(controller, r"(?m)^  group:")
                self.assertIn(f"OwnerShow: {{fileID: {owner_id}}}", controller)
                self.assertIn("CardNum: 4", controller)
                self.assertIn("isFull: 0", controller)
                self.assertIn("isCanClick: 0", controller)
                self.assertIn(f"group: {{fileID: {group_transform_id}}}", adapter)
                self.assertNotEqual(group_go_id, group_transform_id)

    def test_editor_validator_is_registered_tests_compatibility_and_reopens_without_saving(self):
        self.assertIn("OnlineSeedBankPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)
        self.assertIn("controller.group = secondGroup.transform", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertNotIn("EditorSceneManager.SaveScene", self.editor)
        self.assertIn("controller.OwnerShow", self.editor)

    def test_canvas_inventory_tracks_four_adapter_group_bindings_and_retains_owner_refs(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "OnlineSeedBankViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "OnlineSeedBank" and row["source_property"] == "group"]
        owner_rows = [row for row in self.field_inventory if row["source_component"] == "OnlineSeedBank" and row["source_property"] == "OwnerShow"]
        self.assertEqual(4, len(adapter_rows))
        self.assertEqual([], stale_rows)
        self.assertEqual(4, len(owner_rows))

    def test_no_persistent_unity_events_target_the_moved_online_seed_bank_components(self):
        moved_ids = ("5841", "71418995", "953539086", "1341827512", "196579872", "196579873", "196579874", "196579875")
        self.assertFalse(any(
            any(row.get("target_component_file_id", "").endswith("-" + file_id + "-0") for file_id in moved_ids)
            for row in self.events
        ))


if __name__ == "__main__":
    unittest.main()
