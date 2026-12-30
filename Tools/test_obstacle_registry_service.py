#!/usr/bin/env python3
"""Guards active-obstacle registry extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ObstacleRegistryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/ObstacleRegistryService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/ObstacleRegistryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_registry_facades(self):
        self.assertIn("obstacles = ObstacleRegistryService.Register(obstacles, obstacle)", self.manager)
        self.assertIn("ObstacleRegistryService.Unregister(obstacles, obstacle)", self.manager)

    def test_service_preserves_null_duplicate_and_order_rules(self):
        self.assertIn("if (obstacle == null)", self.service)
        self.assertIn("if (obstacles == null)", self.service)
        self.assertIn("if (!obstacles.Contains(obstacle))", self.service)
        self.assertIn("obstacles.Add(obstacle)", self.service)
        self.assertIn("obstacles.Remove(obstacle)", self.service)

    def test_editor_migration_checks_registry_lifecycle(self):
        for marker in ("Register(null, null)", "registry.Count == 2", "Unregister(registry, first)", "DestroyImmediate(firstObject)"):
            self.assertIn(marker, self.migration)
        self.assertIn("ObstacleRegistryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
