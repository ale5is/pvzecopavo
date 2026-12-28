"""Protect pure player authentication policy and the server adapter boundary."""

from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
SERVICE = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs"
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
INGRESS = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Ingress.cs"
MIGRATION = ROOT / "Assets/Editor/PlayerAuthenticatorMigration.cs"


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


class PlayerAuthenticatorServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = SERVICE.read_text(encoding="utf-8")
        cls.server = SERVER.read_text(encoding="utf-8")
        cls.ingress = INGRESS.read_text(encoding="utf-8")
        cls.migration = MIGRATION.read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_authenticator_is_a_pure_service_with_no_unity_singleton_dependency(self):
        self.assertIn("public sealed class PlayerAuthenticator", self.service)
        self.assertIn("public bool TryValidate(", self.service)
        for forbidden in ("UnityEngine", "MonoBehaviour", "GameManager.Instance", "LVManager", "SendFailConnectMsg"):
            self.assertNotIn(forbidden, self.service)

    def test_server_owns_service_and_keeps_failure_delivery_in_its_adapter(self):
        self.assertIn("private readonly PlayerAuthenticator playerAuthenticator = new()", self.server)
        adapter = body(self.ingress, "private bool ValidatePlayer(")
        self.assertIn("playerAuthenticator.TryValidate(", adapter)
        self.assertIn("HasValidReconnectToken", adapter)
        self.assertIn("SendFailConnectMsg(failureMessage, clientId)", adapter)
        self.assertIn("() => LVManager.Instance?.InGame == true", adapter)
        self.assertIn("() => gm.LocalPlayerSave != null", adapter)
        self.assertIn("() => gm.LocalPlayerSave.CmdEnable", adapter)

    def test_guard_order_matches_legacy_server_policy(self):
        validate = body(self.service, "public bool TryValidate(")
        ordered = (
            "if (info == null)",
            "if (!gameManagerAvailable)",
            "if (info.VersionCode != serverVersionCode)",
            "if (info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion",
            "if (string.IsNullOrWhiteSpace(info.Name)",
            "if (hostPlayer?.Name == info.Name",
            "if (reconnectPlayers.Any",
            "string clientPassword",
            "if (players.Count >= 3)",
            "if (isGameInProgress != null && isGameInProgress())",
            "if (localPlayerSaveAvailable == null || !localPlayerSaveAvailable())",
            "if (info.CmdEnable !=",
        )
        positions = [validate.index(item) for item in ordered]
        self.assertEqual(sorted(positions), positions)

    def test_reconnect_gate_precedes_fresh_join_password_capacity_and_game_guards(self):
        validate = body(self.service, "public bool TryValidate(")
        reconnect = validate.index("if (reconnectPlayers.Any")
        password = validate.index("string clientPassword", reconnect)
        self.assertIn("hasValidReconnectToken(info)", validate[reconnect:password])
        self.assertIn("return true", validate[reconnect:password])
        self.assertLess(password, validate.index("if (players.Count >= 3)"))
        self.assertLess(validate.index("if (players.Count >= 3)"), validate.index("if (isGameInProgress"))

    def test_identity_password_and_command_guards_remain_explicit(self):
        validate = body(self.service, "public bool TryValidate(")
        self.assertIn("info.Name.Length > 64", validate)
        self.assertIn("info.Name.Any(char.IsControl)", validate)
        self.assertIn("pair.Key != clientId", validate)
        self.assertIn("StringComparison.Ordinal", validate)
        self.assertIn("(info.Password ?? string.Empty).Trim()", validate)
        self.assertIn("(hostPassword ?? string.Empty).Trim()", validate)
        self.assertIn("info.CmdEnable != (serverCmdEnable != null && serverCmdEnable())", validate)

    def test_external_unity_state_is_deferred_until_its_original_guard_position(self):
        validate = body(self.service, "public bool TryValidate(")
        self.assertIn("Func<bool> isGameInProgress", self.service)
        self.assertIn("Func<bool> localPlayerSaveAvailable", self.service)
        self.assertIn("Func<bool> serverCmdEnable", self.service)
        adapter = body(self.ingress, "private bool ValidatePlayer(")
        self.assertIn("() => LVManager.Instance?.InGame == true", adapter)

    def test_editor_validator_executes_policy_cases_and_is_registered(self):
        for token in ("new PlayerAuthenticator()", "CreateInfo(", "TryValidate(", "reconnects", "evaluationOrder"):
            self.assertIn(token, self.migration)
        self.assertIn("PlayerAuthenticatorMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
