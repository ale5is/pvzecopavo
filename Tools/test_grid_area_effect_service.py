#!/usr/bin/env python3
"""Guards grid area-effect extraction from MapManager."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class GridAreaEffectServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/GridAreaEffectService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/GridAreaEffectServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_area_effect_facades(self):
        for call in (
            "GridAreaEffectService.ApplyLight(currMap, Gridpos, x, y, isLight, noCorner, lvl)",
            "GridAreaEffectService.ApplyHeat(currMap, Gridpos, x, y, isAdd)",
            "GridAreaEffectService.ApplyCover(currMap, Gridpos, x, y, isCover, noCorner)",
        ):
            with self.subTest(call=call):
                self.assertIn(call, self.manager)

    def test_service_preserves_counters_bounds_and_corner_exclusion(self):
        self.assertIn("grid.LightNum += level", self.service)
        self.assertIn("grid.LightNum -= level", self.service)
        self.assertIn("grid.HotNum++", self.service)
        self.assertIn("grid.HotNum--", self.service)
        self.assertIn("grid.CoverNum++", self.service)
        self.assertIn("grid.CoverNum--", self.service)
        self.assertIn("point.x == min.x || point.x == maxX", self.service)
        self.assertIn("point.y == min.y || point.y == maxY", self.service)
        self.assertIn("point.x >= min.x && point.x < min.x + width", self.service)

    def test_editor_migration_exercises_all_three_effects(self):
        for marker in ("ApplyLight", "ApplyHeat", "ApplyCover", "DestroyImmediate(mapObject)"):
            self.assertIn(marker, self.migration)
        self.assertIn("GridAreaEffectServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
