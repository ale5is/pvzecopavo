import unittest
from pathlib import Path
from plantcard_source import read_plant_card_source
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


class SeedBankCardSlotAllocationServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = read("Assets/Scripts/01_Gameplay/SeedBankCardSlotAllocationService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT) + read("Assets/Scripts/05_UI/SeedBank.Selection.cs")
        cls.plant_card = read_plant_card_source(ROOT)
        cls.editor = read("Assets/Editor/SeedBankCardSlotAllocationServiceMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_allocation_service_is_pure_and_uses_slot_availability_port(self):
        self.assertIn("public interface ISeedBankCardSlotAvailability", self.service)
        self.assertIn("public static class SeedBankCardSlotAllocationService", self.service)
        for forbidden in ("UnityEngine", "MonoBehaviour", "PlantCard", "SeedBank.Instance", "Object.Instantiate"):
            self.assertNotIn(forbidden, self.service)

    def test_empty_slot_lookup_preserves_first_match_and_unity_alive_guard(self):
        body = block_body(self.service, "public static int FindFirstEmptySlot<")
        self.assertIn("slots == null", body)
        self.assertIn("T slot = slots[i]", body)
        self.assertIn("slot != null && slot.IsCardSlotAlive && slot.IsCardSlotEmpty", body)
        self.assertIn("return -1", body)

    def test_capacity_rule_preserves_add_permission_and_strict_limit(self):
        body = block_body(self.service, "public static bool CanCreateSlot(")
        self.assertIn("return canAddSlot && currentSlotCount < maxSlotCount", body)

    def test_seedbank_addcard_keeps_mutation_and_instantiation_but_delegates_allocation(self):
        body = block_body(self.seed_bank, "public void AddCard(")
        self.assertIn("LV.Instance.CurrLVType == LVType.PvP", body)
        self.assertIn("SeedBankCardSlotAllocationService.FindFirstEmptySlot(slotList)", body)
        self.assertIn("SeedBankCardSlotAllocationService.CanCreateSlot(canAddSlot, slotList.Count, 15)", body)
        self.assertIn("slot.AddChoose(card)", body)
        self.assertIn("slot.CDTo(CurrCd)", body)
        self.assertIn("Object.Instantiate(GameManager.Instance.GameConf.CardSlot)", body)
        self.assertIn("component.CardId = slotList.Count", body)
        self.assertNotIn("slotList[i].CardPlantType == PlantType.Nope", body)
        self.assertNotIn("slotList.Count < 15", body)

    def test_plantcard_port_preserves_empty_definition_and_destroyed_unity_object(self):
        self.assertIn("ISeedBankCardSlotAvailability", self.plant_card)
        self.assertIn("bool ISeedBankCardSlotAvailability.IsCardSlotAlive => this != null", self.plant_card)
        self.assertIn("CardPlantType == PlantType.Nope && CardZombieType == ZombieType.Nope", self.plant_card)

    def test_editor_migration_covers_null_destroyed_slots_and_capacity_boundaries(self):
        self.assertIn("SeedBankCardSlotAllocationServiceMigration.ValidateCurrentProject()", self.runner)
        for marker in ("deadEmpty", "FindFirstEmptySlot", "CanCreateSlot(true, 14, 15)", "CanCreateSlot(true, 15, 15)", "destroyed/null filtering"):
            self.assertIn(marker, self.editor)


if __name__ == "__main__":
    unittest.main()
