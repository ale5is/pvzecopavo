"""Protect OnlineNetworkClient NGO/UDP transport methods and local-host loopback."""

import hashlib
from pathlib import Path
import unittest
from online_network_client_source import read_online_network_client_source

ROOT = Path(__file__).resolve().parents[1]
DIRECTORY = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = DIRECTORY / "OnlineNetworkClient.cs"
PARTIAL = DIRECTORY / "OnlineNetworkClient.Transport.cs"
VALIDATOR = ROOT / "Assets/Editor/OnlineNetworkClientTransportPartialMigration.cs"
EXPECTED_HASHES = {
    "RegisterMessageHandler": "d6cc9094877a7383b8c4934d5fa7c7a51297feff469c7d87beb535933217b26a",
    "UnregisterMessageHandler": "fa04f5590cdb582c57634e14a87b1cf44f8696cade68fd739a74bf39022fa395",
    "RegisterNetworkCallbacks": "f04a84125cba0d18257450a7c928b56a3fd17fad3df57538fddb63dd04c5d0a0",
    "UnregisterNetworkCallbacks": "8173e0dff1831b6c7a94102963654723f4c201a5781713146e0d2b7ac241dc31",
    "ConfigureTransport": "0c3132903b5140a91b9a00339735a4246aa967f3f1bcfb9861d5bbe0aded78f9",
    "SendMsg": "7a0b92c45810af4ddfe952b98c5c485a5b61b354edd366c3bdc6d8618fc18dc2",
}


def method_body(source: str, signature: str) -> str:
    start = source.index(signature); opening = source.index("{", start); depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[start:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkClientTransportPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.combined = read_online_network_client_source(ROOT)
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_six_transport_method_bodies_match_the_pre_extraction_source(self):
        for name, expected in EXPECTED_HASHES.items():
            signature = ("private bool " if name == "ConfigureTransport" else "private void ") + name + "("
            with self.subTest(method=name):
                self.assertEqual(expected, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())
                self.assertNotIn(signature, self.main)

    def test_udp_configuration_and_named_message_callback_registration_are_preserved(self):
        configure = method_body(self.partial, "private bool ConfigureTransport(")
        register = method_body(self.partial, "private void RegisterMessageHandler(")
        callbacks = method_body(self.partial, "private void RegisterNetworkCallbacks(")
        self.assertIn("transport.SetConnectionData(", configure)
        self.assertIn("port > ushort.MaxValue", configure)
        self.assertIn("RegisterNamedMessageHandler(", register)
        self.assertIn("ReceiveMessage", register)
        self.assertIn("OnClientConnectedCallback += OnClientConnected", callbacks)
        self.assertIn("OnClientDisconnectCallback += OnClientDisconnect", callbacks)

    def test_sendmsg_keeps_local_host_loopback_and_ngo_handoff(self):
        send = method_body(self.partial, "private void SendMsg(")
        self.assertIn("OnlineNetworkServer.Instance?", send)
        self.assertIn("ReceiveClientMessage(", send)
        self.assertIn("SendNamedMessage(", send)
        self.assertIn("writer.WriteValueSafe(type1)", send)
        self.assertIn("writer.WriteValueSafe(type2)", send)
        self.assertIn("writer.WriteValueSafe(content)", send)
        receive = method_body(self.main, "public void ReceiveMessage(")
        self.assertIn("senderClientId != NetworkManager.ServerClientId", receive)
        self.assertIn("MaxPacket", receive)

    def test_editor_validator_is_registered_and_other_partial_validators_share_transport(self):
        for token in ("MethodNames", "GetMethods", "SetConnectionData", "ReceiveClientMessage"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineNetworkClientTransportPartialMigration.ValidateCurrentProject()", runner)
        outbound = (ROOT / "Assets/Editor/OnlineNetworkClientOutboundMessagesPartialMigration.cs").read_text(encoding="utf-8")
        lifecycle = (ROOT / "Assets/Editor/OnlineNetworkClientConnectionLifecyclePartialMigration.cs").read_text(encoding="utf-8")
        self.assertIn("OnlineNetworkClient.Transport.cs", outbound)
        self.assertIn("OnlineNetworkClient.Transport.cs", lifecycle)


if __name__ == "__main__":
    unittest.main()
