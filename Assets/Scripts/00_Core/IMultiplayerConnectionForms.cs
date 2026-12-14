using System;

public enum MultiplayerConnectionForm
{
    LocalHost,
    LocalJoin,
    RelayHost,
    RelayJoin
}

public struct LocalHostConnectionInput
{
    public string Address;
    public string Port;
    public string Password;
}

public struct LocalJoinConnectionInput
{
    public string Address;
    public string Port;
    public string Password;
}

public struct RelayJoinConnectionInput
{
    public string Code;
    public string Password;
}

/// <summary>
/// Owns the four connection forms and exposes their values without leaking TMP
/// components or scene objects into multiplayer session orchestration.
/// </summary>
public interface IMultiplayerConnectionForms
{
    int DefaultPort { get; }
    void Initialize();
    void Show(MultiplayerConnectionForm form);
    void Hide(MultiplayerConnectionForm form);
    LocalHostConnectionInput ReadLocalHost();
    LocalJoinConnectionInput ReadLocalJoin();
    string ReadRelayHostPassword();
    RelayJoinConnectionInput ReadRelayJoin();
    bool TryGetPort(MultiplayerConnectionForm form, out int port);
    bool IsLocalHostAddressEmpty { get; }
    void SetLocalHostAddressIfEmpty(string address);
    bool SetStatus(MultiplayerConnectionForm form, string message);
}
