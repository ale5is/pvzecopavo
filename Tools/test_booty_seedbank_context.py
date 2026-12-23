import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class BootySeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.booty = read("Assets/Scripts/00_Core/Booty.cs")
        cls.level = read("Assets/Scripts/01_Gameplay/World/LVManager.cs")
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardChooserContext.cs")
        cls.editor = read("Assets/Editor/LVManagerSeedBankContextMigration.cs")
        cls.game_manager = read("Assets/Scripts/00_Core/GameManager.cs")

    def test_booty_uses_injected_card_lookup_for_local_and_network_rewards(self):
        self.assertNotIn("SeedBank.Instance", self.booty)
        local = method_body(self.booty, "public void InitThis(ISeedBankCardChooserContext cardChooserContext)")
        network = method_body(self.booty, "public void InitThis(SynBooty syn, ISeedBankCardChooserContext cardChooserContext)")
        self.assertIn("SetPlantRewardCard(LV.Instance.BootyPlant, cardChooserContext)", local)
        self.assertIn("SetPlantRewardCard(syn.BootyPlant, cardChooserContext)", network)

    def test_missing_card_data_hides_only_the_preview_without_changing_reward_flow(self):
        preview = method_body(self.booty, "private void SetPlantRewardCard(")
        self.assertIn("cardChooserContext.GetPlantCardInfo(plantType)", preview)
        self.assertIn("if (plantCard == null || plantCard.OwnerSprite == null)", preview)
        self.assertIn("CardREderer.transform.localScale = Vector3.zero", preview)
        self.assertIn("MoneyREderer.transform.localScale = Vector3.zero", preview)
        self.assertIn("CardREderer.sprite = plantCard.OwnerSprite", preview)
        self.assertIn("CardREderer.transform.localScale = Vector3.one", preview)
        self.assertIn("SunNumText != null", preview)
        seed_chooser = read("Assets/Scripts/05_UI/SeedChooser.cs")
        card_lookup = method_body(seed_chooser, "public UIPlantCardNC GetCardInfo(PlantType plantType)")
        self.assertIn("pageCards[j].EnsureOwnerSprite()", card_lookup)
        collect = method_body(self.booty, "public void CollectBooty()")
        self.assertIn("GameManager.Instance.AddNewPlant(LV.Instance.BootyPlant)", collect)

    def test_lvmanager_passes_card_context_to_both_booty_initializers(self):
        spawn = method_body(self.level, "public void SpawnBooty(")
        self.assertIn("booty.InitThis(syn1, seedBankCardChooserContext)", spawn)
        self.assertIn("booty.InitThis(seedBankCardChooserContext)", spawn)
        self.assertIn("UIPlantCardNC GetPlantCardInfo(PlantType plantType)", self.contract)
        self.assertIn("ISeedBankCardChooserContext.GetPlantCardInfo(PlantType plantType) => GetPlantNc(plantType)", self.seed_bank)
        self.assertIn("LVManagerSeedBankContextMigration.ValidateCurrentProject()", read("Assets/Editor/ProjectAuditRunner.cs"))
        self.assertIn("SeedBank card chooser context was not injected", self.editor)

    def test_unlocking_first_plant_refreshes_the_live_chooser_card(self):
        add = method_body(self.game_manager, "public void AddNewPlant(")
        self.assertIn("LocalPlayerSave.UnlockedPlants.Add", add)
        self.assertIn("UIManager.Instance.ChooserPresentation.UnlockPlantCard(plantType)", add)
        unlock = method_body(read("Assets/Scripts/05_UI/ChooserPresentationAdapter.cs"), "public bool UnlockPlantCard(")
        self.assertIn("card.IsUnLock = true", unlock)
        self.assertIn("card.isForCreate = false", unlock)


if __name__ == "__main__":
    unittest.main()
