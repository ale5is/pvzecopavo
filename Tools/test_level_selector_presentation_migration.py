import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class LevelSelectorPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/05_UI/LevelSelector.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/ILevelSelectorPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/LevelSelectorPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/LevelSelectorPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_controller_uses_contract_and_has_no_serialized_view_fields(self):
        self.assertIn("OfType<ILevelSelectorPresentation>().ToArray()", self.controller)
        self.assertIn("private ILevelSelectorPresentation presentation", self.controller)
        self.assertRegex(self.controller, r"(?s)public\s+GameObject\s+IconPrefab\s*\{.*?get\s*=>\s*Presentation.*?set\s*\{.*?Presentation\.IconPrefab")
        self.assertNotRegex(self.controller, r"(?m)public\s+GameObject\s+IconPrefab\s*;")
        for field in ("Title", "WeatherContent", "PassNumContent", "PassTimeContent", "Difficulty", "IconGroup", "AdvcBtn", "MiniGBtn", "PuzzBtn"):
            self.assertNotRegex(self.controller, rf"(?m)public\s+(?:Image|Text|Transform)\s+{field}\b")

    def test_contract_covers_all_moved_view_operations(self):
        for method in ("InitializeCategoryMaterials", "SetDifficulty", "ResetCategoryButtons", "HighlightCategory", "SetLevelSummary", "SetWeatherText", "ClearMapIcons", "CreateMapIcon"):
            self.assertIn("void " + method, self.contract)
            self.assertIn("public void " + method, self.adapter)

    def test_adapter_owns_exact_original_targets(self):
        block = re.search(r"(?ms)^--- !u!114 &196579850\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        self.assertIn("m_GameObject: {fileID: 753}", block)
        for field, target in zip(("title", "weatherContent", "passNumContent", "passTimeContent", "difficulty", "iconGroup", "adventureButton", "miniGameButton", "puzzleButton"), (1026763547, 1087629495, 826822903, 999496150, 1746606177, 4319, 1630269340, 1007000320, 305257085)):
            self.assertIn(f"{field}: {{fileID: {target}}}", block)
        self.assertIn("iconPrefab: {fileID: 1709254077376921, guid: 09d34825c25c90148a9d70dfca0f1995, type: 3}", block)

    def test_legacy_scene_bindings_removed_and_non_view_state_preserved(self):
        block = re.search(r"(?ms)^--- !u!114 &5607\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
        for field in ("Title", "WeatherContent", "PassNumContent", "PassTimeContent", "Difficulty", "IconGroup", "AdvcBtn", "MiniGBtn", "PuzzBtn"):
            self.assertNotRegex(block, rf"(?m)^  {field}:")
        self.assertNotIn("IconPrefab:", block)
        self.assertIn("IsEasy: 1", block)

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("LevelSelectorPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)


if __name__ == "__main__":
    unittest.main()
