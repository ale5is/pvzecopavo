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

public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands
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
    private const string RelayConnectionType = "udp";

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
    public System.Threading.Tasks.Task<bool> StartServer(
        IPAddress ip,
        int port,
        string password = "")
    {
        return StartServer(ip, port, password, enableDiscovery: true);
    }

    public System.Threading.Tasks.Task<bool> StartServer(
        IPAddress ip,
        int port,
        string password,
        bool enableDiscovery)
    {
        return StartLocalServer(ip, port, password, enableDiscovery);
    }

    public System.Threading.Tasks.Task<bool> StartLocalServer(
        IPAddress ip,
        int port,
        string password = "")
    {
        return StartLocalServer(ip, port, password, enableDiscovery: true);
    }

    public System.Threading.Tasks.Task<bool> StartLocalServer(
        IPAddress ip,
        int port,
        string password,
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
                "[OnlineNetworkServer] No se pudo iniciar el host LAN: " +
                exception.Message);
            return System.Threading.Tasks.Task.FromResult(false);
        }

        if (!hostStarted)
        {
            LastLocalError = "NetworkManager.StartHost devolvió false.";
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

            transport.SetRelayServerData(
                new RelayServerData(
                    allocation,
                    RelayConnectionType));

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
