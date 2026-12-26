#!/usr/bin/env python3
"""Guards extraction of active/hypnotized zombie collection membership."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieRegistryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ASSETS / "Scripts/00_Core/ZombieManager.cs").read_text(encoding="utf-8")
        cls.service = (ASSETS / "Scripts/00_Core/ZombieRegistryService.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieRegistryServiceMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_list_ownership_and_delegates_mutations(self):
        for marker in (
            "private List<ZombieBase> zombies = new List<ZombieBase>();",
            "private List<ZombieBase> hypnoZombies = new List<ZombieBase>();",
            "ZombieRegistryService.Register(zombies, zombie)",
            "ZombieRegistryService.Remove(zombies, hypnoZombies, zombie)",
            "ZombieRegistryService.ToggleHypno(zombies, hypnoZombies, zombie)",
        ):
            self.assertIn(marker, self.manager)

    def test_service_preserves_membership_order_and_result_states(self):
        for marker in (
            "zombies.Contains(zombie)", "zombies.Add(zombie)",
            "zombie.isHypno", "hypnoZombies.Remove(zombie)",
            "zombies.Remove(zombie)", "hypnoZombies.Contains(zombie)",
            "RemovalResult.RemovedActive", "RemovalResult.RemovedHypnotized",
            "HypnoResult.MovedToHypno", "HypnoResult.RestoredToActive",
        ):
            self.assertIn(marker, self.service)

    def test_editor_migration_checks_duplicates_order_and_transfers(self):
        for marker in ("Register(active, first)", "active[0] == first", "MovedToHypno",
                       "RemovedHypnotized", "RestoredToActive"):
            self.assertIn(marker, self.migration)
        self.assertIn("ZombieRegistryServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
