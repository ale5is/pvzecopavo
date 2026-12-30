#!/usr/bin/env python3
"""Guards extraction of spatial queries from ZombieManager."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieSpatialQueryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ASSETS / "Scripts/00_Core/ZombieManager.cs").read_text(encoding="utf-8")
        cls.partial = (ASSETS / "Scripts/00_Core/ZombieManager.SpatialQueries.cs").read_text(encoding="utf-8")
        cls.manager = cls.main + cls.partial
        cls.service = (ASSETS / "Scripts/00_Core/ZombieSpatialQueryService.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieSpatialQueryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_collections_and_public_facades(self):
        self.assertIn("public partial class ZombieManager : MonoBehaviour", self.main)
        self.assertIn("public partial class ZombieManager", self.partial)
        for marker in (
            "private List<ZombieBase> zombies = new List<ZombieBase>();",
            "private List<ZombieBase> hypnoZombies = new List<ZombieBase>();",
            "ZombieSpatialQueryService.GetLastZombieByLine(",
            "ZombieSpatialQueryService.GetZombieByLineMinDistance(",
            "ZombieSpatialQueryService.GetZombieByLineMinDisCanNoCollGet(",
            "ZombieSpatialQueryService.GetZombieByLineMinDisNoDir(",
            "ZombieSpatialQueryService.GetZombiesByLine(",
            "ZombieSpatialQueryService.GetZombies(",
            "ZombieSpatialQueryService.GetAllZombies(",
        ):
            self.assertIn(marker, self.manager)
        for name, count in (("GetLastZombieByLine", 1), ("GetZombieByLineMinDistance", 1),
                            ("GetZombieByLineMinDisCanNoCollGet", 1), ("GetZombieByLineMinDisNoDir", 1),
                            ("GetZombiesByLine", 3), ("GetZombies", 1), ("GetAllZombies", 1)):
            self.assertEqual(count, len(re.findall(rf"(?m)^\s*public\s+[^\n]*\b{name}\s*\(", self.partial)), name)

    def test_query_service_owns_all_spatial_predicates_without_singletons(self):
        self.assertNotIn("ZombieManager.Instance", self.service)
        self.assertNotIn("MapManager.Instance", self.service)
        for marker in (
            "zombie.GetCurrentMap()", "zombie.ContainLine(lineNum)",
            "zombie.collider2d.enabled", "zombie.CanNoCollGet", "zombie.Hp > 0",
            "sqrDistance >= maxSqrDistance", "sqrDistance < minSqrDistance",
            "Mathf.Abs(targetPos.x - zombie.transform.position.x) < distance",
            "if (distance <= 0f)",
        ):
            self.assertIn(marker, self.service)

    def test_editor_migration_checks_collection_ownership_and_empty_boundaries(self):
        for marker in ("GetLastZombieByLine(zombies", "GetZombieByLineMinDistance(zombies",
                       "GetZombies(zombies", "GetAllZombies(zombies", "typeof(ZombieManager).GetMethod"):
            self.assertIn(marker, self.migration)
        self.assertIn("ZombieSpatialQueryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
