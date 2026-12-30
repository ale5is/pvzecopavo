import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from player_manager_source import read_player_manager_source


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


class ZombieManagerSeedBankCardInventoryContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.zombies = (
            read("Assets/Scripts/00_Core/ZombieManager.cs")
            + read("Assets/Scripts/00_Core/ZombieManager.Lifecycle.cs")
        )
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.player_manager = read_player_manager_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardInventoryContext.cs")

    def test_izombie_completion_uses_the_bound_card_inventory_context(self):
        check = method_body(self.zombies, "private void CheckAllZombieDeadForLV(")
        self.assertNotIn("SeedBank.Instance", check)
        self.assertIn("PlayerManager.Instance.SeedBankCardInventoryContext.AllNoSunPlace()", check)
        self.assertIn("PlayerManager.Instance.SeedBankCardInventoryContext != null", check)

    def test_seedbank_card_inventory_context_exposes_the_existing_availability_rule(self):
        self.assertIn("bool AllNoSunPlace()", self.contract)
        self.assertIn("ISeedBankCardInventoryContext.AllNoSunPlace() => AllNoSunPlace()", self.seed_bank)
        self.assertIn("ISeedBankCardInventoryContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("{", 1)[0])

    def test_player_manager_binds_and_unbinds_the_inventory_context(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("PlayerManager.Instance.BindSeedBankCardInventoryContext(this)", awake)
        self.assertIn("PlayerManager.Instance.UnbindSeedBankCardInventoryContext(this)", destroy)
        self.assertIn("public ISeedBankCardInventoryContext SeedBankCardInventoryContext", self.player_manager)


if __name__ == "__main__":
    unittest.main()
