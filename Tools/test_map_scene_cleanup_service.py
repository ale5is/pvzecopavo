#!/usr/bin/env python3
"""Guards ordered MapManager world-scene cleanup extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapSceneCleanupServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = read_map_manager_source(ROOT)
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/MapSceneCleanupService.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MapSceneCleanupServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_null_normalization_and_focus_policy(self):
        self.assertIn("if (iceroads == null) iceroads = new List<Iceroad>()", self.manager)
        self.assertIn("if (puddles == null) puddles = new List<Puddle>()", self.manager)
        self.assertIn("if (mapList == null) mapList = new List<MapBase>()", self.manager)
        self.assertIn("if (portalCs == null) portalCs = new List<PortalController>()", self.manager)
        self.assertIn("if (obstacles == null) obstacles = new List<Obstacle>()", self.manager)
        self.assertIn("MapFocusRegistry.SetFocusedMap(null)", self.manager)
        self.assertIn("MapSceneCleanupService.ResetScene(iceroads, puddles, mapList, portalCs, obstacles)", self.manager)

    def test_service_preserves_snapshot_and_teardown_order(self):
        for marker in (
            "new List<Iceroad>(iceRoads)",
            "new List<Puddle>(puddles)",
            "new List<Obstacle>(obstacles)",
            "iceRoadSnapshot[i].Dead()",
            "puddleSnapshot[i].Destroy()",
            "gridList[j].DesToryGrid()",
            "map.StopAllCoroutines()",
            "Object.Destroy(map.gameObject)",
            "portals.Clear()",
            "obstacleSnapshot[i].DestroyThis()",
        ):
            self.assertIn(marker, self.service)

    def test_editor_migration_exercises_self_removing_registries(self):
        for marker in ("roadDeadField", "puddleDisappearingField", "obstacleRegistry", "DestroyImmediate"):
            self.assertIn(marker, self.migration)
        self.assertIn("MapSceneCleanupServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
