#!/usr/bin/env python3
"""Guards obstacle registry query extraction from MapManager."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ObstacleQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/ObstacleQueryService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/ObstacleQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_obstacle_query_facades(self):
        self.assertIn("ObstacleQueryService.GetAllOnMap(obstacles, map)", self.manager)
        self.assertIn("ObstacleQueryService.GetWithinDistance(obstacles, pos, dis)", self.manager)

    def test_service_preserves_strict_radius_and_ordered_filtering(self):
        self.assertIn("obstacle.CurrMap == map", self.service)
        self.assertIn("distance <= 0f", self.service)
        self.assertIn("sqrMagnitude < maxSqrDistance", self.service)
        self.assertIn("for (int i = 0; i < obstacles.Count; i++)", self.service)

    def test_editor_migration_checks_runtime_fixtures(self):
        self.assertIn("around.Count == 2", self.migration)
        self.assertIn("ObstacleQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
