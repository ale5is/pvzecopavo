#!/usr/bin/env python3
"""Guards grid-list query extraction from MapManager."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class GridSpatialQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/GridSpatialQueryService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/GridSpatialQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_manager_keeps_grid_query_facades(self):
        for call in (
            "GridSpatialQueryService.FindNearestGrid(map, worldPos)",
            "GridSpatialQueryService.FindNearestGridOnLine(map, worldPos, line)",
            "GridSpatialQueryService.FindGridByCoordinates(map, x, y)",
            "GridSpatialQueryService.GetColumnGrids(map, x)",
            "GridSpatialQueryService.GetLineY(currMap, line)",
            "GridSpatialQueryService.GetUpperGrid(GetCurrMap(grid.Position), grid)",
            "GridSpatialQueryService.GetNextGrid(GetCurrMap(grid.Position), grid, isRight)",
            "GridSpatialQueryService.GetAroundGrid(GetCurrMap(grid.Position), grid, radius)",
            "GridSpatialQueryService.GetLineGrids(GetCurrMap(pos), lineNum)",
            "GridSpatialQueryService.GetGridsAtX(mapList, 0)",
        ):
            with self.subTest(call=call):
                self.assertIn(call, self.manager)

    def test_service_preserves_grid_order_distance_and_bounds(self):
        self.assertIn("99999f * 99999f", self.service)
        self.assertIn("sqrMagnitude", self.service)
        self.assertIn("Mathf.Abs(worldPosition.x - grid.Position.x)", self.service)
        self.assertIn("grid.Point.x == x && grid.Point.y == y", self.service)
        self.assertIn("grid.Point.x == nearestGrid.Point.x", self.service)
        self.assertIn("line >= map.MapGridNum.y", self.service)
        self.assertIn("int nextIndex = index + offset", self.service)
        self.assertIn("coordinates.Contains(candidate.Point)", self.service)
        self.assertIn("grid.Point.y == line", self.service)
        self.assertIn("grid.Point.x == x", self.service)
        self.assertIn("yield return grid", self.service)

    def test_editor_migration_checks_runtime_grid_fixtures(self):
        self.assertIn("new Vector2Int(1, 1)", self.migration)
        self.assertIn("column.Count == 2", self.migration)
        self.assertIn("around.Count == 4", self.migration)
        self.assertIn("GetNextGrid(map, first, true) == second", self.migration)
        self.assertIn("zeroColumn.Count == 2", self.migration)
        self.assertIn("GridSpatialQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
