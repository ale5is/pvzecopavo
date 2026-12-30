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


class SeedBankCooldownServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = source("Assets/Scripts/01_Gameplay/SeedBankCooldownService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT) + source("Assets/Scripts/05_UI/SeedBank.Selection.cs")
        cls.plant_card = read_plant_card_source(ROOT)
        cls.editor_migration = source("Assets/Editor/SeedBankCooldownServiceMigration.cs")
        cls.editor_runner = source("Assets/Editor/ProjectAuditRunner.cs")

    def test_cooldown_service_contract_is_independent_of_seedbank_and_plantcard(self):
        self.assertIn("public interface ISeedBankCooldownCard", self.service)
        self.assertIn("public static class SeedBankCooldownService", self.service)
        self.assertNotIn("SeedBank.Instance", self.service)
        self.assertNotIn("PlantCard", self.service)
        for member in ("CooldownCardId", "CooldownPlantType", "RemainingCooldown", "CanPlace"):
            self.assertIn(member, self.service)

    def test_client_authority_guard_precedes_card_iteration_and_mutation(self):
        body = method_body(self.service, "public static bool ClearCooldown(")
        guard = body.index("if (isClient || cards == null)")
        loop = body.index("for (int i = 0; i < cards.Count; i++)")
        mutation = body.index("card.RemainingCooldown = 0f")
        self.assertLess(guard, loop)
        self.assertLess(loop, mutation)

    def test_authoritative_clear_targets_first_ready_matching_type_and_publishes_after_reset(self):
        body = method_body(self.service, "public static bool ClearCooldown(")
        self.assertIn("card.CooldownPlantType != plantType", body)
        self.assertIn("card.RemainingCooldown <= 0f", body)
        mutation = body.index("card.RemainingCooldown = 0f")
        publish = body.index("publishAuthoritativeReset?.Invoke(card.CooldownCardId)")
        returned = body.index("return true")
        self.assertLess(mutation, publish)
        self.assertLess(publish, returned)

    def test_failed_placement_cooldown_reset_is_card_id_scoped(self):
        body = method_body(self.service, "public static void ClearFailedCooldown(")
        self.assertIn("card.CooldownCardId == cardId", body)
        self.assertIn("card.RemainingCooldown = 0f", body)
        self.assertIn("return;", body)

    def test_bulk_start_and_clear_preserve_distinct_can_place_and_timer_semantics(self):
        start = method_body(self.service, "public static void StartAllCooldowns(")
        clear = method_body(self.service, "public static void ClearAllCooldowns(")
        self.assertIn("cards[i].CanPlace = false", start)
        self.assertNotIn("RemainingCooldown", start)
        self.assertIn("cards[i].RemainingCooldown = 0f", clear)
        self.assertNotIn("CanPlace", clear)

    def test_plantcard_adapts_existing_cooldown_fields_and_canplace_property(self):
        self.assertIn("MonoBehaviour, ISeedBankCooldownCard", self.plant_card)
        self.assertIn("int ISeedBankCooldownCard.CooldownCardId => CardId", self.plant_card)
        self.assertIn("PlantType ISeedBankCooldownCard.CooldownPlantType => CardPlantType", self.plant_card)
        self.assertIn("get => currTimeForCd", self.plant_card)
        self.assertIn("set => currTimeForCd = value", self.plant_card)
        self.assertIn("get => CanPlace", self.plant_card)
        self.assertIn("set => CanPlace = value", self.plant_card)

    def test_seedbank_compatibility_facades_delegate_without_duplicate_loops(self):
        expected = {
            "public void PlantFailClearCD(": "SeedBankCooldownService.ClearFailedCooldown(slotList, cardID)",
            "public bool ClearCD(": "SeedBankCooldownService.ClearCooldown(",
            "public void StartAllCD(": "SeedBankCooldownService.StartAllCooldowns(slotList)",
            "public void ClearAllCD(": "SeedBankCooldownService.ClearAllCooldowns(slotList)",
        }
        for signature, call in expected.items():
            with self.subTest(signature=signature):
                body = method_body(self.seed_bank, signature)
                self.assertIn(call, body)
                self.assertNotIn("for (int i = 0; i < slotList.Count; i++)", body)

    def test_unity_editor_audit_runs_the_service_behavior_contract(self):
        self.assertIn("SeedBankCooldownServiceMigration.ValidateCurrentProject()", self.editor_runner)
        for expected in (
            "SeedBankCooldownService.ClearCooldown(",
            "SeedBankCooldownService.ClearFailedCooldown(cards, 5)",
            "SeedBankCooldownService.StartAllCooldowns(cards)",
            "SeedBankCooldownService.ClearAllCooldowns(cards)",
            "Client cooldown reset was not rejected",
            "Authoritative cooldown reset did not clear and publish",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, self.editor_migration)


if __name__ == "__main__":
    unittest.main()
