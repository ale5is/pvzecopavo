using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

public class MultiplayerUI : MonoBehaviour
{
    public static MultiplayerUI Instance;

    [Header("Connection forms")]
    [SerializeField] private MonoBehaviour connectionFormsComponent;

    [Header("Session services")]
    [SerializeField] private MonoBehaviour sessionServiceComponent;

    [Header("Connection feedback")]
    [SerializeField] private MonoBehaviour connectionFeedbackComponent;

    [System.NonSerialized] private IMultiplayerSessionService sessionServiceOverride;
    [System.NonSerialized] private IMultiplayerConnectionFeedback connectionFeedbackOverride;
    [System.NonSerialized] private IMultiplayerCodePresentation codePresentationOverride;
    private IMultiplayerConnectionForms Forms => connectionFormsComponent != null
        ? connectionFormsComponent as IMultiplayerConnectionForms : null;
    private IMultiplayerSessionService SessionService => sessionServiceOverride ??
        (sessionServiceComponent != null ? sessionServiceComponent as IMultiplayerSessionService : null);
    private IMultiplayerConnectionFeedback ConnectionFeedback => connectionFeedbackOverride ??
        (connectionFeedbackComponent != null ? connectionFeedbackComponent as IMultiplayerConnectionFeedback : null);
    private IMultiplayerCodePresentation CodePresentation => codePresentationOverride ??
        UIManager.Instance?.MultiplayerCodePresentation;

    private bool isCreatingLocalGame;
    private bool isJoiningLocalGame;
    private bool isCreatingRelayGame;
    private bool isJoiningRelayGame;
    private int connectionViewGeneration;
    private int relayHostAttemptGeneration;
    private int relayJoinAttemptGeneration;
    private Coroutine publicIpCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializeFields();
    }

    private void InitializeFields()
    {
        if (Forms == null)
            Debug.LogError("[MultiplayerUI] MultiplayerConnectionFormsAdapter is not assigned.", this);
        else
            Forms.Initialize();

        if (SessionService == null)
            Debug.LogError("[MultiplayerUI] MultiplayerSessionService is not assigned.", this);
        if (ConnectionFeedback == null)
            Debug.LogError("[MultiplayerUI] MultiplayerConnectionFeedbackAdapter is not assigned.", this);
    }

    private void OnDisable()
    {
        UnsubscribeConnectionEvents();
        InvalidatePendingViewOperations(preserveConnectedClientDuringSceneTransition: true);
    }

    private void OnEnable()
    {
        SubscribeConnectionEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeConnectionEvents();
        InvalidatePendingViewOperations(preserveConnectedClientDuringSceneTransition: true);
        if (Instance == this)
            Instance = null;
    }

    public void OpenHostCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Show(MultiplayerConnectionForm.LocalHost);

        CodePresentation?.Hide();

        if (Forms != null && Forms.IsLocalHostAddressEmpty)
            publicIpCoroutine = StartCoroutine(GetPublicIP(connectionViewGeneration));
    }

    public void CloseHostCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Hide(MultiplayerConnectionForm.LocalHost);
    }

    public void OpenJoinCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Show(MultiplayerConnectionForm.LocalJoin);

        CodePresentation?.Hide();
    }

    public void CloseJoinCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Hide(MultiplayerConnectionForm.LocalJoin);
    }

    public void OpenRelayHostCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Show(MultiplayerConnectionForm.RelayHost);

        CodePresentation?.Hide();
    }

    public void CloseRelayHostCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Hide(MultiplayerConnectionForm.RelayHost);
    }

    public void OpenRelayJoinCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Show(MultiplayerConnectionForm.RelayJoin);

        CodePresentation?.Hide();
    }

    public void CloseRelayJoinCanvas()
    {
        InvalidatePendingViewOperations();
        Forms?.Hide(MultiplayerConnectionForm.RelayJoin);
    }

    public async void CreateGame()
    {
        if (isCreatingLocalGame)
            return;

        IMultiplayerConnectionForms forms = Forms;
        IMultiplayerSessionService sessions = SessionService;
        if (forms == null || sessions == null)
        {
            ShowHostStatus("Los formularios o el servicio de sesión no están configurados.", true);
            return;
        }

        LocalHostConnectionInput input = forms.ReadLocalHost();
        if (!forms.TryGetPort(MultiplayerConnectionForm.LocalHost, out int port))
        {
            ShowHostStatus("Puerto inválido.", true);
            return;
        }

        int viewGeneration = connectionViewGeneration;
        isCreatingLocalGame = true;
        try
        {
            MultiplayerSessionResult result = await sessions.StartLocalHostAsync(port, input.Password.Trim());
            if (this == null)
            {
                if (result.Success)
                    sessions.Leave();
                return;
            }

            if (viewGeneration != connectionViewGeneration)
            {
                if (result.Success)
                    sessions.Leave();
                return;
            }

            if (!result.Success)
            {
                ShowHostStatus(result.ErrorMessage, true);
                return;
            }

            ShowHostStatus("Servidor iniciado. IP: " + input.Address + " Puerto: " + port);
            CloseHostCanvas();
        }
        catch (Exception ex)
        {
            if (this != null && viewGeneration == connectionViewGeneration)
                ShowHostStatus("No se pudo iniciar el servidor: " + ex.Message, true);
        }
        finally
        {
            if (this != null)
                isCreatingLocalGame = false;
        }
    }

    public void JoinGame()
    {
        if (isJoiningLocalGame)
            return;

        IMultiplayerConnectionForms forms = Forms;
        IMultiplayerSessionService sessions = SessionService;
        if (forms == null || sessions == null)
        {
            ShowJoinStatus("Los formularios o el servicio de sesión no están configurados.", true);
            return;
        }

        LocalJoinConnectionInput input = forms.ReadLocalJoin();
        if (!forms.TryGetPort(MultiplayerConnectionForm.LocalJoin, out int port))
        {
            ShowJoinStatus("Puerto inválido.", true);
            return;
        }

        try
        {
            isJoiningLocalGame = true;
            if (!sessions.TryJoinLocal(input.Address.Trim(), port, input.Password.Trim(), out string errorMessage))
            {
                isJoiningLocalGame = false;
                ShowJoinStatus(errorMessage, true);
                return;
            }

            ShowJoinStatus("Conectando a " + input.Address.Trim() + ":" + port + "...");
            // StartClient has only accepted the request; keep it cancellable
            // while NGO performs the connection handshake.
            forms.Hide(MultiplayerConnectionForm.LocalJoin);
        }
        catch (Exception ex)
        {
            isJoiningLocalGame = false;
            ShowJoinStatus(
                "No se pudo conectar: " +
                ex.Message, true);
        }
    }

    public void CreateRelayGame()
    {
        if (isCreatingRelayGame)
            return;

        IMultiplayerConnectionForms forms = Forms;
        IMultiplayerSessionService sessions = SessionService;
        if (forms == null || sessions == null)
        {
            ShowRelayHostStatus("Los formularios o el servicio de sesión no están configurados.", true);
            return;
        }

        string password = forms.ReadRelayHostPassword().Trim();
        isCreatingRelayGame = true;
        int attemptGeneration = ++relayHostAttemptGeneration;
        _ = CreateRelayGameAsync(connectionViewGeneration, attemptGeneration, password, sessions);
    }

    private async Task CreateRelayGameAsync(int viewGeneration, int attemptGeneration, string password,
        IMultiplayerSessionService sessions)
    {
        try
        {
            ShowRelayHostStatus(
                "Creando partida...");

            MultiplayerSessionResult result = await sessions.StartRelayHostAsync(password);

            if (this == null)
            {
                if (result.Success)
                    sessions.Leave();
                return;
            }

            if (viewGeneration != connectionViewGeneration || attemptGeneration != relayHostAttemptGeneration)
            {
                if (result.Success)
                    sessions.Leave();
                return;
            }

            if (!result.Success)
            {
                ShowRelayHostStatus(result.ErrorMessage, true);
                return;
            }

            IMultiplayerCodePresentation presentation = CodePresentation;
            bool presentationReady = false;
            try
            {
                presentationReady = presentation != null && presentation.Show(result.JoinCode);
            }
            catch (Exception presentationException)
            {
                Debug.LogException(presentationException, this);
            }

            if (!presentationReady)
            {
                Debug.LogError("[MultiplayerUI] Relay host started, but the join-code presentation is unavailable. Closing the host to avoid an inaccessible session.", this);
                sessions.Leave();
                ShowRelayHostStatus("No se pudo mostrar el código de la partida. Se cerró el servidor.", true);
                return;
            }

            isCreatingRelayGame = false;
            CloseRelayHostCanvas();
        }
        catch (Exception ex)
        {
            if (this != null && viewGeneration == connectionViewGeneration &&
                attemptGeneration == relayHostAttemptGeneration)
                ShowRelayHostStatus("No se pudo crear la partida Relay: " + ex.Message, true);
        }
        finally
        {
            if (this != null && attemptGeneration == relayHostAttemptGeneration)
                isCreatingRelayGame = false;
        }
    }

    public void JoinRelayGame()
    {
        if (isJoiningRelayGame)
            return;

        IMultiplayerConnectionForms forms = Forms;
        IMultiplayerSessionService sessions = SessionService;
        if (forms == null || sessions == null)
        {
            ShowRelayJoinStatus("Los formularios o el servicio de sesión no están configurados.", true);
            return;
        }

        RelayJoinConnectionInput input = forms.ReadRelayJoin();
        string joinCode = input.Code.Trim();
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            ShowRelayJoinStatus("Ingrese el código de partida.", true);
            return;
        }

        isJoiningRelayGame = true;
        int attemptGeneration = ++relayJoinAttemptGeneration;
        _ = JoinRelayGameAsync(connectionViewGeneration, attemptGeneration, joinCode,
            input.Password.Trim(), sessions);
    }

    private async Task JoinRelayGameAsync(int viewGeneration, int attemptGeneration, string joinCode,
        string password, IMultiplayerSessionService sessions)
    {
        bool clientStartAccepted = false;
        try
        {
            ShowRelayJoinStatus("Conectando...");
            MultiplayerSessionResult result = await sessions.JoinRelayAsync(joinCode, password);

            if (this == null)
            {
                if (result.Success)
                    sessions.CancelPendingClientJoin();
                return;
            }

            if (viewGeneration != connectionViewGeneration || attemptGeneration != relayJoinAttemptGeneration)
            {
                if (result.Success)
                    sessions.CancelPendingClientJoin();
                return;
            }

            if (!result.Success)
            {
                ShowRelayJoinStatus(result.ErrorMessage, true);
                return;
            }

            // StartClient returning true only means NGO began connecting. Keep
            // the join operation cancellable until the connection is accepted,
            // rejected or times out.
            clientStartAccepted = true;
            ShowRelayJoinStatus("Conectando mediante Relay...");
        }
        catch (Exception exception)
        {
            if (this != null && viewGeneration == connectionViewGeneration &&
                attemptGeneration == relayJoinAttemptGeneration)
                ShowRelayJoinStatus("No se pudo conectar a la partida Relay: " + exception.Message, true);
        }
        finally
        {
            if (this != null && attemptGeneration == relayJoinAttemptGeneration && !clientStartAccepted)
                isJoiningRelayGame = false;
        }
    }

    public void ConnectSuccess()
    {
        isJoiningLocalGame = false;
        isJoiningRelayGame = false;
        ShowJoinStatus(
            "Conectado correctamente.");

        ShowRelayJoinStatus(
            "Conectado correctamente.");

        CloseJoinCanvas();
        CloseRelayJoinCanvas();
    }

    public void ReJoinGame()
    {
        OpenJoinCanvas();
    }

    public void LeaveGame()
    {
        InvalidatePendingViewOperations();
        CodePresentation?.Hide();
        SessionService?.Leave();
    }

    private IEnumerator GetPublicIP(int viewGeneration)
    {
        IMultiplayerSessionService sessions = SessionService;
        if (sessions == null)
            yield break;

        yield return sessions.FetchPublicIpAddress(
            publicIP =>
            {
                if (this == null || viewGeneration != connectionViewGeneration)
                    return;
                Forms?.SetLocalHostAddressIfEmpty(publicIP);
                ShowHostStatus("IP pública: " + publicIP);
            },
            errorMessage =>
            {
                if (this != null && viewGeneration == connectionViewGeneration)
                    ShowHostStatus(errorMessage, true);
            });

        if (this != null && viewGeneration == connectionViewGeneration)
            publicIpCoroutine = null;
    }

    private void ShowHostStatus(string message, bool isError = false)
    {
        ShowFormStatus(MultiplayerConnectionForm.LocalHost, message, isError);
    }

    private void ShowJoinStatus(string message, bool isError = false)
    {
        ShowFormStatus(MultiplayerConnectionForm.LocalJoin, message, isError);
    }

    private void ShowRelayHostStatus(string message, bool isError = false)
    {
        ShowFormStatus(MultiplayerConnectionForm.RelayHost, message, isError);
    }

    private void ShowRelayJoinStatus(string message, bool isError = false)
    {
        ShowFormStatus(MultiplayerConnectionForm.RelayJoin, message, isError);
    }

    private void ShowFormStatus(MultiplayerConnectionForm form, string message, bool isError)
    {
        if (Forms?.SetStatus(form, message) != true && isError)
            ConnectionFeedback?.ShowMessage(message, false);
    }

    private void SubscribeConnectionEvents()
    {
        UnsubscribeConnectionEvents();

        IMultiplayerSessionService sessions = SessionService;
        if (sessions != null)
        {
            sessions.ConnectionEstablished += ConnectSuccess;
            sessions.ConnectionMessageRequested += HandleConnectionMessageRequested;
            sessions.ConnectionConfirmRequested += HandleConnectionConfirmRequested;
        }

        IMultiplayerConnectionFeedback feedback = ConnectionFeedback;
        if (feedback != null)
            feedback.ReconnectRequested += HandleReconnectRequested;
    }

    private void UnsubscribeConnectionEvents()
    {
        IMultiplayerSessionService sessions = SessionService;
        if (sessions != null)
        {
            sessions.ConnectionEstablished -= ConnectSuccess;
            sessions.ConnectionMessageRequested -= HandleConnectionMessageRequested;
            sessions.ConnectionConfirmRequested -= HandleConnectionConfirmRequested;
        }

        IMultiplayerConnectionFeedback feedback = ConnectionFeedback;
        if (feedback != null)
            feedback.ReconnectRequested -= HandleReconnectRequested;
    }

    private void HandleConnectionMessageRequested(string message, bool reconnectOnConfirm)
    {
        isJoiningLocalGame = false;
        isJoiningRelayGame = false;
        ConnectionFeedback?.ShowMessage(message, reconnectOnConfirm);
    }

    private void HandleConnectionConfirmRequested()
    {
        isJoiningLocalGame = false;
        isJoiningRelayGame = false;
        ConnectionFeedback?.Confirm();
    }

    private void HandleReconnectRequested()
    {
        if (SessionService?.CanStartSession == true)
            OpenJoinCanvas();
    }

    private void InvalidatePendingViewOperations(bool preserveConnectedClientDuringSceneTransition = false)
    {
        connectionViewGeneration++;

        if (publicIpCoroutine != null)
        {
            SessionService?.CancelPublicIpAddress();
            StopCoroutine(publicIpCoroutine);
            publicIpCoroutine = null;
        }

        if (isJoiningLocalGame)
        {
            isJoiningLocalGame = false;
            if (!preserveConnectedClientDuringSceneTransition ||
                SessionService?.IsTransportConnectedAwaitingApplicationHandshake != true)
                SessionService?.CancelPendingClientJoin();
            else if (LanNetworkSmokeOptions.Current != null)
                Debug.Log("[PAVO_LAN_SMOKE] UI_PRESERVE_PENDING_CLIENT_JOIN reason=ngo_scene_transition");
        }

        if (isCreatingRelayGame)
        {
            isCreatingRelayGame = false;
            relayHostAttemptGeneration++;
            SessionService?.CancelPendingRelayHost();
        }

        if (isJoiningRelayGame)
        {
            isJoiningRelayGame = false;
            relayJoinAttemptGeneration++;
            if (!preserveConnectedClientDuringSceneTransition ||
                SessionService?.IsTransportConnectedAwaitingApplicationHandshake != true)
                SessionService?.CancelPendingClientJoin();
        }
    }
}
