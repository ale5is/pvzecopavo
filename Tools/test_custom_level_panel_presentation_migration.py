import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class CustomLevelPanelPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ASSETS / "Scripts/05_UI/CustomLevelPanel.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/05_UI/ICustomLevelPanelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/05_UI/CustomLevelPanelPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/CustomLevelPanelPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.inventory = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_controller_has_view_properties_not_serialized_view_fields(self):
        self.assertIn("private ICustomLevelPanelView view", self.controller)
        self.assertIn("OfType<ICustomLevelPanelView>().ToArray()", self.controller)
        for field in ("ListContent", "MapList", "MapListContent", "LvNameText", "ThemeText", "MapText1", "MapText2", "MapText3", "LvTypeText", "BriefText", "MapPreview", "OptionPrefab"):
            self.assertNotRegex(self.controller, rf"(?m)public\s+(?:Transform|Text|Image|GameObject)\s+{field}\b")
            self.assertRegex(self.controller, rf"private\s+[^;]+\s+{field}\s*=>\s*View\?\.")
        self.assertIn("public CustomLevelSave CurrLvSave;", self.controller)

    def test_view_contract_and_adapter_cover_all_twelve_bindings(self):
        for field in ("ListContent", "MapList", "MapListContent", "LvNameText", "ThemeText", "MapText1", "MapText2", "MapText3", "LvTypeText", "BriefText", "MapPreview", "OptionPrefab"):
            self.assertIn(field + " { get; }", self.contract)
            self.assertRegex(self.adapter, rf"public\s+\w+\s+{field}\s*=>")
        self.assertIn("MonoBehaviour, ICustomLevelPanelView", self.adapter)

    def test_scene_adapter_owns_exact_original_targets(self):
        game_object = self.block(1, 306)
        controller = self.block(114, 5158)
        adapter = self.block(114, 196579854)
        self.assertIn("m_Name: CustomLevel", game_object)
        self.assertIn("- component: {fileID: 5158}", game_object)
        self.assertIn("- component: {fileID: 196579854}", game_object)
        self.assertIn("guid: f3b5d7e9a1c24b6d8f0e2a4c6d8b9f31, type: 3}", adapter)
        self.assertIn("m_GameObject: {fileID: 306}", adapter)
        targets = {
            "listContent": 422254599, "mapList": 4160, "mapListContent": 1560642239,
            "lvNameText": 2026442613, "themeText": 51451779, "mapText1": 1388088706,
            "mapText2": 293187620, "mapText3": 1643561955, "lvTypeText": 933543832,
            "briefText": 946895634, "mapPreview": 1936700308,
        }
        for field, target in targets.items():
            self.assertIn(f"{field}: {{fileID: {target}}}", adapter)
        self.assertNotRegex(controller, r"(?m)^  (?:ListContent|MapList|MapListContent|LvNameText|ThemeText|MapText1|MapText2|MapText3|LvTypeText|BriefText|MapPreview|OptionPrefab):")
        self.assertIn("CurrLvSave:", controller)

    def test_original_custom_map_option_prefab_is_preserved(self):
        adapter = self.block(114, 196579854)
        self.assertIn("optionPrefab: {fileID: 1709254077376921, guid: 5fa958b97d0902d4282c3c42f37ad695, type: 3}", adapter)
        meta = (ASSETS / "GameObject/CustomMapOption.prefab.meta").read_text(encoding="utf-8")
        self.assertIn("guid: 5fa958b97d0902d4282c3c42f37ad695", meta)

    def test_ten_persistent_button_actions_still_target_controller(self):
        targets = re.findall(r"m_Target: \{fileID: 5158\}[\s\S]{0,220}?m_MethodName: ([^\n]+)", self.scene)
        self.assertEqual(10, len(targets))
        self.assertEqual({"EditBtnEvent", "Map2Btn", "Map3Btn", "CreateNewBtnEvent", "ChangeLvTypeBtnEvent", "ChangeThemeBtnEvent", "ClearSelectedMap", "DeleteBtnEvent", "Map1Btn", "CloseBtn"}, set(targets))

    def test_editor_validator_and_field_inventory_are_registered(self):
        self.assertIn("CustomLevelPanelPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn('"old_source": ("CustomLevelPanel", _old_field)', self.inventory)
        self.assertIn('"new_source": ("CustomLevelPanelPresentationAdapter", _new_field)', self.inventory)
        self.assertIn('("CustomLevelPanel", "OptionPrefab")', self.inventory)


if __name__ == "__main__":
    unittest.main()
