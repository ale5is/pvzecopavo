using SocketSave;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public partial class OnlineNetworkClient : MonoBehaviour
{
    public static OnlineNetworkClient Instance;

    [NonSerialized] private ISeedBankNetworkContext seedBankNetworkContext;

    public event Action ConnectionEstablished;
    public event Action<string, bool> ConnectionMessageRequested;
    public event Action ConnectionConfirmRequested;

    private const string MessageName = "PVZ_ONLINE_MESSAGE";
    private const int MaxPacket = 1048576;
    private const string RelayConnectionType = "udp";
    private const float TransportConnectionTimeoutSeconds = 60f;
    private const float ConnectionResponseTimeoutSeconds = 15f;

    private bool needLog;
    public string LastLocalError { get; private set; }
    public string LastRelayError { get; private set; }
    private bool needLog2;
    private bool onlineCheck;
    private bool isHandOver;

    private int reconnectCode;
    private string reconnectToken = "";

    private bool connectOverCalled;
    private bool connectionResponseReceived;

    private Coroutine waitConnect;

    private string pendingPassword = "";

    private OnlinePlayerInfo pendingOnlinePlayerInfo;
    private bool hasPendingOnlinePlayerInfo;
    private bool pendingPlayerListDone;
    private bool pendingBattlePlayerListDone;

    private bool relayConnecting;
    private int relayJoinGeneration;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[OnlineNetworkClient] Duplicate client singleton detected; keeping the persistent owner.");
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
        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_OWNER id=" + GetInstanceID() +
                " scene=" + gameObject.scene.name + " parent=" + (transform.parent != null ? transform.parent.name : "root"));
        BindSeedBankNetworkContext(SeedBankNetworkContextRegistry.Current);
        Application.runInBackground = true;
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

    private void Update()
    {
        ProcessPendingOnlinePlayerInfo();
    }

    private void OnDestroy()
    {
        // A duplicate scene instance is destroyed during NGO scene
        // synchronization. It must never shut down the active session or
        // unregister the persistent owner's callbacks.
        if (!ReferenceEquals(Instance, this))
            return;

        if (LanNetworkSmokeOptions.Current != null)
            Debug.LogWarning("[PAVO_LAN_SMOKE] ONLINE_CLIENT_OWNER_DESTROYED id=" + GetInstanceID());

        NetworkManager manager = NetworkManager.Singleton;
        bool clientOnlySession = manager != null && manager.IsClient && !manager.IsServer;
        bool relayClientPending = clientOnlySession &&
                                  (GameManager.Instance == null || !GameManager.Instance.isOnline);
        if (relayConnecting || relayClientPending)
            CancelPendingClientJoin();
        else if (clientOnlySession)
            CloseClient();
        else
        {
            relayJoinGeneration++;
            relayConnecting = false;
            StopWaitConnect();
        }

        UnregisterNetworkCallbacks();
        UnregisterMessageHandler();

        // A scene service may reconcile its cached client reference on the
        // next operation. Release subscribers immediately so a destroyed
        // client cannot retain the service through its managed event lists.
        ConnectionEstablished = null;
        ConnectionMessageRequested = null;
        ConnectionConfirmRequested = null;
        seedBankNetworkContext = null;

        if (Instance == this)
            Instance = null;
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
            ReceiveMessage);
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

    private void RegisterNetworkCallbacks()
    {
        var manager = NetworkManager.Singleton;

        if (manager == null)
            return;

        manager.OnClientConnectedCallback -= OnClientConnected;
        manager.OnClientDisconnectCallback -= OnClientDisconnect;

        manager.OnClientConnectedCallback += OnClientConnected;
        manager.OnClientDisconnectCallback += OnClientDisconnect;

        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_CALLBACK_REGISTERED owner=" + GetInstanceID() +
                " singleton=" + (Instance != null ? Instance.GetInstanceID().ToString() : "missing") +
                " manager=" + manager.GetInstanceID() + " active=" + isActiveAndEnabled +
                " isServer=" + manager.IsServer + " isClient=" + manager.IsClient +
                " localId=" + manager.LocalClientId);
    }

    private void UnregisterNetworkCallbacks()
    {
        var manager = NetworkManager.Singleton;

        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_CALLBACK_UNREGISTER owner=" + GetInstanceID() +
                " singleton=" + (Instance != null ? Instance.GetInstanceID().ToString() : "missing") +
                " manager=" + (manager != null ? manager.GetInstanceID().ToString() : "missing") +
                " stack=" + System.Environment.StackTrace);

        if (manager == null)
            return;

        manager.OnClientConnectedCallback -= OnClientConnected;
        manager.OnClientDisconnectCallback -= OnClientDisconnect;
    }

    private bool ConfigureTransport(
        IPAddress ip,
        int port)
    {
        LastLocalError = string.Empty;
        var manager = NetworkManager.Singleton;

        if (manager == null)
        {
            LastLocalError = "NetworkManager no encontrado.";
            return false;
        }

        var transport =
            manager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            LastLocalError = "UnityTransport no encontrado.";
            Debug.LogError(
                "[OnlineNetworkClient] No se encontró UnityTransport.");

            return false;
        }

        if (ip == null)
        {
            LastLocalError = "IP del servidor inválida.";
            Debug.LogError(
                "[OnlineNetworkClient] IP del servidor inválida.");

            return false;
        }

        if (port < 1 ||
            port > ushort.MaxValue)
        {
            LastLocalError = "Puerto inválido: " + port;
            Debug.LogError(
                $"[OnlineNetworkClient] Puerto inválido: {port}");

            return false;
        }
        transport.SetConnectionData(
            ip.ToString(),
            (ushort)port,
            "0.0.0.0");
        return true;
    }

















    public void ReceiveMessage(
        ulong senderClientId,
        FastBufferReader reader)
    {
        var manager = NetworkManager.Singleton;

        if (manager == null ||
            manager.IsServer ||
            senderClientId != NetworkManager.ServerClientId)
        {
            Debug.LogWarning(
                "[OnlineNetworkClient] Ignored a named message that did not originate from the server.");
            return;
        }

        try
        {
            reader.ReadValueSafe(
                out byte type1);

            reader.ReadValueSafe(
                out byte type2);

            reader.ReadValueSafe(
                out string content);

            content ??= "";

            if (Encoding.UTF8.GetByteCount(content) > MaxPacket)
            {
                Debug.LogWarning(
                    "[OnlineNetworkClient] Rejected an oversized server message.");
                return;
            }

            ProcessMessage(
                type1,
                type2,
                content);
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[OnlineNetworkClient] Error leyendo mensaje: " +
                ex);
        }
    }

    public void ReceiveMessage(
        byte type1,
        byte type2,
        string content)
    {
        ProcessMessage(
            type1,
            type2,
            content ?? "");
    }

    private void SendMsg(
        string content,
        byte type1,
        byte type2)
    {
        var manager = NetworkManager.Singleton;

        if (manager == null ||
            !manager.IsListening)
        {
            return;
        }

        content ??= "";

        int size =
            Encoding.UTF8.GetByteCount(content) +
            256;

        if (size > MaxPacket)
            return;

        using var writer =
            new FastBufferWriter(
                size,
                Allocator.Temp);

        writer.WriteValueSafe(type1);
        writer.WriteValueSafe(type2);
        writer.WriteValueSafe(content);

        if (manager.IsServer)
        {
            OnlineNetworkServer.Instance?
                .ReceiveClientMessage(
                    NetworkManager.ServerClientId,
                    type1,
                    type2,
                    content);

            return;
        }

        if (manager.CustomMessagingManager == null)
            return;

        manager.CustomMessagingManager.SendNamedMessage(
            MessageName,
            NetworkManager.ServerClientId,
            writer);
    }

    private void ProcessMessage(
        byte type1,
        byte type2,
        string content)
    {
        try
        {
        if (type1 == 0)
        {
            ProcessConnection(
                type2,
                content);

            return;
        }

        if (type1 == 1)
        {
            ProcessGame(
                type2,
                content);

            return;
        }

        if (type1 == 2)
        {
            ProcessSpawn(
                type2,
                content);

            return;
        }

        if (type1 == 3)
        {
            ProcessWorld(
                type2,
                content);

            return;
        }

        if (type1 == 4)
        {
            ProcessCommand(
                type2,
                content);
        }
            }
        catch (Exception exception)
        {
            Debug.LogWarning("[OnlineNetworkClient] Rejected malformed server message: " + exception.Message);
        }
    }

    private void ProcessConnection(
        byte type,
        string content)
    {
        connectionResponseReceived = true;

        if (type == byte.MaxValue)
        {
            onlineCheck = true;
            return;
        }

        if (type == 1)
        {
            isHandOver = true;
            needLog = false;

            var info =
                JsonUtility.FromJson<ConnectInfo>(
                    content);

            if (info == null)
                return;

            bool inGame = LVManager.Instance?.InGame == true;
            ConnectionMessageRequested?.Invoke(
                inGame ? "Por favor, inténtelo de nuevo." : info.msg ?? "",
                !inGame);

            CloseClient();
            return;
        }

        if (type == 2)
        {
            var info =
                JsonUtility.FromJson<OnlinePlayerInfo>(
                    content);

            if (info == null ||
                GameManager.Instance == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(info.ReconnectToken))
                reconnectToken = info.ReconnectToken;

            ConnectSuccess();

            pendingOnlinePlayerInfo = info;
            hasPendingOnlinePlayerInfo = true;
            pendingPlayerListDone = false;
            pendingBattlePlayerListDone = false;

            ProcessPendingOnlinePlayerInfo();
            return;
        }

        if (type == 3)
        {
            var info =
                JsonUtility.FromJson<ReConnectInfo>(
                    content);

            if (info == null ||
                GameManager.Instance == null)
            {
                return;
            }

            ConnectSuccess();

            if (ReConnect.Instance == null)
            {
                CloseClient();
                return;
            }

            if (info.isWait)
                ReConnect.Instance.OpenInit(false);
            else
                ReConnect.Instance.OverClose();

            ReConnect.Instance.LoadPlayerList(
                info.names ??
                new List<string>());
        }
    }

    private void ProcessPendingOnlinePlayerInfo()
    {
        if (!hasPendingOnlinePlayerInfo ||
            pendingOnlinePlayerInfo == null)
        {
            return;
        }

        var info = pendingOnlinePlayerInfo;

        var players =
            info.players ??
            new List<PlayerInfo>();

        if (!pendingPlayerListDone &&
            PlayerList.Instance != null)
        {
            PlayerList.Instance.UpdatePlayerList(
                info.HostPlayer,
                players);

            pendingPlayerListDone = true;
        }

        if (!pendingBattlePlayerListDone &&
            BattlePlayerList.Instance != null)
        {
            BattlePlayerList.Instance.UpdatePlayerList(
                info.HostPlayer,
                players);

            pendingBattlePlayerListDone = true;
        }

        if (pendingPlayerListDone &&
            pendingBattlePlayerListDone)
        {
            ClearPendingPlayerInfo();
        }
    }

    private void ClearPendingPlayerInfo()
    {
        pendingOnlinePlayerInfo = null;
        hasPendingOnlinePlayerInfo = false;
        pendingPlayerListDone = false;
        pendingBattlePlayerListDone = false;
    }





























    // Retain the old entrypoint for any external callers while the session
    // boundary uses the accurate generic pending-client name.
    public void CancelRelayJoin() => CancelPendingClientJoin();









































}
