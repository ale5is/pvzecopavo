import unittest
from pathlib import Path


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
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankPlantTransformationContext.cs")
        cls.editor = read("Assets/Editor/PlantManagerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_manager_context_is_runtime_only_and_singleton_is_used_only_for_composition(self):
        self.assertIn("[NonSerialized] private ISeedBankPlantTransformationContext seedBankPlantTransformationContext", self.manager)
        awake = method_body(self.manager, "private void Awake()")
        self.assertIn("BindExistingSeedBankPlantTransformationContext()", awake)
        binding = method_body(self.manager, "private void BindExistingSeedBankPlantTransformationContext()")
        self.assertIn("BindSeedBankPlantTransformationContext(SeedBank.Instance)", binding)
        self.assertEqual(2, self.manager.count("SeedBank.Instance"))
        self.assertNotIn("SeedBank.Instance", self.manager.replace(awake, "").replace(binding, ""))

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
        unbind = method_body(self.manager, "public void UnbindSeedBankPlantTransformationContext(")
        self.assertIn("ReferenceEquals(seedBankPlantTransformationContext, context)", unbind)

    def test_editor_migration_checks_both_initialization_orders_and_cleanup(self):
        self.assertIn("PlantManagerSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PlantManager Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before PlantManager Awake", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)


if __name__ == "__main__":
    unittest.main()
