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


class PlantBaseSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plant = read("Assets/Scripts/01_Gameplay/Plants/PlantBase.cs")
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankPlantTransformationContext.cs")
        cls.manager = read("Assets/Scripts/00_Core/PlantManager.cs")
        cls.editor = read("Assets/Editor/PlantManagerSeedBankContextMigration.cs")

    def test_plantbase_has_no_seedbank_singleton_reference(self):
        self.assertNotIn("SeedBank.Instance", self.plant)

    def test_frozen_evolution_uses_the_shared_plant_replacement_service(self):
        frozen = method_body(self.plant, "public void Frozen(")
        self.assertIn("PlantManager.Instance.SeedBankPlantTransformationContext", frozen)
        self.assertIn("PlantPlacementService.TryReplacePlant(", frozen)
        self.assertIn("PlantPlacementService.PlantReplaceResult.NotStarted", frozen)
        self.assertIn("FrozenEvolution", frozen)

    def test_move_to_grid_preserves_client_bypass_and_server_validation(self):
        move = method_body(self.plant, "public void MoveToGrid(")
        self.assertIn("GameManager.Instance.isClient", move)
        self.assertIn("PlantPlacementService.CanPlacePlant(", move)
        self.assertIn("PlantManager.Instance.SeedBankPlantTransformationContext", move)
        self.assertIn("-2", move)
        self.assertIn("PlacePlayer", move)

    def test_transformation_context_is_also_the_placement_service_context(self):
        self.assertIn("ISeedBankPlantTransformationContext : IPlantPlacementContext", self.contract)
        self.assertIn("ISeedBankPlantTransformationContext SeedBankPlantTransformationContext", self.manager)
        self.assertIn("IPlantPlacementContext).IsAssignableFrom(typeof(ISeedBankPlantTransformationContext))", self.editor)

    def test_manager_exposes_the_bound_context_without_serializing_it(self):
        self.assertIn("[NonSerialized] private ISeedBankPlantTransformationContext seedBankPlantTransformationContext", self.manager)
        self.assertIn("SeedBankPlantTransformationContext =>", self.manager)


if __name__ == "__main__":
    unittest.main()
