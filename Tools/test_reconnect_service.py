"""Protect the player-facing reconnect orchestration service."""

from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
SERVICE = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectService.cs"
STORE = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectCredentialStore.cs"
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
MIGRATION = ROOT / "Assets/Editor/ReconnectServiceMigration.cs"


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


class ReconnectServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = SERVICE.read_text(encoding="utf-8")
        cls.store = STORE.read_text(encoding="utf-8")
        cls.server = SERVER.read_text(encoding="utf-8")
        cls.migration = MIGRATION.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_service_owns_the_credential_store_and_is_unity_independent(self):
        self.assertIn("public sealed class ReconnectService", self.service)
        self.assertIn("private readonly ReconnectCredentialStore credentials", self.service)
        self.assertIn("new ReconnectCredentialStore(clock, expectedProtocolVersion, tokenBytesFactory, lifetimeSeconds)", self.service)
        self.assertNotIn("UnityEngine", self.service)
        self.assertNotIn("MonoBehaviour", self.service)

    def test_player_info_protocol_and_token_are_bound_in_one_service_boundary(self):
        valid = body(self.service, "public bool HasValidToken(")
        consume = body(self.service, "public bool TryConsumeToken(")
        for source in (valid, consume):
            self.assertIn("info.Name", source)
            self.assertIn("info.AuthProtocolVersion", source)
            self.assertIn("info.ReconnectToken", source)
        self.assertIn("info != null", valid)
        self.assertIn("rotatedToken = null", consume)

    def test_issue_expiry_rotation_remove_and_clear_are_thin_store_operations(self):
        expected = {
            "public string IssueConnected(": "credentials.IssueConnected(playerName)",
            "public bool StartExpiry(": "credentials.StartExpiry(playerName)",
            "public bool Remove(": "credentials.Remove(playerName)",
            "public void Clear(": "credentials.Clear()",
        }
        for signature, call in expected.items():
            self.assertIn(call, body(self.service, signature))
        self.assertIn("credentials.TryConsume(", body(self.service, "public bool TryConsumeToken("))
        self.assertIn("DefaultLifetimeSeconds", self.service)
        self.assertIn("SHA256", self.store)

    def test_server_owns_service_with_original_realtime_clock_and_protocol(self):
        self.assertIn("private ReconnectService reconnectService", self.server)
        self.assertIn("new ReconnectService(", self.server)
        self.assertIn("Time.realtimeSinceStartup", self.server)
        self.assertIn("OnlineAuthProtocol.CurrentVersion", self.server)
        self.assertNotIn("ReconnectCredentials", self.server)
        self.assertNotIn("ReconnectCredentialStore reconnectCredentialStore", self.server)

    def test_server_wrappers_preserve_exception_boundaries_and_lifecycle_cleanup(self):
        issue = body(self.server, "private string IssueReconnectToken(")
        expiry = body(self.server, "private bool StartReconnectTokenExpiry(")
        valid = body(self.server, "private bool HasValidReconnectToken(")
        consume = body(self.server, "private bool TryConsumeReconnectToken(")
        self.assertIn("Reconnect.IssueConnected(playerName)", issue)
        self.assertIn("Reconnect.StartExpiry(playerName)", expiry)
        self.assertIn("Reconnect.HasValidToken(info)", valid)
        self.assertIn("Reconnect.TryConsumeToken(info, out rotatedToken)", consume)
        self.assertIn("catch (CryptographicException exception)", issue)
        self.assertIn("catch (PlatformNotSupportedException exception)", valid)
        self.assertIn("reconnectService?.Clear()", body(self.server, "private void ClearServerState("))
        self.assertIn("reconnectService?.Remove(player.Name)", self.server)

    def test_editor_validator_executes_credential_lifecycle_and_is_registered(self):
        for token in ("new ReconnectService(", "StartExpiry(", "TryConsumeToken(", "rotatedToken", "service.Remove(", "service.Clear()"):
            self.assertIn(token, self.migration)
        self.assertIn("ReconnectServiceMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
