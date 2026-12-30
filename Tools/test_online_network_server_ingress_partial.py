"""Protect ingress dispatch, rate limiting and authentication on the original server."""

import hashlib
from pathlib import Path
import re
import unittest
from online_network_server_source import read_online_network_server_source

ROOT = Path(__file__).resolve().parents[1]
SERVER_DIR = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
MAIN = SERVER_DIR / "OnlineNetworkServer.cs"
PARTIAL = SERVER_DIR / "OnlineNetworkServer.Ingress.cs"
MIGRATION = ROOT / "Assets/Editor/OnlineNetworkServerIngressPartialMigration.cs"
METHODS = ("HandleClientMessage", "ConsumeMessageRate", "HandleConnectionMessage", "ValidatePlayer")
EXPECTED_BLOCK_SHA256 = "a87d2a621793b10f974b743680cb0d93f783a1864f884b7867e5222853c0e9d0"


def body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{": depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0: return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class OnlineNetworkServerIngressPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = MAIN.read_text(encoding="utf-8")
        cls.partial = PARTIAL.read_text(encoding="utf-8")
        cls.migration = MIGRATION.read_text(encoding="utf-8")
        cls.rate_service = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkMessageRateService.cs").read_text(encoding="utf-8")
        cls.authenticator = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_ingress_block_matches_the_frozen_rate_service_facade_contract(self):
        start = self.partial.index("    private void HandleClientMessage(")
        end = self.partial.rindex("}\n")
        block = self.partial[start:end]
        self.assertEqual(EXPECTED_BLOCK_SHA256, hashlib.sha256(block.encode()).hexdigest())
        names = re.findall(r"(?m)^    private\s+[\w<>,\[\]?]+\s+(\w+)\s*\(", block)
        self.assertEqual(METHODS, tuple(names))

    def test_handlers_are_only_declared_in_the_ingress_partial(self):
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.main)
        self.assertIn("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands", self.partial)
        for name in METHODS:
            pattern = r"(?m)^\s*private\s+[\w<>,\[\]?]+\s+" + re.escape(name) + r"\s*\("
            self.assertRegex(self.partial, pattern)
            self.assertNotRegex(self.main, pattern)

    def test_rate_limits_and_connection_guards_keep_their_order(self):
        dispatch = body(self.partial, "private void HandleClientMessage(")
        self.assertLess(dispatch.index("NetworkMessageRateChannel.Connection"), dispatch.index("HandleConnectionMessage,"))
        self.assertLess(dispatch.index("NetworkMessageRateChannel.Game"), dispatch.index("ProcessGameMessage("))
        self.assertLess(dispatch.index("content.Length > MaxChatPayloadCharacters"), dispatch.index("NetworkMessageRateChannel.Chat"))
        rate = body(self.partial, "private bool ConsumeMessageRate(")
        self.assertIn("rateLimitService.TryConsume(", rate)
        self.assertIn("Time.unscaledTime", rate)
        service = body(self.rate_service, "public bool TryConsume(")
        self.assertIn("window.Count >= limit", service)
        self.assertLess(service.index("window.Count >= limit"), service.index("window.Count++"))

    def test_authentication_checks_protocol_identity_reconnect_and_password(self):
        validate = body(self.authenticator, "public bool TryValidate(")
        self.assertLess(validate.index("info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion"), validate.index("if (reconnectPlayers.Any"))
        reconnect = validate.index("if (reconnectPlayers.Any")
        password = validate.index("string clientPassword", reconnect)
        self.assertIn("hasValidReconnectToken(info)", validate[reconnect:password])
        self.assertIn("StringComparison.Ordinal", validate[password:])
        self.assertIn("info.Name.Any(char.IsControl)", validate)
        wrapper = body(self.partial, "private bool ValidatePlayer(")
        self.assertIn("playerAuthenticator.TryValidate(", wrapper)
        self.assertIn("SendFailConnectMsg(failureMessage, clientId)", wrapper)

    def test_compiled_editor_validator_is_registered_and_composite_reader_sees_partial(self):
        self.assertIn("GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)", self.migration)
        self.assertIn("OnlineNetworkServerIngressPartialMigration.ValidateCurrentProject()", self.runner)
        combined = read_online_network_server_source(ROOT)
        for name in METHODS: self.assertIn(name + "(", combined)


if __name__ == "__main__":
    unittest.main()
