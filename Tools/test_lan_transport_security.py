#!/usr/bin/env python3
"""Guard fail-closed DTLS configuration for direct LAN and secure Relay."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SECURITY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/LanTransportSecurity.cs"
CLIENT = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
GENERATOR = ROOT / "Tools/New-LanCertificate.ps1"
MANIFEST = ROOT / "Packages/manifest.json"
LOCK = ROOT / "Packages/packages-lock.json"


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class LanTransportSecurityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.security = SECURITY.read_text(encoding="utf-8")
        cls.client = CLIENT.read_text(encoding="utf-8")
        cls.server = SERVER.read_text(encoding="utf-8")
        cls.generator = GENERATOR.read_text(encoding="utf-8")
        cls.manifest = MANIFEST.read_text(encoding="utf-8")
        cls.lock = LOCK.read_text(encoding="utf-8")

    def test_project_uses_transport_2_1_for_dtls_api(self):
        self.assertIn('"com.unity.transport": "2.1.0"', self.manifest)
        transport_section = self.lock[self.lock.index('"com.unity.transport": {'):]
        self.assertIn('"version": "2.1.0"', transport_section)

    def test_direct_host_requires_certificate_and_private_key_before_enabling_encryption(self):
        body = method_body(self.security, "public static bool TryConfigureDirectHost(\n        UnityTransport transport,\n        string securityDirectory,")
        self.assertIn("ServerCertificateFileName", body)
        self.assertIn("ServerPrivateKeyFileName", body)
        self.assertIn("SetServerSecrets(certificate, privateKey)", body)
        self.assertIn("transport.UseEncryption = true", body)
        self.assertIn("return false", body)

    def test_direct_client_pins_certificate_and_expected_common_name(self):
        body = method_body(self.security, "public static bool TryConfigureDirectClient(\n        UnityTransport transport,\n        string securityDirectory,")
        self.assertIn("SetClientSecrets(ServerCommonName, certificate)", body)
        self.assertIn("transport.UseEncryption = true", body)
        self.assertIn("ServerCommonName = \"pavo-lan-host\"", self.security)

    def test_pem_inputs_are_bounded_and_reparse_points_are_rejected(self):
        body = method_body(self.security, "private static bool TryReadPem(")
        self.assertIn("FileAttributes.ReparsePoint", body)
        self.assertIn("Length > 65536", body)
        self.assertIn("Directory.Exists", body)

    def test_relay_also_enables_utp_encryption_for_dtls_relay_server_data(self):
        body = method_body(self.security, "public static void ConfigureRelay(")
        self.assertIn("transport.UseEncryption = true", body)
        self.assertIn('RelayConnectionType = "dtls"', self.client)
        self.assertIn('RelayConnectionType = "dtls"', self.server)
        client_relay = method_body(self.client, "public async System.Threading.Tasks.Task<bool> JoinRelayGame(")
        server_relay = method_body(self.server, "public async System.Threading.Tasks.Task<string> StartRelayServer(")
        self.assertLess(client_relay.index("ConfigureRelay(transport)"), client_relay.index("SetRelayServerData("))
        self.assertLess(server_relay.index("ConfigureRelay(transport)"), server_relay.index("SetRelayServerData("))

    def test_actual_network_manager_transport_must_remain_encrypted(self):
        validator = method_body(self.security, "public static bool TryValidateConfiguredTransport(")
        self.assertIn("manager.NetworkConfig.NetworkTransport", validator)
        self.assertIn("ReferenceEquals", validator)
        self.assertIn("!transport.UseEncryption", validator)
        self.assertIn("TryValidateConfiguredTransport(manager, transport", self.server)
        self.assertIn('ValidateEncryptedTransport(manager, transport, "host-prestart")', self.server)
        self.assertIn('ValidateEncryptedTransport(manager, transport, "host-poststart")', self.server)
        self.assertIn('ValidateEncryptedTransport(manager, transport, "relay-host-prestart")', self.server)
        self.assertIn('ValidateEncryptedTransport(manager, transport, "relay-host-poststart")', self.server)
        self.assertIn('ValidateEncryptedTransport(manager, transport, "client-prestart")', self.client)
        self.assertIn('"client-poststart"', self.client)
        self.assertIn('"relay-client-prestart"', self.client)
        self.assertIn('"relay-client-poststart"', self.client)

    def test_direct_host_and_client_fail_closed_before_network_start(self):
        host = method_body(
            self.server,
            "public System.Threading.Tasks.Task<bool> StartLocalServer(\n        IPAddress ip,\n        int port,\n        string password,\n        string securityDirectory,\n        bool enableDiscovery)")
        client = method_body(
            self.client,
            "private bool ConfigureTransport(\n        IPAddress ip,\n        int port,\n        string securityDirectory)")
        self.assertLess(host.index("TryConfigureDirectHost"), host.index("manager.StartHost()"))
        self.assertLess(client.index("TryConfigureDirectClient"), client.index("transport.SetConnectionData("))
        self.assertIn("LAN rechazado", host)
        self.assertIn("LAN rechazado", client)

    def test_certificate_generator_keeps_private_key_host_only_and_pins_server_identity(self):
        self.assertIn("RSA]::Create(3072)", self.generator)
        self.assertIn("CN=pavo-lan-host", self.generator)
        self.assertIn("AddDnsName('pavo-lan-host')", self.generator)
        self.assertIn("ExportPkcs8PrivateKeyPem()", self.generator)
        self.assertIn("icacls.exe", self.generator)
        self.assertIn("Never copy lan-server-key.pem off the host", self.generator)


if __name__ == "__main__":
    unittest.main()
