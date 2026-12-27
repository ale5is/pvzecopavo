"""Guards the plant/zombie placement facade extraction from SeedBank."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
METHODS = (
    "LikeColumnPlace", "CheckPlant", "PlantConfirm", "SetGridInfo",
    "CheckZombie", "ZombieConfirm", "ReplacePlant", "TryReplacePlant",
)


class SeedBankPlacementPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SeedBank.cs").read_text(encoding="utf-8")
        cls.placement = (UI / "SeedBank.Placement.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SeedBankPlacementPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_placement_facade_methods_moved_without_replacing_component(self):
        self.assertIn("public partial class SeedBank : MonoBehaviour", self.main)
        self.assertIn("public partial class SeedBank", self.placement)
        for name in METHODS:
            pattern = rf"(?m)^\s*public\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.placement)), name)

    def test_placement_services_and_context_contracts_are_preserved(self):
        for marker in (
            "PlantPlacementService.CanPlacePlant(", "PlantPlacementService.TryPlacePlant(",
            "PlantPlacementService.ApplyGridInfo(", "ZombiePlacementService.CanPlaceZombie(",
            "ZombiePlacementService.TryPlaceZombie(", "PlantPlacementService.TryReplacePlant(",
            "IPlantPlacementContext.AdvanceOrder()", "IZombiePlacementContext.ResolveZombieCost(",
            "public enum PlantReplaceResult", "OldPlantRemoved",
        ):
            self.assertIn(marker, self.placement)

    def test_compiled_editor_migration_is_registered(self):
        self.assertIn("SeedBankPlacementPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHODS:
            self.assertIn(f'"{name}"', self.migration)


if __name__ == "__main__":
    unittest.main()
