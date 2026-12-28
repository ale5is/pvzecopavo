#!/usr/bin/env python3
"""Guard host-start result propagation and NGO NetworkBehaviour destruction."""
from pathlib import Path
import json
import unittest
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs"
SERVICES = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/UnityServicesInitializer.cs"
CLIENT = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"
RECONNECT_STORE = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectCredentialStore.cs"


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
        cls.server = read_online_network_server_source(ROOT)
        cls.authenticator = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs").read_text(encoding="utf-8")
        cls.reconnect_service = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectService.cs").read_text(encoding="utf-8")
        cls.ui = UI.read_text(encoding="utf-8")
        cls.services = SERVICES.read_text(encoding="utf-8")
        cls.client = read_online_network_client_source(ROOT)
        cls.reconnect_store = RECONNECT_STORE.read_text(encoding="utf-8")

    def test_network_behaviour_destroy_calls_base_cleanup(self):
        self.assertIn("public override void OnDestroy()", self.server)
        body = method_body(self.server, "public override void OnDestroy()")
        self.assertIn("finally", body)
        self.assertIn("base.OnDestroy();", body)
        self.assertIn("UnregisterNetworkCallbacks();", body)

    def test_local_host_start_returns_awaitable_result(self):
        self.assertIn("System.Threading.Tasks.Task<bool> StartServer(", self.server)
        start = method_body(
            self.server,
            'public System.Threading.Tasks.Task<bool> StartServer(\n        IPAddress ip,\n        int port,\n        string password = "")')
        self.assertIn("return StartServer(ip, port, password, enableDiscovery: true);", start)
        configured_start = method_body(
            self.server,
            "public System.Threading.Tasks.Task<bool> StartServer(\n        IPAddress ip,\n        int port,\n        string password,\n        bool enableDiscovery)")
        self.assertIn("return StartLocalServer(ip, port, password, enableDiscovery);", configured_start)
        local = method_body(
            self.server,
            'public System.Threading.Tasks.Task<bool> StartLocalServer(\n        IPAddress ip,\n        int port,\n        string password,\n        bool enableDiscovery)')
        self.assertIn("Task.FromResult(false)", local)
        self.assertIn("Task.FromResult(true)", local)
        self.assertNotIn("async System.Threading.Tasks.Task<bool> StartLocalServer", self.server)

    def test_ui_reports_success_only_after_host_start_succeeds(self):
        body = method_body(self.ui, "public async void CreateGame()")
        self.assertIn("await sessions.StartLocalHostAsync(port, input.Password.Trim())", body)
        self.assertIn("if (!result.Success)", body)
        self.assertLess(body.index("if (!result.Success)"), body.index("Servidor iniciado."))
        self.assertIn("if (viewGeneration != connectionViewGeneration)", body)
        self.assertIn("sessions.Leave()", body)
        self.assertNotIn("OnlineNetworkServer", self.ui)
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
        self.assertIn("CreateRelayGameAsync(connectionViewGeneration, attemptGeneration, password, sessions)", entry)
        body = method_body(self.ui, "private async Task CreateRelayGameAsync(")
        self.assertIn("viewGeneration != connectionViewGeneration", body)
        self.assertIn("attemptGeneration != relayHostAttemptGeneration", body)
        self.assertIn("await sessions.StartRelayHostAsync(password)", body)
        self.assertIn("presentationReady = presentation != null && presentation.Show(result.JoinCode)", body)
        self.assertIn("if (!presentationReady)", body)
        self.assertIn("sessions.Leave()", body)
        self.assertIn("finally", body)
        self.assertIn("isCreatingRelayGame = false", body)

        join_entry = method_body(self.ui, "public void JoinRelayGame()")
        self.assertIn("if (isJoiningRelayGame)", join_entry)
        self.assertIn("JoinRelayGameAsync(connectionViewGeneration, attemptGeneration", join_entry)
        join_body = method_body(self.ui, "private async Task JoinRelayGameAsync(")
        self.assertIn("await sessions.JoinRelayAsync(joinCode, password)", join_body)
        self.assertIn("viewGeneration != connectionViewGeneration", join_body)
        self.assertIn("sessions.CancelPendingClientJoin()", join_body)
        self.assertIn("catch (Exception exception)", join_body)
        self.assertIn("finally", join_body)

    def test_network_client_cancels_stale_relay_allocations_and_reports_lan_start(self):
        local_join = method_body(
            self.client,
            "public bool JoinGame(\n        IPAddress ip,\n        int port,\n        string passWord)")
        self.assertIn("return false", local_join)
        self.assertIn("return true", local_join)
        self.assertLess(local_join.index("manager.StartClient()"), local_join.index("StartCoroutine(WaitLog())"))
        self.assertLess(local_join.index("RegisterMessageHandler()"), local_join.index("StartCoroutine(WaitLog())"))
        relay_join = method_body(self.client, "public async System.Threading.Tasks.Task<bool> JoinRelayGame(")
        self.assertIn("int generation = ++relayJoinGeneration", relay_join)
        self.assertGreaterEqual(relay_join.count("IsRelayJoinCurrent(generation, gm, manager)"), 2)
        self.assertIn("if (generation == relayJoinGeneration)", relay_join)
        self.assertLess(relay_join.index("manager.StartClient()"), relay_join.index("StartCoroutine(WaitLog())"))
        self.assertLess(relay_join.index("RegisterMessageHandler()"), relay_join.index("StartCoroutine(WaitLog())"))
        wait_log = method_body(self.client, "private IEnumerator WaitLog(float timeoutSeconds = -1f)")
        self.assertNotIn("waitConnect != null", wait_log)
        current = method_body(self.client, "private bool IsRelayJoinCurrent(")
        self.assertIn("generation == relayJoinGeneration", current)
        self.assertIn("GameManager.Instance == gameManager", current)
        cancel = method_body(self.client, "public void CancelPendingClientJoin()")
        self.assertIn("relayJoinGeneration++", cancel)
        self.assertIn("manager.Shutdown()", cancel)

    def test_relay_host_and_client_keep_original_udp_allocation_sequence(self):
        host = method_body(self.server, "public async System.Threading.Tasks.Task<string> StartRelayServer(")
        client = method_body(self.client, "public async System.Threading.Tasks.Task<bool> JoinRelayGame(")

        self.assertIn('private const string RelayConnectionType = "udp";', self.server)
        self.assertIn('private const string RelayConnectionType = "udp";', self.client)
        self.assertLess(host.index("services.InitializeServices()"), host.index("CreateAllocationAsync("))
        self.assertLess(host.index("CreateAllocationAsync("), host.index("SetRelayServerData("))
        self.assertLess(host.index("SetRelayServerData("), host.index("GetJoinCodeAsync("))
        self.assertLess(host.index("GetJoinCodeAsync("), host.index("manager.StartHost()"))
        self.assertIn("new RelayServerData(\n                    allocation,\n                    RelayConnectionType)", host)
        self.assertGreaterEqual(host.count("IsRelayStartCurrent(generation, gm, manager)"), 3)
        self.assertIn("ConfigureClientSceneSynchronization(manager)", host)
        self.assertIn("finally", host)
        self.assertIn("relayServerStarting = false", host)
        cancel_host = method_body(self.server, "public void CancelRelayStart()")
        close_host = method_body(self.server, "public void CloseServer()")
        self.assertIn("if (relayServerStarting)", cancel_host)
        self.assertIn("CloseServer()", cancel_host)
        self.assertIn("relayServerStartGeneration++", close_host)
        self.assertIn("manager.Shutdown()", close_host)

        self.assertLess(client.index("services.InitializeServices()"), client.index("JoinAllocationAsync("))
        self.assertLess(client.index("JoinAllocationAsync("), client.index("SetRelayServerData("))
        self.assertLess(client.index("SetRelayServerData("), client.index("manager.StartClient()"))
        self.assertIn("new RelayServerData(\n                    allocation,\n                    RelayConnectionType)", client)
        self.assertIn("PrepareConnection()", client)
        self.assertIn("RegisterNetworkCallbacks()", client)
        self.assertIn("CleanupFailedClientStart(manager)", client)

        package_lock = json.loads((ROOT / "Packages/packages-lock.json").read_text(encoding="utf-8"))
        self.assertEqual(package_lock["dependencies"]["com.unity.transport"]["version"], "1.5.0")

    def test_multiplayer_ui_is_decoupled_from_concrete_network_services(self):
        self.assertIn("IMultiplayerConnectionForms", self.ui)
        self.assertIn("IMultiplayerSessionService", self.ui)
        self.assertNotIn("GameManager", self.ui)
        self.assertNotIn("OnlineNetworkServer", self.ui)
        self.assertNotIn("OnlineNetworkClient", self.ui)
        self.assertNotIn("NetworkManager", self.ui)
        self.assertNotIn("UnityWebRequest", self.ui)
        self.assertIn("FetchPublicIpAddress", self.ui)
        contracts = (ROOT / "Assets/Scripts/00_Core/IMultiplayerSessionService.cs").read_text(encoding="utf-8")
        self.assertIn("bool IsTransportConnectedAwaitingApplicationHandshake { get; }", contracts)
        self.assertIn("SessionService?.IsTransportConnectedAwaitingApplicationHandshake", self.ui)
        service = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs").read_text(encoding="utf-8")
        self.assertIn("public bool IsTransportConnectedAwaitingApplicationHandshake", service)
        self.assertIn("OnlineNetworkServer.Instance", service)
        self.assertIn("OnlineNetworkClient.Instance", service)
        self.assertIn("NetworkManager.Singleton", service)
        self.assertIn("UnityWebRequest.Get(\"https://api.ipify.org\")", service)
        self.assertIn("[SerializeField, Range(1, 100)] private int relayMaxConnections = 3", service)
        self.assertIn("StartRelayHostAsync(string password)", service)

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
        self.assertIn("Reconnect.IssueConnected(playerName)", issue)
        store_issue = method_body(self.reconnect_store, "private string IssueConnected(string playerName, float now)")
        random_source = method_body(self.reconnect_store, "private static byte[] CreateRandomTokenBytes(")
        self.assertIn("RandomNumberGenerator.Create()", random_source)
        self.assertIn("new byte[32]", random_source)
        self.assertIn("HashToken(token)", store_issue)
        self.assertIn("TokenHash = tokenHash", store_issue)
        self.assertIn("ExpiresAt = float.PositiveInfinity", store_issue)
        self.assertIn("private sealed class Credential", self.reconnect_store)
        self.assertIn("public const float DefaultLifetimeSeconds = 300f", self.reconnect_store)

        disconnect = method_body(self.server, "private void RemovePlayer(")
        self.assertIn("StartReconnectTokenExpiry(player.Name)", disconnect)
        issue = method_body(self.server, "private string IssueReconnectToken(")
        self.assertIn("Reconnect.IssueConnected(playerName)", issue)
        self.assertIn("catch (InvalidOperationException exception)", issue)
        self.assertIn("catch (CryptographicException exception)", issue)
        self.assertIn("catch (PlatformNotSupportedException exception)", issue)
        self.assertIn("Reconnect.Remove(playerName)", issue)
        self.assertIn("return string.Empty", issue)
        expiry = method_body(self.server, "private bool StartReconnectTokenExpiry(")
        self.assertIn("return Reconnect.StartExpiry(playerName)", expiry)
        self.assertIn("catch (InvalidOperationException exception)", expiry)
        self.assertIn("Reconnect.Remove(playerName)", expiry)
        self.assertIn("return false", expiry)
        store_expiry = method_body(self.reconnect_store, "public bool StartExpiry(")
        self.assertIn("catch (InvalidOperationException)", store_expiry)
        self.assertIn("credentials.Remove(playerName)", store_expiry)
        self.assertIn("return false", store_expiry)
        self.assertIn("return true", store_expiry)
        self.assertIn("if (!StartReconnectTokenExpiry(player.Name))", disconnect)
        self.assertLess(disconnect.index("if (!StartReconnectTokenExpiry(player.Name))"),
                        disconnect.index("reConnectPlayer.Add(player)"))

        validate = method_body(self.server, "private bool HasValidReconnectToken(")
        self.assertIn("Reconnect.HasValidToken(info)", validate)
        service_validate = method_body(self.reconnect_service, "public bool HasValidToken(")
        self.assertIn("info.AuthProtocolVersion", service_validate)
        self.assertIn("catch (InvalidOperationException exception)", validate)
        self.assertIn("catch (CryptographicException exception)", validate)
        self.assertIn("catch (PlatformNotSupportedException exception)", validate)
        self.assertNotIn("info.ReCntCode", validate)
        store_validate = method_body(self.reconnect_store, "private bool HasValidToken(string playerName, string token, float now)")
        self.assertIn("now >= credential.ExpiresAt", store_validate)
        self.assertIn("credentials.Remove(playerName)", store_validate)
        self.assertIn("FixedTimeEquals(credential.TokenHash, HashToken(token))", store_validate)

        consume = method_body(self.server, "private bool TryConsumeReconnectToken(")
        self.assertIn("Reconnect.TryConsumeToken", consume)
        service_consume = method_body(self.reconnect_service, "public bool TryConsumeToken(")
        self.assertIn("credentials.TryConsume", service_consume)
        self.assertNotIn("reconnectTokens.Remove", consume)
        self.assertIn("catch (CryptographicException exception)", consume)
        self.assertIn("catch (PlatformNotSupportedException exception)", consume)
        self.assertIn("catch (InvalidOperationException exception)", consume)
        self.assertIn("exception.GetType().Name", consume)
        store_consume = method_body(self.reconnect_store, "public bool TryConsume(")
        self.assertEqual(1, store_consume.count("ReadClock()"),
                         "Reconnect validation and rotation must share one monotonic-time snapshot.")
        self.assertLess(store_consume.index("HasValidToken(playerName, token, now)"),
                        store_consume.index("IssueConnected(playerName, now)"))

        load = method_body(self.server, "public void LoadLv(")
        self.assertIn("IssueReconnectToken(playerName)", load)
        self.assertIn("SendJsonToClient(", load)
        self.assertIn("playerLoad.ReCntCode = 0", load)

        validate_player = method_body(self.authenticator, "public bool TryValidate(")
        self.assertIn("info.VersionCode != serverVersionCode", validate_player)
        self.assertIn("info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion", validate_player)
        self.assertIn("info.AuthProtocolVersion > OnlineAuthProtocol.CurrentVersion", validate_player)

    def test_reconnect_is_consumed_before_registration_and_rotation_is_private_to_the_owner(self):
        connection = method_body(self.server, "private void HandleConnectionMessage(")
        self.assertLess(connection.index("ValidatePlayer("), connection.index("clientPlayers[clientId] = info"))
        self.assertLess(connection.index("clientPlayers[clientId] = info"), connection.index("AddPlayerFromClient("))

        validate = method_body(self.authenticator, "public bool TryValidate(")
        reconnect_validation = validate[validate.index("if (reconnectPlayers.Any(player => player?.Name == info.Name))"):]
        self.assertLess(reconnect_validation.index("hasValidReconnectToken(info)"),
                        reconnect_validation.index("return true"))

        add = method_body(self.server, "private void AddPlayerFromClient(")
        reconnect = add[add.index("if (CanReConnect(player))"):add.index("AddNewPlayer(")]
        self.assertLess(reconnect.index("TryConsumeReconnectToken(player, out string rotatedToken)"),
                        reconnect.index("players.Add(player)"))
        self.assertLess(reconnect.index("players.Add(player)"), reconnect.index("reConnectPlayer.RemoveAll"))
        self.assertLess(reconnect.index("reConnectPlayer.RemoveAll"), reconnect.index("ReConnectListChange()"))
        self.assertLess(reconnect.index("ReConnectListChange()"), reconnect.index("SendJsonToClient("))
        self.assertIn("clientId,", reconnect)
        self.assertIn("CreatePublicOnlinePlayerInfo(rotatedToken)", reconnect)
        self.assertNotIn("SendMessage(", reconnect,
                         "The rotated plaintext credential must never enter a broadcast message.")
        failed_consume = reconnect[reconnect.index("if (!TryConsumeReconnectToken"):reconnect.index("players.Add(player)")]
        self.assertLess(failed_consume.index("clientPlayers.Remove(clientId)"),
                        failed_consume.index("DisconnectClient(clientId)"))

    def test_reconnect_expiry_boundary_removes_credentials_before_rejecting(self):
        validate = method_body(self.reconnect_store, "private bool HasValidToken(string playerName, string token, float now)")
        expiry_check = validate.index("now >= credential.ExpiresAt")
        expiry_remove = validate.index("credentials.Remove(playerName)")
        expiry_return = validate.index("return false", expiry_remove)
        fixed_time_compare = validate.index("FixedTimeEquals(")
        self.assertLess(expiry_check, expiry_remove)
        self.assertLess(expiry_remove, expiry_return)
        self.assertLess(expiry_return, fixed_time_compare)
        public_validate = method_body(self.reconnect_store, "public bool HasValidToken(")
        self.assertIn("protocolVersion", public_validate)
        self.assertIn("HasValidTokenArguments", public_validate)
        self.assertNotIn("ReCntCode", self.reconnect_store)

        disconnect = method_body(self.server, "private void RemovePlayer(")
        in_game = disconnect.index("if (LVManager.Instance?.InGame == true)")
        expiry_start = disconnect.index("StartReconnectTokenExpiry(player.Name)")
        self.assertLess(in_game, expiry_start)
        expiry_failure = disconnect[disconnect.index("if (!StartReconnectTokenExpiry"):disconnect.index("if (!reConnectPlayer.Any")]
        self.assertIn("RemoveDone(player)", expiry_failure)
        self.assertIn("return", expiry_failure)
        self.assertLess(expiry_start, disconnect.index("reConnectPlayer.Add(player)"))
        self.assertIn("reconnectService?.Remove(player.Name)",
                      method_body(self.server, "private void RemoveDone("))

    def test_reconnect_rotation_keeps_the_previous_credential_until_new_hash_is_ready(self):
        consume = method_body(self.reconnect_store, "public bool TryConsume(")
        issue = method_body(self.reconnect_store, "private string IssueConnected(string playerName, float now)")
        random_bytes = issue.index("byte[] tokenBytes = tokenBytesFactory()")
        digest = issue.index("string tokenHash = HashToken(token)")
        replacement = issue.index("Credential replacement = new Credential")
        replace_credential = issue.index("credentials[playerName] = replacement")
        self.assertLess(random_bytes, digest)
        self.assertLess(digest, replacement)
        self.assertLess(replacement, replace_credential)
        self.assertLess(consume.index("HasValidToken(playerName, token, now)"),
                        consume.index("IssueConnected(playerName, now)"))
        self.assertIn("Array.Clear(tokenBytes, 0, tokenBytes.Length)", issue)
        self.assertIn("credentials[playerName] = replacement", issue)

    def test_lan_and_relay_keep_the_original_udp_transport(self):
        self.assertIn('RelayConnectionType = "udp"', self.server)
        self.assertIn('RelayConnectionType = "udp"', self.client)
        self.assertNotIn("LanTransportSecurity", self.server)
        self.assertNotIn("LanTransportSecurity", self.client)
        self.assertNotIn("ValidateEncryptedTransport", self.server)
        self.assertNotIn("ValidateEncryptedTransport", self.client)
        package_lock = json.loads((ROOT / "Packages/packages-lock.json").read_text(encoding="utf-8"))
        self.assertEqual(package_lock["dependencies"]["com.unity.transport"]["version"], "1.5.0")
    def test_client_sends_protocol_v1_and_rotates_token_from_private_server_responses(self):
        send = method_body(self.client, "private void SendConnectionInfo()")
        self.assertIn("AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion", send)
        self.assertIn("ReconnectToken = reconnectToken", send)
        self.assertIn("ReCntCode = reconnectCode", send)
        receive = method_body(self.client, "private void ProcessGame(")
        self.assertIn("load.ReconnectToken", receive)
        self.assertIn("reconnectToken = load.ReconnectToken", receive)
        self.assertIn("info.ReconnectToken", self.client)


if __name__ == "__main__":
    unittest.main()
