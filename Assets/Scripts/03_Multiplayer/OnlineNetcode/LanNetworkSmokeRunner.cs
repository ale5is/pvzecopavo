using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Player-only two-process LAN/DTLS smoke. It deliberately exercises the real
/// scene-owned session service and never treats StartClient acceptance as a handshake.
/// </summary>
public sealed class LanNetworkSmokeRunner : MonoBehaviour
{
    private const string LogPrefix = "[PAVO_LAN_SMOKE] ";
    private const string BuildIdentity = "pvzecopavo-lan-additive-sync-20261221.7";
    private const float ShutdownTimeoutSeconds = 8f;
    private const float PostHandshakeHoldSeconds = 4f;
    private static readonly string[] ExpectedSynchronizedScenes =
    {
        FrontendCatalogSceneBootstrap.GameplaySceneName,
        FrontendCatalogSceneBootstrap.CoreServicesSceneName,
        FrontendCatalogSceneBootstrap.WorldRuntimeSceneName,
        FrontendCatalogSceneBootstrap.GameplayWorldSceneName,
        FrontendCatalogSceneBootstrap.GameplayEffectsSceneName,
        FrontendCatalogSceneBootstrap.CameraPresentationSceneName,
        FrontendCatalogSceneBootstrap.GameplayUISceneName,
        FrontendCatalogSceneBootstrap.CatalogSceneName,
        FrontendCatalogSceneBootstrap.MultiplayerSceneName,
        FrontendCatalogSceneBootstrap.WorldLightingSceneName
    };

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetLongPathName(string shortPath, StringBuilder longPath, uint bufferLength);

    private static bool bootstrapStarted;

    private MultiplayerSessionService sessionService;
    private bool clientJoinStarted;
    private bool connectionEstablished;
    private int exitCode = 1;
    private bool finishStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetBootstrapState()
    {
        bootstrapStarted = false;
        LanNetworkSmokeOptions.SetCurrent(null);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BootstrapFromCommandLine()
    {
        string[] arguments = Environment.GetCommandLineArgs();
        if (bootstrapStarted)
            return;

        if (!LanNetworkSmokeOptions.TryBeginBootstrap(
                arguments, out LanNetworkSmokeOptions options, out string parseError))
        {
            if (LanNetworkSmokeOptions.WasRequested)
                Application.Quit(2);
            return;
        }

        bootstrapStarted = true;
        if (Application.platform != RuntimePlatform.WindowsPlayer)
        {
            Debug.LogError(LogPrefix + "FAIL this harness requires a Windows Player build.");
            Application.Quit(2);
            return;
        }

        if (!ValidateIsolatedDirectories(options, out string directoryError))
        {
            LanNetworkSmokeOptions.SetStartupError(directoryError);
            Debug.LogError(LogPrefix + "FAIL unsafe smoke directories: " + directoryError);
            Application.Quit(2);
            return;
        }

        LanNetworkSmokeOptions.PublishValidated(options);
        Application.runInBackground = true;

        GameObject runnerObject = new GameObject("LanNetworkSmokeRunner");
        DontDestroyOnLoad(runnerObject);
        runnerObject.AddComponent<LanNetworkSmokeRunner>();
        Debug.Log(LogPrefix + "BUILD_ID=" + BuildIdentity + " unity=" + Application.unityVersion +
            " version=" + Application.version);
        Debug.Log(LogPrefix + "BOOTSTRAP role=" + options.Role +
            " nonce=" + options.SessionNonce + " port=" + options.Port);
    }

    private void Start()
    {
        StartCoroutine(RunSmoke());
    }

    private IEnumerator RunSmoke()
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(RunSmokeCore());
        while (stack.Count > 0)
        {
            IEnumerator current = stack.Peek();
            bool moved;
            object yielded = null;
            try
            {
                moved = current.MoveNext();
                if (moved)
                    yielded = current.Current;
            }
            catch (Exception exception)
            {
                Fail("unhandled smoke coroutine exception: " + exception);
                DisposeEnumerators(stack);
                break;
            }

            if (!moved)
            {
                DisposeEnumerator(stack.Pop());
                continue;
            }

            if (yielded is IEnumerator nested)
            {
                stack.Push(nested);
                continue;
            }

            yield return yielded;
        }

        IEnumerator finish = FinishAndQuit();
        while (true)
        {
            bool moved;
            object yielded = null;
            try
            {
                moved = finish.MoveNext();
                if (moved)
                    yielded = finish.Current;
            }
            catch (Exception exception)
            {
                exitCode = 1;
                Debug.LogException(exception);
                Debug.LogError(LogPrefix + "FAIL exception during shutdown: " + exception.Message);
                try
                {
                    if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                        NetworkManager.Singleton.Shutdown();
                }
                catch (Exception shutdownException)
                {
                    Debug.LogException(shutdownException);
                }
                Application.Quit(1);
                yield break;
            }

            if (!moved)
            {
                DisposeEnumerator(finish);
                yield break;
            }

            yield return yielded;
        }
    }

    private IEnumerator RunSmokeCore()
    {
        LanNetworkSmokeOptions options = LanNetworkSmokeOptions.Current;
        if (options == null)
        {
            Fail("runner started without parsed options");
            yield break;
        }

        float startupDeadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
        while (FrontendCatalogSceneBootstrap.IsRequired &&
               !FrontendCatalogSceneBootstrap.IsReady &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError) &&
               Time.realtimeSinceStartup < startupDeadline)
        {
            yield return null;
        }

        if (FrontendCatalogSceneBootstrap.IsRequired && !FrontendCatalogSceneBootstrap.IsReady)
        {
            Fail("frontend bootstrap did not become ready: " + FrontendCatalogSceneBootstrap.LoadError);
            yield break;
        }

        while ((GameManager.Instance == null || !GameManager.Instance.IsStartupReady) &&
               Time.realtimeSinceStartup < startupDeadline)
        {
            yield return null;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.IsStartupReady)
        {
            Fail("GameManager startup did not become ready");
            yield break;
        }

        if (gameManager.LocalPlayerSave == null ||
            !string.Equals(gameManager.LocalPlayerSave.playerName, options.PlayerName, StringComparison.Ordinal) ||
            gameManager.LocalPlayerSave.CmdEnable ||
            !string.IsNullOrEmpty(gameManager.lastSavePath) ||
            !PathEquals(gameManager.SavePath, options.SaveDirectory))
        {
            Fail("GameManager did not use the role-specific ephemeral profile and save root");
            yield break;
        }

        if (!Directory.Exists(options.SaveDirectory) || Directory.EnumerateFiles(options.SaveDirectory, "*", SearchOption.AllDirectories).Any())
        {
            Fail("isolated save root is missing or already contains files");
            yield break;
        }

        while ((NetworkManager.Singleton == null || FindSessionService() == null) &&
               Time.realtimeSinceStartup < startupDeadline)
        {
            yield return null;
        }

        NetworkManager networkManager = NetworkManager.Singleton;
        sessionService = FindSessionService();
        if (networkManager == null || sessionService == null || !sessionService.isActiveAndEnabled ||
            networkManager.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>() == null)
        {
            Fail("scene-owned MultiplayerSessionService or NetworkManager/UnityTransport is unavailable");
            yield break;
        }

        UnityTransport componentTransport = networkManager.GetComponent<UnityTransport>();
        UnityTransport configuredTransport = networkManager.NetworkConfig.NetworkTransport as UnityTransport;
        if (componentTransport == null || !ReferenceEquals(componentTransport, configuredTransport))
        {
            Fail("NetworkManager.NetworkConfig does not reference the UnityTransport configured by the LAN session services");
            yield break;
        }
        networkManager.LogLevel = LogLevel.Developer;
        if (!networkManager.NetworkConfig.EnableSceneManagement)
        {
            Fail("NGO scene management must remain enabled so the smoke exercises production scene synchronization");
            yield break;
        }
        Debug.Log(LogPrefix + "TRANSPORT_CONFIG id=" + configuredTransport.GetInstanceID() +
            " protocol=" + configuredTransport.Protocol + " encryption=" + configuredTransport.UseEncryption +
            " address=" + configuredTransport.ConnectionData.Address + " port=" + configuredTransport.ConnectionData.Port +
            " listen=" + configuredTransport.ConnectionData.ServerListenAddress);

        float sessionDeadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
        if (options.IsHost)
            yield return RunHost(options, gameManager, networkManager, sessionDeadline);
        else
            yield return RunClient(options, gameManager, networkManager, sessionDeadline);
    }

    private void DisposeEnumerators(Stack<IEnumerator> stack)
    {
        while (stack.Count > 0)
            DisposeEnumerator(stack.Pop());
    }

    private static void DisposeEnumerator(IEnumerator enumerator)
    {
        try
        {
            (enumerator as IDisposable)?.Dispose();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private IEnumerator RunHost(
        LanNetworkSmokeOptions options,
        GameManager gameManager,
        NetworkManager networkManager,
        float deadline)
    {
        Action<ulong> onClientConnected = clientId =>
            Debug.Log(LogPrefix + "NGO_CLIENT_CONNECTED role=host clientId=" + clientId);
        Action<ulong> onClientDisconnected = clientId =>
            Debug.LogWarning(LogPrefix + "NGO_CLIENT_DISCONNECTED role=host clientId=" + clientId);
        NetworkSceneManager.SceneEventDelegate onSceneEvent = sceneEvent =>
            Debug.Log(LogPrefix + "SCENE_EVENT role=host type=" + sceneEvent.SceneEventType +
                " scene=" + sceneEvent.SceneName + " clientId=" + sceneEvent.ClientId);
        NetworkSceneManager sceneManager = null;
        networkManager.OnClientConnectedCallback += onClientConnected;
        networkManager.OnClientDisconnectCallback += onClientDisconnected;
        try
        {
        Task<MultiplayerSessionResult> startTask = sessionService.StartLocalHostAsync(
            options.Port, string.Empty, options.SecurityDirectory, enableDiscovery: false);
        while (!startTask.IsCompleted && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (!startTask.IsCompleted || startTask.IsCanceled || startTask.IsFaulted || !startTask.Result.Success)
        {
            string reason = !startTask.IsCompleted ? "host start timed out" :
                startTask.IsFaulted ? startTask.Exception?.GetBaseException().Message :
                startTask.IsCanceled ? "host start was cancelled" : startTask.Result.ErrorMessage;
            Fail("host could not start: " + reason);
            yield break;
        }

        if (networkManager.SceneManager == null ||
            networkManager.SceneManager.ClientSynchronizationMode != LoadSceneMode.Additive)
        {
            Fail("host did not configure additive initial client scene synchronization");
            yield break;
        }

        sceneManager = networkManager.SceneManager;
        if (sceneManager != null)
            sceneManager.OnSceneEvent += onSceneEvent;
        LogTransportState("host-after-start", networkManager);
        Debug.Log(LogPrefix + "HOST_STARTED port=" + options.Port +
            " name=" + gameManager.LocalPlayerSave.playerName + " discovery=disabled");

        // Give the client the full configured handshake window after the listener is ready;
        // slow host startup must not consume the peer-connect budget.
        deadline = Time.realtimeSinceStartup + options.TimeoutSeconds;

        OnlineNetworkServer server = OnlineNetworkServer.Instance;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (NetworkManager.Singleton != null && server != null &&
                networkManager.ConnectedClientsIds.Count >= 2 &&
                server.GetAllPlayerNameList().Contains(options.PeerPlayerName, StringComparer.Ordinal))
            {
                Debug.Log(LogPrefix + "HOST_HANDSHAKE_CONFIRMED clients=" +
                    networkManager.ConnectedClientsIds.Count + " peer=" + options.PeerPlayerName);
                exitCode = 0;
                Debug.Log(LogPrefix + "PASS role=host nonce=" + options.SessionNonce);
                yield return new WaitForSecondsRealtime(PostHandshakeHoldSeconds);
                yield break;
            }
            yield return null;
        }

        Fail("host did not observe two connected clients and the expected peer name; connectedIds=" +
            string.Join(",", networkManager.ConnectedClientsIds) + "; playerNames=" +
            string.Join(",", server != null ? server.GetAllPlayerNameList() : new List<string>()));
        }
        finally
        {
            networkManager.OnClientConnectedCallback -= onClientConnected;
            networkManager.OnClientDisconnectCallback -= onClientDisconnected;
            if (sceneManager != null)
                sceneManager.OnSceneEvent -= onSceneEvent;
        }
    }

    private IEnumerator RunClient(
        LanNetworkSmokeOptions options,
        GameManager gameManager,
        NetworkManager networkManager,
        float deadline)
    {
        Action onConnectionEstablished = () => connectionEstablished = true;
        OnlineNetworkClient onlineClient = OnlineNetworkClient.Instance;
        if (onlineClient == null)
        {
            Fail("persistent OnlineNetworkClient singleton is unavailable before local join");
            yield break;
        }
        Action<ulong> onClientConnected = clientId =>
            Debug.Log(LogPrefix + "NGO_CLIENT_CONNECTED role=client clientId=" + clientId +
                " localId=" + networkManager.LocalClientId + " manager=" + networkManager.GetInstanceID() +
                " singleton=" + (NetworkManager.Singleton != null ? NetworkManager.Singleton.GetInstanceID().ToString() : "missing") +
                " isClient=" + networkManager.IsClient + " isServer=" + networkManager.IsServer);
        Action<ulong> onClientDisconnected = clientId =>
            Debug.LogWarning(LogPrefix + "NGO_CLIENT_DISCONNECTED role=client clientId=" + clientId +
                " localId=" + networkManager.LocalClientId);
        bool sceneSyncCompleted = false;
        NetworkSceneManager.SceneEventDelegate onSceneEvent = sceneEvent =>
        {
            Debug.Log(LogPrefix + "SCENE_EVENT role=client type=" + sceneEvent.SceneEventType +
                " scene=" + sceneEvent.SceneName + " clientId=" + sceneEvent.ClientId);
            if (sceneEvent.SceneEventType == SceneEventType.SynchronizeComplete)
                sceneSyncCompleted = true;
        };
        NetworkSceneManager sceneManager = null;
        onlineClient.ConnectionEstablished += onConnectionEstablished;
        networkManager.OnClientConnectedCallback += onClientConnected;
        networkManager.OnClientDisconnectCallback += onClientDisconnected;
        try
        {
            if (!sessionService.TryJoinLocal(
                    options.HostAddress, options.Port, string.Empty, options.SecurityDirectory, out string joinError))
            {
                Fail("TryJoinLocal rejected the start request: " + joinError);
                yield break;
            }

            clientJoinStarted = true;
            // NGO creates NetworkSceneManager inside StartClient. Subscribe
            // immediately after the synchronous start request, before any
            // transport or scene synchronization can complete.
            sceneManager = networkManager.SceneManager;
            if (sceneManager == null)
            {
                Fail("NetworkSceneManager was not created by the accepted StartClient request");
                yield break;
            }
            sceneManager.OnSceneEvent += onSceneEvent;
            LogTransportState("client-after-start", networkManager);
            Debug.Log(LogPrefix + "CLIENT_JOIN_ACCEPTED host=" + options.HostAddress + " port=" + options.Port);

            while ((!connectionEstablished || !gameManager.isOnline || !sceneSyncCompleted) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            if (!connectionEstablished || !gameManager.isOnline ||
                !sceneSyncCompleted || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient ||
                sceneManager.ClientSynchronizationMode != LoadSceneMode.Additive)
            {
                Fail("StartClient was accepted but ConnectionEstablished/isOnline handshake was not observed; " +
                    "ngConnected=" + networkManager.IsConnectedClient + " localId=" + networkManager.LocalClientId +
                    " connectedIds=" + string.Join(",", networkManager.ConnectedClientsIds) +
                    " sceneSyncCompleted=" + sceneSyncCompleted +
                    " sceneSyncMode=" + (sceneManager != null ? sceneManager.ClientSynchronizationMode.ToString() : "missing"));
                yield break;
            }

            // Allow Unity's deferred Destroy calls for any rejected duplicate singleton to settle
            // before asserting that NGO reused the already-loaded additive scenes.
            yield return null;
            if (!ValidateSynchronizedSceneOwnership(sessionService, onlineClient, networkManager, out string sceneError))
            {
                Fail("additive scene synchronization did not preserve unique runtime owners: " + sceneError);
                yield break;
            }

            Debug.Log(LogPrefix + "CLIENT_HANDSHAKE_ESTABLISHED local=" + options.PlayerName +
                " host=" + options.HostAddress + " port=" + options.Port);
            exitCode = 0;
            Debug.Log(LogPrefix + "PASS role=client nonce=" + options.SessionNonce);
            yield return new WaitForSecondsRealtime(PostHandshakeHoldSeconds);
        }
        finally
        {
            onlineClient.ConnectionEstablished -= onConnectionEstablished;
            networkManager.OnClientConnectedCallback -= onClientConnected;
            networkManager.OnClientDisconnectCallback -= onClientDisconnected;
            if (sceneManager != null)
                sceneManager.OnSceneEvent -= onSceneEvent;
        }
    }

    private IEnumerator FinishAndQuit()
    {
        if (finishStarted)
            yield break;
        finishStarted = true;

        NetworkManager networkManager = NetworkManager.Singleton;
        sessionService = FindSessionService();
        if (sessionService != null)
        {
            if (LanNetworkSmokeOptions.Current != null && LanNetworkSmokeOptions.Current.IsClient &&
                clientJoinStarted && !connectionEstablished)
            {
                sessionService.CancelPendingClientJoin();
            }
            else
            {
                sessionService.Leave();
            }
        }
        else if (networkManager != null && networkManager.IsListening)
        {
            networkManager.Shutdown();
        }

        float shutdownDeadline = Time.realtimeSinceStartup + ShutdownTimeoutSeconds;
        while (networkManager != null && networkManager.IsListening &&
               Time.realtimeSinceStartup < shutdownDeadline)
        {
            yield return null;
        }

        if (networkManager != null && networkManager.IsListening)
        {
            Debug.LogError(LogPrefix + "FAIL NetworkManager did not shut down cleanly");
            networkManager.Shutdown();
            exitCode = 1;
        }

        LanNetworkSmokeOptions options = LanNetworkSmokeOptions.Current;
        if (options != null)
        {
            string certificatePath = Path.Combine(options.SecurityDirectory, LanTransportSecurity.ServerCertificateFileName);
            string privateKeyPath = Path.Combine(options.SecurityDirectory, LanTransportSecurity.ServerPrivateKeyFileName);
            if (!File.Exists(certificatePath) || (options.IsHost != File.Exists(privateKeyPath)))
            {
                Debug.LogError(LogPrefix + "FAIL role-specific DTLS certificate/key state changed during the session");
                exitCode = 1;
            }
        }

        if (options != null && Directory.Exists(options.SaveDirectory))
        {
            int saveFileCount = Directory.EnumerateFiles(options.SaveDirectory, "*", SearchOption.AllDirectories).Count();
            if (saveFileCount != 0)
            {
                Debug.LogError(LogPrefix + "FAIL isolated save root contains " + saveFileCount + " file(s)");
                exitCode = 1;
            }
            else
            {
                Debug.Log(LogPrefix + "PERSISTENCE_ISOLATED saveFiles=0 lastSavePath=empty");
            }
        }

        Debug.Log(LogPrefix + "EXIT code=" + exitCode);
        yield return new WaitForSecondsRealtime(0.25f);
        Application.Quit(exitCode);
    }

    private void Fail(string message)
    {
        exitCode = 1;
        Debug.LogError(LogPrefix + "FAIL " + message);
    }

    private static MultiplayerSessionService FindSessionService()
    {
        MultiplayerSessionService[] services = FindObjectsOfType<MultiplayerSessionService>(true)
            .Where(service => service != null && service.isActiveAndEnabled)
            .ToArray();
        if (services.Length != 1)
            return null;
        return services[0];
    }

    private static bool ValidateSynchronizedSceneOwnership(
        MultiplayerSessionService originalSessionService,
        OnlineNetworkClient originalOnlineClient,
        NetworkManager originalNetworkManager,
        out string error)
    {
        foreach (string expectedScene in ExpectedSynchronizedScenes)
        {
            int loadedCount = 0;
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (scene.IsValid() && scene.isLoaded &&
                    string.Equals(scene.name, expectedScene, StringComparison.Ordinal))
                {
                    loadedCount++;
                }
            }

            if (loadedCount != 1)
            {
                error = expectedScene + " loaded scene count=" + loadedCount + " (expected 1)";
                return false;
            }
        }

        int sessionServiceCount = FindObjectsOfType<MultiplayerSessionService>(true)
            .Count(service => service != null && service.isActiveAndEnabled);
        int onlineClientCount = FindObjectsOfType<OnlineNetworkClient>(true).Length;
        int onlineServerCount = FindObjectsOfType<OnlineNetworkServer>(true).Length;
        int networkManagerCount = FindObjectsOfType<NetworkManager>(true).Length;
        MultiplayerSessionService currentSessionService = FindSessionService();
        bool sameSessionService = ReferenceEquals(currentSessionService, originalSessionService);
        bool sameOnlineClient = ReferenceEquals(OnlineNetworkClient.Instance, originalOnlineClient);
        bool sameNetworkManager = ReferenceEquals(NetworkManager.Singleton, originalNetworkManager);
        if (sessionServiceCount != 1 || onlineClientCount != 1 || onlineServerCount != 1 || networkManagerCount != 1 ||
            !sameSessionService || !sameOnlineClient || !sameNetworkManager)
        {
            error = "owners sessionService=" + sessionServiceCount +
                " onlineClient=" + onlineClientCount +
                " onlineServer=" + onlineServerCount +
                " networkManager=" + networkManagerCount +
                " sameSessionService=" + sameSessionService +
                " sameOnlineClient=" + sameOnlineClient +
                " sameNetworkManager=" + sameNetworkManager;
            return false;
        }

        error = null;
        Debug.Log(LogPrefix + "SCENE_SYNC_REUSE_PASS scenes=" + ExpectedSynchronizedScenes.Length +
            " sessionServices=1 onlineClients=1 onlineServers=1 networkManagers=1");
        return true;
    }

    private static void LogTransportState(string stage, NetworkManager networkManager)
    {
        Unity.Netcode.Transports.UTP.UnityTransport transport = networkManager != null
            ? networkManager.NetworkConfig.NetworkTransport as Unity.Netcode.Transports.UTP.UnityTransport
            : null;
        if (transport == null)
        {
            Debug.LogError(LogPrefix + "TRANSPORT_STATE stage=" + stage + " transport=missing");
            return;
        }

        Debug.Log(LogPrefix + "TRANSPORT_STATE stage=" + stage +
            " id=" + transport.GetInstanceID() +
            " sameConfiguredTransport=" + ReferenceEquals(transport, networkManager.GetComponent<UnityTransport>()) +
            " protocol=" + transport.Protocol + " encryption=" + transport.UseEncryption +
            " address=" + transport.ConnectionData.Address + " port=" + transport.ConnectionData.Port +
            " listen=" + transport.ConnectionData.ServerListenAddress +
            " clientSyncMode=" + (networkManager.SceneManager != null ? networkManager.SceneManager.ClientSynchronizationMode.ToString() : "missing") +
            " listening=" + networkManager.IsListening + " client=" + networkManager.IsClient +
            " server=" + networkManager.IsServer);
    }

    private static bool ValidateIsolatedDirectories(LanNetworkSmokeOptions options, out string error)
    {
        error = null;
        try
        {
            string persistentRoot = Path.GetFullPath(Application.persistentDataPath);
            if (IsSameOrChildPath(options.SaveDirectory, persistentRoot) ||
                IsSameOrChildPath(options.SecurityDirectory, persistentRoot))
            {
                error = "save/security roots must not be inside Application.persistentDataPath";
                return false;
            }

            string saveParent = Directory.GetParent(options.SaveDirectory)?.FullName;
            string securityParent = Directory.GetParent(options.SecurityDirectory)?.FullName;
            string tempRoot = Path.GetFullPath(Path.GetTempPath());
            string expectedSaveName = options.IsHost ? "host-save" : "client-save";
            string expectedSecurityName = options.IsHost ? "host-security" : "client-security";
            bool sameParent = !string.IsNullOrWhiteSpace(saveParent) && PathEquals(saveParent, securityParent);
            bool expectedNames = string.Equals(
                    Path.GetFileName(options.SaveDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                    expectedSaveName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(
                    Path.GetFileName(options.SecurityDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                    expectedSecurityName, StringComparison.OrdinalIgnoreCase);
            bool underTemp = !string.IsNullOrWhiteSpace(saveParent) && IsSameOrChildPath(saveParent, tempRoot);
            if (!sameParent || !expectedNames || !underTemp)
            {
                error = "role directories must be expected siblings inside the system-temp root; saveParent=" + saveParent +
                    "; securityParent=" + securityParent + "; tempRoot=" + tempRoot +
                    "; sameParent=" + sameParent + "; expectedNames=" + expectedNames + "; underTemp=" + underTemp;
                return false;
            }

            string ownershipMarker = Path.Combine(saveParent, ".pavo-lan-smoke-owned");
            if (!File.Exists(ownershipMarker) ||
                (File.GetAttributes(ownershipMarker) & FileAttributes.ReparsePoint) != 0 ||
                !string.Equals(File.ReadAllText(ownershipMarker), options.SessionNonce, StringComparison.Ordinal))
            {
                error = "system-temp root ownership marker does not match the session nonce";
                return false;
            }

            if (!Directory.Exists(options.SaveDirectory))
            {
                error = "isolated save directory does not exist";
                return false;
            }

            if ((File.GetAttributes(options.SaveDirectory) & FileAttributes.ReparsePoint) != 0 ||
                (File.GetAttributes(saveParent) & FileAttributes.ReparsePoint) != 0)
            {
                error = "smoke root/save directory cannot be a reparse point";
                return false;
            }

            if (Directory.EnumerateFileSystemEntries(options.SaveDirectory).Any())
            {
                error = "isolated save directory must be empty before the Player starts";
                return false;
            }

            if (!Directory.Exists(options.SecurityDirectory))
            {
                error = "security directory does not exist";
                return false;
            }

            FileAttributes securityAttributes = File.GetAttributes(options.SecurityDirectory);
            if ((securityAttributes & FileAttributes.ReparsePoint) != 0)
            {
                error = "security directory is a reparse point";
                return false;
            }

            string certificatePath = Path.Combine(options.SecurityDirectory, LanTransportSecurity.ServerCertificateFileName);
            string privateKeyPath = Path.Combine(options.SecurityDirectory, LanTransportSecurity.ServerPrivateKeyFileName);
            if (!File.Exists(certificatePath))
            {
                error = "server certificate is missing";
                return false;
            }

            bool privateKeyExists = File.Exists(privateKeyPath);
            if (options.IsHost != privateKeyExists)
            {
                error = options.IsHost
                    ? "host private key is missing"
                    : "client security directory must contain only the public certificate, not the private key";
                return false;
            }

            if ((File.GetAttributes(certificatePath) & FileAttributes.ReparsePoint) != 0 ||
                (privateKeyExists && (File.GetAttributes(privateKeyPath) & FileAttributes.ReparsePoint) != 0))
            {
                error = "certificate/key files cannot be reparse points";
                return false;
            }

            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private static bool IsSameOrChildPath(string candidate, string parent)
    {
        string normalizedCandidate = GetCanonicalFullPath(candidate)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string normalizedParent = GetCanonicalFullPath(parent)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return string.Equals(normalizedCandidate, normalizedParent, StringComparison.OrdinalIgnoreCase) ||
               normalizedCandidate.StartsWith(normalizedParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static bool PathEquals(string first, string second)
    {
        return string.Equals(GetCanonicalFullPath(first), GetCanonicalFullPath(second), StringComparison.OrdinalIgnoreCase);
    }

    private static string GetCanonicalFullPath(string path)
    {
        string fullPath = Path.GetFullPath(path);
        var buffer = new StringBuilder(32768);
        uint length = GetLongPathName(fullPath, buffer, (uint)buffer.Capacity);
        if (length == 0 || length >= buffer.Capacity)
            throw new IOException("Could not canonicalize a smoke directory path for safe comparison: " + fullPath,
                new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
        return buffer.ToString();
    }
}
