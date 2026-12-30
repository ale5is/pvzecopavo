import unittest
from pathlib import Path
from plantcard_source import read_plant_card_source
from seedbank_source import read_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
    start = text.index(signature)
    opening = text.index("{", start)
    depth = 0
    for index in range(opening, len(text)):
        if text[index] == "{":
            depth += 1
        elif text[index] == "}":
            depth -= 1
            if depth == 0:
                return text[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class SeedBankSelectionPersistenceServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = source("Assets/Scripts/01_Gameplay/SeedBankSelectionPersistenceService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT) + source("Assets/Scripts/05_UI/SeedBank.Selection.cs")
        cls.plant_card = read_plant_card_source(ROOT)
        cls.editor_runner = source("Assets/Editor/ProjectAuditRunner.cs")
        cls.editor_migration = source("Assets/Editor/SeedBankSelectionPersistenceMigration.cs")

    def test_persistence_service_uses_data_contract_not_ui_or_seedbank_singleton(self):
        self.assertIn("public interface ISeedBankSelectedCard", self.service)
        self.assertIn("public static class SeedBankSelectionPersistenceService", self.service)
        self.assertNotIn("SeedBank.Instance", self.service)
        self.assertNotIn("PlantCard", self.service)
        self.assertNotIn("UIPlantCardNC", self.service)

    def test_capture_clears_destination_before_null_or_empty_source_return(self):
        body = method_body(self.service, "public static void Capture(")
        clear = body.index("destination.Clear()")
        null_check = body.index("if (cards == null)")
        loop = body.index("for (int i = 0; i < cards.Count; i++)")
        self.assertLess(clear, null_check)
        self.assertLess(null_check, loop)

    def test_capture_preserves_order_and_imitater_identity_while_skipping_empty_slots(self):
        body = method_body(self.service, "public static void Capture(")
        self.assertIn("card == null || !card.HasSelection", body)
        self.assertIn("card.IsImitaterSelection", body)
        self.assertIn("? PlantType.Imitater", body)
        self.assertIn("new CardType(plantType, card.SelectedZombieType)", body)
        loop = body.index("for (int i = 0; i < cards.Count; i++)")
        self.assertNotIn("return;", body[loop:])

    def test_restore_routes_plant_cards_only_to_sun_or_combined_banks(self):
        body = method_body(self.service, "public static void Restore(")
        plant_branch = body.index("if (card.plantType != PlantType.Nope)")
        plant_gate = body.index("bankType == SeedBankType.SunBank", plant_branch)
        zombie_branch = body.index("else if (card.zombieType != ZombieType.Nope")
        self.assertLess(plant_branch, plant_gate)
        self.assertLess(plant_gate, zombie_branch)
        self.assertIn("selectPlant?.Invoke(card.plantType)", body)

    def test_restore_routes_zombies_only_to_moon_or_combined_banks(self):
        body = method_body(self.service, "public static void Restore(")
        self.assertIn("bankType == SeedBankType.MoonBank", body)
        self.assertIn("bankType == SeedBankType.SunAndMoonBank", body)
        self.assertIn("selectZombie?.Invoke(card.zombieType)", body)

    def test_plantcard_exposes_existing_selection_data_without_new_serialized_state(self):
        self.assertIn("ISeedBankSelectedCard", self.plant_card)
        self.assertIn("bool ISeedBankSelectedCard.HasSelection", self.plant_card)
        self.assertIn("CardPlantType != PlantType.Nope || CardZombieType != ZombieType.Nope", self.plant_card)
        self.assertIn("bool ISeedBankSelectedCard.IsImitaterSelection => isImitater", self.plant_card)
        self.assertIn("PlantType ISeedBankSelectedCard.SelectedPlantType => CardPlantType", self.plant_card)
        self.assertIn("ZombieType ISeedBankSelectedCard.SelectedZombieType => CardZombieType", self.plant_card)

    def test_seedbank_save_and_restore_facades_delegate_to_service(self):
        save = method_body(self.seed_bank, "public void SaveSelectedCard(")
        capture = save.index("SeedBankSelectionPersistenceService.Capture(slotList, LastSelectCard)")
        save_user = save.index("GameManager.Instance.SaveUserInfo()")
        self.assertLess(capture, save_user)
        self.assertNotIn("for (int i = 0; i < slotList.Count; i++)", save)

        load = method_body(self.seed_bank, "public void LoadLastCard(")
        self.assertIn("LV.Instance == null || LastSelectCard == null", load)
        self.assertIn("SeedBankSelectionPersistenceService.Restore(", load)
        self.assertIn("GetPlantNc(plantType)?.ClickThis(false)", load)
        self.assertIn("GetZombieNc(zombieType)?.ClickThis(false)", load)
        self.assertNotIn("for (int i = 0; i < LastSelectCard.Count; i++)", load)

    def test_editor_audit_exercises_capture_and_all_bank_restore_modes(self):
        self.assertIn("SeedBankSelectionPersistenceMigration.ValidateCurrentProject()", self.editor_runner)
        for expected in (
            "SeedBankSelectionPersistenceService.Capture(cards, saved)",
            "SeedBankType.SunBank",
            "SeedBankType.MoonBank",
            "SeedBankType.SunAndMoonBank",
            "PlantType.Imitater",
            "ZombieType.BucketZombie",
            "Selected-card capture did not preserve order",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, self.editor_migration)


if __name__ == "__main__":
    unittest.main()
