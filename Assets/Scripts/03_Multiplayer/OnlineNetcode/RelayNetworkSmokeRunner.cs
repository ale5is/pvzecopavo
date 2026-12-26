using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Two-independent-Player live Unity Relay acceptance test. Uses the
/// production MultiplayerSessionService, Authentication, Relay allocation,
/// UDP transport, NGO and application handshake.
/// </summary>
public sealed class RelayNetworkSmokeRunner : MonoBehaviour
{
    private const string Flag = "--pavo-relay-smoke";
    private const string LogPrefix = "[PAVO_RELAY_SMOKE] ";
    private const float ShutdownTimeoutSeconds = 8f;
    private const float PostHandshakeHoldSeconds = 4f;
    private static readonly string[] ExpectedScenes =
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

    private static bool bootstrapStarted;
    private MultiplayerSessionService sessionService;
    private bool clientJoinStarted;
    private bool connectionEstablished;
    private bool finishStarted;
    private int exitCode = 1;
    private string joinCodeFile;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        string[] arguments = Environment.GetCommandLineArgs();
        if (bootstrapStarted || !arguments.Any(argument => string.Equals(argument, Flag, StringComparison.Ordinal)))
            return;

        bootstrapStarted = true;
        string[] lanArguments = arguments.Where(argument => !string.Equals(argument, Flag, StringComparison.Ordinal)).ToArray();
        if (!LanNetworkSmokeOptions.TryBeginBootstrap(lanArguments, out LanNetworkSmokeOptions options, out string parseError))
        {
            Debug.LogError(LogPrefix + "FAIL invalid options: " + parseError);
            Application.Quit(2);
            return;
        }

        string directoryError = null;
        if (Application.platform != RuntimePlatform.WindowsPlayer ||
            !LanNetworkSmokeRunner.ValidateIsolatedDirectories(options, out directoryError))
        {
            Debug.LogError(LogPrefix + "FAIL unsupported platform or unsafe isolated directories: " + directoryError);
            Application.Quit(2);
            return;
        }

        string codeFile = Environment.GetEnvironmentVariable("PAVO_RELAY_SMOKE_JOIN_FILE");
        if (string.IsNullOrWhiteSpace(codeFile) || !Path.IsPathRooted(codeFile))
        {
            Debug.LogError(LogPrefix + "FAIL PAVO_RELAY_SMOKE_JOIN_FILE must be an absolute path.");
            Application.Quit(2);
            return;
        }

        string fullCodeFile = Path.GetFullPath(codeFile);
        if (fullCodeFile.StartsWith(Path.GetFullPath(Application.persistentDataPath) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError(LogPrefix + "FAIL join-code file cannot be inside persistentDataPath.");
            Application.Quit(2);
            return;
        }

        LanNetworkSmokeOptions.PublishValidated(options);
        GameObject runner = new GameObject(nameof(RelayNetworkSmokeRunner));
        DontDestroyOnLoad(runner);
        runner.AddComponent<RelayNetworkSmokeRunner>().joinCodeFile = fullCodeFile;
        Application.runInBackground = true;
        Debug.Log(LogPrefix + "BOOTSTRAP role=" + options.Role + " nonce=" + options.SessionNonce +
            " unity=" + Application.unityVersion + " version=" + Application.version);
    }

    private void Start() => StartCoroutine(Run());

    private IEnumerator Run()
    {
        LanNetworkSmokeOptions options = LanNetworkSmokeOptions.Current;
        float startupDeadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
        while (FrontendCatalogSceneBootstrap.IsRequired && !FrontendCatalogSceneBootstrap.IsReady &&
               string.IsNullOrEmpty(FrontendCatalogSceneBootstrap.LoadError) && Time.realtimeSinceStartup < startupDeadline)
            yield return null;

        while ((GameManager.Instance == null || !GameManager.Instance.IsStartupReady) &&
               Time.realtimeSinceStartup < startupDeadline)
            yield return null;

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.IsStartupReady || gameManager.LocalPlayerSave == null ||
            gameManager.LocalPlayerSave.playerName != options.PlayerName || gameManager.LocalPlayerSave.CmdEnable ||
            !string.IsNullOrEmpty(gameManager.lastSavePath) ||
            !string.Equals(Path.GetFullPath(gameManager.SavePath), Path.GetFullPath(options.SaveDirectory), StringComparison.OrdinalIgnoreCase))
        {
            Fail("GameManager did not start with the expected isolated profile/save root");
            yield return FinishAndQuit();
            yield break;
        }

        while ((NetworkManager.Singleton == null || FindSessionService() == null) &&
               Time.realtimeSinceStartup < startupDeadline)
            yield return null;

        NetworkManager manager = NetworkManager.Singleton;
        sessionService = FindSessionService();
        if (manager == null || sessionService == null || !sessionService.isActiveAndEnabled ||
            manager.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>() == null ||
            !manager.NetworkConfig.EnableSceneManagement)
        {
            Fail("production MultiplayerSessionService/NetworkManager/UnityTransport is unavailable");
            yield return FinishAndQuit();
            yield break;
        }

        manager.LogLevel = LogLevel.Developer;
        if (options.IsHost)
            yield return RunHost(options, manager);
        else
            yield return RunClient(options, manager);

        yield return FinishAndQuit();
    }

    private IEnumerator RunHost(LanNetworkSmokeOptions options, NetworkManager manager)
    {
        Action<ulong> connected = id => Debug.Log(LogPrefix + "NGO_CONNECTED role=host clientId=" + id);
        Action<ulong> disconnected = id => Debug.LogWarning(LogPrefix + "NGO_DISCONNECTED role=host clientId=" + id);
        manager.OnClientConnectedCallback += connected;
        manager.OnClientDisconnectCallback += disconnected;
        try
        {
            Task<MultiplayerSessionResult> start = sessionService.StartRelayHostAsync(string.Empty);
            float deadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
            while (!start.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!start.IsCompleted || start.IsFaulted || start.IsCanceled || !start.Result.Success ||
                string.IsNullOrWhiteSpace(start.Result.JoinCode))
            {
                Fail("Relay host allocation/start failed: " + (!start.IsCompleted ? "timeout" :
                    start.IsFaulted ? start.Exception?.GetBaseException().Message : start.Result.ErrorMessage));
                yield break;
            }

            string code = start.Result.JoinCode.Trim();
            File.WriteAllText(joinCodeFile, code);
            Debug.Log(LogPrefix + "HOST_ALLOCATION_READY codeLength=" + code.Length +
                " authenticated=" + (UnityServicesInitializer.Instance != null && UnityServicesInitializer.Instance.IsAuthenticated));
            if (manager.SceneManager == null || manager.SceneManager.ClientSynchronizationMode != LoadSceneMode.Additive)
            {
                Fail("Relay host did not configure additive client scene synchronization");
                yield break;
            }

            OnlineNetworkServer server = OnlineNetworkServer.Instance;
            deadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (manager.ConnectedClientsIds.Count >= 2 && server != null &&
                    server.GetAllPlayerNameList().Contains(options.PeerPlayerName, StringComparer.Ordinal))
                {
                    if (!ValidateScenesAndOwners(out string error))
                    {
                        Fail("host scene/owner validation failed: " + error);
                        yield break;
                    }
                    Debug.Log(LogPrefix + "HOST_HANDSHAKE_CONFIRMED clients=" + manager.ConnectedClientsIds.Count +
                        " peer=" + options.PeerPlayerName + " protocol=udp");
                    exitCode = 0;
                    Debug.Log(LogPrefix + "PASS role=host");
                    yield return new WaitForSecondsRealtime(PostHandshakeHoldSeconds);
                    yield break;
                }
                yield return null;
            }
            Fail("host did not observe the peer application handshake; connected=" +
                string.Join(",", manager.ConnectedClientsIds) + " players=" +
                string.Join(",", server != null ? server.GetAllPlayerNameList() : new System.Collections.Generic.List<string>()));
        }
        finally
        {
            manager.OnClientConnectedCallback -= connected;
            manager.OnClientDisconnectCallback -= disconnected;
        }
    }

    private IEnumerator RunClient(LanNetworkSmokeOptions options, NetworkManager manager)
    {
        float deadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
        while (!File.Exists(joinCodeFile) && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (!File.Exists(joinCodeFile))
        {
            Fail("timed out waiting for host join code");
            yield break;
        }

        string code = File.ReadAllText(joinCodeFile).Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            Fail("host join-code file was empty");
            yield break;
        }

        OnlineNetworkClient client = OnlineNetworkClient.Instance;
        if (client == null)
        {
            Fail("persistent OnlineNetworkClient is unavailable");
            yield break;
        }
        Action established = () => connectionEstablished = true;
        Action<ulong> connected = id => Debug.Log(LogPrefix + "NGO_CONNECTED role=client clientId=" + id);
        Action<ulong> disconnected = id => Debug.LogWarning(LogPrefix + "NGO_DISCONNECTED role=client clientId=" + id);
        client.ConnectionEstablished += established;
        manager.OnClientConnectedCallback += connected;
        manager.OnClientDisconnectCallback += disconnected;
        NetworkSceneManager sceneManager = null;
        bool sceneSyncCompleted = false;
        NetworkSceneManager.SceneEventDelegate sceneEvent = evt =>
        {
            Debug.Log(LogPrefix + "SCENE_EVENT type=" + evt.SceneEventType + " scene=" + evt.SceneName);
            if (evt.SceneEventType == SceneEventType.SynchronizeComplete)
                sceneSyncCompleted = true;
        };
        try
        {
            Task<MultiplayerSessionResult> join = sessionService.JoinRelayAsync(code, string.Empty);
            clientJoinStarted = true;
            deadline = Time.realtimeSinceStartup + options.TimeoutSeconds;
            while (!join.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!join.IsCompleted || join.IsFaulted || join.IsCanceled || !join.Result.Success)
            {
                Fail("Relay JoinAllocation/StartClient failed: " + (!join.IsCompleted ? "timeout" :
                    join.IsFaulted ? join.Exception?.GetBaseException().Message : join.Result.ErrorMessage));
                yield break;
            }

            sceneManager = manager.SceneManager;
            if (sceneManager == null)
            {
                Fail("NGO did not create NetworkSceneManager after Relay StartClient");
                yield break;
            }
            sceneManager.OnSceneEvent += sceneEvent;
            Debug.Log(LogPrefix + "CLIENT_JOIN_ACCEPTED authenticated=" +
                (UnityServicesInitializer.Instance != null && UnityServicesInitializer.Instance.IsAuthenticated));

            while ((!connectionEstablished || !GameManager.Instance.isOnline ||
                    (!sceneSyncCompleted && !AllExpectedScenesLoaded())) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            if (!connectionEstablished || !GameManager.Instance.isOnline || !manager.IsConnectedClient ||
                sceneManager.ClientSynchronizationMode != LoadSceneMode.Additive ||
                (!sceneSyncCompleted && !AllExpectedScenesLoaded()))
            {
                Fail("Relay transport/application handshake or additive scene sync timed out; connected=" +
                    manager.IsConnectedClient + " online=" + GameManager.Instance.isOnline +
                    " applicationHandshake=" + connectionEstablished + " scenesLoaded=" + AllExpectedScenesLoaded());
                yield break;
            }

            if (!ValidateScenesAndOwners(out string validationError))
            {
                Fail("client scene/owner validation failed: " + validationError);
                yield break;
            }

            exitCode = 0;
            Debug.Log(LogPrefix + "CLIENT_HANDSHAKE_ESTABLISHED peer=" + options.PeerPlayerName + " protocol=udp");
            Debug.Log(LogPrefix + "PASS role=client");
            yield return new WaitForSecondsRealtime(PostHandshakeHoldSeconds);
        }
        finally
        {
            client.ConnectionEstablished -= established;
            manager.OnClientConnectedCallback -= connected;
            manager.OnClientDisconnectCallback -= disconnected;
            if (sceneManager != null)
                sceneManager.OnSceneEvent -= sceneEvent;
        }
    }

    private IEnumerator FinishAndQuit()
    {
        if (finishStarted)
            yield break;
        finishStarted = true;
        NetworkManager manager = NetworkManager.Singleton;
        if (sessionService != null)
        {
            if (LanNetworkSmokeOptions.Current.IsClient && clientJoinStarted && !connectionEstablished)
                sessionService.CancelPendingClientJoin();
            else
                sessionService.Leave();
        }
        else if (manager != null && manager.IsListening)
            manager.Shutdown();

        float deadline = Time.realtimeSinceStartup + ShutdownTimeoutSeconds;
        while (manager != null && manager.IsListening && Time.realtimeSinceStartup < deadline)
            yield return null;
        if (manager != null && manager.IsListening)
        {
            manager.Shutdown();
            Fail("NetworkManager did not shut down cleanly");
        }

        LanNetworkSmokeOptions options = LanNetworkSmokeOptions.Current;
        if (Directory.Exists(options.SaveDirectory) && Directory.EnumerateFiles(options.SaveDirectory, "*", SearchOption.AllDirectories).Any())
            Fail("isolated save directory contains files after Relay test");
        Debug.Log(LogPrefix + "EXIT code=" + exitCode);
        yield return new WaitForSecondsRealtime(0.25f);
        Application.Quit(exitCode);
    }

    private static bool AllExpectedScenesLoaded()
    {
        foreach (string expected in ExpectedScenes)
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.IsValid() && scene.isLoaded && string.Equals(scene.name, expected, StringComparison.Ordinal))
                    count++;
            }
            if (count != 1)
                return false;
        }
        return true;
    }

    private static bool ValidateScenesAndOwners(out string error)
    {
        if (!AllExpectedScenesLoaded())
        {
            error = "expected additive scenes are not loaded exactly once";
            return false;
        }
        int sessionCount = FindObjectsOfType<MultiplayerSessionService>(true).Count(x => x != null && x.isActiveAndEnabled);
        int clientCount = FindObjectsOfType<OnlineNetworkClient>(true).Length;
        int serverCount = FindObjectsOfType<OnlineNetworkServer>(true).Length;
        int managerCount = FindObjectsOfType<NetworkManager>(true).Length;
        if (sessionCount != 1 || clientCount != 1 || serverCount != 1 || managerCount != 1 ||
            OnlineNetworkClient.Instance == null || NetworkManager.Singleton == null)
        {
            error = "owner counts session=" + sessionCount + " client=" + clientCount +
                " server=" + serverCount + " manager=" + managerCount;
            return false;
        }
        error = null;
        return true;
    }

    private static MultiplayerSessionService FindSessionService()
    {
        MultiplayerSessionService[] services = FindObjectsOfType<MultiplayerSessionService>(true)
            .Where(service => service != null && service.isActiveAndEnabled).ToArray();
        return services.Length == 1 ? services[0] : null;
    }

    private void Fail(string message)
    {
        exitCode = 1;
        Debug.LogError(LogPrefix + "FAIL " + message);
    }
}
