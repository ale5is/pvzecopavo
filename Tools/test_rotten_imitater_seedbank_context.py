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


class RottenImitaterSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rotten = read("Assets/Scripts/01_Gameplay/Plants/RottenImitater.cs")
        cls.manager = read("Assets/Scripts/00_Core/PlantManager.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankPlantTransformationContext.cs")
        cls.editor = read("Assets/Editor/PlantManagerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_rotten_imitater_no_longer_reads_seedbank_singleton(self):
        self.assertNotIn("SeedBank.Instance", self.rotten)
        self.assertIn("PlantManager.Instance.SeedBankPlantTransformationContext", self.rotten)

    def test_plant_transformation_uses_context_checks_and_confirmation(self):
        event = method_body(self.rotten, "public override void SpecialAnimEvent2()")
        self.assertIn("seedBankContext.CheckPlant(plantBase, base.currGrid, -2, PlacePlayer)", event)
        self.assertIn("seedBankContext.PlantConfirm(plantBase, base.currGrid, -2, 0, PlacePlayer)", event)
        self.assertIn("!plantBase.IsZombiePlant", event)
        self.assertIn("Object.Destroy(plantBase.gameObject)", event)

    def test_zombie_transformation_uses_context_checks_and_confirmation(self):
        event = method_body(self.rotten, "public override void SpecialAnimEvent3()")
        self.assertIn("seedBankContext.CheckZombie(zombieType, base.currGrid, -2, PlacePlayer)", event)
        self.assertIn("seedBankContext.ZombieConfirm(zombieType, zombieBase, base.currGrid, -2, PlacePlayer, false)", event)
        self.assertIn("Object.Destroy(zombieBase.gameObject)", event)

    def test_manager_exposes_shared_runtime_context_and_preserves_start_plant_behavior(self):
        self.assertIn("ISeedBankPlantTransformationContext SeedBankPlantTransformationContext", self.manager)
        load = method_body(self.manager, "public void LoadLvStartPlant()")
        self.assertIn("seedBankPlantTransformationContext.CheckPlant(newPlant, thisGrid, -2, null)", load)
        self.assertIn("seedBankPlantTransformationContext.PlantConfirm(newPlant, thisGrid, -2, 3, null)", load)

    def test_seedbank_implements_and_binds_the_transformation_context(self):
        self.assertIn("public partial class SeedBank :", self.seed_bank)
        self.assertIn("IPlantManagerSeedBankContext", self.seed_bank)
        self.assertIn("ISeedBankPlantTransformationContext", (ROOT / "Assets/Scripts/00_Core/IPlantManagerSeedBankContext.cs").read_text(encoding="utf-8"))
        self.assertIn("bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName);", self.contract)
        self.assertIn("bool CheckZombie(ZombieType type, Grid grid, int needMoon, string playerName);", self.contract)
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("BindSeedBankPlantTransformationContext(this)", awake)
        self.assertIn("UnbindSeedBankPlantTransformationContext(this)", destroy)
        self.assertIn("PlantManagerSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PlantManagerSeedBankContextMigration", self.editor)


if __name__ == "__main__":
    unittest.main()
