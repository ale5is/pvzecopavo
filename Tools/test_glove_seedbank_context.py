import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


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


class GloveSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.glove = read("Assets/Scripts/05_UI/Glove.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/IGloveSeedBankContext.cs")
        cls.cancellation_contract = read("Assets/Scripts/00_Core/ISeedBankCardPlacementCancellationContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/GloveSeedBankContextRegistry.cs")
        cls.editor = read("Assets/Editor/GloveSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_glove_context_is_nonserialized_and_resolved_from_registry_in_awake(self):
        self.assertIn("[System.NonSerialized] private IGloveSeedBankContext seedBankContext", self.glove)
        awake = method_body(self.glove, "private void Awake()")
        self.assertIn("GloveSeedBankContextRegistry.Current", awake)
        self.assertIn("BindSeedBankContext(GloveSeedBankContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", self.glove)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_glove_cancels_placement_and_validates_both_entity_types_through_context(self):
        setter = method_body(self.glove, "private set")
        update = method_body(self.glove, "private void Update()")
        sync = method_body(self.glove, "public void SynClient(")
        self.assertIn("CancelAllCardPlacement(cancelSelection: true)", setter)
        self.assertIn("seedBankContext.CheckPlant(currPlant, gridPointByMouse, -2, currPlant.PlacePlayer)", update)
        self.assertIn("seedBankContext.CheckPlant(", sync)
        self.assertIn("seedBankContext.CheckZombie(", sync)
        self.assertNotIn("SeedBank.Instance", setter + update + sync)

    def test_contract_contains_only_glove_operations(self):
        self.assertIn("IGloveSeedBankContext : ISeedBankCardPlacementCancellationContext", self.contract)
        self.assertIn("void CancelAllCardPlacement(bool cancelSelection)", self.cancellation_contract)
        self.assertIn("bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName)", self.contract)
        self.assertIn("bool CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName)", self.contract)
        self.assertEqual(2, sum(1 for line in self.contract.splitlines() if line.strip().endswith(";")))

    def test_seedbank_binds_and_unbinds_glove_by_identity(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("Glove.Instance.BindSeedBankContext(this)", awake)
        self.assertIn("Glove.Instance.UnbindSeedBankContext(this)", destroy)
        self.assertIn("GloveSeedBankContextRegistry.Register(this)", awake)
        self.assertIn("GloveSeedBankContextRegistry.Unregister(this)", destroy)
        unbind = method_body(self.glove, "public void UnbindSeedBankContext(")
        self.assertIn("ReferenceEquals(seedBankContext, context)", unbind)

    def test_editor_migration_checks_both_awake_orders_and_cleanup(self):
        self.assertIn("GloveSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("Glove Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before Glove Awake", self.editor)
        self.assertIn("GloveSeedBankContextRegistry.Current", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)


if __name__ == "__main__":
    unittest.main()
