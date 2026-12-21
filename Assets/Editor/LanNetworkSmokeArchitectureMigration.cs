using System;
using System.IO;

namespace Pavo.EditorAudit
{
    /// <summary>
    /// Static contract audit for the opt-in two-process LAN/DTLS smoke harness.
    /// It does not start networking, write profiles, or mutate project assets.
    /// </summary>
    public static class LanNetworkSmokeArchitectureMigration
    {
        public static void ValidateCurrentProject()
        {
            string options = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeOptions.cs");
            string runner = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs");
            string gameManager = Read("Assets/Scripts/00_Core/GameManager.cs");
            string sessionService = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs");
            string networkServer = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs");
            string networkClient = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs");
            string transportSecurity = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanTransportSecurity.cs");
            string connectionMigration = Read("Assets/Editor/MultiplayerConnectionArchitectureMigration.cs");
            string onlineClient = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs");
            string networkManagerGuard = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkManagerSingletonGuard.cs");
            string networkServerGuard = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServerSingletonGuard.cs");
            string networkManagerGuardMeta = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkManagerSingletonGuard.cs.meta");
            string networkServerGuardMeta = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServerSingletonGuard.cs.meta");
            string multiplayerScene = Read("Assets/Scenes/Multiplayer.unity");
            string powershell = Read("Tools/Run-LanNetworkSmoke.ps1");
            string certificateGenerator = Read("Tools/New-LanCertificate.ps1");

            Require(options, "TryBeginBootstrap", "strict options bootstrap");
            Require(options, "PublishValidated", "validated options publication");
            Require(options, "--pavo-lan-smoke", "opt-in command-line flag");
            Require(options, "PathsOverlap", "separate save/security roots");
            Require(options, "IPAddress.IsLoopback", "loopback-only host address");
            Require(options, "FileAttributes.ReparsePoint", "reparse-point path rejection");
            if (options.Contains("RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)"))
                throw new InvalidOperationException("LanNetworkSmokeOptions must not publish options from a second competing BeforeSceneLoad initializer.");

            EnsureBefore(runner, "TryBeginBootstrap(", "ValidateIsolatedDirectories(options", "Runner must parse before validating the generated temporary root.");
            EnsureBefore(runner, "ValidateIsolatedDirectories(options", "PublishValidated(options)", "Runner must publish options only after temporary root/certificate validation.");
            Require(runner, "Path.GetTempPath()", "system temporary root restriction");
            Require(runner, "GetLongPathName", "Windows short-name canonicalization for safe temp-root comparison");
            Require(runner, ".pavo-lan-smoke-owned", "generated root ownership marker");
            Require(runner, "Application.persistentDataPath", "persistent-data isolation check");
            Require(runner, "ConnectedClientsIds.Count >= 2", "host remote-client count handshake");
            Require(runner, "GetAllPlayerNameList().Contains(options.PeerPlayerName", "host peer-name handshake");
            Require(runner, "slow host startup must not consume the peer-connect budget", "independent host-start and peer-handshake timeout budgets");
            int runClientIndex = runner.IndexOf("private IEnumerator RunClient", StringComparison.Ordinal);
            if (runClientIndex < 0)
                throw new InvalidOperationException("LAN smoke client runner entrypoint is missing.");
            string clientRunner = runner.Substring(runClientIndex);
            Require(clientRunner, "ConnectionEstablished += onConnectionEstablished", "client handshake event subscription");
            Require(clientRunner, "TryJoinLocal(", "real session-service client join");
            EnsureBefore(clientRunner, "ConnectionEstablished += onConnectionEstablished", "TryJoinLocal(", "Client must subscribe to ConnectionEstablished before initiating the join.");
            EnsureBefore(clientRunner, "TryJoinLocal(", "sceneManager.OnSceneEvent += onSceneEvent",
                "Client must subscribe to NetworkSceneManager only after StartClient creates it, but before scene sync can complete.");
            Require(runner, "!gameManager.isOnline", "client online-state handshake validation");
            Require(runner, "CancelPendingClientJoin()", "pending-client cleanup");
            Require(runner, "Stack<IEnumerator>", "nested coroutine exception guard");
            Require(runner, "Application.Quit(exitCode)", "process exit-code reporting");
            Require(runner, "enableDiscovery: false", "isolated host discovery port");
            Require(runner, "NetworkManager.NetworkConfig does not reference the UnityTransport", "runtime transport identity check");
            Require(runner, "TRANSPORT_CONFIG id=", "runtime transport configuration evidence");
            Require(runner, "LogLevel.Developer", "diagnostic Netcode logs in the opt-in smoke only");
            Require(runner, "NetworkConfig.EnableSceneManagement", "smoke must retain production NGO scene synchronization");
            Require(runner, "NGO_CLIENT_CONNECTED role=client", "NGO client callback evidence");
            Require(runner, "connectedIds=", "connection-state diagnostics on failure");
            Require(runner, "SCENE_EVENT role=client", "NGO scene synchronization diagnostics");
            Require(runner, "SceneEventType.SynchronizeComplete", "client must observe the full initial scene synchronization");
            Require(runner, "ValidateSynchronizedSceneOwnership", "preloaded additive scenes and their runtime owners must not be duplicated");
            Require(runner, "SCENE_SYNC_REUSE_PASS", "preloaded additive scene and network owner reuse evidence");
            Require(runner, "pvzecopavo-lan-additive-sync-20261221.7", "Player smoke build identity marker");
            Require(onlineClient, "TransportConnectionTimeoutSeconds = 60f",
                "transport timeout must allow NGO additive scene synchronization to finish before application authentication timeout begins");
            Require(onlineClient, "private IEnumerator WaitLog(float timeoutSeconds = -1f)",
                "WaitLog must yield before its Coroutine handle is assigned by StartCoroutine");
            int waitLogStart = onlineClient.IndexOf("private IEnumerator WaitLog(", StringComparison.Ordinal);
            int waitLogEnd = onlineClient.IndexOf("\n    private ", waitLogStart + 1, StringComparison.Ordinal);
            string waitLogBody = waitLogStart >= 0
                ? onlineClient.Substring(waitLogStart, waitLogEnd > waitLogStart ? waitLogEnd - waitLogStart : onlineClient.Length - waitLogStart)
                : string.Empty;
            if (waitLogBody.Contains("waitConnect != null"))
                throw new InvalidOperationException("WaitLog cannot depend on the Coroutine handle before StartCoroutine returns it.");
            Require(runner, "onlineClient.ConnectionEstablished += onConnectionEstablished",
                "client handshake observer must survive replacement of scene-owned session-service views");
            if (runner.Contains("NetworkConfig.EnableSceneManagement = false"))
                throw new InvalidOperationException("LAN smoke must exercise production NGO scene synchronization instead of disabling it.");
            Require(runner, "sessionService = FindSessionService();",
                "shutdown must reconcile the scene-owned session service after scene synchronization");
            Require(sessionService, "transportConnectedAwaitingApplicationHandshake",
                "scene unload must preserve an NGO-connected client until application PlayerInfo handshake completes");
            string multiplayerUi = Read("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs");
            Require(multiplayerUi,
                "IsTransportConnectedAwaitingApplicationHandshake",
                "scene-owned MultiplayerUI must not cancel a transport-connected client during NGO scene synchronization");
            Require(multiplayerUi, "InvalidatePendingViewOperations(preserveConnectedClientDuringSceneTransition: true)",
                "only scene disable/destroy may preserve the pending handshake; explicit user navigation must remain cancellable");
            Require(networkManagerGuard, "DefaultExecutionOrder(-32000)", "duplicate NetworkManager guard must run before NGO Awake");
            Require(networkManagerGuard, "existingManager != null && existingManager != localManager", "duplicate NetworkManager detection");
            Require(networkManagerGuard, "gameObject.SetActive(false)", "duplicate NetworkManager must be disabled before NGO initialization");
            Require(networkManagerGuard, "DontDestroyOnLoad(gameObject)", "active NetworkManager root must survive NGO scene synchronization");
            Require(runner, "role-specific DTLS certificate/key state changed", "DTLS material revalidation");

            EnsureBefore(gameManager, "LanNetworkSmokeOptions.WasRequested && lanSmokeOptions == null", "MigrateLegacyWindowsStorage();",
                "Invalid smoke arguments must fail closed before legacy migration or profile IO.");
            Require(gameManager, "SavePath = lanSmokeOptions.SaveDirectory", "role-specific save root");
            Require(gameManager, "LocalPlayerSave = new UserSave", "ephemeral host/client UserSave");
            Require(gameManager, "CmdEnable = false", "matching non-admin handshake mode");
            Require(gameManager, "lastSavePath = string.Empty", "no persistent profile selection");
            Require(gameManager, "root = SavePath;", "custom-content path isolation");
            Require(gameManager, "LanNetworkSmokeOptions.WasRequested && LanNetworkSmokeOptions.Current == null",
                "invalid command-line startup must not fall through to normal startup");

            Require(onlineClient, "if (Instance != null && Instance != this)",
                "duplicate scene synchronization must preserve the active client singleton");
            Require(onlineClient, "DontDestroyOnLoad(gameObject)",
                "active LAN client callbacks must survive NGO scene synchronization");
            Require(onlineClient, "transform.SetParent(null, true)",
                "persistent OnlineNetworkClient must be a root before DontDestroyOnLoad");
            EnsureBefore(onlineClient, "if (!ReferenceEquals(Instance, this))", "NetworkManager manager = NetworkManager.Singleton",
                "Destroying a duplicate client object must not shut down the active session.");
            Require(connectionMigration, "OnlineNetworkClientDuplicateDestroyPreview",
                "Editor regression must invoke OnDestroy on a duplicate client object");
            Require(connectionMigration, "establishedBeforeDuplicateDestroy",
                "Editor regression must verify the persistent owner's event subscriptions survive duplicate destruction");
            Require(connectionMigration, "OnlineNetworkServerDuplicateRootPreview();",
                "Editor audit must execute the early duplicate NetworkObject root guard preview");
            Require(connectionMigration, "OnlineNetworkServerDuplicateRootPreview",
                "Editor regression must invoke the early duplicate authoritative server-root guard");
            Require(onlineClient, "manager.IsConnectedClient", "application auth timeout must start after NGO transport/scene synchronization");
            Require(onlineClient, "deadline = Time.realtimeSinceStartup + ConnectionResponseTimeoutSeconds",
                "application auth response must receive a fresh timeout after NGO connects");

            Require(networkManagerGuard, "DefaultExecutionOrder(-32000)", "network manager duplicate guard must execute before NGO Awake");
            Require(networkManagerGuard, "NetworkManager.Singleton", "network manager singleton ownership check");
            Require(networkManagerGuard, "persistentOwner != null && persistentOwner != this", "static owner must survive a transient NGO singleton reset during scene sync");
            Require(networkManagerGuard, "gameObject.SetActive(false)", "duplicate network root must be disabled before NGO initializes");
            Require(networkManagerGuard, "transform.SetParent(null, true)", "persistent NetworkManager root must be detached before DontDestroyOnLoad");
            Require(networkManagerGuard, "DontDestroyOnLoad(gameObject)", "the active transport root must persist across synchronized scene loads");
            Require(networkServerGuard, "DefaultExecutionOrder(-32000)", "authoritative NetworkObject duplicate guard must execute before NGO Awake");
            Require(networkServerGuard, "existingServer != null && existingServer != localServer", "duplicate OnlineNetworkServer detection");
            Require(networkServerGuard, "persistentOwner != null && persistentOwner != this", "static server owner must survive a transient NGO singleton reset during scene sync");
            Require(networkServerGuard, "gameObject.SetActive(false)", "duplicate server root must be disabled before NetworkObject initialization");
            Require(networkServerGuard, "transform.SetParent(null, true)", "persistent server root must be detached before DontDestroyOnLoad");
            Require(networkServerGuard, "DontDestroyOnLoad(gameObject)", "authoritative server NetworkObject must persist across scene synchronization");
            Require(multiplayerScene, "guid: " + ReadGuid(networkManagerGuardMeta),
                "Multiplayer scene must attach the early NetworkManager singleton guard");
            Require(multiplayerScene, "guid: " + ReadGuid(networkServerGuardMeta),
                "Multiplayer scene must attach the early authoritative server singleton guard");

            Require(sessionService, "StartLocalHostAsync(", "explicit host security overload");
            Require(sessionService, "string password, string securityDirectory, bool enableDiscovery)",
                "explicit host security directory and discovery mode");
            Require(sessionService, "TryJoinLocal(", "explicit client security overload");
            Require(sessionService, "string password, string securityDirectory, out string errorMessage)",
                "explicit client security directory");
            Require(networkServer, "TryConfigureDirectHost(transport, securityDirectory", "host DTLS key/certificate directory");
            Require(networkServer, "SetClientSynchronizationMode(LoadSceneMode.Additive)",
                "host initial client synchronization must reuse preloaded additive scenes");
            Require(networkServer, "ConfigureClientSceneSynchronization(manager)",
                "LAN and Relay hosts must both configure additive scene synchronization");
            Require(networkServer, "ValidateEncryptedTransport(manager, transport, \"host-poststart\")",
                "LAN host must verify DTLS remains enabled after StartHost");
            Require(networkServer, "ValidateEncryptedTransport(manager, transport, \"relay-host-poststart\")",
                "Relay host must verify DTLS remains enabled after StartHost");
            Require(networkServer, "if (enableDiscovery)", "discovery suppression for two-process smoke");
            Require(networkServer, "if (Instance != null && Instance != this)", "authoritative server rejects duplicate Awake before replacing its singleton");
            Require(networkServer, "DontDestroyOnLoad(gameObject)", "authoritative server owner persists across scene synchronization");
            Require(networkClient, "TryConfigureDirectClient(transport, securityDirectory", "client public-certificate directory");
            Require(networkClient, "ValidateEncryptedTransport(manager, transport, \"client-prestart\")",
                "LAN client must verify DTLS before StartClient");
            Require(networkClient, "client-poststart", "LAN client must verify DTLS after StartClient");
            Require(networkClient, "relay-client-poststart", "Relay client must verify DTLS after StartClient");
            Require(transportSecurity, "TryValidateConfiguredTransport", "actual NetworkManager transport must be validated");
            Require(transportSecurity, "ReferenceEquals(manager.NetworkConfig.NetworkTransport, transport)",
                "the encrypted UnityTransport must be the one actually used by NetworkManager");
            Require(transportSecurity, "Path.Combine(Application.persistentDataPath, SecurityDirectoryName)",
                "normal sessions retain their default security directory");
            if (CountOccurrences(transportSecurity, "transport.UseEncryption = true;") < 3 ||
                transportSecurity.Contains("TEMPORARY LOCAL TRANSPORT DIAGNOSTIC"))
                throw new InvalidOperationException("Direct LAN host/client and Relay must all enable UTP DTLS encryption.");
            if (transportSecurity.Contains("LanNetworkSmokeOptions.Current"))
                throw new InvalidOperationException("LanTransportSecurity default paths must not be globally overridden by the smoke harness.");

            Require(powershell, "New-LanCertificate.ps1", "temporary DTLS certificate generation");
            Require(powershell, "/CN=pavo-lan-host", "OpenSSL certificate common name must match the pinned DTLS server name");
            Require(powershell, "subjectAltName=DNS:pavo-lan-host", "OpenSSL certificate SAN must match the pinned DTLS server name");
            Require(certificateGenerator, "CN=pavo-lan-host", "PowerShell 7 certificate common name must match the pinned DTLS server name");
            Require(certificateGenerator, "AddDnsName('pavo-lan-host')", "PowerShell 7 certificate SAN must match the pinned DTLS server name");
            Require(certificateGenerator, "RSACng(3072)", "Windows PowerShell 5.1 must generate the host key with CNG");
            Require(certificateGenerator, "CngKeyBlobFormat]::Pkcs8PrivateBlob", "Windows PowerShell 5.1 must export a PKCS#8 private key accepted by Unity Transport");
            Require(certificateGenerator, "BEGIN PRIVATE KEY", "PowerShell 5.1 certificate fallback must emit a PKCS#8 PEM envelope");
            Require(powershell, "-or [string]::IsNullOrWhiteSpace($OpenSslPath)", "PowerShell 5.1 must use the built-in certificate generator when OpenSSL is unavailable");
            Require(powershell, "Start-Process -FilePath $resolvedPlayer", "separate Player process launch");
            Require(powershell, "--role', 'host", "host command line");
            Require(powershell, "--role', 'client", "client command line");
            Require(powershell, "lan-server-cert.pem", "public certificate copy");
            Require(powershell, "lan-server-key.pem", "private key exclusion check");
            Require(powershell, "allProcessesStopped", "process exit confirmation before temp cleanup");
            Require(powershell, "$success -and $allProcessesStopped", "failed smoke logs must be preserved until diagnosis");
            Require(powershell, "BUILD_ID=pvzecopavo-lan-additive-sync-20261221.7", "PowerShell runner must reject stale Player builds");
            Require(powershell, "SCENE_SYNC_REUSE_PASS", "PowerShell runner must require successful additive scene reuse");
            Require(powershell, "TRANSPORT_SECURITY role=host-poststart", "PowerShell runner must require host DTLS after StartHost");
            Require(powershell, "TRANSPORT_SECURITY role=client-poststart", "PowerShell runner must require client DTLS after StartClient");
            Require(powershell, "lan-server-key.pem", "smoke cleanup must remove the ephemeral host private key after both Players stop");
            Require(powershell, "Remove-Item -LiteralPath $tempRoot -Recurse -Force", "generated-root-only cleanup");
            if (powershell.Contains("Copy-Item -LiteralPath (Join-Path $hostSecurity 'lan-server-key.pem')"))
                throw new InvalidOperationException("The host private key must never be copied into the client security directory.");
        }

        private static string Read(string relativePath)
        {
            if (!File.Exists(relativePath))
                throw new FileNotFoundException("LAN smoke audit source is missing.", relativePath);
            return File.ReadAllText(relativePath);
        }

        private static string ReadGuid(string meta)
        {
            const string prefix = "guid: ";
            int start = meta.IndexOf(prefix, StringComparison.Ordinal);
            if (start < 0)
                throw new InvalidOperationException("LAN smoke guard meta is missing its GUID.");
            start += prefix.Length;
            int end = meta.IndexOfAny(new[] { '\r', '\n' }, start);
            if (end < 0)
                end = meta.Length;
            string guid = meta.Substring(start, end - start).Trim();
            if (guid.Length != 32)
                throw new InvalidOperationException("LAN smoke guard meta has an invalid GUID.");
            return guid;
        }

        private static void Require(string source, string token, string contract)
        {
            if (!source.Contains(token))
                throw new InvalidOperationException("LAN smoke contract missing: " + contract + " (" + token + ").");
        }

        private static void EnsureBefore(string source, string first, string second, string error)
        {
            int firstIndex = source.IndexOf(first, StringComparison.Ordinal);
            int secondIndex = source.IndexOf(second, StringComparison.Ordinal);
            if (firstIndex < 0 || secondIndex < 0 || firstIndex >= secondIndex)
                throw new InvalidOperationException(error);
        }

        private static int CountOccurrences(string source, string token)
        {
            int count = 0;
            int offset = 0;
            while ((offset = source.IndexOf(token, offset, StringComparison.Ordinal)) >= 0)
            {
                count++;
                offset += token.Length;
            }
            return count;
        }
    }
}
