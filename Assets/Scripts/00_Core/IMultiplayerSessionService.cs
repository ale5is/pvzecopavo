using System;
using System.Collections;
using System.Threading.Tasks;

public struct MultiplayerSessionResult
{
    public bool Success;
    public string ErrorMessage;
    public string JoinCode;

    public static MultiplayerSessionResult Succeeded(string joinCode = "")
    {
        return new MultiplayerSessionResult { Success = true, JoinCode = joinCode ?? "" };
    }

    public static MultiplayerSessionResult Failed(string message)
    {
        return new MultiplayerSessionResult { Success = false, ErrorMessage = message ?? "" };
    }
}

/// <summary>
/// Network/session boundary consumed by the multiplayer UI facade.
/// </summary>
public interface IMultiplayerSessionService
{
    event Action ConnectionEstablished;
    event Action<string, bool> ConnectionMessageRequested;
    event Action ConnectionConfirmRequested;
    bool IsOnline { get; }
    bool CanStartSession { get; }
    bool IsTransportConnectedAwaitingApplicationHandshake { get; }
    IEnumerator FetchPublicIpAddress(Action<string> onSuccess, Action<string> onFailure);
    void CancelPublicIpAddress();
    Task<MultiplayerSessionResult> StartLocalHostAsync(int port, string password);
    bool TryJoinLocal(string address, int port, string password, out string errorMessage);
    Task<MultiplayerSessionResult> StartRelayHostAsync(string password);
    Task<MultiplayerSessionResult> JoinRelayAsync(string joinCode, string password);
    void CancelPendingRelayHost();
    void CancelPendingClientJoin();
    void Leave();
}
