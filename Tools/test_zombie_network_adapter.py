#!/usr/bin/env python3
"""Guards extraction of server-side zombie spawn packet serialization."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ZombieNetworkAdapterTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (
            (ASSETS / "Scripts/00_Core/ZombieManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/ZombieManager.Spawning.cs").read_text(encoding="utf-8")
        )
        cls.adapter = (ASSETS / "Scripts/00_Core/ZombieNetworkAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ZombieNetworkAdapterMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_manager_keeps_server_send_facade(self):
        self.assertIn("private void ServerSendZombie(", self.manager)
        self.assertIn("ZombieNetworkAdapter.SendSpawn(", self.manager)

    def test_adapter_preserves_pvp_and_composite_id_semantics_without_singletons(self):
        for marker in (
            "level.CurrLVType == LVType.PvP", "!pvpSelector.IsSameTeam(zombie.PlacePlayer)",
            "0f - spawn.SpawnPos.x", "for (int i = 0; i < zombie.OnlineIdNum; i++)",
            "spawn.OnlineId = server.ItemId", "zombie.OnlineId = spawn.OnlineId",
            "spawn.SpCode = spawnCode", "server.SpawnZombie(spawn)", "zombie.ServerInitInfo()",
        ):
            self.assertIn(marker, self.adapter)
        for singleton in ("GameManager.Instance", "LV.Instance", "PvPSelector.Instance", "OnlineNetworkServer.Instance"):
            self.assertNotIn(singleton, self.adapter)

    def test_editor_migration_checks_packet_contract_and_context(self):
        self.assertIn("ZombieNetworkAdapterMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("spawn.UpdateLine = updateLine", self.migration)
        self.assertIn("composite zombie ID reservation", self.migration)


if __name__ == "__main__":
    unittest.main()
