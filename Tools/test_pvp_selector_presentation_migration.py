import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PvPSelectorPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ASSETS / "Scripts/03_Multiplayer/PvPSelector.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/03_Multiplayer/IPvPSelectorView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/03_Multiplayer/PvPSelectorPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/PvPSelectorPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.inventory = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_controller_has_view_properties_and_retains_pvp_state(self):
        self.assertIn("private IPvPSelectorView view", self.controller)
        self.assertIn("OfType<IPvPSelectorView>().ToArray()", self.controller)
        for field in ("SkySunImg", "SkyMoonImg", "LeftImg", "RightImg", "Plant", "Zombie", "PlantAndZombie", "StartPage", "SettingPage", "StartBtnTr", "SettingBtnTr", "TimeInput", "SunNumInput", "ModeTexts", "RedNameTexts", "BlueNameTexts", "CardNumText"):
            self.assertNotRegex(self.controller, rf"(?m)public\s+(?:Image|Sprite|Transform|InputField|List<Text>|Text)\s+{field}\b")
            self.assertRegex(self.controller, rf"private\s+[^;]+\s+{field}\s*=>\s*View\?\.")
        for field in ("CurrMode", "SkySun", "SkyMoon", "RedTeamNames", "BlueTeamNames", "CardNum"):
            self.assertRegex(self.controller, rf"public\s+(?:PvPMode|bool|List<string>|int)\s+{field}\b")
        self.assertIn("public string StartTime => TimeInput.text;", self.controller)
        self.assertIn("public string StartSunNum => SunNumInput.text;", self.controller)

    def test_view_contract_and_adapter_cover_all_seventeen_properties(self):
        fields = ("SkySunImg", "SkyMoonImg", "LeftImg", "RightImg", "Plant", "Zombie", "PlantAndZombie", "StartPage", "SettingPage", "StartBtnTr", "SettingBtnTr", "TimeInput", "SunNumInput", "ModeTexts", "RedNameTexts", "BlueNameTexts", "CardNumText")
        for field in fields:
            self.assertIn(field + " { get; }", self.contract)
            self.assertRegex(self.adapter, rf"public\s+\w+(?:<\w+>)?\s+{field}\s*=>")
        self.assertIn("MonoBehaviour, IPvPSelectorView", self.adapter)

    def test_scene_adapter_preserves_all_scene_targets_and_arrays(self):
        game_object = self.block(1, 1466)
        controller = self.block(114, 6292)
        adapter = self.block(114, 196579857)
        self.assertIn("m_Name: PvPSelector", game_object)
        self.assertIn("- component: {fileID: 6292}", game_object)
        self.assertIn("- component: {fileID: 196579857}", game_object)
        self.assertIn("guid: f5b7d9e1a3c54d6f8a0b2c4e6f8d1b32, type: 3}", adapter)
        self.assertIn("m_GameObject: {fileID: 1466}", adapter)
        for field, target in (("skySunImg", 4090), ("skyMoonImg", 345784420), ("leftImg", 771218827), ("rightImg", 447963164), ("startPage", 3924), ("settingPage", 4336), ("startBtnTr", 4248), ("settingBtnTr", 4132), ("timeInput", 1394429946), ("sunNumInput", 633980990), ("cardNumText", 1656789705)):
            self.assertIn(f"{field}: {{fileID: {target}}}", adapter)
        arrays = {
            "modeTexts": (33270764, 954801001, 677633068, 378636609),
            "redNameTexts": (651276076, 477341612, 1273909530),
            "blueNameTexts": (423918493, 1507972462, 1653418717),
        }
        for field, targets in arrays.items():
            block = re.search(rf"(?ms)^  {field}:\n(.*?)(?=^  [a-zA-Z]\w*:|\Z)", adapter)
            self.assertIsNotNone(block)
            self.assertEqual(list(targets), [int(value) for value in re.findall(r"fileID: (\d+)", block.group(1))])
        for field in ("SkySunImg", "SkyMoonImg", "LeftImg", "RightImg", "Plant", "Zombie", "PlantAndZombie", "StartPage", "SettingPage", "StartBtnTr", "SettingBtnTr", "TimeInput", "SunNumInput", "ModeTexts", "RedNameTexts", "BlueNameTexts", "CardNumText"):
            self.assertNotRegex(controller, rf"(?m)^  {field}:")
        self.assertIn("CurrMode: 0", controller)
        self.assertIn("RedTeamNames: []", controller)
        self.assertIn("BlueTeamNames: []", controller)
        self.assertIn("CardNum: 10", controller)

    def test_original_sprite_assets_are_preserved(self):
        adapter = self.block(114, 196579857)
        self.assertIn("plant: {fileID: 21300000, guid: 525c20fabeef50643b1aa6d8398a7def, type: 2}", adapter)
        self.assertIn("zombie: {fileID: 21300000, guid: 45d80db21e95441419004123ff1a7cd8, type: 2}", adapter)
        self.assertIn("plantAndZombie: {fileID: 21300000, guid: 3af48bdeea8903b44a37c57bf716f29b, type: 2}", adapter)

    def test_thirteen_persistent_button_actions_still_target_controller(self):
        targets = re.findall(r"m_Target: \{fileID: 6292\}[\s\S]{0,220}?m_MethodName: ([^\n]+)", self.scene)
        self.assertEqual(13, len(targets))
        self.assertEqual({"SunChangeBtn", "AddCard", "JoinBlueBtn", "MoonChangeBtn", "DownCard", "ZvZBtn", "StartBtn", "PvZBtn", "SettingBtn", "PvPBtn", "JoinRedBtn", "BackBtn", "PZvPZBtn"}, set(targets))

    def test_editor_validator_and_field_inventory_are_registered(self):
        self.assertIn("PvPSelectorPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn('"old_source": ("PvPSelector", _old_field)', self.inventory)
        self.assertIn('"new_source": ("PvPSelectorPresentationAdapter", _new_field)', self.inventory)
        self.assertIn('("PvPSelector", "Plant")', self.inventory)


if __name__ == "__main__":
    unittest.main()
