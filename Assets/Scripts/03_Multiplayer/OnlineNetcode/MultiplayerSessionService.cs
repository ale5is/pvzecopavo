using System;
using System.Collections;
using System.Net;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Owns access to the existing GameManager, NGO, LAN and Unity Relay services.
/// It contains no view references and can be replaced behind IMultiplayerSessionService.
/// </summary>
[DisallowMultipleComponent]
public sealed class MultiplayerSessionService : MonoBehaviour, IMultiplayerSessionService
{
    [Header("Relay configuration")]
    [SerializeField, Range(1, 100)] private int relayMaxConnections = 3;

    public event Action ConnectionEstablished;
    public event Action<string, bool> ConnectionMessageRequested;
    public event Action ConnectionConfirmRequested;

    private OnlineNetworkClient subscribedClient;
    private UnityWebRequest activePublicIpRequest;
    private int publicIpRequestGeneration;

    public bool IsOnline => GameManager.Instance != null && GameManager.Instance.isOnline;
    public bool CanStartSession => this != null && isActiveAndEnabled &&
                                  GameManager.Instance != null && !GameManager.Instance.isOnline;
    public bool IsTransportConnectedAwaitingApplicationHandshake
    {
        get
        {
            NetworkManager manager = NetworkManager.Singleton;
            return manager != null && manager.IsClient && !manager.IsServer && manager.IsConnectedClient &&
                   GameManager.Instance != null && !GameManager.Instance.isOnline;
        }
    }

    private void OnEnable()
    {
        EnsureClientEventSubscription();
    }

    private void Start()
    {
        EnsureClientEventSubscription();
    }

    private void OnDisable()
    {
        CancelPublicIpAddress();
        CancelPendingRelayHost();
        // NGO scene synchronization can unload and reload the Multiplayer
        // scene after the transport connects but before PlayerInfo is accepted.
        // Preserve that in-flight application handshake across the transition.
        NetworkManager manager = NetworkManager.Singleton;
        bool transportConnectedAwaitingApplicationHandshake = IsTransportConnectedAwaitingApplicationHandshake;
        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] SESSION_SERVICE_DISABLE manager=" +
                (manager != null ? manager.GetInstanceID().ToString() : "missing") +
                " isClient=" + (manager != null && manager.IsClient) +
                " isServer=" + (manager != null && manager.IsServer) +
                " connected=" + (manager != null && manager.IsConnectedClient) +
                " isOnline=" + (GameManager.Instance != null && GameManager.Instance.isOnline) +
                " preserve=" + transportConnectedAwaitingApplicationHandshake);
        if (!transportConnectedAwaitingApplicationHandshake)
            CancelPendingClientJoin();
        UnsubscribeClientEvents();
    }

    public IEnumerator FetchPublicIpAddress(Action<string> onSuccess, Action<string> onFailure)
    {
        if (this == null || !isActiveAndEnabled)
        {
            onFailure?.Invoke("El servicio de sesión no está activo.");
            yield break;
        }

        CancelPublicIpAddress();
        int generation = publicIpRequestGeneration;
        using UnityWebRequest request = UnityWebRequest.Get("https://api.ipify.org");
        activePublicIpRequest = request;
        yield return request.SendWebRequest();

        if (this == null || !isActiveAndEnabled || generation != publicIpRequestGeneration ||
            !ReferenceEquals(activePublicIpRequest, request))
            yield break;

        activePublicIpRequest = null;

        if (request.result != UnityWebRequest.Result.Success)
        {
            onFailure?.Invoke("No se pudo obtener la IP pública.");
            yield break;
        }

        onSuccess?.Invoke(request.downloadHandler.text.Trim());
    }

    public void CancelPublicIpAddress()
    {
        publicIpRequestGeneration++;
        UnityWebRequest request = activePublicIpRequest;
        activePublicIpRequest = null;
        if (request != null && !request.isDone)
            request.Abort();
    }

    public Task<MultiplayerSessionResult> StartLocalHostAsync(int port, string password)
    {
        return StartLocalHostAsync(port, password, LanTransportSecurity.SecurityDirectoryPath, enableDiscovery: true);
    }

    public async Task<MultiplayerSessionResult> StartLocalHostAsync(
        int port, string password, string securityDirectory, bool enableDiscovery)
    {
        if (!isActiveAndEnabled)
            return MultiplayerSessionResult.Failed("El servicio de sesión no está activo.");
        EnsureClientEventSubscription();
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
            return MultiplayerSessionResult.Failed("GameManager no encontrado.");
        if (gameManager.isOnline)
            return MultiplayerSessionResult.Failed("Ya estás conectado.");

        OnlineNetworkServer server = OnlineNetworkServer.Instance;
        if (server == null)
            return MultiplayerSessionResult.Failed("Servidor de red no encontrado.");

        try
        {
            bool started = await server.StartServer(
                IPAddress.Any, port, password ?? "", securityDirectory, enableDiscovery);
            if (this == null || !isActiveAndEnabled || gameManager == null || GameManager.Instance != gameManager)
            {
                if (started)
                    CloseServer(server);
                return MultiplayerSessionResult.Failed("El servicio o la sesión del juego se cerró durante el inicio del servidor.");
            }

            return started
                ? MultiplayerSessionResult.Succeeded()
                : MultiplayerSessionResult.Failed(string.IsNullOrWhiteSpace(server.LastLocalError)
                    ? "No se pudo iniciar el servidor. Verifica el puerto y el transporte de red."
                    : "No se pudo iniciar el servidor LAN: " + server.LastLocalError);
        }
        catch (Exception exception)
        {
            if (server != null)
                CloseServer(server);
            return MultiplayerSessionResult.Failed("No se pudo iniciar el servidor: " + exception.Message);
        }
    }

    public bool TryJoinLocal(string address, int port, string password, out string errorMessage)
    {
        return TryJoinLocal(address, port, password, LanTransportSecurity.SecurityDirectoryPath, out errorMessage);
    }

    public bool TryJoinLocal(
        string address, int port, string password, string securityDirectory, out string errorMessage)
    {
        if (!isActiveAndEnabled)
        {
            errorMessage = "El servicio de sesión no está activo.";
            return false;
        }
        EnsureClientEventSubscription();
        string normalizedAddress = address != null ? address.Trim() : "";
        if (string.IsNullOrWhiteSpace(normalizedAddress))
        {
            errorMessage = "Ingrese la IP del host.";
            return false;
        }
        if (!IPAddress.TryParse(normalizedAddress, out IPAddress parsedAddress))
        {
            errorMessage = "Dirección IP inválida.";
            return false;
        }
        if (port < 1 || port > 65535)
        {
            errorMessage = "Puerto inválido.";
            return false;
        }

        errorMessage = "";
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
            errorMessage = "GameManager no encontrado.";
        else if (gameManager.isOnline)
            errorMessage = "Ya estás conectado.";
        else if (OnlineNetworkClient.Instance == null)
            errorMessage = "Cliente de red no encontrado.";
        else if (!OnlineNetworkClient.Instance.JoinGame(parsedAddress, port, password ?? "", securityDirectory))
        {
            string detail = OnlineNetworkClient.Instance.LastLocalError;
            errorMessage = string.IsNullOrWhiteSpace(detail)
                ? "No se pudo iniciar el cliente. Verifica NetworkManager, transporte y configuración de seguridad."
                : "No se pudo iniciar el cliente LAN: " + detail;
        }

        return string.IsNullOrEmpty(errorMessage);
    }

    public async Task<MultiplayerSessionResult> StartRelayHostAsync(string password)
    {
        if (!isActiveAndEnabled)
            return MultiplayerSessionResult.Failed("El servicio de sesión no está activo.");
        EnsureClientEventSubscription();
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
            return MultiplayerSessionResult.Failed("GameManager no encontrado.");
        if (gameManager.isOnline)
            return MultiplayerSessionResult.Failed("Ya estás conectado.");

        OnlineNetworkServer server = OnlineNetworkServer.Instance;
        if (server == null)
            return MultiplayerSessionResult.Failed("Servidor de red no encontrado.");

        try
        {
            string joinCode = await server.StartRelayServer(Mathf.Clamp(relayMaxConnections, 1, 100), password ?? "");
            if (this == null || !isActiveAndEnabled)
            {
                if (!string.IsNullOrEmpty(joinCode))
                    CloseServer(server);
                return MultiplayerSessionResult.Failed("El servicio de sesión se desactivó o destruyó durante la creación de Relay.");
            }

            return string.IsNullOrEmpty(joinCode)
                ? MultiplayerSessionResult.Failed(string.IsNullOrWhiteSpace(server.LastRelayError)
                    ? "No se pudo crear la partida Relay."
                    : "No se pudo crear la partida Relay: " + server.LastRelayError)
                : MultiplayerSessionResult.Succeeded(joinCode);
        }
        catch (Exception exception)
        {
            return MultiplayerSessionResult.Failed("No se pudo crear la partida Relay: " + exception.Message);
        }
    }

    public async Task<MultiplayerSessionResult> JoinRelayAsync(string joinCode, string password)
    {
        if (!isActiveAndEnabled)
            return MultiplayerSessionResult.Failed("El servicio de sesión no está activo.");
        EnsureClientEventSubscription();
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
            return MultiplayerSessionResult.Failed("GameManager no encontrado.");
        if (gameManager.isOnline)
            return MultiplayerSessionResult.Failed("Ya estás conectado.");

        OnlineNetworkClient client = OnlineNetworkClient.Instance;
        if (client == null)
            return MultiplayerSessionResult.Failed("Cliente de red no encontrado.");

        try
        {
            bool started = await client.JoinRelayGame(joinCode, password ?? "");
            if (this == null || !isActiveAndEnabled)
            {
                if (started)
                    client.CancelPendingClientJoin();
                return MultiplayerSessionResult.Failed("El servicio de sesión se desactivó o destruyó durante la conexión Relay.");
            }

            return started
                ? MultiplayerSessionResult.Succeeded()
                : MultiplayerSessionResult.Failed(string.IsNullOrWhiteSpace(client.LastRelayError)
                    ? "No se pudo conectar a la partida."
                    : "No se pudo conectar a la partida Relay: " + client.LastRelayError);
        }
        catch (Exception exception)
        {
            return MultiplayerSessionResult.Failed("No se pudo conectar a la partida Relay: " + exception.Message);
        }
    }

    public void CancelPendingRelayHost()
    {
        OnlineNetworkServer server = OnlineNetworkServer.Instance;
        if (server != null)
            server.CancelRelayStart();
    }

    public void CancelPendingClientJoin()
    {
        OnlineNetworkClient client = OnlineNetworkClient.Instance;
        if (client != null)
        {
            client.CancelPendingClientJoin();
            return;
        }

        NetworkManager manager = NetworkManager.Singleton;
        if (manager != null && manager.IsClient && !manager.IsServer)
        {
            manager.Shutdown();
            if (GameManager.Instance != null)
                GameManager.Instance.isOnline = false;
        }
    }

    public void Leave()
    {
        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null || (!manager.IsClient && !manager.IsServer))
            return;

        if (manager.IsServer)
        {
            OnlineNetworkServer server = OnlineNetworkServer.Instance;
            if (server != null)
                server.CloseServer();
            else
                manager.Shutdown();

            if (GameManager.Instance != null)
                GameManager.Instance.isOnline = false;
            return;
        }

        OnlineNetworkClient client = OnlineNetworkClient.Instance;
        if (client != null)
        {
            client.CloseClient();
            return;
        }

        manager.Shutdown();
        if (GameManager.Instance != null)
            GameManager.Instance.isOnline = false;
    }

    private static void CloseServer(OnlineNetworkServer server)
    {
        if (server != null)
        {
            server.CloseServer();
            return;
        }

        NetworkManager manager = NetworkManager.Singleton;
        if (manager != null && manager.IsListening)
            manager.Shutdown();
    }

    private void EnsureClientEventSubscription()
    {
        if (!isActiveAndEnabled)
        {
            UnsubscribeClientEvents();
            return;
        }

        OnlineNetworkClient client = OnlineNetworkClient.Instance;
        if (ReferenceEquals(client, subscribedClient))
            return;

        UnsubscribeClientEvents();
        if (client == null)
            return;

        subscribedClient = client;
        subscribedClient.ConnectionEstablished += HandleConnectionEstablished;
        subscribedClient.ConnectionMessageRequested += HandleConnectionMessageRequested;
        subscribedClient.ConnectionConfirmRequested += HandleConnectionConfirmRequested;
    }

    private void UnsubscribeClientEvents()
    {
        // ReferenceEquals is intentional: Unity's overloaded == treats a
        // destroyed MonoBehaviour as null, but its managed event fields can
        // still retain this service's delegates until the reference is cleared.
        if (!ReferenceEquals(subscribedClient, null))
        {
            subscribedClient.ConnectionEstablished -= HandleConnectionEstablished;
            subscribedClient.ConnectionMessageRequested -= HandleConnectionMessageRequested;
            subscribedClient.ConnectionConfirmRequested -= HandleConnectionConfirmRequested;
        }
        subscribedClient = null;
    }

    private void HandleConnectionEstablished() => ConnectionEstablished?.Invoke();
    private void HandleConnectionMessageRequested(string message, bool reconnect) =>
        ConnectionMessageRequested?.Invoke(message, reconnect);
    private void HandleConnectionConfirmRequested() => ConnectionConfirmRequested?.Invoke();
}
