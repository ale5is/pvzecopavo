import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class LevelDisplayPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/05_UI/LevelDisPlay.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/05_UI/ILevelDisplayPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/LevelDisplayPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.chooser_contract = (ROOT / "Assets/Scripts/00_Core/IChooserPresentation.cs").read_text(encoding="utf-8")
        cls.chooser_adapter = (ROOT / "Assets/Scripts/05_UI/ChooserPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.plant_card = (ROOT / "Assets/Scripts/05_UI/UIPlantCardNC.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/LevelDisplayPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_controller_uses_presentation_contract_not_serialized_view_fields(self):
        self.assertIn("OfType<ILevelDisplayPresentation>().ToArray()", self.controller)
        self.assertIn("private ILevelDisplayPresentation presentation", self.controller)
        for field in ("MapImage", "LevelText", "REnderer", "LvCard", "LockImg"):
            self.assertNotRegex(self.controller, rf"(?m)public\s+(?:Image|Text|Transform)\s+{field}\b")

    def test_contract_covers_all_existing_view_operations(self):
        for method in ("SetLockVisible", "SetCardColor", "SetMapColor", "SetLevelText", "SetMapSprite", "SetCardSprite", "SetCardVisible", "SetSelectionColor"):
            self.assertIn(method, self.contract)
            self.assertIn("public void " + method, self.adapter)

    def test_level_reward_card_uses_chooser_owner_even_when_seedchooser_is_inactive(self):
        self.assertIn("UIPlantCardNC GetPlantCardInfo(PlantType plantType)", self.chooser_contract)
        self.assertIn("bool UnlockPlantCard(PlantType plantType)", self.chooser_contract)
        self.assertIn("public UIPlantCardNC GetPlantCardInfo(PlantType plantType)", self.chooser_adapter)
        self.assertIn("public bool UnlockPlantCard(PlantType plantType)", self.chooser_adapter)
        self.assertIn("GetComponentsInChildren<UIPlantCardNC>(true)", self.chooser_adapter)
        self.assertIn("sceneCards[i].CardPlantType == plantType", self.chooser_adapter)
        self.assertIn("sceneCards[i].EnsureOwnerSprite()", self.chooser_adapter)
        self.assertIn("public Sprite EnsureOwnerSprite()", self.plant_card)
        self.assertIn("Sprite ownerSprite = EnsureOwnerSprite()", self.plant_card)
        self.assertIn("UIManager.Instance.ChooserPresentation", self.controller)
        self.assertIn("chooser.GetPlantCardInfo(lv.BootyPlant)", self.controller)
        self.assertNotIn("SeedChooser.Instance.GetCardInfo(lv.BootyPlant)", self.controller)
        self.assertIn("cardInfo.OwnerSprite != null", self.controller)
        self.assertIn("presentation.SetCardVisible(true)", self.controller)

    def test_four_original_controller_components_are_preserved(self):
        for file_id in (6122, 1789396819, 937330542, 744667144):
            self.assertRegex(self.scene, rf"(?m)^--- !u!114 &{file_id}$")
        for file_id in (196579846, 196579847, 196579848, 196579849):
            self.assertRegex(self.scene, rf"(?m)^--- !u!114 &{file_id}$")

    def test_each_adapter_targets_its_original_five_components(self):
        expected = {
            196579846: (1296, 1202689332, 1466777412, 1202689332, 3866, 3878),
            196579847: (1789396817, 414755175, 1537126559, 414755175, 53438939, 999894893),
            196579848: (937330540, 296298499, 674367371, 296298499, 350426400, 11852965),
            196579849: (744667142, 780291576, 563522232, 780291576, 837006135, 519275059),
        }
        for adapter_id, ids in expected.items():
            block = re.search(rf"(?ms)^--- !u!114 &{adapter_id}\r?\n.*?(?=^--- !u!|\Z)", self.scene).group(0)
            self.assertIn(f"m_GameObject: {{fileID: {ids[0]}}}", block)
            for key, target in zip(("mapImage", "levelText", "selectionRenderer", "levelCard", "lockImage"), ids[1:]):
                self.assertIn(f"{key}: {{fileID: {target}}}", block)

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("LevelDisplayPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("four LevelDisPlay cards", self.editor)


if __name__ == "__main__":
    unittest.main()
