"""Pin the explicit legacy/current multiplayer authentication compatibility policy."""
from pathlib import Path
import unittest
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]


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


class AuthProtocolCompatibilityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.protocol = (ROOT / "Assets/Scripts/03_Multiplayer/Messages/OnlineAuthProtocol.cs").read_text(encoding="utf-8")
        cls.player_info = (ROOT / "Assets/Scripts/03_Multiplayer/Messages/PlayerInfo.cs").read_text(encoding="utf-8")
        cls.server = read_online_network_server_source(ROOT)
        cls.authenticator = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs").read_text(encoding="utf-8")
        cls.reconnect_store = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectCredentialStore.cs").read_text(encoding="utf-8")
        cls.reconnect_service = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectService.cs").read_text(encoding="utf-8")
        cls.client = read_online_network_client_source(ROOT)
        cls.document = (ROOT / "MULTIPLAYER_AUTH_PROTOCOL.md").read_text(encoding="utf-8")

    def test_client_and_server_share_the_same_version_constants(self):
        self.assertIn("public const int LegacyVersion = 0", self.protocol)
        self.assertIn("public const int CurrentVersion = 1", self.protocol)
        send = method_body(self.client, "private void SendConnectionInfo()")
        self.assertIn("AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion", send)
        self.assertNotIn("ReconnectAuthProtocolVersion", self.server)

    def test_legacy_version_is_fresh_join_only_and_future_versions_are_rejected(self):
        validate = method_body(self.authenticator, "public bool TryValidate(")
        self.assertIn("info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion", validate)
        self.assertIn("info.AuthProtocolVersion > OnlineAuthProtocol.CurrentVersion", validate)
        reconnect_branch = validate.index("if (reconnectPlayers.Any(player => player?.Name == info.Name))")
        fresh_join_branch = validate.index("string clientPassword", reconnect_branch)
        self.assertLess(reconnect_branch, fresh_join_branch)
        self.assertIn("hasValidReconnectToken(info)", validate[reconnect_branch:fresh_join_branch])
        self.assertIn("hostPassword", validate[fresh_join_branch:])

    def test_reconnect_requires_current_version_and_token_not_legacy_numeric_code(self):
        validate = method_body(self.server, "private bool HasValidReconnectToken(")
        self.assertIn("Reconnect.HasValidToken(info)", validate)
        self.assertNotIn("ReCntCode", validate)
        service = method_body(self.reconnect_service, "public bool HasValidToken(")
        self.assertIn("info.AuthProtocolVersion", service)
        self.assertIn("credentials.HasValidToken", service)
        arguments = method_body(self.reconnect_store, "private bool HasValidTokenArguments(")
        self.assertIn("protocolVersion == expectedProtocolVersion", arguments)
        self.assertIn("!string.IsNullOrEmpty(token)", arguments)
        credential_check = method_body(self.reconnect_store, "private bool HasValidToken(string playerName, string token, float now)")
        self.assertIn("now >= credential.ExpiresAt", credential_check)
        self.assertIn("FixedTimeEquals", credential_check)
        self.assertIn("ReconnectToken = string.Empty", self.server)
        self.assertIn("public int AuthProtocolVersion", self.player_info)
        self.assertIn("public string ReconnectToken", self.player_info)

    def test_tokens_are_sent_per_client_and_never_in_public_player_lists(self):
        load_level = method_body(self.server, "public void LoadLv(")
        self.assertIn("playerLoad.ReconnectToken = IssueReconnectToken(playerName)", load_level)
        self.assertIn("SendJsonToClient(", load_level)
        reconnect = method_body(self.server, "private void AddPlayerFromClient(")
        self.assertIn("SendJsonToClient(", reconnect)
        public_player = method_body(self.server, "private static PlayerInfo CreatePublicPlayerInfo(")
        self.assertIn("Password = string.Empty", public_player)
        self.assertIn("ReconnectToken = string.Empty", public_player)
        public_online_player = method_body(self.server, "private OnlinePlayerInfo CreatePublicOnlinePlayerInfo(")
        self.assertIn("ReconnectToken = reconnectToken ?? string.Empty", public_online_player)

    def test_documented_matrix_matches_the_wire_contract(self):
        for statement in (
            "`0` (`LegacyVersion`)",
            "`1` (`CurrentVersion`)",
            "Legacy clients can join a new session, but cannot resume",
            "there is no version negotiation",
            "32-byte cryptographically random token",
            "five-minute expiry begins when the player disconnects",
            "Successful reconnect rotates the token",
        ):
            with self.subTest(statement=statement):
                self.assertIn(statement, self.document)


if __name__ == "__main__":
    unittest.main()
