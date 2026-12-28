#!/usr/bin/env python3
"""Guards environmental grid-selection extraction from MapManager."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class GridEnvironmentQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/GridEnvironmentQueryService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/GridEnvironmentQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_environment_query_facades(self):
        for call in (
            "GridEnvironmentQueryService.GetRandomWaterGrid(mapList)",
            "GridEnvironmentQueryService.GetRandomWaterGrid(currMap)",
            "GridEnvironmentQueryService.GetRandomNonWaterLine(currMap, moveOnIce)",
            "GridEnvironmentQueryService.GetRandomGridWithPlant(currMap)",
            "GridEnvironmentQueryService.GetRandomIceAffectedGrid(currMap, pos)",
        ):
            with self.subTest(call=call):
                self.assertIn(call, self.manager)

    def test_service_preserves_water_ice_and_plant_selection_rules(self):
        self.assertIn("grid.isWaterGrid", self.service)
        self.assertIn("if (moveOnIce && grid.IsIce)", self.service)
        self.assertIn("waterLines.Contains(grid.Point.y)", self.service)
        self.assertIn("grid.CurrPlantBase != null", self.service)
        self.assertIn("grid.IceRoadNum > 0 || grid.SnowLvl > 0 || grid.IsIce", self.service)
        self.assertIn("GridSelectionService.GetFarthestGrid", self.service)
        self.assertIn("GridSpatialQueryService.GetColumnGrids", self.service)

    def test_editor_migration_exercises_environment_selection(self):
        for marker in ("GetRandomWaterGrid", "GetRandomNonWaterLine", "GetRandomGridWithPlant", "GetRandomIceAffectedGrid"):
            self.assertIn(marker, self.migration)
        self.assertIn("GridEnvironmentQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
