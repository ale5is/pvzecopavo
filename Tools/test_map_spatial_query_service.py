#!/usr/bin/env python3
"""Guards map spatial-query extraction from MapManager."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapSpatialQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/MapSpatialQueryService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/MapSpatialQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_manager_retains_compatibility_facades(self):
        for call in (
            "MapSpatialQueryService.FindMapAtPosition(mapList, pos)",
            "MapSpatialQueryService.IsPositionInsideMap(map, pos)",
            "MapSpatialQueryService.GetMapIndex(mapList, map)",
            "MapSpatialQueryService.GetNearestMap(mapList, pos)",
            "MapSpatialQueryService.GetMapHighestY(currMap)",
            "MapSpatialQueryService.GetMapPosition(currMap)",
        ):
            with self.subTest(call=call):
                self.assertIn(call, self.manager)

    def test_service_preserves_strict_bounds_and_null_handling(self):
        self.assertIn("position.x > mapPosition.x - halfSize.x", self.service)
        self.assertIn("position.x < mapPosition.x + halfSize.x", self.service)
        self.assertIn("if (maps == null)", self.service)
        self.assertIn("if (map == null)", self.service)
        self.assertIn("sqrMagnitude", self.service)
        self.assertIn("map.transform.position.y + map.MapHalfLengthWidth.y", self.service)
        self.assertIn("return map != null ? (Vector2)map.transform.position : Vector2.zero", self.service)

    def test_editor_migration_checks_runtime_spatial_fixtures(self):
        self.assertIn("new Vector3(14.3f, 0f, 0f)", self.migration)
        self.assertIn("GetMapIndex(maps, outside) == -1", self.migration)
        self.assertIn("GetMapHighestY(null) == -1f", self.migration)
        self.assertIn("GetMapPosition(null) == Vector2.zero", self.migration)
        self.assertIn("MapSpatialQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
