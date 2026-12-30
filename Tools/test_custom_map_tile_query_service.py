#!/usr/bin/env python3
"""Guards extraction of custom-map neighbor tile lookup."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class CustomMapTileQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.map_base = (ASSETS / "Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/CustomMapTileQueryService.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/CustomMapTileQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_map_base_keeps_public_query_facade(self):
        self.assertIn("public List<CustomTile> GetAroundTile(Vector2Int point)", self.map_base)
        self.assertIn("CustomMapTileQueryService.GetAroundTile(tiles, point)", self.map_base)

    def test_service_preserves_order_range_and_capacity(self):
        for marker in (
            "new List<CustomTile>(8)",
            "tile == null || tile.CurrGrid == null",
            "x <= 1 && y <= 1 && (x != 0 || y != 0)",
            "result.Add(tile)",
            "result.Count >= 8",
        ):
            self.assertIn(marker, self.service)

    def test_editor_migration_checks_order_and_eight_tile_cap(self):
        for marker in ("neighborPoints", "ninthNeighbor", "actual.Count == 8", "actual[i] == expected[i]"):
            self.assertIn(marker, self.migration)
        self.assertIn("CustomMapTileQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
