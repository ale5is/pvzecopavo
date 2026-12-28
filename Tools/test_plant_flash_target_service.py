#!/usr/bin/env python3
"""Guards map-wide plant flash target extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PlantFlashTargetServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/PlantFlashTargetService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/PlantFlashTargetServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_start_stop_flash_facades(self):
        self.assertIn("PlantFlashTargetService.GetTargets(mapList, plantType, startingFlash: true)", self.manager)
        self.assertIn("PlantFlashTargetService.GetTargets(mapList, plantType, startingFlash: false)", self.manager)

    def test_service_preserves_parent_carried_and_hypno_rules(self):
        self.assertIn("!plant.isHypno && plant.GetPlantType() == plantType", self.service)
        self.assertIn("!plant.CarryPlant.isHypno", self.service)
        self.assertIn("plant.GetPlantType() == plantType", self.service)
        self.assertIn("plant.CarryPlant.GetPlantType() == plantType", self.service)
        self.assertIn("targets.Add(plant.CarryPlant)", self.service)

    def test_editor_migration_exercises_target_order_and_nulls(self):
        for marker in ("parentA", "carryB", "parentC", "GetTargets(null", "DestroyImmediate(mapObject)"):
            self.assertIn(marker, self.migration)
        self.assertIn("PlantFlashTargetServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
