using SocketSave;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

public class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands
{
    public static OnlineNetworkServer Instance;

    [NonSerialized] private ISeedBankNetworkContext seedBankNetworkContext;

    private const string MessageName = "PVZ_ONLINE_MESSAGE";
    private const int MaxPacket = 1048576;
    private const int MaxChatCharacters = 512;
    private const int MaxChatPayloadCharacters = 8192;
    private const int DiscoveryPort = 47777;
    private const string DiscoveryRequest = "PVZ_DISCOVERY_REQUEST";
    private const string DiscoveryResponse = "PVZ_DISCOVERY_RESPONSE";
    private const string RelayConnectionType = "dtls";

    [Header("UI")]
    [SerializeField] private BattlePlayerList battlePlayerList;
    [SerializeField] private PlayerList playerList;

    public bool isServerOpen;
    public string LastLocalError { get; private set; }
    public string LastRelayError { get; private set; }

    private readonly List<PlayerInfo> players = new();
    private readonly Dictionary<ulong, PlayerInfo> clientPlayers = new();
    private readonly List<PlayerInfo> reConnectPlayer = new();
    private readonly List<PlayerInfo> handQuitPlayer = new();

    private PlayerInfo hostPlayer;
    private string hostPassword = "";

    private UdpClient discoverySocket;
    private Thread discoveryThread;
    private volatile bool discoveryRunning;

    private int discoveryGamePort = 7777;
    private string discoveryHostName = "Host";
    private string discoveryVersion = "";
    private bool discoveryPasswordRequired;
    private bool relayServerStarting;
    private int relayServerStartGeneration;

    private ReconnectCredentialStore reconnectCredentialStore;
    private ReconnectCredentialStore ReconnectCredentials
    {
        get
        {
            if (reconnectCredentialStore == null)
            {
                reconnectCredentialStore = new ReconnectCredentialStore(
                    () => Time.realtimeSinceStartup,
                    OnlineAuthProtocol.CurrentVersion);
            }

            return reconnectCredentialStore;
        }
    }

    private sealed class MessageRateWindow
    {
        public float WindowStarted;
        public int Count;
    }

    private readonly Dictionary<ulong, MessageRateWindow> connectionMessageRates = new();
    private readonly Dictionary<ulong, MessageRateWindow> gameMessageRates = new();
    private readonly Dictionary<ulong, MessageRateWindow> chatMessageRates = new();
    private readonly Dictionary<ulong, MessageRateWindow> toolMessageRates = new();
    private readonly Dictionary<ulong, MessageRateWindow> itemMessageRates = new();

    private int itemId;

    public int noHostPlayerNum => players.Count;
    public int ItemId => ++itemId;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[OnlineNetworkServer] Duplicate authoritative server singleton rejected; keeping the persistent owner.");
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (Application.isPlaying)
        {
            if (transform.parent != null)
                transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
        }
        BindSeedBankNetworkContext(SeedBankNetworkContextRegistry.Current);

        battlePlayerList ??= BattlePlayerList.Instance;
        playerList ??= PlayerList.Instance;
    }

    public void BindSeedBankNetworkContext(ISeedBankNetworkContext context)
    {
        seedBankNetworkContext = context;
    }

    public void UnbindSeedBankNetworkContext(ISeedBankNetworkContext context)
    {
        if (ReferenceEquals(seedBankNetworkContext, context))
            seedBankNetworkContext = null;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer)
            return;

        RegisterMessageHandler();
        RegisterNetworkCallbacks();

        isServerOpen = true;

        InitializeHostPlayer();

        StartCoroutine(SendHeartbeat());
        StartCoroutine(CheckConnect());

        UpdatePlayerLists();
    }

    public override void OnNetworkDespawn()
    {
        UnregisterNetworkCallbacks();

        if (IsServer)
            UnregisterMessageHandler();

        StopDiscovery();
        StopAllCoroutines();

        if (IsServer)
            ClearServerState(true);

        base.OnNetworkDespawn();
    }

    private void RegisterNetworkCallbacks()
    {
        var manager = NetworkManager.Singleton;

        if (manager == null)
            return;

        manager.OnClientDisconnectCallback -= HandleClientDisconnected;
        manager.OnClientDisconnectCallback += HandleClientDisconnected;
    }

    private void UnregisterNetworkCallbacks()
    {
        var manager = NetworkManager.Singleton;

        if (manager == null)
            return;

        manager.OnClientDisconnectCallback -= HandleClientDisconnected;
    }

    private void RegisterMessageHandler()
    {
        var manager = NetworkManager.Singleton;

        if (manager?.CustomMessagingManager == null)
            return;

        try
        {
            manager.CustomMessagingManager
                .UnregisterNamedMessageHandler(MessageName);
        }
        catch
        {
        }

        manager.CustomMessagingManager.RegisterNamedMessageHandler(
            MessageName,
            ReceiveNamedMessage);
    }

    private void UnregisterMessageHandler()
    {
        var manager = NetworkManager.Singleton;

        if (manager?.CustomMessagingManager == null)
            return;

        try
        {
            manager.CustomMessagingManager
                .UnregisterNamedMessageHandler(MessageName);
        }
        catch
        {
        }
    }

    private void ReceiveNamedMessage(
        ulong clientId,
        FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out byte type1);
            reader.ReadValueSafe(out byte type2);
            reader.ReadValueSafe(out string content);

            content ??= "";

            if (Encoding.UTF8.GetByteCount(content) > MaxPacket)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected an oversized client message from " +
                    clientId + ".");
                return;
            }

            ReceiveClientMessage(
                clientId,
                type1,
                type2,
                content);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[OnlineNetworkServer] Error leyendo mensaje: " +
                ex);
        }
    }

    private void InitializeHostPlayer()
    {
        var gm = GameManager.Instance;

        if (gm == null)
            return;

        string name =
            gm.LocalPlayerSave?.playerName ??
            "Host";

        hostPlayer = new PlayerInfo
        {
            Name = name,
            VersionCode = gm.VersionCode
        };

        gm.HostName = name;
        gm.isOnline = true;
    }

    private void ClearPlayerUI()
    {
        battlePlayerList?.UpdatePlayerList(
            null,
            new List<PlayerInfo>());

        playerList?.UpdatePlayerList(
            null,
            new List<PlayerInfo>());
    }

    private void ClearServerState(
        bool clearUI)
    {
        isServerOpen = false;

        if (GameManager.Instance != null)
            GameManager.Instance.isOnline = false;

        players.Clear();
        clientPlayers.Clear();
        reConnectPlayer.Clear();
        handQuitPlayer.Clear();

        hostPlayer = null;
        hostPassword = "";

        discoveryGamePort = 7777;
        discoveryHostName = "Host";
        discoveryVersion = "";
        discoveryPasswordRequired = false;

        reconnectCredentialStore?.Clear();
        connectionMessageRates.Clear();
        gameMessageRates.Clear();
        chatMessageRates.Clear();
        toolMessageRates.Clear();
        itemMessageRates.Clear();
        itemId = 0;

        if (clearUI)
            ClearPlayerUI();
    }

    private static bool ConfigureClientSceneSynchronization(NetworkManager manager)
    {
        if (manager == null || manager.SceneManager == null)
        {
            Debug.LogError("[OnlineNetworkServer] NetworkSceneManager is required for additive client synchronization.");
            return false;
        }

        try
        {
            manager.SceneManager.SetClientSynchronizationMode(LoadSceneMode.Additive);
            if (manager.SceneManager.ClientSynchronizationMode != LoadSceneMode.Additive)
            {
                Debug.LogError("[OnlineNetworkServer] NGO did not retain additive initial client scene synchronization.");
                return false;
            }

            if (LanNetworkSmokeOptions.Current != null)
                Debug.Log("[PAVO_LAN_SMOKE] SERVER_SCENE_SYNC_MODE=Additive");
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("[OnlineNetworkServer] Could not configure additive client scene synchronization: " + exception);
            return false;
        }
    }

    private static bool ValidateEncryptedTransport(
        NetworkManager manager,
        UnityTransport transport,
        string role)
    {
        if (!LanTransportSecurity.TryValidateConfiguredTransport(manager, transport, out string error))
        {
            Debug.LogError("[OnlineNetworkServer] " + role + " rechazado: " + error);
            return false;
        }

        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] TRANSPORT_SECURITY role=" + role +
                " id=" + transport.GetInstanceID() + " encryption=" + transport.UseEncryption);
        return true;
    }

    public System.Threading.Tasks.Task<bool> StartServer(
        IPAddress ip,
        int port,
        string password = "")
    {
        return StartServer(ip, port, password, LanTransportSecurity.SecurityDirectoryPath, enableDiscovery: true);
    }

    public System.Threading.Tasks.Task<bool> StartServer(
        IPAddress ip,
        int port,
        string password,
        string securityDirectory,
        bool enableDiscovery)
    {
        return StartLocalServer(ip, port, password, securityDirectory, enableDiscovery);
    }

    public System.Threading.Tasks.Task<bool> StartLocalServer(
        IPAddress ip,
        int port,
        string password = "")
    {
        return StartLocalServer(ip, port, password, LanTransportSecurity.SecurityDirectoryPath, enableDiscovery: true);
    }

    public System.Threading.Tasks.Task<bool> StartLocalServer(
        IPAddress ip,
        int port,
        string password,
        string securityDirectory,
        bool enableDiscovery)
    {
        LastLocalError = string.Empty;
        var gm = GameManager.Instance;

        if (gm == null ||
            gm.isOnline ||
            port < 1 ||
            port > ushort.MaxValue)
        {
            LastLocalError = gm == null ? "GameManager no encontrado." :
                gm.isOnline ? "Ya estás conectado." : "Puerto inválido.";
            return System.Threading.Tasks.Task.FromResult(false);
        }

        var manager = NetworkManager.Singleton;

        if (manager == null)
        {
            LastLocalError = "NetworkManager no encontrado.";
            return System.Threading.Tasks.Task.FromResult(false);
        }

        var transport =
            manager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            LastLocalError = "UnityTransport no encontrado.";
            return System.Threading.Tasks.Task.FromResult(false);
        }

        if (!LanTransportSecurity.TryConfigureDirectHost(transport, securityDirectory, out string securityError))
        {
            LastLocalError = securityError;
            Debug.LogError("[OnlineNetworkServer] LAN rechazado: " + securityError);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        StopAllCoroutines();
        StopDiscovery();
        ClearServerState(true);

        hostPassword =
            (password ?? "").Trim();

        discoveryGamePort = port;

        discoveryHostName =
            gm.LocalPlayerSave?.playerName ??
            "Host";

        discoveryVersion =
            gm.VersionCode ??
            "";

        discoveryPasswordRequired =
            !string.IsNullOrEmpty(
                hostPassword);

        string address =
            ip?.ToString() ??
            "0.0.0.0";

        transport.SetConnectionData(
            address,
            (ushort)port,
            "0.0.0.0");

        if (!ValidateEncryptedTransport(manager, transport, "host-prestart"))
        {
            LastLocalError = "La validación DTLS del host LAN falló antes de iniciar.";
            ClearServerState(true);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        bool hostStarted;
        try
        {
            hostStarted = manager.StartHost();
        }
        catch (System.Exception exception)
        {
            LastLocalError = exception.Message;
            ClearServerState(true);
            Debug.LogError(
                "[OnlineNetworkServer] No se pudo iniciar el host LAN cifrado: " +
                exception.Message);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        if (!hostStarted)
        {
            LastLocalError = "NetworkManager.StartHost devolvió false.";
            ClearServerState(true);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        if (!ValidateEncryptedTransport(manager, transport, "host-poststart"))
        {
            LastLocalError = "La validación DTLS del host LAN falló después de iniciar.";
            if (manager.IsListening)
                manager.Shutdown();
            ClearServerState(true);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        if (!ConfigureClientSceneSynchronization(manager))
        {
            LastLocalError = "No se pudo configurar la sincronización de escenas del host LAN.";
            if (manager.IsListening)
                manager.Shutdown();
            ClearServerState(true);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        isServerOpen = true;

        InitializeHostPlayer();
        if (enableDiscovery)
            StartDiscovery();
        UpdatePlayerLists();

        return System.Threading.Tasks.Task.FromResult(true);
    }

    public async System.Threading.Tasks.Task<string> StartRelayServer(
        int maxConnections,
        string password = "")
    {
        if (relayServerStarting)
        {
            LastRelayError = "Ya hay una creación de partida Relay en curso.";
            return "";
        }

        LastRelayError = string.Empty;

        var gm = GameManager.Instance;

        if (gm == null ||
            gm.isOnline)
        {
            LastRelayError = gm == null ? "GameManager no encontrado." : "Ya estás conectado.";
            return "";
        }

        var manager =
            NetworkManager.Singleton;

        if (manager == null)
        {
            LastRelayError = "NetworkManager no encontrado.";
            return "";
        }

        var transport =
            manager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            LastRelayError = "UnityTransport no encontrado.";
            return "";
        }

        var services =
            UnityServicesInitializer.Instance;

        if (services == null)
        {
            LastRelayError = "UnityServicesInitializer no encontrado en la escena Multiplayer.";
            return "";
        }

        relayServerStarting = true;
        int generation = ++relayServerStartGeneration;

        try
        {
            if (!await services.InitializeServices())
            {
                LastRelayError = string.IsNullOrWhiteSpace(services.LastInitializationError)
                    ? "Unity Services no pudo inicializarse. Verifica Project ID, Authentication y conexión a Internet."
                    : services.LastInitializationError;
                return "";
            }

            if (!IsRelayStartCurrent(generation, gm, manager))
            {
                LastRelayError = "La solicitud Relay fue cancelada durante la inicialización.";
                return "";
            }

            if (manager.IsListening)
                manager.Shutdown();

            StopAllCoroutines();
            StopDiscovery();
            ClearServerState(true);

            hostPassword =
                (password ?? "").Trim();

            Allocation allocation =
                await RelayService.Instance
                    .CreateAllocationAsync(
                        Mathf.Clamp(
                            maxConnections,
                            1,
                            100));

            if (!IsRelayStartCurrent(generation, gm, manager))
            {
                LastRelayError = "La solicitud Relay fue cancelada al crear la asignación.";
                return "";
            }

            LanTransportSecurity.ConfigureRelay(transport);

            transport.SetRelayServerData(
                new RelayServerData(
                    allocation,
                    RelayConnectionType));

            if (!ValidateEncryptedTransport(manager, transport, "relay-host-prestart"))
            {
                LastRelayError = "La validación DTLS del host Relay falló antes de iniciar.";
                ClearServerState(true);
                return "";
            }

            string joinCode =
                await RelayService.Instance
                    .GetJoinCodeAsync(
                        allocation.AllocationId);

            if (!IsRelayStartCurrent(generation, gm, manager))
            {
                LastRelayError = "La solicitud Relay fue cancelada al obtener el código de unión.";
                return "";
            }

            if (!manager.StartHost())
            {
                LastRelayError = "NetworkManager.StartHost devolvió false para Relay.";
                ClearServerState(true);
                return "";
            }

            if (!ValidateEncryptedTransport(manager, transport, "relay-host-poststart"))
            {
                LastRelayError = "La validación DTLS del host Relay falló después de iniciar.";
                if (manager.IsListening)
                    manager.Shutdown();
                ClearServerState(true);
                return "";
            }

            if (!ConfigureClientSceneSynchronization(manager))
            {
                LastRelayError = "No se pudo configurar la sincronización de escenas del host Relay.";
                if (manager.IsListening)
                    manager.Shutdown();
                ClearServerState(true);
                return "";
            }

            isServerOpen = true;

            InitializeHostPlayer();
            UpdatePlayerLists();

            Debug.Log(
                "[OnlineNetworkServer] Relay creado. " +
                "JoinCode=" +
                joinCode);

            return joinCode;
        }
        catch (Exception ex)
        {
            LastRelayError = ex.Message;
            Debug.LogError(
                "[OnlineNetworkServer] Error creando Relay: " +
                ex);

            if (IsRelayStartCurrent(generation, gm, manager))
            {
                if (manager.IsListening)
                    manager.Shutdown();

                ClearServerState(true);
            }

            return "";
        }
        finally
        {
            if (generation == relayServerStartGeneration)
                relayServerStarting = false;
        }
    }

    private bool IsRelayStartCurrent(
        int generation,
        GameManager gameManager,
        NetworkManager networkManager)
    {
        return this != null &&
               isActiveAndEnabled &&
               generation == relayServerStartGeneration &&
               GameManager.Instance == gameManager &&
               NetworkManager.Singleton == networkManager;
    }

    private void StartDiscovery()
    {
        StopDiscovery();

        discoveryRunning = true;

        discoveryThread =
            new Thread(DiscoveryLoop)
            {
                IsBackground = true
            };

        discoveryThread.Start();
    }

    private void DiscoveryLoop()
    {
        try
        {
            using UdpClient socket =
                new(DiscoveryPort);

            socket.EnableBroadcast = true;
            socket.Client.ReceiveTimeout = 500;
            discoverySocket = socket;

            while (discoveryRunning)
            {
                try
                {
                    IPEndPoint endpoint =
                        new(
                            IPAddress.Any,
                            0);

                    byte[] data =
                        socket.Receive(
                            ref endpoint);

                    string message =
                        Encoding.UTF8.GetString(data);

                    if (message != DiscoveryRequest)
                        continue;

                    string json =
                        "{\"name\":\"" +
                        EscapeJson(discoveryHostName) +
                        "\",\"version\":\"" +
                        EscapeJson(discoveryVersion) +
                        "\",\"port\":" +
                        discoveryGamePort +
                        ",\"passwordRequired\":" +
                        (discoveryPasswordRequired
                            ? "true"
                            : "false") +
                        "}";

                    byte[] response =
                        Encoding.UTF8.GetBytes(
                            DiscoveryResponse +
                            "|" +
                            json);

                    socket.Send(
                        response,
                        response.Length,
                        endpoint);
                }
                catch (SocketException)
                {
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            if (discoveryRunning)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Error en descubrimiento: " +
                    ex.Message);
            }
        }
        finally
        {
            discoverySocket = null;
            discoveryRunning = false;
        }
    }

    private static string EscapeJson(
        string value)
    {
        return (value ?? "")
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"");
    }

    private void StopDiscovery()
    {
        discoveryRunning = false;

        try
        {
            discoverySocket?.Close();
        }
        catch
        {
        }

        discoverySocket = null;

        if (discoveryThread != null &&
            discoveryThread.IsAlive)
        {
            try
            {
                discoveryThread.Join(150);
            }
            catch
            {
            }
        }

        discoveryThread = null;
    }

    public void CloseServer()
    {
        relayServerStartGeneration++;
        relayServerStarting = false;
        StopDiscovery();
        StopAllCoroutines();

        var manager =
            NetworkManager.Singleton;

        if (manager != null &&
            manager.IsListening)
        {
            manager.Shutdown();
        }

        ClearServerState(true);
    }

    public void CancelRelayStart()
    {
        if (relayServerStarting)
            CloseServer();
    }

    private void OnApplicationQuit()
    {
        try
        {
            StopAllCoroutines();
            StopDiscovery();
            ClearServerState(false);
        }
        catch
        {
        }
    }

    public override void OnDestroy()
    {
        relayServerStartGeneration++;
        relayServerStarting = false;
        try
        {
            if (Instance == this)
            {
                UnregisterNetworkCallbacks();
                StopAllCoroutines();
                StopDiscovery();
                ClearServerState(false);
            }
        }
        catch
        {
        }
        finally
        {
            seedBankNetworkContext = null;
            if (Instance == this)
                Instance = null;

            base.OnDestroy();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void ReceiveMessageServerRpc(
        byte type1,
        byte type2,
        string content,
        ServerRpcParams rpcParams = default)
    {
        var manager = NetworkManager.Singleton;

        if (!IsServer ||
            !isServerOpen ||
            manager == null)
            return;

        ulong clientId = rpcParams.Receive.SenderClientId;
        if (clientId != NetworkManager.ServerClientId &&
            !manager.ConnectedClients.ContainsKey(clientId))
            return;

        content ??= "";
        if (Encoding.UTF8.GetByteCount(content) > MaxPacket)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected an oversized ServerRpc message from " +
                clientId + ".");
            return;
        }

        HandleClientMessage(
            clientId,
            type1,
            type2,
            content);
    }

    public void ReceiveClientMessage(
        ulong clientId,
        byte type1,
        byte type2,
        string content)
    {
        var manager = NetworkManager.Singleton;

        if (!IsServer ||
            !isServerOpen ||
            manager == null)
            return;

        if (clientId != NetworkManager.ServerClientId &&
            !manager.ConnectedClients.ContainsKey(clientId))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Ignored a message from a client that is no longer connected: " +
                clientId + ".");
            return;
        }

        HandleClientMessage(
            clientId,
            type1,
            type2,
            content ?? "");
    }

    private void HandleClientMessage(
        ulong clientId,
        byte type1,
        byte type2,
        string content)
    {
        if (type1 == 0)
        {
            // Connection/authentication packets are also client-controlled. Keep
            // heartbeats working while bounding repeated JSON validation attempts.
            if (!ConsumeMessageRate(connectionMessageRates, clientId, 30, 10f))
                return;

            HandleConnectionMessage(
                clientId,
                type2,
                content);

            return;
        }

        PlayerInfo player;

        if (clientId == NetworkManager.ServerClientId)
        {
            player = hostPlayer;
            if (player == null)
                return;
        }
        else if (!clientPlayers.TryGetValue(
            clientId,
            out player))
        {
            return;
        }

        // Bound client-originated work per connection before JSON parsing,
        // scene lookups, entity operations, or chat fan-out.
        if (type1 == 1 &&
            !ConsumeMessageRate(
                gameMessageRates,
                clientId,
                90,
                1f))
        {
            return;
        }

        if (type1 == 2 &&
            content.Length > MaxChatPayloadCharacters)
        {
            Debug.LogWarning("[OnlineNetworkServer] Rejected an oversized chat payload.");
            return;
        }

        if (type1 == 2 &&
            !ConsumeMessageRate(
                chatMessageRates,
                clientId,
                8,
                10f))
        {
            return;
        }

        if (type1 == 1)
        {
            try
            {
                ProcessGameMessage(type2, content, player, clientId);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[OnlineNetworkServer] Rejected malformed game message: " + exception.Message);
            }
            return;
        }

        if (type1 == 2)
        {
            try
            {
                HandleChatMessage(type2, content, player, clientId);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[OnlineNetworkServer] Rejected malformed chat message: " + exception.Message);
            }
        }
    }

    private bool ConsumeMessageRate(
        Dictionary<ulong, MessageRateWindow> windows,
        ulong clientId,
        int limit,
        float windowSeconds)
    {
        float now = Time.unscaledTime;

        if (!windows.TryGetValue(
                clientId,
                out var window) ||
            now - window.WindowStarted >= windowSeconds ||
            now < window.WindowStarted)
        {
            window = new MessageRateWindow
            {
                WindowStarted = now,
                Count = 0
            };
            windows[clientId] = window;
        }

        if (window.Count >= limit)
        {
            return false;
        }

        window.Count++;
        return true;
    }

    private void HandleConnectionMessage(
        ulong clientId,
        byte type,
        string msg)
    {
        if (type == 1)
        {
            PlayerInfo info;

            try
            {
                info =
                    JsonUtility.FromJson<PlayerInfo>(
                        msg);
            }
            catch
            {
                info = null;
            }

            if (!ValidatePlayer(
                    info,
                    clientId))
            {
                DisconnectClient(clientId);
                return;
            }

            info.Heartbeat = true;

            clientPlayers[clientId] = info;

            AddPlayerFromClient(
                clientId,
                info);

            return;
        }

        if (type == 2)
        {
            RemovePlayerByClient(
                clientId,
                true);

            return;
        }

        if (type == byte.MaxValue)
        {
            if (clientPlayers.TryGetValue(
                    clientId,
                    out var player))
            {
                player.Heartbeat = true;
            }

            SendMessageToClient(
                clientId,
                0,
                byte.MaxValue);
        }
    }

    private bool ValidatePlayer(
        PlayerInfo info,
        ulong clientId)
    {
        if (info == null)
        {
            SendFailConnectMsg(
                "Información del jugador no válida.",
                clientId);

            return false;
        }

        var gm =
            GameManager.Instance;

        if (gm == null)
        {
            SendFailConnectMsg(
                "GameManager no está disponible.",
                clientId);

            return false;
        }

        if (info.VersionCode != gm.VersionCode)
        {
            SendFailConnectMsg(
                "Diferente a la versión del juego del servidor. " +
                "Versión del juego del servidor :v" +
                gm.VersionCode,
                clientId);

            return false;
        }

        if (info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion ||
            info.AuthProtocolVersion > OnlineAuthProtocol.CurrentVersion)
        {
            SendFailConnectMsg(
                "Protocolo de autenticación no compatible con este servidor.",
                clientId);
            return false;
        }

        // Player names are used as identity keys by reconnect, PvP teams,
        // card ownership and private messaging. Validate them before either
        // the new-connection or reconnect path can accept the identity.
        if (string.IsNullOrWhiteSpace(info.Name) ||
            info.Name.Length > 64 ||
            info.Name.Any(char.IsControl))
        {
            SendFailConnectMsg(
                "El nombre del jugador no es válido.",
                clientId);

            return false;
        }

        if (hostPlayer?.Name == info.Name ||
            players.Any(p => p?.Name == info.Name) ||
            clientPlayers.Any(pair =>
                pair.Key != clientId &&
                pair.Value?.Name == info.Name))
        {
            SendFailConnectMsg(
                "El nombre entra en conflicto con el de un jugador en línea; " +
                "no se pudo unir a la partida.",
                clientId);

            return false;
        }

        if (CanReConnect(info))
        {
            if (!HasValidReconnectToken(info))
            {
                SendFailConnectMsg(
                    "Token de reconexión inválido o vencido. Vuelve a unirte a la partida.",
                    clientId);

                return false;
            }

            return true;
        }

        string clientPassword =
            (info.Password ?? "").Trim();

        string serverPassword =
            (hostPassword ?? "").Trim();

        if (!string.IsNullOrEmpty(serverPassword) &&
            !string.Equals(
                clientPassword,
                serverPassword,
                StringComparison.Ordinal))
        {
            SendFailConnectMsg(
                "Contraseña incorrecta; no se pudo unir.",
                clientId);

            return false;
        }

        if (players.Count >= 3)
        {
            SendFailConnectMsg(
                "Server lleno; error al unirse.",
                clientId);

            return false;
        }

        if (hostPlayer?.Name == info.Name)
        {
            SendFailConnectMsg(
                "El nombre entra en conflicto con el de un jugador en línea; " +
                "no se pudo unir a la partida.",
                clientId);

            return false;
        }

        if (LVManager.Instance?.InGame == true)
        {
            SendFailConnectMsg(
                "La partida ya ha comenzado; no se pudo unir.",
                clientId);

            return false;
        }

        if (gm.LocalPlayerSave == null)
        {
            SendFailConnectMsg(
                "No se pudo cargar la información del jugador.",
                clientId);

            return false;
        }

        if (info.CmdEnable !=
            gm.LocalPlayerSave.CmdEnable)
        {
            SendFailConnectMsg(
                info.CmdEnable
                    ? "Has habilitado los comandos, pero el servidor no; no puedes unirte"
                    : "No has habilitado los comandos, pero el servidor sí; no puedes unirte",
                clientId);

            return false;
        }

        if (players.Any(
                p => p?.Name == info.Name))
        {
            SendFailConnectMsg(
                "El nombre entra en conflicto con el de un jugador en línea; " +
                "no se pudo unir a la partida.",
                clientId);

            return false;
        }

        return true;
    }

    private void AddPlayerFromClient(
        ulong clientId,
        PlayerInfo player)
    {
        if (player == null)
            return;

        if (CanReConnect(player))
        {
            if (!TryConsumeReconnectToken(player, out string rotatedToken))
            {
                clientPlayers.Remove(clientId);
                SendFailConnectMsg(
                    "El token de reconexión ya fue utilizado o venció.",
                    clientId);
                DisconnectClient(clientId);
                return;
            }

            players.Add(player);

            reConnectPlayer.RemoveAll(
                p => p?.Name == player.Name);

            ReConnectListChange();

            SendJsonToClient(
                clientId,
                0,
                2,
                CreatePublicOnlinePlayerInfo(rotatedToken));

            return;
        }

        AddNewPlayer(
            player,
            clientId);

        SendCommandBag(clientId);

        if (PvPSelector.Instance != null)
        {
            SynPvPMode(
                new PvPModeSyn
                {
                    Mode =
                        PvPSelector.Instance.CurrMode
                },
                clientId);

            PvPSelector.Instance.ServerSynTeam();
        }

        SpectatorList.Instance?
            .ServerSynSpectList();
    }

    private void DisconnectClient(
        ulong clientId)
    {
        var manager =
            NetworkManager.Singleton;

        if (manager?.ConnectedClientsIds.Contains(
                clientId) == true)
        {
            manager.DisconnectClient(clientId);
        }
    }

    private void ProcessGameMessage(
        byte type,
        string msg,
        PlayerInfo player,
        ulong clientId)
    {
        if (player == null)
            return;

        // Spectators may leave spectator mode, but cannot issue gameplay,
        // team, preview, or cooldown messages while spectating in PvP.
        if (LV.Instance?.CurrLVType == LVType.PvP &&
            SpectatorList.Instance != null &&
            SpectatorList.Instance.IsSpectator(player.Name) &&
            type != 13)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a game message from a PvP spectator.");
            return;
        }

        if (type == 0)
        {
            PlacePlant(
                JsonUtility.FromJson<PlantSpawn>(msg),
                player,
                clientId);

            return;
        }

        if (type == 1)
        {
            ApplyTool(
                JsonUtility.FromJson<ToolApply>(msg),
                player,
                clientId);

            return;
        }

        if (type == 2)
        {
            ClickedSun clickedSun = null;
            try
            {
                clickedSun = JsonUtility.FromJson<ClickedSun>(msg);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Invalid sun collection payload: " +
                    exception.Message);
                return;
            }

            // FlyPos is a server-originated tomb absorption instruction,
            // never a valid client request.
            if (clickedSun == null ||
                clickedSun.FlyPos ||
                clickedSun.OnlineSunId <= 0)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected an invalid client sun collection request.");
                return;
            }

            SkyManager.Instance?.OnlineCollectSun(clickedSun, player.Name);
            return;
        }

        if (type == 3)
        {
            ChangeMap(
                JsonUtility.FromJson<PlayerMap>(msg),
                player);

            return;
        }

        if (type == 4)
        {
            SelectCard(
                JsonUtility.FromJson<SelectCard>(msg),
                player);

            return;
        }

        if (type == 5)
        {
            SelectPrepare(
                JsonUtility.FromJson<SelectPrepare>(msg),
                player);

            return;
        }

        if (type == 6)
        {
            // Dropped-card requests instantiate and validate world entities; keep
            // their interaction budget separate from general gameplay traffic.
            if (!ConsumeMessageRate(itemMessageRates, clientId, 6, 1f))
                return;

            SynItem item = null;

            try
            {
                item = JsonUtility.FromJson<SynItem>(msg);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Invalid item synchronization payload: " +
                    exception.Message);
                return;
            }

            // Clients may only request collection/use of a dropped card.
            // Plant, zombie, puddle, portal and vase state is server-authoritative.
            if (item == null ||
                item.OnlineId <= 0 ||
                item.Type != SynItemType.Card ||
                item.SynCode == null ||
                item.SynCode.Length < 4 ||
                item.SynCode[0] != 1 ||
                !IsFinitePosition(item.Twofloat))
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected an unauthorized client item synchronization request.");
                return;
            }

            // Never trust a player name supplied inside the payload.
            item.AName = player.Name;
            SynItem(item);

            return;
        }

        if (type == 7)
        {
            var preview =
                JsonUtility.FromJson<PlantPreview>(msg);

            if (preview != null && IsFinitePosition(preview.GridPos))
            {
                // The display name is connection-bound; never trust a client-supplied name.
                preview.PlayerName = player.Name;
                BattlePlayerList.Instance?.PreviewPlant(preview);
                PlacePreview(preview, clientId);
            }

            return;
        }

        if (type == 8)
        {
            // This legacy packet lets clients set their mirrored card cooldown
            // to "ready" at will. There is no server-verifiable proof that the
            // gameplay effect which clears a cooldown actually occurred.
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected client-controlled card cooldown update; online client cooldown clearing is disabled pending an authoritative event.");
            return;
        }

        if (type == 9)
        {
            var preview =
                JsonUtility.FromJson<ShovelPreview>(msg);

            if (preview != null && IsFinitePosition(preview.GridPos))
            {
                // Prevent one client from drawing or clearing another player's preview.
                preview.PlayerName = player.Name;
                BattlePlayerList.Instance?
                    .PreviewShovel(
                        preview.PlayerName,
                        preview.GridPos,
                        preview.isShow);

                ShovelPreview(
                    preview,
                    clientId);
            }

            return;
        }

        if (type == 10)
        {
            PlaceZombie(
                JsonUtility.FromJson<ZombieSpawnApply>(msg),
                player,
                clientId);

            return;
        }

        if (type == 11)
        {
            var preview =
                JsonUtility.FromJson<ZombiePreview>(msg);

            if (preview != null && IsFinitePosition(preview.GridPos))
            {
                // Bind the preview to the authenticated connection identity.
                preview.PlayerName = player.Name;
                BattlePlayerList.Instance?.PreviewZombie(preview);
                ZombiePreview(preview, clientId);
            }

            return;
        }

        if (type == 12)
        {
            // Team assignment is a lobby operation; freeze it once the level is loaded.
            if (LVManager.Instance != null &&
                LVManager.Instance.InGame)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected a team change after the PvP match started.");
                return;
            }

            var team =
                JsonUtility.FromJson<JoinTeamApply>(msg);

            if (team != null &&
                PvPSelector.Instance != null)
            {
                if (team.isRed)
                    PvPSelector.Instance.JoinRed(player.Name);
                else
                    PvPSelector.Instance.JoinBlue(player.Name);
            }

            return;
        }

        if (type == 13)
        {
            var spectator =
                JsonUtility.FromJson<JoinSpecApply>(msg);

            if (spectator == null ||
                SpectatorList.Instance == null)
            {
                return;
            }

            // Joining spectator mode is allowed during a match. Leaving it is
            // not: otherwise a spectator could clear the server-side spectator
            // flag and immediately regain access to gameplay message types.
            if (LVManager.Instance?.InGame == true &&
                !spectator.isJoin &&
                SpectatorList.Instance.IsSpectator(player.Name))
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected a spectator exit during an active match.");
                return;
            }

            SpectatorList.Instance.ClientJoinSpect(
                player.Name,
                spectator.isJoin);

            return;
        }

        if (type == 14)
        {
            // The legacy slot-machine packet contains client-selected outcomes and positions.
            // The legacy server path used a shared pending-spin counter and
            // the host's resource identity, allowing clients to claim prizes
            // without an authoritative per-player spin transaction.
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected client-controlled slot machine result; multiplayer slot machine is disabled pending server-authoritative redesign.");
            return;
        }
    }

    private static bool TryResolveServerPlacementGrid(
        Vector2 requestedPosition,
        out Grid grid)
    {
        grid = null;

        if (!IsFinitePosition(requestedPosition) ||
            MapManager.Instance == null)
        {
            return false;
        }

        MapBase map =
            MapManager.Instance.GetCurrMap(requestedPosition);

        if (map == null ||
            map.GridList == null ||
            map.GridList.Count == 0)
        {
            return false;
        }

        Grid resolved =
            MapManager.Instance.GetGridByWorldPos(
                map,
                requestedPosition);

        if (resolved == null ||
            !map.GridList.Contains(resolved))
        {
            return false;
        }

        grid = resolved;
        return true;
    }

    private void PlacePlant(
        PlantSpawn spawn,
        PlayerInfo player,
        ulong clientId)
    {
        if (spawn == null ||
            player == null ||
            PlantManager.Instance == null ||
            MapManager.Instance == null ||
            seedBankNetworkContext == null ||
            !IsFinitePosition(spawn.GridPos))
        {
            return;
        }

        bool isImitater = spawn.SPcode == 2;
        if ((spawn.SPcode != 0 && spawn.SPcode != 2) ||
            BattlePlayerList.Instance == null ||
            !BattlePlayerList.Instance.CanUsePlantCard(
                player.Name,
                spawn.CardId,
                spawn.plantType,
                isImitater))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a plant placement from an unselected or cooling-down card.");
            return;
        }

        var cd =
            new UpdateCardCD
            {
                CardId = spawn.CardId,
                name = player.Name
            };

        ReversePvP(
            ref spawn.GridPos,
            player.Name);

        if (!TryResolveServerPlacementGrid(
            spawn.GridPos,
            out Grid grid))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected placement outside a map.");
            return;
        }

        var plant =
            PlantManager.Instance.GetNewPlant(
                spawn.plantType);

        if (plant == null)
            return;

        if (seedBankNetworkContext.CheckPlant(
                plant,
                grid,
                -1,
                player.Name))
        {
            int needSun = -1;
            cd.OK = false;

            if (spawn.SPcode == 2)
            {
                plant.InitForCreate(
                    false,
                    null,
                    false);

                int? plantCost = seedBankNetworkContext.ResolvePlantCost(plant.GetPlantType());
                if (!plantCost.HasValue)
                {
                    Destroy(plant.gameObject);
                    return;
                }
                needSun = plantCost.Value;
            }

            if (!seedBankNetworkContext.PlantConfirm(
                    plant,
                    grid,
                    needSun,
                    spawn.SPcode,
                    player.Name))
            {
                if (plant != null)
                    Destroy(plant.gameObject);

                cd.OK = true;
                SendJsonToClient(
                    clientId,
                    2,
                    4,
                    cd);
                return;
            }

            SendJson(2, 4, cd);

            BattlePlayerList.Instance?
                .UpdateCardCD(
                    cd.name,
                    cd.CardId,
                    cd.OK);

            seedBankNetworkContext.PlaceLikeColumn(
                grid,
                spawn.plantType,
                ZombieType.Nope,
                -1,
                player.Name,
                false);
        }
        else
        {
            cd.OK = true;

            SendJsonToClient(
                clientId,
                2,
                4,
                cd);

            Destroy(plant.gameObject);
        }
    }

    private void PlaceZombie(
        ZombieSpawnApply spawn,
        PlayerInfo player,
        ulong clientId)
    {
        if (spawn == null ||
            player == null ||
            ZombieManager.Instance == null ||
            MapManager.Instance == null ||
            seedBankNetworkContext == null ||
            !IsFinitePosition(spawn.GridPos))
        {
            return;
        }

        if (BattlePlayerList.Instance == null ||
            !BattlePlayerList.Instance.CanUseZombieCard(
                player.Name,
                spawn.CardId,
                spawn.Type))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a zombie placement from an unselected or cooling-down card.");
            return;
        }

        var cd =
            new UpdateCardCD
            {
                CardId = spawn.CardId,
                name = player.Name
            };

        ReversePvP(
            ref spawn.GridPos,
            player.Name);

        if (!TryResolveServerPlacementGrid(
            spawn.GridPos,
            out Grid grid))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected placement outside a map.");
            return;
        }

        var zombie =
            ZombieManager.Instance.GetNewZombie(
                spawn.Type);

        if (zombie == null)
            return;

        if (seedBankNetworkContext.CheckZombie(
                spawn.Type,
                grid,
                -1,
                player.Name))
        {
            cd.OK = false;

            if (!seedBankNetworkContext.ZombieConfirm(
                    spawn.Type,
                    zombie,
                    grid,
                    -1,
                    player.Name,
                    spawn.isRat))
            {
                if (zombie != null)
                    Destroy(zombie.gameObject);

                cd.OK = true;
                SendJsonToClient(
                    clientId,
                    2,
                    4,
                    cd);
                return;
            }

            SendJson(2, 4, cd);

            BattlePlayerList.Instance?
                .UpdateCardCD(
                    cd.name,
                    cd.CardId,
                    cd.OK);

            seedBankNetworkContext.PlaceLikeColumn(
                grid,
                PlantType.Nope,
                spawn.Type,
                -1,
                player.Name,
                spawn.isRat);
        }
        else
        {
            cd.OK = true;

            SendJsonToClient(
                clientId,
                2,
                4,
                cd);

            Destroy(zombie.gameObject);
        }
    }

    private static bool IsFinitePosition(Vector2 position)
    {
        return !float.IsNaN(position.x) &&
               !float.IsInfinity(position.x) &&
               !float.IsNaN(position.y) &&
               !float.IsInfinity(position.y);
    }

    private void ReversePvP(
        ref Vector2 pos,
        string player)
    {
        if (LV.Instance?.CurrLVType == LVType.PvP &&
            PvPSelector.Instance != null &&
            !PvPSelector.Instance.IsSameTeam(player))
        {
            pos.x = -pos.x;
        }
    }

    private void ApplyTool(
        ToolApply apply,
        PlayerInfo player,
        ulong clientId)
    {
        if (apply == null ||
            player == null ||
            MapManager.Instance == null ||
            LVManager.Instance == null ||
            !LVManager.Instance.GameIsStart)
        {
            return;
        }

        // Only the two sound/action variants emitted by the normal shovel UI
        // are valid. Reject undefined enum values and non-finite coordinates
        // before any world-space conversion or scene lookup.
        if (apply.type != ToolType.Shovel &&
            apply.type != ToolType.Glove)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected an unsupported tool action.");
            return;
        }

        if (float.IsNaN(apply.GridPos.x) ||
            float.IsInfinity(apply.GridPos.x) ||
            float.IsNaN(apply.GridPos.y) ||
            float.IsInfinity(apply.GridPos.y))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a tool action with non-finite coordinates.");
            return;
        }

        if (apply.type == ToolType.Shovel &&
            apply.Sound != 1 &&
            apply.Sound != 2)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected an invalid shovel action variant.");
            return;
        }

        if (apply.type == ToolType.Glove &&
            apply.OnlineId <= 0)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a glove action without a valid entity ID.");
            return;
        }

        // Tool actions mutate world entities. Keep a stricter per-connection
        // budget than the general gameplay-message limit to reduce rapid
        // repeated shovel/glove operations.
        if (!ConsumeMessageRate(
                toolMessageRates,
                clientId,
                6,
                1f))
        {
            return;
        }

        apply.User = player.Name;

        // Match player-side coordinates to the authoritative host map before
        // resolving the target grid (same transform used for plant/zombie placement).
        ReversePvP(
            ref apply.GridPos,
            player.Name);

        var grid =
            MapManager.Instance.GetGridByWorldPos(
                apply.GridPos);

        if (grid == null)
            return;

        if (apply.type == ToolType.Shovel)
        {
            if (Shovel.Instance?.ClearPlant(
                    grid,
                    apply.GridPos,
                    player.Name) != true)
            {
                return;
            }

            BattlePlayerList.Instance?
                .PlayShovelAnimation(
                    grid.Position,
                    apply.Sound,
                    player.Name);

            SendJson(2, 6, apply);
            return;
        }

        Glove.Instance?.SynClient(
            apply.OnlineId,
            apply.GridPos,
            player.Name);
    }

    private void ChangeMap(
        PlayerMap map,
        PlayerInfo player)
    {
        if (map == null ||
            player == null ||
            !IsFinitePosition(map.Pos))
            return;

        map.PlayerName = player.Name;

        ChangeMap(map);

        BattlePlayerList.Instance?
            .UpdateMapSprite(
                map.PlayerName,
                map.Pos);
    }

    private void SelectCard(
        SelectCard card,
        PlayerInfo player)
    {
        // Deck selection and cancellation are lobby-only operations. Without
        // this server-side phase check, a modified client could alter its
        // authoritative selected-card map after gameplay had started.
        if (LVManager.Instance == null ||
            LVManager.Instance.InGame ||
            card == null ||
            player == null ||
            card.cardId < 0)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a card selection without a valid local slot ID.");
            return;
        }

        card.PlayerName = player.Name;

        SelectCard(card);

        if (BattlePlayerList.Instance == null)
            return;

        if (card.isBack)
        {
            BattlePlayerList.Instance.CancelCard(
                card.PlayerName,
                card.cardId);
        }
        else
        {
            BattlePlayerList.Instance.SelectCard(
                card.PlayerName,
                card.plantType,
                card.zombieType,
                card.noAnim,
                card.cardId);
        }
    }

    private void SelectPrepare(
        SelectPrepare prepare,
        PlayerInfo player)
    {
        // Ready state belongs to the lobby. Ignore delayed or forged ready
        // updates after the authoritative level transition has begun.
        if (prepare == null ||
            player == null ||
            LVManager.Instance == null ||
            LVManager.Instance.InGame)
        {
            return;
        }

        prepare.PlayerName = player.Name;

        SelectPrepare(prepare);

        BattlePlayerList.Instance?
            .UpdateState(
                prepare.PlayerName,
                prepare.isPrepare);
    }

    private void HandleChatMessage(
        byte type,
        string msg,
        PlayerInfo player,
        ulong clientId)
    {
        if (type == 0)
        {
            if (msg == null || msg.Length > MaxChatCharacters)
            {
                Debug.LogWarning("[OnlineNetworkServer] Rejected an oversized public chat message.");
                return;
            }

            ChatInput.Instance?.AddMessage(msg);

            SendMessageExcept(
                clientId,
                4,
                0,
                msg);

            return;
        }

        if (type != 1)
            return;

        PrivateChatMsg chat = null;
        try
        {
            chat = JsonUtility.FromJson<PrivateChatMsg>(msg);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[OnlineNetworkServer] Invalid private chat payload: " + exception.Message);
            return;
        }

        if (chat == null ||
            player == null ||
            string.IsNullOrWhiteSpace(chat.PlayerName) ||
            chat.content == null ||
            chat.content.Length > MaxChatCharacters)
        {
            Debug.LogWarning("[OnlineNetworkServer] Rejected an invalid or oversized private chat message.");
            return;
        }

        if (GameManager.Instance?.LocalPlayerSave != null &&
            chat.PlayerName ==
            GameManager.Instance.LocalPlayerSave.playerName)
        {
            ChatInput.Instance?.AddMessage(
                "Jugador" +
                player.Name +
                "Susurro:" +
                chat.content,
                new Color32(
                    123,
                    123,
                    123,
                    255));
        }
        else
        {
            SendPrivateChatMsg(
                chat.PlayerName,
                chat.content,
                player.Name);
        }
    }

    private void SendNamedMessageToClient(
        ulong clientId,
        byte type1,
        byte type2,
        string content)
    {
        var manager =
            NetworkManager.Singleton;

        if (!IsServer ||
            manager == null ||
            !manager.IsListening ||
            manager.CustomMessagingManager == null)
        {
            return;
        }

        content ??= "";

        int contentBytes =
            Encoding.UTF8.GetByteCount(content);

        if (contentBytes > MaxPacket)
        {
            Debug.LogError(
                $"[OnlineNetworkServer] Mensaje demasiado grande. Bytes={contentBytes}");

            return;
        }

        int size =
            contentBytes +
            1024;

        using var writer =
            new FastBufferWriter(
                size,
                Allocator.Temp);

        writer.WriteValueSafe(
            type1);

        writer.WriteValueSafe(
            type2);

        writer.WriteValueSafe(
            content);

        manager.CustomMessagingManager.SendNamedMessage(
            MessageName,
            clientId,
            writer);
    }

    private void SendMessage(
        byte type1,
        byte type2,
        string content = "")
    {
        if (!IsServer)
            return;

        var manager =
            NetworkManager.Singleton;

        if (manager == null)
            return;

        foreach (var clientId in
                 manager.ConnectedClientsIds)
        {
            if (clientId ==
                NetworkManager.ServerClientId)
                continue;

            SendNamedMessageToClient(
                clientId,
                type1,
                type2,
                content);
        }
    }

    private void SendMessageToClient(
        ulong clientId,
        byte type1,
        byte type2,
        string content = "")
    {
        if (!IsServer)
            return;

        if (clientId == NetworkManager.ServerClientId)
        {
            OnlineNetworkClient.Instance?.ReceiveMessage(
                type1,
                type2,
                content ?? "");
            return;
        }

        var manager =
            NetworkManager.Singleton;

        if (manager?.ConnectedClientsIds.Contains(
                clientId) != true)
            return;

        SendNamedMessageToClient(
            clientId,
            type1,
            type2,
            content);
    }

    private void SendMessageExcept(
        ulong excludedClientId,
        byte type1,
        byte type2,
        string content = "")
    {
        if (!IsServer)
            return;

        var manager =
            NetworkManager.Singleton;

        if (manager == null)
            return;

        foreach (var clientId in
                 manager.ConnectedClientsIds)
        {
            if (clientId == NetworkManager.ServerClientId ||
                clientId == excludedClientId)
                continue;

            SendNamedMessageToClient(
                clientId,
                type1,
                type2,
                content);
        }
    }

    private void SendJson(
        byte type1,
        byte type2,
        object value)
    {
        SendMessage(
            type1,
            type2,
            JsonUtility.ToJson(value));
    }

    private void SendJsonToClient(
        ulong clientId,
        byte type1,
        byte type2,
        object value)
    {
        SendMessageToClient(
            clientId,
            type1,
            type2,
            JsonUtility.ToJson(value));
    }

    private void SendJsonExcept(
        ulong excludedClientId,
        byte type1,
        byte type2,
        object value)
    {
        SendMessageExcept(
            excludedClientId,
            type1,
            type2,
            JsonUtility.ToJson(value));
    }

    private void RemovePlayerByClient(
        ulong clientId,
        bool intentional)
    {
        if (!clientPlayers.TryGetValue(
                clientId,
                out var player))
        {
            return;
        }

        if (intentional &&
            !handQuitPlayer.Any(
                p => p?.Name == player.Name))
        {
            handQuitPlayer.Add(player);
        }

        RemovePlayer(
            player,
            clientId);
    }

    private void RemovePlayer(
        PlayerInfo player,
        ulong clientId)
    {
        if (player == null)
            return;

        clientPlayers.Remove(clientId);
        connectionMessageRates.Remove(clientId);
        gameMessageRates.Remove(clientId);
        chatMessageRates.Remove(clientId);
        toolMessageRates.Remove(clientId);
        itemMessageRates.Remove(clientId);

        int index =
            players.FindIndex(
                p => p?.Name == player.Name);

        if (index < 0)
            return;

        player =
            players[index];

        players.RemoveAt(index);

        Debug.Log(
            "[OnlineNetworkServer] Jugador desconectado: " +
            player.Name);

        if (LVManager.Instance?.InGame == true)
        {
            if (handQuitPlayer.Remove(
                    player))
            {
                RemoveDone(player);
                return;
            }

            if (!StartReconnectTokenExpiry(player.Name))
            {
                // Without a usable expiry deadline, do not advertise a player
                // as reconnectable after their credential has been removed.
                RemoveDone(player);
                return;
            }

            if (!reConnectPlayer.Any(
                    p => p?.Name == player.Name))
            {
                reConnectPlayer.Add(player);
            }

            ReConnect.Instance?.OpenInit(false);
            ReConnectListChange();

            return;
        }

        RemoveDone(player);
    }

    private void RemovePlayerOnDisconnect(
        ulong clientId)
    {
        if (!clientPlayers.TryGetValue(
                clientId,
                out var player))
        {
            return;
        }

        RemovePlayer(
            player,
            clientId);
    }

    public void HandleClientDisconnected(
        ulong clientId)
    {
        if (!IsServer)
            return;

        Debug.Log(
            "[OnlineNetworkServer] NGO desconectó al cliente: " +
            clientId);

        connectionMessageRates.Remove(clientId);
        gameMessageRates.Remove(clientId);
        chatMessageRates.Remove(clientId);
        toolMessageRates.Remove(clientId);
        itemMessageRates.Remove(clientId);

        RemovePlayerOnDisconnect(
            clientId);
    }

    public void SynItem(
        SynItem syn)
    {
        if (syn == null)
            return;

        if (syn.Type == SynItemType.AllItem ||
            syn.Type == SynItemType.Plant)
        {
            PlantManager.Instance?
                .OnlineGetPlant(syn.OnlineId)?
                .OnlineSynPlant(syn);
        }

        if (syn.Type == SynItemType.AllItem ||
            syn.Type == SynItemType.Zombie)
        {
            ZombieManager.Instance?
                .OnlineGetZombie(syn.OnlineId)?
                .OnlineSynZombie(syn);
        }

        if (syn.Type == SynItemType.AllItem ||
            syn.Type == SynItemType.Puddle)
        {
            var puddles =
                MapManager.Instance?.puddles;

            if (puddles != null)
            {
                foreach (var item in puddles)
                {
                    if (item?.OnlineId != syn.OnlineId)
                        continue;

                    item.StartDisappear();
                    break;
                }
            }
        }

        if (syn.Type == SynItemType.AllItem ||
            syn.Type == SynItemType.Portal)
        {
            var portals =
                MapManager.Instance?.portalCs;

            if (portals != null)
            {
                foreach (var item in portals)
                {
                    if (item?.OnlineId != syn.OnlineId)
                        continue;

                    item.ClientReset(syn);
                    break;
                }
            }
        }

        if (syn.Type == SynItemType.AllItem ||
            syn.Type == SynItemType.Vase)
        {
            LvItemManager.Instance?.SynVase(syn);
        }

        if (syn.Type == SynItemType.AllItem ||
            syn.Type == SynItemType.Card)
        {
            seedBankNetworkContext?.SynDropCard(syn);
        }
    }

    public List<string> GetAllPlayerNameList()
    {
        var names =
            new List<string>();

        if (hostPlayer != null)
            names.Add(hostPlayer.Name);

        names.AddRange(
            players
                .Where(p => p != null)
                .Select(p => p.Name));

        return names;
    }

    public List<PlayerInfo> GetPlayers()
    {
        return new List<PlayerInfo>(players);
    }

    public PlayerInfo GetHostPlayer()
    {
        return hostPlayer;
    }

    private void UpdatePlayerLists()
    {
        battlePlayerList ??= BattlePlayerList.Instance;
        playerList ??= PlayerList.Instance;

        var currentPlayers =
            players
                .Where(p => p != null)
                .ToList();

        battlePlayerList?.UpdatePlayerList(
            hostPlayer,
            currentPlayers);

        playerList?.UpdatePlayerList(
            hostPlayer,
            currentPlayers);
    }

    private void AddNewPlayer(
        PlayerInfo player,
        ulong clientId)
    {
        if (player == null ||
            players.Any(
                p => p?.Name == player.Name))
            return;

        players.Add(player);

        UpdatePlayerLists();

        string content =
            player.Name +
            " Te has unido a la partida";

        reconnectCredentialStore?.Remove(player.Name);

        ChatInput.Instance?.AddMessage(
            content,
            new Color32(
                255,
                255,
                0,
                255));

        SendMessage(
            4,
            1,
            content);

        SendJsonToClient(
            clientId,
            0,
            2,
            CreatePublicOnlinePlayerInfo());
    }

    private void RemoveDone(
        PlayerInfo player)
    {
        if (player == null)
            return;

        reconnectCredentialStore?.Remove(player.Name);

        string content =
            player.Name +
            "Saliste del juego";

        ChatInput.Instance?.AddMessage(
            content,
            new Color32(
                255,
                255,
                0,
                255));

        SendMessage(
            4,
            1,
            content);

        UpdatePlayerLists();

        PvPSelector.Instance?
            .ClearQuitPlayer(player.Name);

        SpectatorList.Instance?
            .ClearPlayer(player.Name);

        SendJson(
            0,
            2,
            CreatePublicOnlinePlayerInfo());
    }

    private static PlayerInfo CreatePublicPlayerInfo(PlayerInfo source)
    {
        if (source == null)
            return null;

        // Password and reconnect credentials are authentication secrets, not
        // player-list data. Never serialize the server's internal PlayerInfo.
        return new PlayerInfo
        {
            VersionCode = source.VersionCode,
            Name = source.Name,
            CmdEnable = source.CmdEnable,
            Heartbeat = source.Heartbeat,
            ReCntCode = 0,
            Password = string.Empty,
            ReconnectToken = string.Empty
        };
    }

    private OnlinePlayerInfo CreatePublicOnlinePlayerInfo(string reconnectToken = null)
    {
        return new OnlinePlayerInfo
        {
            HostPlayer = CreatePublicPlayerInfo(hostPlayer),
            players = players
                .Where(player => player != null)
                .Select(CreatePublicPlayerInfo)
                .ToList(),
            ReconnectToken = reconnectToken ?? string.Empty
        };
    }

    private string IssueReconnectToken(string playerName)
    {
        try
        {
            return ReconnectCredentials.IssueConnected(playerName);
        }
        catch (InvalidOperationException exception)
        {
            ReconnectCredentials.Remove(playerName);
            Debug.LogError("[OnlineNetworkServer] Reconnect token issuance failed: " + exception.GetType().Name);
            return string.Empty;
        }
        catch (CryptographicException exception)
        {
            ReconnectCredentials.Remove(playerName);
            Debug.LogError("[OnlineNetworkServer] Reconnect token issuance failed: " + exception.GetType().Name);
            return string.Empty;
        }
        catch (PlatformNotSupportedException exception)
        {
            ReconnectCredentials.Remove(playerName);
            Debug.LogError("[OnlineNetworkServer] Reconnect token issuance failed: " + exception.GetType().Name);
            return string.Empty;
        }
    }

    private bool StartReconnectTokenExpiry(string playerName)
    {
        try
        {
            return ReconnectCredentials.StartExpiry(playerName);
        }
        catch (InvalidOperationException exception)
        {
            ReconnectCredentials.Remove(playerName);
            Debug.LogError("[OnlineNetworkServer] Reconnect token expiry failed: " + exception.GetType().Name);
            return false;
        }
    }

    private bool HasValidReconnectToken(PlayerInfo info)
    {
        if (info == null)
            return false;

        try
        {
            return ReconnectCredentials.HasValidToken(
                info.Name,
                info.AuthProtocolVersion,
                info.ReconnectToken);
        }
        catch (InvalidOperationException exception)
        {
            Debug.LogError("[OnlineNetworkServer] Reconnect token validation failed: " + exception.GetType().Name);
            return false;
        }
        catch (CryptographicException exception)
        {
            Debug.LogError("[OnlineNetworkServer] Reconnect token validation failed: " + exception.GetType().Name);
            return false;
        }
        catch (PlatformNotSupportedException exception)
        {
            Debug.LogError("[OnlineNetworkServer] Reconnect token validation failed: " + exception.GetType().Name);
            return false;
        }
    }

    private bool TryConsumeReconnectToken(PlayerInfo info, out string rotatedToken)
    {
        rotatedToken = null;
        if (info == null)
            return false;

        try
        {
            return ReconnectCredentials.TryConsume(
                info.Name,
                info.AuthProtocolVersion,
                info.ReconnectToken,
                out rotatedToken);
        }
        catch (CryptographicException exception)
        {
            Debug.LogError("[OnlineNetworkServer] Reconnect token rotation failed: " + exception.GetType().Name);
            return false;
        }
        catch (PlatformNotSupportedException exception)
        {
            Debug.LogError("[OnlineNetworkServer] Reconnect token rotation failed: " + exception.GetType().Name);
            return false;
        }
        catch (InvalidOperationException exception)
        {
            Debug.LogError("[OnlineNetworkServer] Reconnect token rotation failed: " + exception.GetType().Name);
            return false;
        }
    }

    public void SendFailConnectMsg(
        string msg,
        ulong clientId)
    {
        SendJsonToClient(
            clientId,
            0,
            1,
            new ConnectInfo
            {
                msg = msg
            });
    }

    public void SendHostCD(
        int cardID,
        bool isOK)
    {
        var save =
            GameManager.Instance?.LocalPlayerSave;

        if (save == null)
            return;

        SendJson(
            2,
            4,
            new UpdateCardCD
            {
                name = save.playerName,
                CardId = cardID,
                OK = isOK
            });
    }

    public void SendChatMsg(
        string content)
    {
        SendMessage(
            4,
            0,
            content);
    }

    public void SendPrivateChatMsg(
        string name,
        string content,
        string sender)
    {
        var clientId =
            GetClientIdByPlayer(name);

        if (clientId == ulong.MaxValue)
            return;

        SendJsonToClient(
            clientId,
            4,
            2,
            new PrivateChatMsg
            {
                PlayerName = sender,
                content = content
            });
    }

    public void KickPlayer(
        string name)
    {
        var player =
            players.FirstOrDefault(
                p => p?.Name == name);

        if (player == null)
            return;

        if (!handQuitPlayer.Any(
                p => p?.Name == player.Name))
        {
            handQuitPlayer.Add(player);
        }

        var clientId =
            GetClientIdByPlayer(name);

        if (clientId == ulong.MaxValue)
            return;

        SendFailConnectMsg(
            "Has sido expulsado de la partida",
            clientId);

        DisconnectClient(clientId);
    }

    public void LoadLv(
        LoadLVBag loadLV)
    {
        if (!IsServer ||
            loadLV == null)
            return;

        // Issue a distinct high-entropy token to each player and send it only
        // through that player's private NGO message. Legacy integer fields are
        // left at zero; new servers never accept them for reconnect auth.
        foreach (var pair in clientPlayers.ToList())
        {
            string playerName = pair.Value?.Name;
            if (string.IsNullOrEmpty(playerName))
                continue;

            LoadLVBag playerLoad = JsonUtility.FromJson<LoadLVBag>(
                JsonUtility.ToJson(loadLV));
            if (playerLoad == null)
                continue;

            playerLoad.ReCntCode = 0;
            playerLoad.ReconnectToken = IssueReconnectToken(playerName);

            SendJsonToClient(
                pair.Key,
                1,
                0,
                playerLoad);
        }
    }

    public void SendAddCard(
        AddCardBag bag,
        string playerName)
    {
        var clientId =
            GetClientIdByPlayer(playerName);

        if (clientId == ulong.MaxValue)
            return;

        SendJsonToClient(
            clientId,
            1,
            12,
            bag);
    }

    public void StartRunLv()
    {
        SendMessage(1, 1);
    }

    public void BigWaveComing(
        WaveComing wave)
    {
        SendJson(1, 2, wave);
    }

    public void UpdateSunNum(
        SunNumBag sun)
    {
        SendJson(1, 3, sun);
    }

    public void SendSynBag(
        SynItem syn)
    {
        SendJson(1, 6, syn);
    }

    public void ChangeMap(
        PlayerMap map)
    {
        SendJson(1, 7, map);
    }

    public void SelectCard(
        SelectCard card)
    {
        SendJson(1, 4, card);
    }

    public void SelectPrepare(
        SelectPrepare prepare)
    {
        SendJson(1, 5, prepare);
    }

    public void GameOver(
        GameOver over)
    {
        SendJson(1, 8, over);
    }

    public void SynTeamList(
        PvPTeamList list)
    {
        SendJson(1, 9, list);
    }

    public void SynPvPMode(
        PvPModeSyn syn,
        ulong clientId = ulong.MaxValue)
    {
        if (clientId == ulong.MaxValue)
            SendJson(1, 10, syn);
        else
            SendJsonToClient(
                clientId,
                1,
                10,
                syn);
    }

    public void SynSpectList(
        SpectList list)
    {
        SendJson(1, 11, list);
    }

    public void SynFlagMeter(
        FlagMeterSyn syn)
    {
        SendJson(1, 13, syn);
    }

    public void SynTimeTable(
        TimetableSyn syn)
    {
        SendJson(1, 14, syn);
    }

    public void SpawnSun(
        SunSpawn spawn)
    {
        SendJson(2, 1, spawn);
    }

    public void ClickedSun(
        ClickedSun sun)
    {
        SendJson(2, 2, sun);
    }

    public void SpawnPlant(
        PlantSpawn spawn)
    {
        SendJson(2, 0, spawn);
    }

    public void PlacePreview(
        PlantPreview preview,
        ulong? clientId)
    {
        ulong excludedClientId =
            clientId ??
            NetworkManager.Singleton?.LocalClientId ??
            ulong.MaxValue;

        SendJsonExcept(
            excludedClientId,
            2,
            3,
            preview);
    }

    public void ZombiePreview(
        ZombiePreview preview,
        ulong? clientId)
    {
        ulong excludedClientId =
            clientId ??
            NetworkManager.Singleton?.LocalClientId ??
            ulong.MaxValue;

        SendJsonExcept(
            excludedClientId,
            3,
            5,
            preview);
    }

    public void ShovelPreview(
        ShovelPreview preview,
        ulong? clientId)
    {
        ulong excludedClientId =
            clientId ??
            NetworkManager.Singleton?.LocalClientId ??
            ulong.MaxValue;

        SendJsonExcept(
            excludedClientId,
            2,
            5,
            preview);
    }

    public void SpawnZombie(
        ZombieSpawn spawn)
    {
        SendJson(3, 0, spawn);
    }

    public void SpawnGraveStone(
        GraveStoneSpawn spawn)
    {
        SendJson(3, 1, spawn);
    }

    public void SpawnPuddle(
        PuddleSpawn spawn)
    {
        SendJson(3, 2, spawn);
    }

    public void SpawnPortal(
        PortalSpawn spawn)
    {
        SendJson(3, 6, spawn);
    }

    public void SpawnVase(
        VaseSpawn spawn)
    {
        SendJson(3, 9, spawn);
    }

    public void SpawnDropCard(
        CardSpawn spawn)
    {
        SendJson(3, 10, spawn);
    }

    public void SpawnMelt(
        MeltSpawn spawn)
    {
        SendJson(3, 11, spawn);
    }

    public void SpawnFallHail(
        FallHailSpawn spawn)
    {
        SendJson(3, 12, spawn);
    }

    public void SpawnLightning(
        LightingSpawn spawn)
    {
        SendJson(3, 3, spawn);
    }

    public void SendShovelAnim(
        ToolApply apply)
    {
        SendJson(2, 6, apply);
    }

    public void SendGridState(
        SynGrid grid)
    {
        SendJson(3, 7, grid);
    }

    public void SendWeatherCmd(
        WeatherChange cmd)
    {
        SendJson(4, 4, cmd);
    }

    public void SendTimeCmd(
        TimeCmd cmd)
    {
        SendJson(4, 5, cmd);
    }

    public void SendMapSyn(
        SynMap map)
    {
        SendJson(3, 4, map);
    }

    public void SendSynBooty(
        SynBooty booty)
    {
        SendJson(3, 8, booty);
    }

    public void SendAcvmentGet(
        Acvname acv,
        string playerName)
    {
        var clientId =
            GetClientIdByPlayer(playerName);

        if (clientId == ulong.MaxValue)
            return;

        SendJsonToClient(
            clientId,
            4,
            6,
            new GetAcvment
            {
                acv = acv
            });
    }

    public void SendCommandBag(
        ulong clientId = ulong.MaxValue)
    {
        if (PlantManager.Instance == null ||
            ZombieManager.Instance == null ||
            SkyManager.Instance == null ||
            PlayerManager.Instance == null ||
            seedBankNetworkContext == null ||
            LvItemManager.Instance == null)
            return;

        var bag =
            new CommandBag
            {
                Pinv = PlantManager.Instance.PlantInvincible,
                Zinv = ZombieManager.Instance.ZombieInvincible,
                DLiCy = SkyManager.Instance.DayLightCycle,
                SnInf = PlayerManager.Instance.SunInfinite,
                CdCle = seedBankNetworkContext.IsNoCooldown,
                ZomStop = ZombieManager.Instance.ZombieDontMove,
                VaseXray = LvItemManager.Instance.VaseAlwaysLight
            };

        if (clientId == ulong.MaxValue)
            SendJson(4, 3, bag);
        else
            SendJsonToClient(
                clientId,
                4,
                3,
                bag);
    }

    private void SendWaitReConnect(
        bool wait)
    {
        var names =
            reConnectPlayer
                .Where(p => p != null)
                .Select(p => p.Name)
                .ToList();

        SendJson(
            0,
            3,
            new ReConnectInfo
            {
                isWait = wait,
                names = names
            });
    }

    private void ReConnectListChange()
    {
        if (reConnectPlayer.Count > 0)
        {
            var names =
                reConnectPlayer
                    .Where(p => p != null)
                    .Select(p => p.Name)
                    .ToList();

            ReConnect.Instance?
                .LoadPlayerList(names);

            SendWaitReConnect(true);
        }
        else
        {
            SendWaitReConnect(false);

            ReConnect.Instance?
                .OverClose();
        }
    }

    private bool CanReConnect(
        PlayerInfo info)
    {
        return info != null &&
               reConnectPlayer.Any(
                   p => p?.Name == info.Name);
    }

    public void GiveUpReConnect()
    {
        foreach (var player in reConnectPlayer)
            RemoveDone(player);

        reConnectPlayer.Clear();

        ReConnectListChange();
    }

    private ulong GetClientIdByPlayer(
        string name)
    {
        if (string.IsNullOrEmpty(name))
            return ulong.MaxValue;

        foreach (var pair in clientPlayers)
        {
            if (pair.Value?.Name == name)
                return pair.Key;
        }

        return ulong.MaxValue;
    }

    private IEnumerator SendHeartbeat()
    {
        float timer =
            Time.realtimeSinceStartup;

        while (
            isServerOpen &&
            GameManager.Instance?.isOnline == true)
        {
            yield return null;

            if (Time.realtimeSinceStartup - timer <= .5f)
                continue;

            SendMessage(
                0,
                byte.MaxValue);

            timer =
                Time.realtimeSinceStartup;
        }
    }

    private IEnumerator CheckConnect()
    {
        float timer =
            Time.realtimeSinceStartup;

        while (
            isServerOpen &&
            GameManager.Instance?.isOnline == true)
        {
            yield return null;

            if (Time.realtimeSinceStartup - timer <= 3f)
                continue;

            var disconnected =
                new List<ulong>();

            foreach (var pair in clientPlayers)
            {
                if (pair.Value == null)
                {
                    disconnected.Add(pair.Key);
                    continue;
                }

                if (!pair.Value.Heartbeat)
                {
                    disconnected.Add(pair.Key);

                    Debug.LogError(
                        pair.Value.Name +
                        "Desconexión por tiempo de espera");
                }
                else
                {
                    pair.Value.Heartbeat = false;
                }
            }

            foreach (var clientId in disconnected)
            {
                RemovePlayerOnDisconnect(clientId);
                DisconnectClient(clientId);
            }

            timer =
                Time.realtimeSinceStartup;
        }
    }
}
