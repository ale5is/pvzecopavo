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

    public bool JoinGame(
        IPAddress ip,
        int port,
        string passWord)
    {
        LastLocalError = string.Empty;
        var gm = GameManager.Instance;

        if (gm == null ||
            gm.isOnline ||
            waitConnect != null ||
            relayConnecting)
        {
            LastLocalError = gm == null ? "GameManager no encontrado." :
                gm.isOnline ? "Ya estás conectado." : "Ya hay una conexión en curso.";
            return false;
        }

        var manager = NetworkManager.Singleton;

        if (manager == null)
        {
            LastLocalError = "NetworkManager no encontrado.";
            Debug.LogError(
                "[OnlineNetworkClient] No existe NetworkManager.");

            return false;
        }

        if (gm.LocalPlayerSave == null)
        {
            LastLocalError = "No se encontró el perfil local del jugador.";
            return false;
        }

        if (!ConfigureTransport(ip, port))
        {
            return false;
        }

        if (manager.IsListening)
            manager.Shutdown();

        pendingPassword =
            (passWord ?? "").Trim();

        PrepareConnection();

        RegisterNetworkCallbacks();

        bool clientStarted;
        try
        {
            clientStarted = manager.StartClient();
        }
        catch (Exception exception)
        {
            LastLocalError = exception.Message;
            CleanupFailedClientStart(manager);
            Debug.LogError(
                "[OnlineNetworkClient] No se pudo iniciar el cliente LAN: " +
                exception.Message);
            return false;
        }

        if (!clientStarted)
        {
            LastLocalError = "NetworkManager.StartClient devolvió false para LAN.";
            CleanupFailedClientStart(manager);

            Debug.LogError(
                "[OnlineNetworkClient] No se pudo iniciar el cliente NGO.");

            return false;
        }
        RegisterMessageHandler();

        waitConnect = StartCoroutine(WaitLog());

        Debug.Log(
            $"[OnlineNetworkClient] Conectando a {ip}:{port}");
        return true;
    }

    public void JoinRelay(
        string joinCode,
        string passWord)
    {
        _ = JoinRelayGame(
            joinCode,
            passWord);
    }

    public async System.Threading.Tasks.Task<bool> JoinRelayGame(
        string joinCode,
        string passWord)
    {
        LastRelayError = string.Empty;
        var gm = GameManager.Instance;

        if (gm == null ||
            gm.isOnline ||
            waitConnect != null ||
            relayConnecting)
        {
            LastRelayError = gm == null ? "GameManager no encontrado." :
                gm.isOnline ? "Ya estás conectado." : "Ya hay una conexión en curso.";
            return false;
        }

        var manager = NetworkManager.Singleton;

        if (manager == null)
        {
            LastRelayError = "NetworkManager no encontrado.";
            Debug.LogError(
                "[OnlineNetworkClient] No existe NetworkManager.");

            return false;
        }

        if (gm.LocalPlayerSave == null)
        {
            LastRelayError = "No se encontró el perfil local del jugador.";
            return false;
        }

        joinCode =
            (joinCode ?? "")
                .Trim()
                .ToUpperInvariant();

        if (string.IsNullOrEmpty(joinCode))
        {
            LastRelayError = "El código Relay está vacío.";
            Debug.LogError(
                "[OnlineNetworkClient] Join Code vacío.");

            return false;
        }

        var services =
            UnityServicesInitializer.Instance;

        if (services == null)
        {
            LastRelayError = "UnityServicesInitializer no encontrado en la escena Multiplayer.";
            Debug.LogError(
                "[OnlineNetworkClient] No existe UnityServicesInitializer.");

            return false;
        }

        relayConnecting = true;
        int generation = ++relayJoinGeneration;

        try
        {
            if (manager.IsListening)
                manager.Shutdown();

            if (!await services.InitializeServices())
            {
                LastRelayError = string.IsNullOrWhiteSpace(services.LastInitializationError)
                    ? "Unity Services no pudo inicializarse. Verifica Project ID, Authentication y conexión a Internet."
                    : services.LastInitializationError;
                Debug.LogError(
                    "[OnlineNetworkClient] No se pudieron inicializar Unity Services.");

                return false;
            }

            if (!IsRelayJoinCurrent(generation, gm, manager))
            {
                LastRelayError = "La solicitud Relay fue cancelada durante la inicialización.";
                return false;
            }

            JoinAllocation allocation =
                await RelayService.Instance
                    .JoinAllocationAsync(
                        joinCode);

            if (!IsRelayJoinCurrent(generation, gm, manager))
            {
                LastRelayError = "La solicitud Relay fue cancelada al obtener la asignación.";
                return false;
            }

            var transport =
                manager.GetComponent<UnityTransport>();

            if (transport == null)
            {
                LastRelayError = "UnityTransport no encontrado.";
                Debug.LogError(
                    "[OnlineNetworkClient] No se encontró UnityTransport.");

                return false;
            }


            transport.SetRelayServerData(
                new RelayServerData(
                    allocation,
                    RelayConnectionType));

            pendingPassword =
                (passWord ?? "").Trim();

            PrepareConnection();

            RegisterNetworkCallbacks();

            if (!manager.StartClient())
            {
                LastRelayError = "NetworkManager.StartClient devolvió false para Relay.";
                CleanupFailedClientStart(manager);

                Debug.LogError(
                    "[OnlineNetworkClient] No se pudo iniciar el cliente Relay.");

                return false;
            }
            RegisterMessageHandler();

            waitConnect = StartCoroutine(WaitLog());

            Debug.Log(
                $"[OnlineNetworkClient] Conectando mediante Relay. JoinCode={joinCode}");

            return true;
        }
        catch (Exception ex)
        {
            LastRelayError = ex.Message;
            if (generation == relayJoinGeneration)
                Debug.LogError(
                    "[OnlineNetworkClient] Error uniéndose a Relay: " +
                    ex);

            if (generation == relayJoinGeneration)
                CleanupFailedClientStart(manager);

            return false;
        }
        finally
        {
            if (generation == relayJoinGeneration)
                relayConnecting = false;
        }
    }

    private bool IsRelayJoinCurrent(int generation, GameManager gameManager, NetworkManager manager)
    {
        return this != null &&
               generation == relayJoinGeneration &&
               relayConnecting &&
               gameManager != null &&
               manager != null &&
               GameManager.Instance == gameManager &&
               !gameManager.isOnline &&
               NetworkManager.Singleton == manager;
    }

    private void PrepareConnection()
    {
        needLog = true;
        needLog2 = false;
        isHandOver = false;

        connectOverCalled = false;
        connectionResponseReceived = false;
        onlineCheck = false;

        ClearPendingPlayerInfo();
    }

    private void OnClientConnected(
        ulong clientId)
    {
        var manager = NetworkManager.Singleton;

        if (LanNetworkSmokeOptions.WasRequested)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_CALLBACK_ENTRY owner=" + GetInstanceID() +
                " singleton=" + (Instance != null ? Instance.GetInstanceID().ToString() : "missing") +
                " manager=" + (manager != null ? manager.GetInstanceID().ToString() : "missing") +
                " isServer=" + (manager != null && manager.IsServer) +
                " isClient=" + (manager != null && manager.IsClient) +
                " clientId=" + clientId + " localId=" + (manager != null ? manager.LocalClientId.ToString() : "missing"));

        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_CALLBACK_INVOKED owner=" + GetInstanceID() +
                " singleton=" + (Instance != null ? Instance.GetInstanceID().ToString() : "missing") +
                " manager=" + (manager != null ? manager.GetInstanceID().ToString() : "missing") +
                " isServer=" + (manager != null && manager.IsServer) +
                " isClient=" + (manager != null && manager.IsClient) +
                " clientId=" + clientId + " localId=" + (manager != null ? manager.LocalClientId.ToString() : "missing"));

        if (manager == null ||
            manager.IsServer ||
            clientId != manager.LocalClientId)
        {
            return;
        }

        Debug.Log(
            $"[OnlineNetworkClient] NGO conectado. ClientId: {clientId}");

        RegisterMessageHandler();
        SendConnectionInfo();
    }

    private void SendConnectionInfo()
    {
        var gm = GameManager.Instance;

        if (gm?.LocalPlayerSave == null)
        {
            Debug.LogWarning(
                "[OnlineNetworkClient] No se pudo preparar PlayerInfo.");

            return;
        }

        var info = new PlayerInfo
        {
            Name = gm.LocalPlayerSave.playerName,
            VersionCode = gm.VersionCode,
            CmdEnable = gm.LocalPlayerSave.CmdEnable,
            ReCntCode = reconnectCode,
            Password = pendingPassword,
            AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion,
            ReconnectToken = reconnectToken
        };

        SendMsg(
            JsonUtility.ToJson(info),
            0,
            1);
    }

    private void OnClientDisconnect(
        ulong clientId)
    {
        var manager = NetworkManager.Singleton;

        if (manager == null ||
            manager.IsServer ||
            clientId != manager.LocalClientId)
        {
            return;
        }

        Debug.Log(
            $"[OnlineNetworkClient] NGO desconectado. ClientId: {clientId}");

        connectionResponseReceived = true;

        if (!isHandOver)
            ConnectOver();
    }

    private IEnumerator SendHeartbeat()
    {
        float timer =
            Time.realtimeSinceStartup;

        while (
            GameManager.Instance?.isOnline == true)
        {
            yield return null;

            if (Time.realtimeSinceStartup - timer <= .5f)
                continue;

            SendMsg(
                "",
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
            GameManager.Instance?.isOnline == true)
        {
            yield return null;

            if (Time.realtimeSinceStartup - timer <= 3f)
                continue;

            if (!onlineCheck)
            {
                CloseClient();
                yield break;
            }

            onlineCheck = false;
            timer =
                Time.realtimeSinceStartup;
        }
    }

    private IEnumerator WaitLog(float timeoutSeconds = -1f)
    {
        float effectiveTimeout = timeoutSeconds >= 0f ? timeoutSeconds : TransportConnectionTimeoutSeconds;
        float deadline = Time.realtimeSinceStartup + effectiveTimeout;
        bool ngoConnected = false;

        // StartCoroutine runs the iterator's first MoveNext before assigning
        // its returned Coroutine to waitConnect. Do not gate this loop on the
        // handle; StopWaitConnect is responsible for explicit cancellation.
        while (
            Time.realtimeSinceStartup <= deadline &&
            GameManager.Instance?.isOnline == false &&
            !connectionResponseReceived)
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (!ngoConnected && manager != null && manager.IsConnectedClient)
            {
                // NGO raises its connected callback only after transport and
                // scene synchronization. Do not spend the application-auth
                // response budget while the host is still syncing scenes.
                ngoConnected = true;
                deadline = Time.realtimeSinceStartup + ConnectionResponseTimeoutSeconds;
            }

            yield return null;
        }

        if (GameManager.Instance?.isOnline == true ||
            connectionResponseReceived)
        {
            waitConnect = null;
            yield break;
        }

        waitConnect = null;

        CloseClient();

        ConnectionConfirmRequested?.Invoke();
    }

    private void ConnectSuccess()
    {
        var gm =
            GameManager.Instance;

        if (gm == null ||
            gm.isOnline)
        {
            return;
        }

        if (waitConnect != null)
        {
            StopCoroutine(waitConnect);
            waitConnect = null;
        }

        needLog2 = true;

        Application.runInBackground = true;

        gm.isOnline = true;
        onlineCheck = true;

        if (Application.isPlaying)
        {
            StartCoroutine(CheckConnect());
            StartCoroutine(SendHeartbeat());
        }

        ConnectionEstablished?.Invoke();
    }

    public void CloseClient()
    {
        relayJoinGeneration++;
        relayConnecting = false;

        var manager =
            NetworkManager.Singleton;

        if (manager != null &&
            manager.IsListening)
        {
            SendMsg(
                "",
                0,
                2);

            isHandOver = true;
        }

        StopWaitConnect();
        UnregisterNetworkCallbacks();
        UnregisterMessageHandler();

        if (manager != null && manager.IsListening)
            manager.Shutdown();

        needLog = false;
        needLog2 = false;

        ConnectOver();
    }

    public void CancelPendingClientJoin()
    {
        var manager = NetworkManager.Singleton;
        bool clientStartPending = manager != null && manager.IsClient &&
                                  (GameManager.Instance == null || !GameManager.Instance.isOnline);
        if (!relayConnecting && !clientStartPending)
            return;

        relayJoinGeneration++;
        relayConnecting = false;

        StopWaitConnect();
        UnregisterNetworkCallbacks();
        UnregisterMessageHandler();

        if (manager != null && manager.IsListening)
            manager.Shutdown();

        needLog = false;
        needLog2 = false;
        isHandOver = false;
        ConnectOver();
    }

    public void ReConnectGiveUp()
    {
        CloseClient();
        ConnectOverDone();
    }

    private void ConnectOver()
    {
        if (connectOverCalled)
            return;

        connectOverCalled = true;

        try
        {
            var gm =
                GameManager.Instance;

            if (gm == null)
                return;

            if (!gm.isOnline)
            {
                StopWaitConnect();
                return;
            }

            gm.isOnline = false;

            StopWaitConnect();

            if (LVManager.Instance?.InGame == true)
            {
                if (isHandOver)
                {
                    LVManager.Instance.QuitBattleGame();
                    ConnectOverDone();
                }
                else if (ReConnect.Instance != null)
                {
                    StopAllCoroutines();
                    ReConnect.Instance.OpenInit(true);
                }
                else
                {
                    ConnectOverDone();
                }
            }
            else
            {
                ConnectOverDone();
            }
        }
        finally
        {
            connectOverCalled = false;
        }
    }

    private void StopWaitConnect()
    {
        if (waitConnect == null)
            return;

        StopCoroutine(waitConnect);
        waitConnect = null;
    }

    private void CleanupFailedClientStart(NetworkManager manager)
    {
        UnregisterNetworkCallbacks();
        UnregisterMessageHandler();
        StopWaitConnect();
        if (manager != null && manager.IsListening)
            manager.Shutdown();
        needLog = false;
        needLog2 = false;
        isHandOver = false;
        onlineCheck = false;
        connectionResponseReceived = false;
        ClearPendingPlayerInfo();
    }

    private void ConnectOverDone()
    {
        reconnectCode = 0;
        reconnectToken = "";
        connectionResponseReceived = false;

        ClearPendingPlayerInfo();

        SpectatorList.Instance?.ClientSynList(
            new List<string>());

        PvPSelector.Instance?.ResetPvPInfo();

        PlayerList.Instance?.UpdatePlayerList(
            null,
            new List<PlayerInfo>());

        BattlePlayerList.Instance?.UpdatePlayerList(
            null,
            new List<PlayerInfo>());

        StopAllCoroutines();

        if (needLog && needLog2)
        {
            ConnectionMessageRequested?.Invoke("Desconectado del servidor", false);
        }
        else if (needLog)
        {
            ConnectionMessageRequested?.Invoke("La conexión ha caducado.", true);
        }
    }

}
