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


class ReconnectSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.reconnect = read("Assets/Scripts/03_Multiplayer/ReConnect.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.editor = read("Assets/Editor/GloveSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_reconnect_cancels_placement_through_the_shared_context(self):
        self.assertIn("[System.NonSerialized] private ISeedBankCardPlacementCancellationContext seedBankPlacementContext", self.reconnect)
        open_init = method_body(self.reconnect, "public void OpenInit(")
        self.assertIn("seedBankPlacementContext.CancelAllCardPlacement(cancelSelection: true)", open_init)
        self.assertIn("SeedBank placement cancellation context is unavailable", open_init)
        self.assertNotIn("SeedBank.Instance", open_init)

    def test_reconnect_binds_and_unbinds_by_identity(self):
        awake = method_body(self.reconnect, "private void Awake()")
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Current", awake)
        self.assertIn("BindSeedBankContext(SeedBankCardPlacementCancellationRegistry.Current)", awake)
        unbind = method_body(self.reconnect, "public void UnbindSeedBankContext(")
        self.assertIn("ReferenceEquals(seedBankPlacementContext, context)", unbind)
        seed_bank_awake = method_body(self.seed_bank, "private void Awake()")
        seed_bank_destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("ReConnect.Instance.BindSeedBankContext(this)", seed_bank_awake)
        self.assertIn("ReConnect.Instance.UnbindSeedBankContext(this)", seed_bank_destroy)
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Register(this)", seed_bank_awake)
        self.assertIn("SeedBankCardPlacementCancellationRegistry.Unregister(this)", seed_bank_destroy)
        self.assertNotIn("SeedBank.Instance", awake)

    def test_editor_migration_covers_both_awake_orders_and_cleanup(self):
        self.assertIn("ReConnect Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before ReConnect Awake", self.editor)
        self.assertIn("ReConnect retained the destroyed SeedBank placement context", self.editor)
        self.assertIn("ReConnect did not unbind the matching SeedBank placement context", self.editor)
        self.assertIn("SeedBankCardPlacementCancellationMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
