import csv
import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class GoOtherMapPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/01_Gameplay/World/GoOtherMap.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/01_Gameplay/World/IGoOtherMapView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/01_Gameplay/World/GoOtherMapViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/GoOtherMapPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))

    def test_adapter_owns_both_original_map_button_images(self):
        self.assertIn("Image GotoMap1 { get; }", self.contract)
        self.assertIn("Image GotoMap2 { get; }", self.contract)
        self.assertIn("[SerializeField] private Image gotoMap1;", self.adapter)
        self.assertIn("[SerializeField] private Image gotoMap2;", self.adapter)
        self.assertIn("MonoBehaviour, IGoOtherMapView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_retains_singleton_and_map_cycling_api(self):
        self.assertIn("public static GoOtherMap Instance;", self.controller)
        self.assertIn("OfType<IGoOtherMapView>()", self.controller)
        self.assertNotRegex(self.controller, r"(?m)^\s*public\s+Image\s+(?:GotoMap1|GotoMap2)\s*;")
        for method in ("LoadInit", "GoOtherYard", "GoOtherYard2"):
            self.assertRegex(self.controller, rf"public\s+void\s+{method}\s*\(")

    def test_scene_moves_images_and_preserves_original_inactive_hierarchy_identity(self):
        game_object = self._block(1, 1060)
        controller = self._block(114, 5903)
        adapter = self._block(114, 196579862)
        self.assertIn("- component: {fileID: 196579862}", game_object)
        self.assertIn("m_Name: GotoOtherMap", game_object)
        self.assertIn("m_IsActive: 1", game_object)
        self.assertIn("guid: c572d551128aa694f6f7b0f8707b550e", controller)
        self.assertIn("m_GameObject: {fileID: 1060}", controller)
        self.assertNotRegex(controller, r"(?m)^  (?:GotoMap1|GotoMap2):")
        self.assertIn("guid: 1c4e6a8b0d2f4397a5c3e8f6210b4d76", adapter)
        self.assertIn("m_GameObject: {fileID: 1060}", adapter)
        self.assertIn("gotoMap1: {fileID: 4197}", adapter)
        self.assertIn("gotoMap2: {fileID: 1408608700}", adapter)

    def test_no_external_field_consumers_or_persistent_unityevents(self):
        pattern = re.compile(r"\bGoOtherMap\.Instance\.(?:GotoMap1|GotoMap2)\b")
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path.name == "GoOtherMap.cs":
                continue
            self.assertIsNone(pattern.search(path.read_text(encoding="utf-8", errors="replace")), str(path))
        events = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 5903\}\r?\n"
            r"        m_TargetAssemblyTypeName: GoOtherMap, Assembly-CSharp\r?\n"
            r"        m_MethodName: (GoOtherYard|GoOtherYard2)\r?\n",
            self.scene,
        )
        self.assertCountEqual(events, ["GoOtherYard", "GoOtherYard2"])

    def test_editor_validator_is_registered_and_checks_runtime_binding_and_reopen(self):
        self.assertIn("GoOtherMapPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("ValidateControllerBindingFixture()", self.editor)
        self.assertIn("ReferenceEquals(GoOtherMap.Instance, controller)", self.editor)
        self.assertIn('"4198:GoOtherYard:RuntimeOnly"', self.editor)
        self.assertIn('"1408608699:GoOtherYard2:RuntimeOnly"', self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("activeInHierarchy", self.editor)

    def test_canvas_inventory_attributes_both_button_images_to_adapter(self):
        adapter_rows = [row for row in self.field_inventory if row["source_component"] == "GoOtherMapViewAdapter"]
        stale_rows = [row for row in self.field_inventory if row["source_component"] == "GoOtherMap" and row["source_property"] in ("GotoMap1", "GotoMap2")]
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
