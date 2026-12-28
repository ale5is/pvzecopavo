#!/usr/bin/env python3
"""Guards IZombie start-plant placement extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class IZombieMapSetupServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/IZombieMapSetupService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/IZombieMapSetupServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_map_specific_stripe_call(self):
        self.assertIn("IZombieMapSetupService.GetStartPlantStripe(list)", self.manager)
        self.assertIn("IZombieMapSetupService.ApplyZombiePlacementBoundary(map, num)", self.manager)
        self.assertIn("map.SetStripe(num)", self.manager)

    def test_service_preserves_stripe_and_boundary_rules(self):
        self.assertIn("startPlantData[0].Count - 1", self.service)
        self.assertIn("grid.Point.x > stripe", self.service)
        self.assertIn("if (map == null || map.GridList == null)", self.service)

    def test_editor_migration_checks_boundary_and_empty_data(self):
        for marker in ("!boundary.CanPlaceZombie", "allowed.CanPlaceZombie", "GetStartPlantStripe(null)", "DestroyImmediate(mapObject)"):
            self.assertIn(marker, self.migration)
        self.assertIn("IZombieMapSetupServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
