#!/usr/bin/env python3
"""Guards extraction of zombie weights and display names from ZombieManager."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieCatalogTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = (ASSETS / "Scripts/00_Core/ZombieCatalog.cs").read_text(encoding="utf-8")
        cls.manager = (ASSETS / "Scripts/00_Core/ZombieManager.cs").read_text(encoding="utf-8")
        cls.factory = (ASSETS / "Scripts/00_Core/ZombieFactory.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_catalog_preserves_all_legacy_mapping_entries(self):
        weights, names = self.catalog.split("public static string GetName", 1)
        self.assertEqual(82, len(re.findall(r"ZombieType\.\w+\s*=>", weights)))
        self.assertEqual(90, len(re.findall(r"case\s+ZombieType\.\w+\s*:", names)))
        for token in (
            "ZombieType.NormalZombie => 1", "ZombieType.DoorAndBucket => 6",
            "ZombieType.GargantuarHelmetRedeye => 19", "ZombieType.RoadrollerZombie => 10",
            "ZombieType.SwampGargantuarBlueEye => 15", "_ => 1",
            'case ZombieType.NormalZombie:\n\t\t\tresult = "普通僵尸";',
            'case ZombieType.Crocodile:\n\t\t\tresult = "僵尸鳄鱼";',
            'case ZombieType.RoadrollerZombie:\n\t\t\tresult = "压路机僵尸";',
            'string result = "???";',
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.catalog)

    def test_zombie_manager_keeps_catalog_facades_and_factory_owns_creation_mappings(self):
        self.assertIn("return ZombieCatalog.GetWeight(type);", self.manager)
        self.assertIn("return ZombieCatalog.GetName(zombieType);", self.manager)
        self.assertIn("return ZombieCatalog.IsGargantuar(type);", self.manager)
        self.assertIn("ZombieCatalog.GetComponentType(Type)", self.factory)
        self.assertIn("ZombieCatalog.GetPrefab(gameManager.GameConf, Type)", self.factory)
        self.assertIn("RottenZombieType = ZombieCatalog.CreateRottenPool();", self.manager)
        self.assertIn("public int GetZombieWeight(ZombieType type)", self.manager)
        self.assertIn("public string GetZombieName(ZombieType zombieType)", self.manager)

    def test_editor_migration_checks_exact_counts_and_runtime_fallbacks(self):
        self.assertIn("weightEntries == 82", self.migration)
        self.assertIn("nameEntries == 90", self.migration)
        self.assertIn("ZombieCatalog.GetWeight((ZombieType)(-1)) == 1", self.migration)
        self.assertIn('ZombieCatalog.GetName((ZombieType)(-1)) == "???"', self.migration)
        self.assertIn("ZombieCatalog.IsGargantuar(ZombieType.SwampGargantuarBlueEyeNoCro)", self.migration)
        self.assertIn("ZombieCatalog.CreateRottenPool().SequenceEqual(expectedRottenPool)", self.migration)
        self.assertIn("componentEntries == 86", self.migration)
        self.assertIn("prefabEntries == 86", self.migration)
        self.assertIn("ZombieCatalog.GetPrefab(null, ZombieType.NormalZombie) == null", self.migration)
        self.assertIn("ZombieCatalog.GetComponentType(ZombieType.PvPTarget) == typeof(ZombieBase)", self.migration)
        self.assertIn("ZombieCatalogMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
