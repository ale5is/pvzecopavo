import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class CreatePanelPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ASSETS / "Scripts/05_UI/CreatePanel.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/05_UI/ICreatePanelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/05_UI/CreatePanelPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ASSETS / "Editor/CreatePanelPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.inventory = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def block(self, class_id, file_id):
        match = re.search(rf"(?ms)^--- !u!{class_id} &{file_id}\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)

    def test_controller_exposes_view_properties_and_keeps_command_context(self):
        self.assertIn("private ICreatePanelView view", self.controller)
        self.assertIn("OfType<ICreatePanelView>().ToArray()", self.controller)
        fields = ("OpenBtn", "BtnPage", "NormalPage", "TimePage", "MapPage", "EntityPage", "CustomBtnPage", "InfoPage", "TilePage", "DecorationPage", "NormalPageBoxList", "StopTimeBox", "WeatherSlider", "WindSlider", "WeatherScaleText", "WindScaleText", "WeatherBoxList", "SelectedGridText", "SelectedPlantText", "SelectedZombieText", "EntityNameText", "EntityHpText", "EntityHpInput", "EntitySpeedText", "SpeedSlider", "EntityAttackText", "AttackSlider", "MapNameInput", "MapBriefInput", "SelectedGridText2", "HouseTypeText", "FenceTypeText", "FenceBackTypeText")
        for field in fields:
            self.assertNotRegex(self.controller, rf"(?m)public\s+(?:Transform|List<Image>|Image|Slider|Text|InputField)\s+{field}\s*(?:;|=\s*new\b)")
            self.assertRegex(self.controller, rf"public\s+[^;]+\s+{field}\s*=>\s*View\?\.")
        self.assertIn("public bool IsCustomMode { get; private set; }", self.controller)
        self.assertIn("[System.NonSerialized] private ISeedBankCommandContext seedBankCommandContext;", self.controller)
        self.assertIn("BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current);\n\t\tResolveView();", self.controller)

    def test_contract_and_adapter_cover_all_thirty_three_view_properties(self):
        fields = ("OpenBtn", "BtnPage", "NormalPage", "TimePage", "MapPage", "EntityPage", "CustomBtnPage", "InfoPage", "TilePage", "DecorationPage", "NormalPageBoxList", "StopTimeBox", "WeatherSlider", "WindSlider", "WeatherScaleText", "WindScaleText", "WeatherBoxList", "SelectedGridText", "SelectedPlantText", "SelectedZombieText", "EntityNameText", "EntityHpText", "EntityHpInput", "EntitySpeedText", "SpeedSlider", "EntityAttackText", "AttackSlider", "MapNameInput", "MapBriefInput", "SelectedGridText2", "HouseTypeText", "FenceTypeText", "FenceBackTypeText")
        for field in fields:
            self.assertIn(field + " { get; }", self.contract)
            self.assertRegex(self.adapter, rf"public\s+\w+(?:<\w+>)?\s+{field}\s*=>")
        self.assertIn("MonoBehaviour, ICreatePanelView", self.adapter)

    def test_scene_adapter_preserves_all_scalar_targets_and_null_lists(self):
        game_object = self.block(1, 430)
        controller = self.block(114, 5274)
        adapter = self.block(114, 196579858)
        self.assertIn("m_Name: CreatePanel", game_object)
        self.assertIn("- component: {fileID: 5274}", game_object)
        self.assertIn("- component: {fileID: 196579858}", game_object)
        self.assertIn("guid: c9e1f3a5b7d94f6a8c0e2b4d6f8a1c35, type: 3}", adapter)
        self.assertIn("m_GameObject: {fileID: 430}", adapter)
        targets = {
            "openBtn": 4581, "btnPage": 4618, "normalPage": 4490, "timePage": 4593, "mapPage": 4435,
            "entityPage": 4296, "customBtnPage": 4391, "infoPage": 3971, "tilePage": 4333, "decorationPage": 4441,
            "stopTimeBox": 971452368, "weatherSlider": 1154229533, "windSlider": 194762229,
            "weatherScaleText": 2018545005, "windScaleText": 4239, "selectedGridText": 1183506835,
            "selectedPlantText": 630221415, "selectedZombieText": 4073, "entityNameText": 1850347759,
            "entityHpText": 1990977654, "entityHpInput": 2114400728, "entitySpeedText": 3850,
            "speedSlider": 1991241122, "entityAttackText": 3861, "attackSlider": 1622776009,
            "mapNameInput": 1886078027, "mapBriefInput": 986700555, "selectedGridText2": 1065518107,
            "houseTypeText": 1296626223, "fenceTypeText": 1774049812, "fenceBackTypeText": 125443093,
        }
        for field, target in targets.items():
            self.assertIn(f"{field}: {{fileID: {target}}}", adapter)
        for field, count in (("normalPageBoxList", 8), ("weatherBoxList", 5)):
            match = re.search(rf"(?ms)^  {field}:\n(.*?)(?=^  [a-zA-Z]\w*:|\Z)", adapter)
            self.assertIsNotNone(match)
            self.assertEqual(count, len(re.findall(r"fileID: 0", match.group(1))))
        for field in ("OpenBtn", "BtnPage", "NormalPage", "TimePage", "MapPage", "EntityPage", "CustomBtnPage", "InfoPage", "TilePage", "DecorationPage", "NormalPageBoxList", "StopTimeBox", "WeatherSlider", "WindSlider", "WeatherScaleText", "WindScaleText", "WeatherBoxList", "SelectedGridText", "SelectedPlantText", "SelectedZombieText", "EntityNameText", "EntityHpText", "EntityHpInput", "EntitySpeedText", "SpeedSlider", "EntityAttackText", "AttackSlider", "MapNameInput", "MapBriefInput", "SelectedGridText2", "HouseTypeText", "FenceTypeText", "FenceBackTypeText"):
            self.assertNotRegex(controller, rf"(?m)^  {field}:")

    def test_all_sixty_three_persistent_callbacks_still_target_controller(self):
        targets = re.findall(r"m_Target: \{fileID: 5274\}", self.scene)
        self.assertEqual(63, len(targets))
        self.assertIn("PersistentEventCount = 63", self.editor)
        self.assertIn("beforeEvents.SequenceEqual(afterEvents)", self.editor)

    def test_editor_validator_preserves_awake_and_destroy_lifecycle(self):
        self.assertIn("CreatePanelPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current)", self.controller)
        self.assertIn("seedBankCommandContext = null;", self.editor)

    def test_field_inventory_maps_the_cross_subtree_open_button(self):
        self.assertIn('"old_source": ("CreatePanel", _old_field)', self.inventory)
        self.assertIn('"new_source": ("CreatePanelPresentationAdapter", _new_field)', self.inventory)
        self.assertIn('"dependency_class": "cross-subtree sibling CreateBtn" if _old_field == "OpenBtn"', self.inventory)


if __name__ == "__main__":
    unittest.main()
