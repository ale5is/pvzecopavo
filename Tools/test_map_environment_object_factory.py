#!/usr/bin/env python3
"""Guards map-owned grave-stone and crater prefab factory extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapEnvironmentObjectFactoryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = read_map_manager_source(ROOT)
        cls.factory = (ASSETS / "Scripts/01_Gameplay/World/MapEnvironmentObjectFactory.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapEnvironmentObjectFactoryMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_public_factories_as_compatibility_facades(self):
        self.assertIn("MapEnvironmentObjectFactory.CreateGraveStone(prefab, grid, map)", self.manager)
        self.assertIn("MapEnvironmentObjectFactory.CreateCrater(GameManager.Instance.GameConf.Crater, grid)", self.manager)

    def test_factory_preserves_initialization_and_parenting_order(self):
        self.assertLess(self.factory.index("graveStone.CreateInit(grid)"),
                        self.factory.index("graveStone.transform.SetParent(ownerMap.transform)"))
        self.assertLess(self.factory.index("instance.transform.position = grid.Position + new Vector2(0f, -0.3f)"),
                        self.factory.index("crater.CreateInit(grid.isWaterGrid, grid)"))
        self.assertIn("Object.Destroy(instance)", self.factory)

    def test_editor_migration_is_registered_and_checks_contract(self):
        self.assertIn("CreateGraveStone(null, null, null)", self.migration)
        self.assertIn("CreateCrater(null, null)", self.migration)
        self.assertIn("MapEnvironmentObjectFactoryMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
