import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class BigTitlePresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/05_UI/BigTitle.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/IBigTitleView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/BigTitleViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/BigTitlePresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))

    def test_adapter_owns_both_original_text_targets(self):
        self.assertIn("Text TitleText { get; }", self.contract)
        self.assertIn("Text BlackText { get; }", self.contract)
        self.assertIn("[SerializeField] private Text titleText;", self.adapter)
        self.assertIn("[SerializeField] private Text blackText;", self.adapter)
        self.assertIn("MonoBehaviour, IBigTitleView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_retains_singleton_and_title_commands(self):
        self.assertIn("public static BigTitle Instance;", self.controller)
        self.assertIn("OfType<IBigTitleView>()", self.controller)
        self.assertIn("if (Instance == this)", self.controller)
        self.assertIn("base.gameObject.SetActive(value: false)", self.controller)
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+Text\s+(?:TitleText|BlackText)\s*;")
        self.assertRegex(self.controller, r"public\s+void\s+LvReset\s*\(")
        self.assertRegex(self.controller, r"public\s+void\s+DisPlayInfo\s*\(")

    def test_scene_moves_texts_and_preserves_original_inactive_hierarchy_identity(self):
        game_object = self._block(1, 204)
        controller = self._block(114, 5057)
        adapter = self._block(114, 196579861)
        self.assertIn("- component: {fileID: 196579861}", game_object)
        self.assertIn("m_Name: BigTitle", game_object)
        self.assertIn("m_IsActive: 1", game_object)
        self.assertIn("guid: a1b3019cbdea0f47f969ffd42e7afddd", controller)
        self.assertIn("m_GameObject: {fileID: 204}", controller)
        self.assertNotRegex(controller, r"(?m)^  (?:TitleText|BlackText):")
        self.assertIn("guid: 9b1d3f5a7c0e4286b4d2f6a8193c5e70", adapter)
        self.assertIn("m_GameObject: {fileID: 204}", adapter)
        self.assertIn("titleText: {fileID: 4411}", adapter)
        self.assertIn("blackText: {fileID: 4205}", adapter)

    def test_no_external_field_consumers_or_persistent_unityevents(self):
        pattern = re.compile(r"\bBigTitle\.Instance\.(?:TitleText|BlackText)\b")
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path.name == "BigTitle.cs":
                continue
            self.assertIsNone(pattern.search(path.read_text(encoding="utf-8", errors="replace")), str(path))
        self.assertNotRegex(self.scene, r"(?m)^\s*m_Target: \{fileID: 5057\}$")

    def test_editor_validator_is_registered_and_checks_lifecycle_and_reopen(self):
        self.assertIn("BigTitlePresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateControllerBindingFixture()", self.editor)
        self.assertIn("ReferenceEquals(BigTitle.Instance, panel)", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("activeInHierarchy", self.editor)

    def test_canvas_inventory_attributes_both_text_refs_to_adapter(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "BigTitleViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "BigTitle" and row["source_property"] in ("TitleText", "BlackText")]
        self.assertEqual(2, len(adapter_rows))
        self.assertEqual([], stale_rows)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.scene,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
