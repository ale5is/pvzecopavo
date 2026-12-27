import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def block_body(source, signature):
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
    raise AssertionError(f"Unclosed block: {signature}")


class SeedBankCardSelectionServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = read("Assets/Scripts/01_Gameplay/SeedBankCardSelectionService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT) + read("Assets/Scripts/05_UI/SeedBank.Selection.cs")
        cls.plant_card = read("Assets/Scripts/05_UI/PlantCard.cs")
        cls.editor = read("Assets/Editor/SeedBankCardSelectionServiceMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_service_is_pure_and_uses_only_selection_slot_port(self):
        self.assertIn("public interface ISeedBankCardSelectionSlot", self.service)
        self.assertIn("public static class SeedBankCardSelectionService", self.service)
        for forbidden in ("UnityEngine", "MonoBehaviour", "SeedBank.Instance", "PlantCard", "GameManager.Instance"):
            self.assertNotIn(forbidden, self.service)

    def test_navigation_preserves_guard_inactive_and_wrap_semantics(self):
        body = block_body(self.service, "public static bool TryResolveNavigationIndex<")
        self.assertIn("resolvedIndex = currentIndex", body)
        self.assertIn("!selectorEnabled || isPaused || cards == null || cards.Count == 0", body)
        self.assertIn("if (HasSelected(cards))", body)
        self.assertIn("resolvedIndex = requestedIndex", body)
        self.assertIn("resolvedIndex = cards.Count - 1", body)

    def test_slot_lookups_preserve_order_and_null_semantics(self):
        available = block_body(self.service, "public static int FindFirstAvailableIndex<")
        selected = block_body(self.service, "public static int FindSelectedCardId<")
        by_id = block_body(self.service, "public static int FindIndexByCardId<")
        has_selected = block_body(self.service, "public static bool HasSelected<")
        for body in (has_selected, available, selected, by_id):
            self.assertIn("IsSelectionSlotAlive", body)
        self.assertIn("!cards[i].IsChosen", available)
        self.assertIn("for (int i = cards.Count - 1; i >= 0; i--)", selected)
        self.assertIn("card.HasSelectionCard", selected)
        self.assertIn("card.SelectionPlantType == plantType", selected)
        self.assertIn("cards[i].SelectionCardId == cardId", by_id)

    def test_seedbank_uses_service_but_keeps_selector_visuals_and_public_facades(self):
        selector = block_body(self.seed_bank, "private int CurrSelectedId")
        self.assertIn("SeedBankCardSelectionService.TryResolveNavigationIndex", selector)
        self.assertIn("Selector.transform.localScale = Vector3.one", selector)
        self.assertIn("selectedCard.WantPlaceThis()", selector)
        self.assertIn("SeedBankCardSelectionService.FindFirstAvailableIndex(slotList)", block_body(self.seed_bank, "public bool ChooseCard("))
        self.assertIn("SeedBankCardSelectionService.FindSelectedCardId(", block_body(self.seed_bank, "private int GetSelectedCardId("))
        self.assertIn("SeedBankCardSelectionService.FindIndexByCardId(slotList, cardId)", block_body(self.seed_bank, "public void ClearChoose(\n        int cardId"))

    def test_plantcard_adapter_preserves_imitater_ui_card_identity(self):
        self.assertIn("ISeedBankCardSelectionSlot", self.plant_card)
        self.assertIn("bool ISeedBankCardSelectionSlot.IsSelectionSlotAlive => this != null", self.plant_card)
        self.assertIn("bool ISeedBankCardSelectionSlot.IsChosen => isChoosed", self.plant_card)
        self.assertIn("bool ISeedBankCardSelectionSlot.HasSelectionCard => MyPlantCard != null", self.plant_card)
        self.assertIn("SelectionPlantType =>\n        MyPlantCard != null ? MyPlantCard.CardPlantType : PlantType.Nope", self.plant_card)
        self.assertIn("SelectionZombieType =>\n        MyPlantCard != null ? MyPlantCard.CardZombieType : ZombieType.Nope", self.plant_card)

    def test_editor_migration_covers_navigation_and_all_slot_queries(self):
        self.assertIn("SeedBankCardSelectionServiceMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "TryResolveNavigationIndex", "FindFirstAvailableIndex", "FindSelectedCardId",
            "FindIndexByCardId", "reverse-order match semantics", "inactive selection",
        ):
            self.assertIn(marker, self.editor)


if __name__ == "__main__":
    unittest.main()
