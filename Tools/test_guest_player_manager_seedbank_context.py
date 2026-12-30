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


class GuestPlayerManagerSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (
            read("Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.cs")
            + read("Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.Placement.cs")
        )
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/IGuestPlayerSeedBankContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/GuestPlayerSeedBankContextRegistry.cs")
        cls.editor = read("Assets/Editor/GuestPlayerManagerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_manager_context_is_runtime_only_and_resolved_from_registry(self):
        self.assertIn("[NonSerialized] private IGuestPlayerSeedBankContext seedBankContext", self.manager)
        awake = method_body(self.manager, "private void Awake()")
        self.assertIn("BindExistingSeedBankContext()", awake)
        binding = method_body(self.manager, "private void BindExistingSeedBankContext()")
        self.assertIn("BindSeedBankContext(GuestPlayerSeedBankContextRegistry.Current)", binding)
        self.assertNotIn("SeedBank.Instance", self.manager)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_guest_plant_placement_preserves_validation_confirmation_and_belt_cleanup(self):
        place = method_body(self.manager, "private void PlaceGuestPlant(")
        self.assertIn("seedBankContext.CheckPlant(", place)
        self.assertIn("seedBankContext.PlantConfirm(", place)
        self.assertIn("seedBankContext.RemoveDropCard(", place)
        self.assertIn("? card.NeedSun", place)
        self.assertIn(": -1", place)
        self.assertIn("card.isImitater", place)
        self.assertIn("? 2", place)
        self.assertNotIn("SeedBank.Instance", place)

    def test_run_guard_and_auto_assignment_use_the_injected_context(self):
        should_run = method_body(self.manager, "private bool ShouldRun()")
        update = method_body(self.manager, "private void Update()")
        self.assertIn("seedBankContext == null", should_run)
        self.assertIn("seedBankContext = null", method_body(self.manager, "private void OnDestroy()"))
        self.assertIn("seedBankContext.SlotCards", update)
        self.assertNotIn("SeedBank.Instance", should_run + update)

    def test_seedbank_binds_and_unbinds_manager_by_identity(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("GuestPlayerManager.Instance.BindSeedBankContext(this)", awake)
        self.assertIn("GuestPlayerManager.Instance.UnbindSeedBankContext(this)", destroy)
        self.assertIn("GuestPlayerSeedBankContextRegistry.Register(this)", awake)
        self.assertIn("GuestPlayerSeedBankContextRegistry.Unregister(this)", destroy)
        unbind = method_body(self.manager, "public void UnbindSeedBankContext(")
        self.assertIn("ReferenceEquals(seedBankContext, context)", unbind)

    def test_editor_migration_checks_both_orders_and_destroy_cleanup(self):
        self.assertIn("GuestPlayerManagerSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GuestPlayerManager composition before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before GuestPlayerManager composition", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)
        self.assertIn("GuestPlayerSeedBankContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
