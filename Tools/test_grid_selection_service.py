#!/usr/bin/env python3
"""Guards random and directional grid selection extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest
ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
class GridSelectionServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        p=ASSETS / "Scripts/01_Gameplay/World/GridSelectionService.cs"
        cls.service=p.read_text(encoding="utf-8") if p.exists() else ""
        cls.manager=read_map_manager_source(ROOT)
        p=ASSETS / "Editor/GridSelectionServiceMigration.cs"
        cls.migration=p.read_text(encoding="utf-8") if p.exists() else ""
        cls.runner=(ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
    def test_map_manager_retains_selection_facades(self):
        for call in ("GridSelectionService.GetFarthestGrid(currMap, worldPos, getLeft, line)", "GridSelectionService.GetRandomGrid(mapList)", "GridSelectionService.GetRandomNoWaterGrid(mapList, outLine)"):
            with self.subTest(call=call): self.assertIn(call, self.manager)
    def test_service_preserves_direction_and_candidate_filters(self):
        for token in ("grid.Position.x < extremeX", "grid.Position.x > extremeX", "grid.Point.x < 0", "grid.Point.x >= outLine", "!grid.isWaterGrid", "Random.Range(0, validMaps.Count)", "Random.Range(0, validGrids.Count)"):
            with self.subTest(token=token): self.assertIn(token, self.service)
    def test_migration_is_in_batch_runner(self):
        self.assertIn("GridSelectionServiceMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("new Vector2Int(0, 0)", self.migration)
if __name__ == "__main__": unittest.main()
