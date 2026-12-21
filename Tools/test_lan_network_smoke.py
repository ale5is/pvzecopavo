import pathlib
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[1]


def read(relative_path: str) -> str:
    return (ROOT / relative_path).read_text(encoding="utf-8")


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
    raise AssertionError(f"Unterminated method body: {signature}")


class LanNetworkSmokeHarnessTests(unittest.TestCase):
    def test_options_parser_is_strict_and_loopback_only(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeOptions.cs")
        for token in (
            "--pavo-lan-smoke",
            "--role",
            "--port",
            "--timeout-seconds",
            "--save-dir",
            "--security-dir",
            "--session-nonce",
            "Duplicate LAN smoke option",
            "Unknown LAN smoke option",
            "IPv4 loopback",
            "PathsOverlap",
            "Current = null",
        ):
            self.assertIn(token, source)

    def test_game_manager_skips_profile_io_and_legacy_migration_for_smoke(self):
        source = read("Assets/Scripts/00_Core/GameManager.cs")
        awake = source.index("LanNetworkSmokeOptions lanSmokeOptions = LanNetworkSmokeOptions.Current;")
        migration = source.index("MigrateLegacyWindowsStorage();", awake)
        self.assertLess(awake, migration)
        self.assertIn("SavePath = lanSmokeOptions.SaveDirectory", source)
        self.assertIn("LocalPlayerSave = new UserSave", source)
        self.assertIn("lastSavePath = string.Empty", source)
        self.assertIn("IsStartupReady = true", source)
        self.assertIn("root = SavePath;", source)
        self.assertIn("yield break;", source[source.index("if (lanSmokeOptions != null)", source.index("private IEnumerator InitializeStartup")):])

    def test_host_and_client_use_explicit_security_directories(self):
        service = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs")
        server = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs")
        client = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs")
        security = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanTransportSecurity.cs")
        self.assertIn("securityDirectory, enableDiscovery", service)
        self.assertIn("TryConfigureDirectHost(transport, securityDirectory", server)
        self.assertIn("if (enableDiscovery)", server)
        self.assertIn("TryConfigureDirectClient(transport, securityDirectory", client)
        self.assertIn("Path.Combine(Application.persistentDataPath, SecurityDirectoryName)", security)
        self.assertNotIn("LanNetworkSmokeOptions.Current", security)
        self.assertGreaterEqual(security.count("transport.UseEncryption = true;"), 3)
        self.assertNotIn("TEMPORARY LOCAL TRANSPORT DIAGNOSTIC", security)

    def test_client_singleton_survives_ngo_scene_synchronization(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs")
        awake = source.index("if (Instance != null && Instance != this)")
        owner = source.index("Instance = this", awake)
        persist = source.index("DontDestroyOnLoad(gameObject)", owner)
        destroy = source.index("if (!ReferenceEquals(Instance, this))")
        manager_cleanup = source.index("NetworkManager manager = NetworkManager.Singleton", destroy)
        self.assertLess(awake, owner)
        self.assertLess(owner, persist)
        self.assertLess(destroy, manager_cleanup)
        self.assertIn("manager.IsConnectedClient", source)
        self.assertIn("deadline = Time.realtimeSinceStartup + ConnectionResponseTimeoutSeconds", source)
        self.assertIn("TransportConnectionTimeoutSeconds = 60f", source)
        self.assertIn("private IEnumerator WaitLog(float timeoutSeconds = -1f)", source)
        wait_log = method_body(source, "private IEnumerator WaitLog(float timeoutSeconds = -1f)")
        self.assertNotIn("waitConnect != null", wait_log)

    def test_network_manager_guard_runs_before_ngo_and_persists_owner(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkManagerSingletonGuard.cs")
        self.assertIn("DefaultExecutionOrder(-32000)", source)
        self.assertIn("NetworkManager.Singleton", source)
        self.assertIn("persistentOwner != null && persistentOwner != this", source)
        self.assertIn("transform.SetParent(null, true)", source)
        self.assertIn("gameObject.SetActive(false)", source)
        self.assertIn("DontDestroyOnLoad(gameObject)", source)

    def test_network_server_guard_runs_before_networkobject_and_persists_owner(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServerSingletonGuard.cs")
        self.assertIn("DefaultExecutionOrder(-32000)", source)
        self.assertIn("existingServer != null && existingServer != localServer", source)
        self.assertIn("persistentOwner != null && persistentOwner != this", source)
        self.assertIn("transform.SetParent(null, true)", source)
        self.assertIn("gameObject.SetActive(false)", source)
        self.assertIn("DontDestroyOnLoad(gameObject)", source)
        migration = read("Assets/Editor/MultiplayerConnectionArchitectureMigration.cs")
        self.assertIn("OnlineNetworkServerDuplicateRootPreview", migration)

    def test_runner_waits_for_real_handshake_and_cleans_pending_client(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs")
        run_client = method_body(source, "private IEnumerator RunClient(")
        subscribe = run_client.index("onlineClient.ConnectionEstablished += onConnectionEstablished")
        join = run_client.index("sessionService.TryJoinLocal(")
        self.assertLess(subscribe, join)
        self.assertLess(join, run_client.index("sceneManager.OnSceneEvent += onSceneEvent"))
        self.assertIn("connectionEstablished || !gameManager.isOnline", source)
        self.assertIn("ConnectedClientsIds.Count >= 2", source)
        self.assertIn("GetAllPlayerNameList().Contains(options.PeerPlayerName", source)
        self.assertIn("CancelPendingClientJoin()", source)
        self.assertIn("Application.Quit(exitCode)", source)
        self.assertIn("slow host startup must not consume the peer-connect budget", source)
        self.assertIn("LogLevel.Developer", source)
        self.assertIn("NetworkConfig.EnableSceneManagement", source)
        self.assertNotIn("NetworkConfig.EnableSceneManagement = false", source)
        self.assertIn("SceneEventType.SynchronizeComplete", source)
        self.assertIn("ValidateSynchronizedSceneOwnership", source)
        self.assertIn("SCENE_SYNC_REUSE_PASS", source)
        self.assertIn("NGO_CLIENT_CONNECTED role=client", source)
        self.assertIn("onlineClient.ConnectionEstablished += onConnectionEstablished", source)
        service = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs")
        self.assertIn("transportConnectedAwaitingApplicationHandshake", service)
        self.assertIn("manager.IsConnectedClient", service)
        ui = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs")
        self.assertIn("IsTransportConnectedAwaitingApplicationHandshake", ui)
        self.assertIn("InvalidatePendingViewOperations(preserveConnectedClientDuringSceneTransition: true)", ui)
        self.assertIn("InvalidatePendingViewOperations();", ui)

    def test_lan_and_relay_hosts_use_additive_initial_client_scene_synchronization(self):
        server = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs")
        self.assertIn("SetClientSynchronizationMode(LoadSceneMode.Additive)", server)
        self.assertGreaterEqual(server.count("ConfigureClientSceneSynchronization(manager)"), 2)
        self.assertIn("SERVER_SCENE_SYNC_MODE=Additive", server)

    def test_runner_restricts_roots_to_nonce_marked_temp_directories(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs")
        for token in (
            "Application.persistentDataPath",
            "Path.GetTempPath()",
            ".pavo-lan-smoke-owned",
            "options.SessionNonce",
            "FileAttributes.ReparsePoint",
            "host-save",
            "client-save",
            "host-security",
            "client-security",
            "GetLongPathName",
            "ServerPrivateKeyFileName",
            "options.IsHost != privateKeyExists",
        ):
            self.assertIn(token, source)

    def test_powershell_runner_uses_two_players_and_only_copies_public_certificate(self):
        source = read("Tools/Run-LanNetworkSmoke.ps1")
        certificate_generator = read("Tools/New-LanCertificate.ps1")
        for token in (
            "New-LanCertificate.ps1",
            "Start-Process -FilePath $resolvedPlayer",
            "--role', 'host",
            "--role', 'client",
            "lan-server-cert.pem",
            "lan-server-key.pem",
            "HOST_STARTED",
            "PASS role=host",
            "PASS role=client",
            "ExitCode -ne 0",
            "Get-ChildItem -LiteralPath $saveDirectory -File -Recurse",
            ".pavo-lan-smoke-owned",
            "Remove-Item -LiteralPath $tempRoot -Recurse -Force",
            "$allProcessesStopped",
            "WaitForExit(5000)",
            "WaitSeconds ($TimeoutSeconds + 10)",
            "WaitSeconds ($TimeoutSeconds + 20)",
            "BUILD_ID=pvzecopavo-lan-additive-sync-20261221.7",
            "SERVER_SCENE_SYNC_MODE=Additive",
            "TRANSPORT_SECURITY role=host-poststart",
            "TRANSPORT_SECURITY role=client-poststart",
            "SCENE_SYNC_REUSE_PASS",
            "/CN=pavo-lan-host",
            "subjectAltName=DNS:pavo-lan-host",
            "basicConstraints=critical,CA:TRUE",
            "extendedKeyUsage=serverAuth",
        ):
            self.assertIn(token, source)
        self.assertNotIn("Copy-Item -LiteralPath (Join-Path $hostSecurity 'lan-server-key.pem')", source)
        self.assertIn("RSACng(3072)", certificate_generator)
        self.assertIn("CngKeyBlobFormat]::Pkcs8PrivateBlob", certificate_generator)
        self.assertIn("BEGIN PRIVATE KEY", certificate_generator)

    def test_player_build_identity_and_scene_reuse_are_required(self):
        runner = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs")
        powershell = read("Tools/Run-LanNetworkSmoke.ps1")
        self.assertIn('BuildIdentity = "pvzecopavo-lan-additive-sync-20261221.7"', runner)
        self.assertIn("sceneManager.OnSceneEvent += onSceneEvent", runner)
        self.assertIn("SceneEventType.SynchronizeComplete", runner)
        self.assertIn("loadedCount != 1", runner)
        self.assertIn("sessionServiceCount != 1", runner)
        self.assertIn("onlineClientCount != 1", runner)
        self.assertIn("onlineServerCount != 1", runner)
        self.assertIn("networkManagerCount != 1", runner)
        self.assertIn("SCENE_SYNC_REUSE_PASS", runner)
        connection_migration = read("Assets/Editor/MultiplayerConnectionArchitectureMigration.cs")
        self.assertIn("OnlineNetworkClientDuplicateDestroyPreview", connection_migration)
        self.assertIn("establishedBeforeDuplicateDestroy", connection_migration)
        self.assertIn("OnlineNetworkServerDuplicateRootPreview();", connection_migration)
        self.assertIn("DuplicateServerRootIsDisabledBeforeReplacingAuthoritativeOwner", read("Assets/Editor/OnlineNetworkServerDuplicateDestroyTests.cs"))
        multiplayer_scene = read("Assets/Scenes/Multiplayer.unity")
        for guard_path in (
            "Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkManagerSingletonGuard.cs",
            "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServerSingletonGuard.cs",
        ):
            guard = read(guard_path)
            meta = read(guard_path + ".meta")
            guid = meta.split("guid: ", 1)[1].splitlines()[0].strip()
            self.assertIn("DefaultExecutionOrder(-32000)", guard)
            self.assertIn("DontDestroyOnLoad(gameObject)", guard)
            self.assertIn("guid: " + guid, multiplayer_scene)
        self.assertIn("BUILD_ID=pvzecopavo-lan-additive-sync-20261221.7", powershell)
        self.assertIn("SCENE_SYNC_REUSE_PASS", powershell)

    def test_runtime_harness_does_not_enable_discovery_for_smoke_host(self):
        source = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs")
        self.assertIn("options.SecurityDirectory, enableDiscovery: false", source)
        self.assertIn("role-specific DTLS certificate/key state changed", source)

    def test_powershell_runner_preserves_failure_logs_until_processes_stop(self):
        source = read("Tools/Run-LanNetworkSmoke.ps1")
        cleanup = source[source.index("finally {"):]
        delete = cleanup.index("Remove-Item -LiteralPath $tempRoot -Recurse -Force")
        condition_start = cleanup.rfind("if (", 0, delete)
        delete_condition = cleanup[condition_start:delete]
        self.assertIn("-not $KeepArtifacts", delete_condition)
        self.assertIn("$success", delete_condition)
        self.assertIn("$allProcessesStopped", delete_condition)
        self.assertIn("LAN smoke artifacts retained at:", cleanup)
        self.assertIn("Remove-Item -LiteralPath (Join-Path $hostSecurity 'lan-server-key.pem')", cleanup)


if __name__ == "__main__":
    unittest.main()
