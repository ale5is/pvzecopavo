import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class StatsManagerPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ASSETS / "Scripts/00_Core/StatsManager.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IStatsManagerView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/00_Core/StatsManagerPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/StatsManagerPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.set_panel = (
            (ASSETS / "Scripts/05_UI/SetPanel.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.MoreOptions.cs").read_text(encoding="utf-8")
        )
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.inventory = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_controller_owns_behavior_not_serialized_view_fields(self):
        self.assertIn("private IStatsManagerView view", self.controller)
        self.assertIn("OfType<IStatsManagerView>().ToArray()", self.controller)
        for field in ("StatsDisPreFab", "Content", "ScrollView"):
            self.assertNotRegex(self.controller, rf"\b{field}\b")
        self.assertIn("public static StatsManager Instance;", self.controller)
        self.assertIn("StatsRecorder.AddStatsNum(stats, addNum)", self.controller)
        self.assertIn("StatsRecorder.ClearStatsNum(stats)", self.controller)
        self.assertIn("View?.ShowStats(StatsSave)", self.controller)
        self.assertIn("View?.HideStats()", self.controller)
        for presentation_detail in ("Instantiate(", "ScrollRect", "RectTransform", "GetStatsName(", "StatsList"):
            self.assertNotIn(presentation_detail, self.controller)
        self.assertIn("StatsManager.Instance.LoadStats()", self.set_panel)
        self.assertIn("StatsManager.Instance.CloseViwer()", self.set_panel)

    def test_view_contract_and_adapter_own_complete_statistics_presentation(self):
        for field in ("StatsDisPreFab", "Content", "ScrollView"):
            self.assertIn(field + " { get; }", self.contract)
            self.assertRegex(self.adapter, rf"public\s+\w+\s+{field}\s*=>")
        self.assertIn("MonoBehaviour, IStatsManagerView", self.adapter)
        for signature in ("void ShowStats(StatsAndAcvSave statsSave);", "void HideStats();"):
            self.assertIn(signature, self.contract)
        for presentation_detail in ("Instantiate(StatsDisPreFab)", "ScrollRect", "RectTransform", "GetStatsName(StatsList[i])", "FormatGameTime("):
            self.assertIn(presentation_detail, self.adapter)

    def test_scene_adapter_owns_exact_original_targets(self):
        game_object = self.block(1, 867)
        controller = self.block(114, 5721)
        adapter = self.block(114, 196579856)
        self.assertIn("m_Name: StatisticsPage", game_object)
        self.assertIn("- component: {fileID: 5721}", game_object)
        self.assertIn("- component: {fileID: 196579856}", game_object)
        self.assertIn("guid: d4f6a8c0e2b4497a9c1e3f5b7d9a2c64, type: 3}", adapter)
        self.assertIn("m_GameObject: {fileID: 867}", adapter)
        self.assertIn("content: {fileID: 333521969}", adapter)
        self.assertIn("scrollView: {fileID: 1275728461}", adapter)
        self.assertNotRegex(controller, r"(?m)^  (?:StatsDisPreFab|Content|ScrollView):")

    def test_original_stats_content_prefab_is_preserved(self):
        adapter = self.block(114, 196579856)
        self.assertIn("statsDisPreFab: {fileID: 1709254077376921, guid: f764827b2b81ce94794ba9bc008712f4, type: 3}", adapter)
        meta = (ASSETS / "GameObject/StatsContent.prefab.meta").read_text(encoding="utf-8")
        self.assertIn("guid: f764827b2b81ce94794ba9bc008712f4", meta)

    def test_editor_validator_and_field_inventory_are_registered(self):
        self.assertIn("using SaveClass;", self.editor)
        self.assertIn("StatsManagerPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("IStatsManagerView.ShowStats", self.editor)
        self.assertIn("controllerSource.Contains(\"View?.ShowStats(StatsSave)\")", self.editor)
        self.assertIn('File.ReadAllText("Assets/Scripts/05_UI/SetPanel.MoreOptions.cs")', self.editor)
        self.assertIn("adapterSource.Contains(\"Instantiate(StatsDisPreFab)\")", self.editor)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn('"old_source": ("StatsManager", _old_field)', self.inventory)
        self.assertIn('"new_source": ("StatsManagerPresentationAdapter", _new_field)', self.inventory)
        self.assertIn('("StatsManager", "StatsDisPreFab")', self.inventory)


if __name__ == "__main__":
    unittest.main()
