#!/usr/bin/env python3
"""Guards host/client portal grid query extraction."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PortalGridQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/PortalGridQueryService.cs").read_text(encoding="utf-8")
        cls.controller = (ASSETS / "Scripts/01_Gameplay/World/PortalController.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/PortalGridQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_portal_controller_keeps_host_client_orchestration(self):
        self.assertIn("PortalGridQueryService.GetAvailableHostGrids(MapManager.Instance.mapList)", self.controller)
        self.assertIn("PortalGridQueryService.GetUniqueClientGrids(spawn.Pos, MapManager.Instance.GetGridByWorldPos)", self.controller)
        self.assertIn("portal.InitThis(grid, this)", self.controller)

    def test_service_preserves_host_and_client_filters(self):
        self.assertIn("grid.Point.x >= 3 && !grid.isWaterGrid", self.service)
        self.assertIn("float.IsNaN(position.x) || float.IsInfinity(position.x)", self.service)
        self.assertIn("grid == null || grid.isWaterGrid || !occupiedGrids.Add(grid)", self.service)
        self.assertIn("yield return grid", self.service)

    def test_editor_migration_checks_order_and_laziness(self):
        for marker in ("hostCandidates[0]", "clientCandidates[1]", "resolveCount == 1", "resolveCount == 2"):
            self.assertIn(marker, self.migration)
        self.assertIn("PortalGridQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
