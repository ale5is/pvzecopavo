#!/usr/bin/env python3
"""Guards map-level grave and water zombie spawn candidate extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapZombieSpawnQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/MapZombieSpawnQueryService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.spawn_partial = (ASSETS / "Scripts/01_Gameplay/World/MapManager.ZombieSpawning.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapZombieSpawnQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.partial_migration = (ASSETS / "Editor/MapManagerZombieSpawningPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_grave_and_water_spawn_owners(self):
        self.assertIn("MapZombieSpawnQueryService.GetGraveStoneSpawnRequests(mapList, level.GraveZombie)", self.manager)
        self.assertIn("MapZombieSpawnQueryService.GetWaterSpawnRequests(mapList, level.WaterZombieNum, level.WaterZombie)", self.manager)
        self.assertIn("zombieManager.OutGround", self.manager)
        self.assertIn("public partial class MapManager : MonoBehaviour", self.spawn_partial)
        self.assertIn("AllGraveOutZombie()", self.spawn_partial)
        self.assertIn("AllMapWaterOutZombie()", self.spawn_partial)
        self.assertIn("typeof(MapManager).GetMethod(\"AllGraveOutZombie\"", self.partial_migration)

    def test_service_preserves_candidate_filters_and_order(self):
        self.assertIn("grid.HaveGraveStone", self.service)
        self.assertIn("grid.isNoIceWater && grid.Point.x > 3", self.service)
        self.assertIn("for (int i = 0; i < maps.Count; i++)", self.service)
        self.assertIn("for (int j = 0; j < map.GridList.Count; j++)", self.service)
        self.assertIn("yield return new SpawnRequest(grid, zombieType)", self.service)
        self.assertIn("Random.Range(0, candidates.Count)", self.service)
        self.assertIn("Lazy yield preserves interleaving", self.service)

    def test_editor_migration_checks_grave_and_water_fixtures(self):
        for marker in ("graveGridA", "graveGridB", "waterCandidate", "frozenWater", "GetWaterSpawnCandidates(null)",
                       "expectedGraveRequests", "expectedWaterRequests", "Random.Range(0, 1000)"):
            self.assertIn(marker, self.migration)
        self.assertIn("MapZombieSpawnQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
