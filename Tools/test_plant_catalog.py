#!/usr/bin/env python3
"""Guards plant pool eligibility, prefab mappings and display-name extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PlantCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/00_Core/PlantCatalog.cs").read_text(encoding="utf-8")
        cls.manager = (ASSETS / "Scripts/00_Core/PlantManager.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/PlantCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_catalog_preserves_pool_exclusions_and_mapping_counts(self):
        pool = self.catalog.split("public static List<PlantType> CreateRandomPool", 1)[1].split("public static bool IsZombiePlant", 1)[0]
        for token in ("Enum.GetValues(typeof(PlantType))", "PlantType.Nope", "PlantType.Hepatica", "PlantType.MoonTombStone"):
            self.assertIn(token, pool)
        prefab, names = self.catalog.split("public static GameObject GetPrefab", 1)[1].split("public static string GetName", 1)
        self.assertEqual(62, len(re.findall(r"PlantType\.\w+\s*=>", prefab)))
        self.assertEqual(62, len(re.findall(r"case\s+PlantType\.\w+\s*:", names)))

    def test_plant_manager_keeps_compatibility_facades(self):
        self.assertIn("AllType.AddRange(PlantCatalog.CreateRandomPool());", self.manager)
        self.assertIn("return PlantCatalog.IsZombiePlant(type);", self.manager)
        self.assertIn("return PlantCatalog.GetPrefab(GameManager.Instance.GameConf, type);", self.manager)
        self.assertIn("return PlantCatalog.GetName(plantType);", self.manager)

    def test_editor_migration_checks_mappings_and_null_fallbacks(self):
        self.assertIn("prefabEntries == 62", self.migration)
        self.assertIn("nameEntries == 62", self.migration)
        self.assertIn("PlantCatalog.GetPrefab(null, PlantType.SunFlower) == null", self.migration)
        self.assertIn("PlantCatalogMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
