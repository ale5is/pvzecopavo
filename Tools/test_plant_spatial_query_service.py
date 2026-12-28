#!/usr/bin/env python3
"""Guards plant/grid spatial query extraction from MapManager."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest
ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
class PlantSpatialQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/PlantSpatialQueryService.cs").read_text(encoding="utf-8") if (ASSETS / "Scripts/01_Gameplay/World/PlantSpatialQueryService.cs").exists() else ""
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/PlantSpatialQueryServiceMigration.cs").read_text(encoding="utf-8") if (ASSETS / "Editor/PlantSpatialQueryServiceMigration.cs").exists() else ""
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
    def test_manager_retains_plant_query_facades(self):
        for call in ("PlantSpatialQueryService.GetMinDistancePlant(currMap, worldPos, line, getHypno)", "PlantSpatialQueryService.GetMinDistancePlant(currMap, worldPos, line, getLeft, getHypno)", "PlantSpatialQueryService.GetLastPlantGrid(currMap, worldPos, line, getLeft, getHyp)", "PlantSpatialQueryService.GetAllPlant(currMap, getHyp)", "PlantSpatialQueryService.GetAroundPlant(currMap, pos, dis, getHyp)", "PlantSpatialQueryService.GetLinePlant(currMap, pos, CurrLine, dis, getHyp)"):
            with self.subTest(call=call): self.assertIn(call, self.manager)
    def test_service_preserves_direction_distance_and_hypno_filters(self):
        for token in ("plant.ZombieCanEat", "plant.isHypno != getHypno", "candidate.Position.x < worldPosition.x", "candidate.Position.x >= worldPosition.x", "sqrMagnitude < maxSqrDistance", "grid.Point.y != line"):
            with self.subTest(token=token): self.assertIn(token, self.service)
    def test_editor_migration_runs_real_grid_fixture(self):
        self.assertIn("new Vector2Int(0, 0)", self.migration)
        self.assertIn("PlantSpatialQueryServiceMigration.ValidateCurrentProject()", self.runner)
if __name__ == "__main__": unittest.main()
