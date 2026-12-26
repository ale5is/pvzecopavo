import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class CustomMapPanelPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ASSETS / "Scripts/01_Gameplay/World/CustomMapPanel.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/01_Gameplay/World/ICustomMapPanelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/01_Gameplay/World/CustomMapPanelPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/CustomMapPanelPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.inventory = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_controller_has_view_properties_not_serialized_view_fields(self):
        self.assertIn("private ICustomMapPanelView view", self.controller)
        self.assertIn("OfType<ICustomMapPanelView>().ToArray()", self.controller)
        for field in ("ListContent", "MapNameText", "ThemeText", "HorizontalText", "VerticalText", "NotesText", "OptionPrefab"):
            self.assertNotRegex(self.controller, rf"(?m)public\s+(?:Transform|Text|GameObject)\s+{field}\b")
            self.assertRegex(self.controller, rf"private\s+[^;]+\s+{field}\s*=>\s*View\?\.")
        self.assertIn("public CustomMapSave CurrMapSave;", self.controller)

    def test_view_contract_and_adapter_cover_all_seven_bindings(self):
        for field in ("ListContent", "MapNameText", "ThemeText", "HorizontalText", "VerticalText", "NotesText", "OptionPrefab"):
            self.assertIn(field + " { get; }", self.contract)
            self.assertRegex(self.adapter, rf"public\s+\w+\s+{field}\s*=>")
        self.assertIn("MonoBehaviour, ICustomMapPanelView", self.adapter)

    def test_scene_adapter_owns_exact_original_targets(self):
        game_object = self.block(1, 515)
        controller = self.block(114, 5363)
        adapter = self.block(114, 196579855)
        self.assertIn("m_Name: CustomMap", game_object)
        self.assertIn("- component: {fileID: 5363}", game_object)
        self.assertIn("- component: {fileID: 196579855}", game_object)
        self.assertIn("guid: c7e9f1a3b5d74c6a8e0f2b4d6a8c1e43, type: 3}", adapter)
        self.assertIn("m_GameObject: {fileID: 515}", adapter)
        targets = {
            "listContent": 308557084, "mapNameText": 2134449846, "themeText": 1773168764,
            "horizontalText": 1396667622, "verticalText": 295660529, "notesText": 2041548127,
        }
        for field, target in targets.items():
            self.assertIn(f"{field}: {{fileID: {target}}}", adapter)
        self.assertNotRegex(controller, r"(?m)^  (?:ListContent|MapNameText|ThemeText|HorizontalText|VerticalText|NotesText|OptionPrefab):")
        self.assertIn("CurrMapSave:", controller)

    def test_original_custom_map_option_prefab_is_preserved(self):
        adapter = self.block(114, 196579855)
        self.assertIn("optionPrefab: {fileID: 1709254077376921, guid: 5fa958b97d0902d4282c3c42f37ad695, type: 3}", adapter)
        meta = (ASSETS / "GameObject/CustomMapOption.prefab.meta").read_text(encoding="utf-8")
        self.assertIn("guid: 5fa958b97d0902d4282c3c42f37ad695", meta)

    def test_nine_persistent_button_actions_still_target_controller(self):
        targets = re.findall(r"m_Target: \{fileID: 5363\}[\s\S]{0,220}?m_MethodName: ([^\n]+)", self.scene)
        self.assertEqual(9, len(targets))
        self.assertEqual({"DeleteBtnEvent", "HorizontalUpBtnEvent", "EditBtnEvent", "VerticalDownBtnEvent", "VerticalUpBtnEvent", "CreateNewBtnEvent", "CloseBtn", "ChangeThemeBtnEvent", "HorizontalDownBtnEvent"}, set(targets))

    def test_editor_validator_and_field_inventory_are_registered(self):
        self.assertIn("CustomMapPanelPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn('"old_source": ("CustomMapPanel", _old_field)', self.inventory)
        self.assertIn('"new_source": ("CustomMapPanelPresentationAdapter", _new_field)', self.inventory)
        self.assertIn('("CustomMapPanel", "OptionPrefab")', self.inventory)


if __name__ == "__main__":
    unittest.main()
