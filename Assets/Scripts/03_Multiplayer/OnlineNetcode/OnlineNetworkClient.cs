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

    // Retain the old entrypoint for any external callers while the session
    // boundary uses the accurate generic pending-client name.
    public void CancelRelayJoin() => CancelPendingClientJoin();

}
