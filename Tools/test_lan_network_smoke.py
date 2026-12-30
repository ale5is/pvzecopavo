import pathlib
import unittest
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source

ROOT = pathlib.Path(__file__).resolve().parents[1]

class LanNetworkSmokeUdpTests(unittest.TestCase):
    def test_runtime_uses_direct_udp_and_no_certificate_gate(self):
        client = read_online_network_client_source(ROOT)
        server = read_online_network_server_source(ROOT)
        self.assertIn('RelayConnectionType = "udp"', client)
        self.assertIn('RelayConnectionType = "udp"', server)
        self.assertIn("SetConnectionData(", client)
        self.assertIn("SetConnectionData(", server)
        for source in (client, server):
            self.assertNotIn("LanTransportSecurity", source)
            self.assertNotIn("ValidateEncryptedTransport", source)

    def test_two_player_smoke_keeps_handshake_and_scene_sync_checks(self):
        runner = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs").read_text(encoding="utf-8")
        script = (ROOT / "Tools/Run-LanNetworkSmoke.ps1").read_text(encoding="utf-8")
        self.assertIn("ConnectionEstablished", runner)
        self.assertIn("SCENE_SYNC_REUSE_PASS", runner)
        self.assertIn("--isolation-dir", script)
        self.assertNotIn("New-LanCertificate", script)
        self.assertNotIn("TRANSPORT_SECURITY", script)

if __name__ == "__main__":
    unittest.main()