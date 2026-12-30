#!/usr/bin/env python3
"""Protect the MapManager zombie-spawn compatibility partial."""

from pathlib import Path
import unittest

from map_manager_source import read_map_manager_source


ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"


class MapManagerZombieSpawningPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = read_map_manager_source(ROOT)
        cls.main = (WORLD / "MapManager.cs").read_text(encoding="utf-8")
        cls.partial = (WORLD / "MapManager.ZombieSpawning.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/MapManagerZombieSpawningPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_both_public_facades_live_only_in_the_same_mapmanager_partial_type(self):
        self.assertIn("public partial class MapManager : MonoBehaviour", self.main)
        self.assertIn("public partial class MapManager : MonoBehaviour", self.partial)
        for method in ("AllGraveOutZombie", "AllMapWaterOutZombie"):
            with self.subTest(method=method):
                self.assertIn(f"public void {method}()", self.partial)
                self.assertNotIn(f"public void {method}()", self.main)
                self.assertIn(method, self.manager)

    def test_grave_and_water_requests_keep_the_existing_query_service_contract(self):
        self.assertIn("MapZombieSpawnQueryService.GetGraveStoneSpawnRequests(mapList, level.GraveZombie)", self.partial)
        self.assertIn("MapZombieSpawnQueryService.GetWaterSpawnRequests(mapList, level.WaterZombieNum, level.WaterZombie)", self.partial)
        self.assertIn("zombieManager.OutGround(", self.partial)
        self.assertIn("needArm: true", self.partial)
        self.assertIn("isHyp: false", self.partial)
        self.assertIn("purple: false", self.partial)

    def test_editor_migration_checks_the_compiled_component_and_is_registered(self):
        self.assertIn("typeof(MapManager).GetMethod(\"AllGraveOutZombie\"", self.migration)
        self.assertIn("typeof(MapManager).GetMethod(\"AllMapWaterOutZombie\"", self.migration)
        self.assertIn("MapManagerZombieSpawningPartialMigration.ValidateCurrentProject();", self.runner)


if __name__ == "__main__":
    unittest.main()
