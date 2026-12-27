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


class PlantManagerSeedBankCommandContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = read("Assets/Scripts/00_Core/PlantManager.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankPlantTransformationContext.cs")
        cls.composite = read("Assets/Scripts/00_Core/IPlantManagerSeedBankContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/PlantManagerSeedBankContextRegistry.cs")
        cls.editor = read("Assets/Editor/PlantManagerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_manager_context_is_runtime_only_and_resolved_from_the_composite_registry(self):
        self.assertIn("[NonSerialized] private ISeedBankPlantTransformationContext seedBankPlantTransformationContext", self.manager)
        awake = method_body(self.manager, "private void Awake()")
        self.assertIn("BindExistingSeedBankContexts()", awake)
        binding = method_body(self.manager, "private void BindExistingSeedBankContexts()")
        self.assertIn("IPlantManagerSeedBankContext context = PlantManagerSeedBankContextRegistry.Current", binding)
        self.assertIn("BindSeedBankPlantTransformationContext(context)", binding)
        self.assertIn("BindSeedBankCooldownContext(context)", binding)
        self.assertNotIn("SeedBank.Instance", self.manager)
        self.assertIn("ISeedBankPlantTransformationContext", self.composite)
        self.assertIn("ISeedBankCooldownContext", self.composite)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_start_plant_placement_uses_plant_transformation_context(self):
        load = method_body(self.manager, "public void LoadLvStartPlant()")
        self.assertIn("seedBankPlantTransformationContext == null", load)
        self.assertIn("seedBankPlantTransformationContext.CheckPlant(newPlant, thisGrid, -2, null)", load)
        self.assertIn("seedBankPlantTransformationContext.PlantConfirm(newPlant, thisGrid, -2, 3, null)", load)
        self.assertNotIn("SeedBank.Instance", load)
        self.assertIn("UnityEngine.Object.Destroy(newPlant.gameObject)", load)

    def test_seedbank_binds_and_unbinds_manager_in_both_directions(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("PlantManager.Instance.BindSeedBankPlantTransformationContext(this)", awake)
        self.assertIn("PlantManager.Instance.UnbindSeedBankPlantTransformationContext(this)", destroy)
        self.assertIn("PlantManagerSeedBankContextRegistry.Register(this)", awake)
        self.assertIn("PlantManagerSeedBankContextRegistry.Unregister(this)", destroy)
        unbind = method_body(self.manager, "public void UnbindSeedBankPlantTransformationContext(")
        self.assertIn("ReferenceEquals(seedBankPlantTransformationContext, context)", unbind)

    def test_editor_migration_checks_both_initialization_orders_and_cleanup(self):
        self.assertIn("PlantManagerSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PlantManager Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before PlantManager Awake", self.editor)
        self.assertIn("PlantManagerSeedBankContextRegistry.Current", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)


if __name__ == "__main__":
    unittest.main()
