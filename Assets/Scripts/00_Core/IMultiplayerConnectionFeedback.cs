using System;

/// <summary>UI feedback boundary for network-client connection messages.</summary>
public interface IMultiplayerConnectionFeedback
{
    event Action ReconnectRequested;
    void ShowMessage(string message, bool reconnectOnConfirm);
    void Confirm();
}
