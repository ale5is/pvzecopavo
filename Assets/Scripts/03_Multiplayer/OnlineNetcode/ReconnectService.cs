using System;
using SocketSave;

/// <summary>Owns player-facing reconnect credential operations over the hash-only credential store.</summary>
public sealed class ReconnectService
{
    private readonly ReconnectCredentialStore credentials;

    public ReconnectService(
        Func<float> clock,
        int expectedProtocolVersion,
        Func<byte[]> tokenBytesFactory = null,
        float lifetimeSeconds = ReconnectCredentialStore.DefaultLifetimeSeconds)
    {
        credentials = new ReconnectCredentialStore(clock, expectedProtocolVersion, tokenBytesFactory, lifetimeSeconds);
    }

    public string IssueConnected(string playerName)
    {
        return credentials.IssueConnected(playerName);
    }

    public bool StartExpiry(string playerName)
    {
        return credentials.StartExpiry(playerName);
    }

    public bool HasValidToken(PlayerInfo info)
    {
        return info != null && credentials.HasValidToken(
            info.Name,
            info.AuthProtocolVersion,
            info.ReconnectToken);
    }

    public bool TryConsumeToken(PlayerInfo info, out string rotatedToken)
    {
        rotatedToken = null;
        return info != null && credentials.TryConsume(
            info.Name,
            info.AuthProtocolVersion,
            info.ReconnectToken,
            out rotatedToken);
    }

    public bool Remove(string playerName)
    {
        return credentials.Remove(playerName);
    }

    public void Clear()
    {
        credentials.Clear();
    }
}
