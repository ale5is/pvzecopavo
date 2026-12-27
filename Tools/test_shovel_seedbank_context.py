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


class ShovelSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.shovel = read("Assets/Scripts/05_UI/Shovel.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.editor = read("Assets/Editor/GloveSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_shovel_cancels_placement_through_a_nonserialized_context(self):
        self.assertIn("[System.NonSerialized] private ISeedBankCardPlacementCancellationContext seedBankPlacementContext", self.shovel)
        setter = method_body(self.shovel, "private set")
        self.assertIn("seedBankPlacementContext.CancelAllCardPlacement(cancelSelection: true)", setter)
        self.assertIn("seedBankPlacementContext == null", setter)
        self.assertNotIn("SeedBank.Instance", setter)

    def test_shovel_binds_and_unbinds_by_identity_in_both_lifecycle_orders(self):
        awake = method_body(self.shovel, "private void Awake()")
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Current", awake)
        self.assertIn("BindSeedBankContext(SeedBankCardPlacementCancellationRegistry.Current)", awake)
        unbind = method_body(self.shovel, "public void UnbindSeedBankContext(")
        self.assertIn("ReferenceEquals(seedBankPlacementContext, context)", unbind)
        seed_bank_awake = method_body(self.seed_bank, "private void Awake()")
        seed_bank_destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("Shovel.Instance.BindSeedBankContext(this)", seed_bank_awake)
        self.assertIn("Shovel.Instance.UnbindSeedBankContext(this)", seed_bank_destroy)
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Register(this)", seed_bank_awake)
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Unregister(this)", seed_bank_destroy)

    def test_editor_migration_exercises_shovel_with_glove_and_seedbank(self):
        self.assertIn("GloveSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("Shovel Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before Shovel Awake", self.editor)
        self.assertIn("Shovel retained the destroyed SeedBank placement context", self.editor)
        self.assertIn("Shovel did not unbind the matching SeedBank placement context", self.editor)
        self.assertIn("SeedBankCardPlacementCancellationMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
