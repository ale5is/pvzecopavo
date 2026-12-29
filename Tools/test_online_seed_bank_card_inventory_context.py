import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from player_manager_source import read_player_manager_source
from online_seed_bank_source import read_online_seed_bank_source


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


class OnlineSeedBankCardInventoryContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.online_seed_bank = read_online_seed_bank_source(ROOT)
        cls.player_manager = read_player_manager_source(ROOT)
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardInventoryContext.cs")
        cls.editor = read("Assets/Editor/PlayerManagerSeedBankPresentationMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_online_seed_bank_uses_player_manager_inventory_context(self):
        self.assertNotIn("SeedBank.Instance", self.online_seed_bank)
        self.assertIn("PlayerManager.Instance.SeedBankCardInventoryContext.AddCard(", self.online_seed_bank)
        self.assertIn("card.CardPlantType", self.online_seed_bank)
        self.assertIn("card.CardZombieType", self.online_seed_bank)
        self.assertIn("card.currTimeForCd", self.online_seed_bank)
        self.assertIn("CanUnChoose: true", self.online_seed_bank)
        self.assertIn("canAddSlot: true", self.online_seed_bank)

    def test_seedbank_implements_the_existing_add_card_operation(self):
        self.assertIn("ISeedBankCardInventoryContext", self.seed_bank.splitlines()[5])
        self.assertIn("PlantType type,\n        ZombieType type1,\n        float CurrCd,\n        bool CanUnChoose,\n        bool canAddSlot)", self.seed_bank)
        self.assertIn("void AddCard(", self.contract)

    def test_player_manager_binds_and_unbinds_inventory_context_by_identity(self):
        self.assertIn("[System.NonSerialized] private ISeedBankCardInventoryContext seedBankCardInventoryContext", self.player_manager)
        self.assertIn("SeedBankCardInventoryContext =>", self.player_manager)
        bind = method_body(self.player_manager, "public void BindSeedBankCardInventoryContext(")
        unbind = method_body(self.player_manager, "public void UnbindSeedBankCardInventoryContext(")
        self.assertIn("seedBankCardInventoryContext = context", bind)
        self.assertIn("ReferenceEquals(seedBankCardInventoryContext, context)", unbind)

    def test_both_awake_orders_and_cleanup_are_covered_by_editor_migration(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("PlayerManager.Instance.BindSeedBankCardInventoryContext(this)", awake)
        self.assertIn("PlayerManager.Instance.UnbindSeedBankCardInventoryContext(this)", destroy)
        self.assertIn("PlayerManagerSeedBankPresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PlayerManager Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before PlayerManager Awake", self.editor)
        self.assertIn("AssertBoundCardInventoryContext", self.editor)


if __name__ == "__main__":
    unittest.main()
