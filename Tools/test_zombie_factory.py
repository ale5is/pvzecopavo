#!/usr/bin/env python3
"""Guards extraction of pooled zombie construction from ZombieManager."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieFactoryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (
            (ASSETS / "Scripts/00_Core/ZombieManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/ZombieManager.Spawning.cs").read_text(encoding="utf-8")
        )
        cls.factory = (ASSETS / "Scripts/00_Core/ZombieFactory.cs").read_text(encoding="utf-8")
        cls.catalog = (ASSETS / "Scripts/00_Core/ZombieCatalog.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieFactoryMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_summon_facade_and_passes_dependencies(self):
        self.assertIn("return ZombieFactory.Create(", self.manager)
        for marker in ("GameManager.Instance,", "LVManager.Instance,", "MapManager.Instance,", "PoolManager.Instance,", "RuntimeObjectsRoot,"):
            self.assertIn(marker, self.manager)
        self.assertNotIn("GetPooledComponent<", self.manager)
        self.assertEqual(self.manager.count("ZombieFactory.CreateFromPrefab(PoolManager.Instance, prefab)"), 2)

    def test_factory_owns_variants_and_uses_catalog_without_singletons(self):
        self.assertIn("ZombieCatalog.GetPrefab(gameManager.GameConf, Type)", self.factory)
        self.assertIn("ZombieCatalog.GetComponentType(Type)", self.factory)
        self.assertNotIn("GameManager.Instance", self.factory)
        self.assertNotIn("LVManager.Instance", self.factory)
        self.assertNotIn("MapManager.Instance", self.factory)
        self.assertNotIn("PoolManager.Instance", self.factory)
        self.assertGreaterEqual(len(re.findall(r"case ZombieType\.", self.factory)), 80)
        for marker in (
            "NormalZombieType.FlagCone", "BobsledType.HelmetAndSled", "SwampGargantuarType.BlueeyeNoCrocodile",
            "mapManager.GetWaterGrid(mapPos)", "zombieBase.SummonInit()",
            "zombieBase.transform.SetParent(runtimeObjectsRoot)",
            "poolManager.GetRuntimeObj(prefab)",
            "zombieObject.GetComponent<ZombieBase>()",
        ):
            self.assertIn(marker, self.factory)

    def test_factory_preflight_matches_catalog_contract(self):
        self.assertIn("GetComponent(requiredComponent)", self.factory)
        self.assertIn("requiredPrefab == null || requiredComponent == null", self.factory)
        self.assertIn("GetComponentType(ZombieType type)", self.catalog)
        self.assertIn("ZombieFactoryMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("Missing factory dependencies must fail closed", self.migration)


if __name__ == "__main__":
    unittest.main()
