#!/usr/bin/env python3
"""Guards map labels and GameConf prefab mapping extraction."""
from pathlib import Path
from map_manager_source import read_map_manager_source
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MapCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/01_Gameplay/World/MapCatalog.cs").read_text(encoding="utf-8")
        cls.manager = read_map_manager_source(ROOT)
        cls.migration = (ASSETS / "Editor/MapCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_catalog_preserves_all_map_label_and_prefab_entries(self):
        series = self.catalog.split("public static string GetSeriesName", 1)[1].split("public static string GetTypeName", 1)[0]
        types = self.catalog.split("public static string GetTypeName", 1)[1].split("public static GameObject GetPrefab", 1)[0]
        prefabs = self.catalog.split("public static GameObject GetPrefab", 1)[1]
        self.assertEqual(3, len(re.findall(r"case\s+MapSeries\.\w+\s*:", series)))
        self.assertEqual(8, len(re.findall(r"case\s+MapType\.\w+\s*:", types)))
        self.assertEqual(8, len(re.findall(r"case\s+MapType\.\w+\s*:", prefabs)))
        self.assertIn("case MapType.Basement:", prefabs)
        self.assertIn("result = config.BackSwamp;", prefabs)

    def test_map_manager_keeps_compatibility_facades_and_missing_config_guard(self):
        self.assertIn("return MapCatalog.GetSeriesName(type);", self.manager)
        self.assertIn("return MapCatalog.GetTypeName(type);", self.manager)
        self.assertIn("return MapCatalog.GetPrefab(GameManager.Instance.GameConf, type);", self.manager)
        self.assertIn("Cannot resolve map prefab because GameManager or GameConf is missing.", self.manager)

    def test_editor_migration_checks_runtime_prefab_and_label_contracts(self):
        self.assertIn("MapCatalog.GetPrefab(config, MapType.Basement) == backSwamp", self.migration)
        self.assertIn("MapCatalog.GetTypeName((MapType)(-1)) == \"\"", self.migration)
        self.assertIn("MapCatalogMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
