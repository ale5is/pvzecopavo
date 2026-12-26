#!/usr/bin/env python3
"""Guards extraction of pooled plant construction from PlantManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PlantFactoryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ASSETS / "Scripts/00_Core/PlantManager.cs").read_text(encoding="utf-8")
        cls.factory = (ASSETS / "Scripts/00_Core/PlantFactory.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/PlantFactoryMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_new_plant_facade(self):
        self.assertIn("public PlantBase GetNewPlant(PlantType type)", self.manager)
        self.assertIn("return PlantFactory.Create(config, PoolManager.Instance, RuntimeObjectsRoot, type)", self.manager)

    def test_factory_owns_catalog_pool_and_special_variant_setup(self):
        for marker in (
            "PlantCatalog.GetPrefab(config, type)", "poolManager.GetRuntimeObj(prefab)",
            "GetComponent<PlantBase>()", "wallNut.SetType(type)", "repeater.SetType(type)",
            "component.PlacePlayer = null", "component.transform.SetParent(runtimeObjectsRoot)",
            "component.SetPlantType(type)",
        ):
            self.assertIn(marker, self.factory)
        self.assertNotIn("GameManager.Instance", self.factory)
        self.assertNotIn("PoolManager.Instance", self.factory)

    def test_editor_migration_checks_variant_and_failure_contracts(self):
        self.assertIn("PlantFactoryMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PlantFactory.Create(null, null, null, PlantType.WallNut)", self.migration)
        self.assertIn("PlantFactory.Create(null, null, null, PlantType.Nope)", self.migration)


if __name__ == "__main__":
    unittest.main()
