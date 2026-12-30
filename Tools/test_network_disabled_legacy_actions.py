#!/usr/bin/env python3
"""Ensure clients do not emit actions that the authoritative server rejects."""
from pathlib import Path
import unittest
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]


class DisabledLegacyNetworkActionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.client = read_online_network_client_source(ROOT)
        cls.server = read_online_network_server_source(ROOT)
        cls.slot_machine = (ROOT / "Assets/Scripts/05_UI/SlotMachine.cs").read_text(encoding="utf-8")

    def test_client_no_longer_has_legacy_cooldown_or_slot_result_emitters(self):
        self.assertNotIn("public void UpdateCD(", self.client)
        self.assertNotIn("public void SendSlotMBag(", self.client)
        self.assertNotIn("SendMsg(\n            JsonUtility.ToJson(\n                new UpdateCardCD", self.client)

    def test_slot_machine_is_disabled_online_and_has_no_slot_result_network_path(self):
        self.assertIn("if (GameManager.Instance.isOnline)", self.slot_machine)
        self.assertIn("联机模式暂不可用", self.slot_machine)
        self.assertNotIn("ClientSend(", self.slot_machine)
        self.assertNotIn("ClientSyn(SlotMchBag", self.slot_machine)
        legacy_dto = (ROOT / "Assets/Scripts/03_Multiplayer/Messages/SlotMchBag.cs").read_text(encoding="utf-8")
        self.assertIn("Retained as a legacy DTO", legacy_dto)
        self.assertIn("[System.Serializable]", legacy_dto)

    def test_server_keeps_fail_closed_guards_for_legacy_or_forged_packets(self):
        self.assertIn("if (type == 8)", self.server)
        self.assertIn("Rejected client-controlled card cooldown update", self.server)
        self.assertIn("if (type == 14)", self.server)
        self.assertIn("Rejected client-controlled slot machine result", self.server)
        # Type 14 remains a valid server-to-client timetable synchronization.
        self.assertIn("SendJson(1, 14, syn)", self.server)


if __name__ == "__main__":
    unittest.main()
