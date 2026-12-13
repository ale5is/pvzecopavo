#!/usr/bin/env python3
"""Guard host-start result propagation and NGO NetworkBehaviour destruction."""
from pathlib import Path
import json
import unittest


ROOT = Path(__file__).resolve().parents[1]
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
UI = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs"
SERVICES = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/UnityServicesInitializer.cs"
CLIENT = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"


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


class OnlineNetworkLifecycleTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = SERVER.read_text(encoding="utf-8")
        cls.ui = UI.read_text(encoding="utf-8")
        cls.services = SERVICES.read_text(encoding="utf-8")
        cls.client = CLIENT.read_text(encoding="utf-8")

    def test_network_behaviour_destroy_calls_base_cleanup(self):
        self.assertIn("public override void OnDestroy()", self.server)
        body = method_body(self.server, "public override void OnDestroy()")
        self.assertIn("finally", body)
        self.assertIn("base.OnDestroy();", body)
        self.assertIn("UnregisterNetworkCallbacks();", body)

    def test_local_host_start_returns_awaitable_result(self):
        self.assertIn("System.Threading.Tasks.Task<bool> StartServer(", self.server)
        start = method_body(self.server, "System.Threading.Tasks.Task<bool> StartServer(")
        self.assertIn("return StartLocalServer(", start)
        local = method_body(self.server, "System.Threading.Tasks.Task<bool> StartLocalServer(")
        self.assertIn("Task.FromResult(false)", local)
        self.assertIn("Task.FromResult(true)", local)
        self.assertNotIn("async", self.server[self.server.index("StartLocalServer(") - 30:self.server.index("StartLocalServer(")])

    def test_ui_reports_success_only_after_host_start_succeeds(self):
        body = method_body(self.ui, "public async void CreateGame()")
        self.assertIn("bool started = await OnlineNetworkServer.Instance.StartServer(", body)
        self.assertIn("if (!started)", body)
        self.assertLess(body.index("if (!started)"), body.index("Servidor iniciado."))
        self.assertNotIn("GameManager.Instance.isOnline = true", body)
        self.assertIn("isCreatingLocalGame", body)

    def test_relay_host_serializes_startup_and_invalidates_cancelled_attempts(self):
        body = method_body(
            self.server,
            "System.Threading.Tasks.Task<string> StartRelayServer(",
        )
        self.assertIn("if (relayServerStarting)", body)
        self.assertIn("relayServerStarting = true", body)
        self.assertGreaterEqual(body.count("IsRelayStartCurrent(generation, gm, manager)"), 3)
        self.assertIn("finally", body)
        close = method_body(self.server, "public void CloseServer()")
        self.assertIn("relayServerStartGeneration++", close)
        self.assertIn("relayServerStarting = false", close)

    def test_unity_services_initialization_shares_one_in_flight_task(self):
        body = method_body(self.services, "public System.Threading.Tasks.Task<bool> InitializeServices()")
        self.assertIn("if (initializationTask != null)", body)
        self.assertIn("return initializationTask", body)
        self.assertIn("Task<bool> task = completion.Task", body)
        self.assertIn("initializationTask = task", body)
        self.assertIn("InitializeServicesCore(completion)", body)
        self.assertIn("return task", body)
        core = method_body(
            self.services,
            "private async System.Threading.Tasks.Task InitializeServicesCore(",
        )
        self.assertIn("UnityServices.InitializeAsync()", core)
        self.assertIn("SignInAnonymouslyAsync()", core)
        self.assertIn("initializationTask = null", core)
        self.assertIn("completion.TrySetResult(initialized)", core)

    def test_relay_ui_blocks_duplicate_clicks_and_handles_destroyed_canvas(self):
        entry = method_body(self.ui, "public void CreateRelayGame()")
        self.assertIn("if (isCreatingRelayGame)", entry)
        self.assertIn("isCreatingRelayGame = true", entry)
        body = method_body(self.ui, "private async System.Threading.Tasks.Task CreateRelayGameAsync()")
        self.assertIn("if (this == null)", body)
        self.assertIn("finally", body)
        self.assertIn("isCreatingRelayGame = false", body)

    def test_network_player_lists_never_serialize_password_or_reconnect_secrets(self):
        helper = method_body(self.server, "private static PlayerInfo CreatePublicPlayerInfo(")
        self.assertIn("Password = string.Empty", helper)
        self.assertIn("ReCntCode = 0", helper)
        public_info = method_body(self.server, "private OnlinePlayerInfo CreatePublicOnlinePlayerInfo(string reconnectToken = null)")
        self.assertIn("CreatePublicPlayerInfo(hostPlayer)", public_info)
        self.assertIn(".Select(CreatePublicPlayerInfo)", public_info)
        self.assertIn("ReconnectToken = reconnectToken ?? string.Empty", public_info)
        self.assertNotIn("HostPlayer = hostPlayer", self.server)
        self.assertEqual(self.server.count("new OnlinePlayerInfo"), 1)

    def test_reconnect_uses_hashed_random_single_use_expiring_tokens(self):
        issue = method_body(self.server, "private string IssueReconnectToken(")
        self.assertIn("RandomNumberGenerator.Create()", issue)
        self.assertIn("new byte[32]", issue)
        self.assertIn("HashReconnectToken(token)", issue)
        self.assertIn("ExpiresAt = float.PositiveInfinity", issue)
        self.assertIn("private sealed class ReconnectCredential", self.server)

        disconnect = method_body(self.server, "private void RemovePlayer(")
        self.assertIn("StartReconnectTokenExpiry(player.Name)", disconnect)
        expiry = method_body(self.server, "private void StartReconnectTokenExpiry(")
        self.assertIn("Time.realtimeSinceStartup + ReconnectTokenLifetimeSeconds", expiry)

        validate = method_body(self.server, "private bool HasValidReconnectToken(")
        self.assertIn("info.AuthProtocolVersion != ReconnectAuthProtocolVersion", validate)
        self.assertIn("info.ReconnectToken", validate)
        self.assertIn("credential.ExpiresAt", validate)
        self.assertIn("FixedTimeEquals", validate)
        self.assertNotIn("info.ReCntCode", validate)

        consume = method_body(self.server, "private bool TryConsumeReconnectToken(")
        self.assertIn("IssueReconnectToken(info.Name)", consume)
        self.assertNotIn("reconnectTokens.Remove(info.Name)", consume)
        self.assertLess(consume.index("IssueReconnectToken(info.Name)"), consume.index("return true"))

        load = method_body(self.server, "public void LoadLv(")
        self.assertIn("IssueReconnectToken(playerName)", load)
        self.assertIn("SendJsonToClient(", load)
        self.assertIn("playerLoad.ReCntCode = 0", load)

        validate_player = method_body(self.server, "private bool ValidatePlayer(")
        self.assertIn("info.VersionCode != gm.VersionCode", validate_player)
        self.assertIn("info.AuthProtocolVersion > ReconnectAuthProtocolVersion", validate_player)

    def test_relay_connections_use_transport_dtls_endpoints(self):
        self.assertIn('RelayConnectionType = "dtls"', self.server)
        self.assertIn('RelayConnectionType = "dtls"', self.client)
        package_lock = json.loads((ROOT / "Packages/packages-lock.json").read_text(encoding="utf-8"))
        transport_version = package_lock["dependencies"]["com.unity.transport"]["version"]
        relay_data = (ROOT / f"Library/PackageCache/com.unity.transport@{transport_version}/Runtime/Relay/RelayServerData.cs").read_text(encoding="utf-8")
        self.assertIn('"udp", "dtls"', relay_data)
        self.assertIn("IsSecure = endpoint.Secure ? (byte)1 : (byte)0", relay_data)

    def test_client_sends_protocol_v1_and_rotates_token_from_private_server_responses(self):
        send = method_body(self.client, "private void SendConnectionInfo()")
        self.assertIn("AuthProtocolVersion = 1", send)
        self.assertIn("ReconnectToken = reconnectToken", send)
        self.assertIn("ReCntCode = reconnectCode", send)
        receive = method_body(self.client, "private void ProcessGame(")
        self.assertIn("load.ReconnectToken", receive)
        self.assertIn("reconnectToken = load.ReconnectToken", receive)
        self.assertIn("info.ReconnectToken", self.client)


if __name__ == "__main__":
    unittest.main()
