#!/usr/bin/env python3
"""Guards lazy Vase Breaker placement extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class VaseBreakerPlacementServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/01_Gameplay/World/VaseBreakerPlacementService.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/VaseBreakerPlacementServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_grid_resolution_and_vase_side_effects(self):
        self.assertIn("VaseBreakerPlacementService.BuildPlan(sourceVases)", self.manager)
        self.assertIn("GetThisGrid(map, placement.PlaceX, placement.RowIndex)", self.manager)
        self.assertIn("LvItemManager.Instance.CreateVase(thisGrid, placement.VaseType)", self.manager)
        self.assertIn("VaseBreakerPlacementService.GetRandomTypeTargets(list, LV.Instance.PlantVaseNum)", self.manager)
        self.assertIn("VaseBreakerPlacementService.GetRandomTypeTargets(list2, LV.Instance.ZombieVaseNum)", self.manager)

    def test_service_preserves_lazy_shuffle_and_row_column_mapping(self):
        self.assertIn("rows.Shuffle()", self.service)
        self.assertIn("columns.Shuffle()", self.service)
        self.assertIn("yield return new Placement(rowIndex, columns[i], row[i])", self.service)
        self.assertIn("i >= columns.Count", self.service)
        self.assertIn("vases.Shuffle()", self.service)
        self.assertIn("yield return vases[i]", self.service)

    def test_editor_migration_compares_seeded_legacy_sequence(self):
        self.assertIn("BuildLegacyPlan(source)", self.migration)
        self.assertIn("UnityEngine.Random.InitState(seed)", self.migration)
        self.assertIn("ReferenceEquals(actual[i].VaseType, expected[i].VaseType)", self.migration)
        self.assertIn("VaseBreakerPlacementServiceMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GetRandomTypeTargets(sourceVases, 2)", self.migration)
        self.assertIn("GetRandomTypeTargets(sourceVases, 0)", self.migration)


if __name__ == "__main__":
    unittest.main()
