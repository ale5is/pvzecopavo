using System;
using System.Collections;
using System.Threading.Tasks;
/// <summary>Editor-only controllable session boundary for multiplayer UI smoke tests.</summary>
public sealed class MultiplayerSessionServiceTestDouble : IMultiplayerSessionService
{
    public event System.Action ConnectionEstablished;
    public event System.Action<string, bool> ConnectionMessageRequested;
    public event System.Action ConnectionConfirmRequested;
    public TaskCompletionSource<MultiplayerSessionResult> RelayHostCompletion;
    public TaskCompletionSource<MultiplayerSessionResult> RelayJoinCompletion;
    public MultiplayerSessionResult RelayHostResult = MultiplayerSessionResult.Failed("Relay host test result not configured.");
    public MultiplayerSessionResult RelayJoinResult = MultiplayerSessionResult.Failed("Relay join test result not configured.");
    public int StartLocalHostCalls;
    public int JoinLocalCalls;
    public bool JoinLocalResult;
    public int StartRelayHostCalls;
    public int JoinRelayCalls;
    public int CancelRelayHostCalls;
    public int CancelPublicIpAddressCalls;
    public int CancelPendingClientJoinCalls;
    public int LeaveCalls;

    public void RaiseConnectionEstablished() => ConnectionEstablished?.Invoke();
    public void RaiseConnectionMessage(string message, bool reconnect) => ConnectionMessageRequested?.Invoke(message, reconnect);
    public void RaiseConnectionConfirm() => ConnectionConfirmRequested?.Invoke();

    public bool IsOnline => false;
    public bool CanStartSession => true;
    public bool IsTransportConnectedAwaitingApplicationHandshake { get; set; }

    public IEnumerator FetchPublicIpAddress(Action<string> onSuccess, Action<string> onFailure)
    {
        yield break;
    }

    public Task<MultiplayerSessionResult> StartLocalHostAsync(int port, string password)
    {
        StartLocalHostCalls++;
        return Task.FromResult(MultiplayerSessionResult.Failed("Local host test result not configured."));
    }

    public bool TryJoinLocal(string address, int port, string password, out string errorMessage)
    {
        JoinLocalCalls++;
        errorMessage = JoinLocalResult ? "" : "Local join test result not configured.";
        return JoinLocalResult;
    }

    public Task<MultiplayerSessionResult> StartRelayHostAsync(string password)
    {
        StartRelayHostCalls++;
        return RelayHostCompletion != null ? RelayHostCompletion.Task : Task.FromResult(RelayHostResult);
    }

    public Task<MultiplayerSessionResult> JoinRelayAsync(string joinCode, string password)
    {
        JoinRelayCalls++;
        return RelayJoinCompletion != null ? RelayJoinCompletion.Task : Task.FromResult(RelayJoinResult);
    }

    public void CancelPendingRelayHost() => CancelRelayHostCalls++;
    public void CancelPublicIpAddress() => CancelPublicIpAddressCalls++;
    public void CancelPendingClientJoin() => CancelPendingClientJoinCalls++;
    public void Leave() => LeaveCalls++;
}

public sealed class MultiplayerConnectionFeedbackTestDouble : IMultiplayerConnectionFeedback
{
    public event System.Action ReconnectRequested;
    public string LastMessage;
    public bool LastReconnectOnConfirm;
    public int MessageCalls;
    public int ConfirmCalls;

    public void ShowMessage(string message, bool reconnectOnConfirm)
    {
        LastMessage = message;
        LastReconnectOnConfirm = reconnectOnConfirm;
        MessageCalls++;
    }

    public void Confirm() => ConfirmCalls++;
    public void RequestReconnect() => ReconnectRequested?.Invoke();
}

public sealed class MultiplayerCodePresentationTestDouble : IMultiplayerCodePresentation
{
    public int ShowCalls;
    public int HideCalls;

    public bool Show(string joinCode)
    {
        ShowCalls++;
        return false;
    }

    public void Hide() => HideCalls++;
}
