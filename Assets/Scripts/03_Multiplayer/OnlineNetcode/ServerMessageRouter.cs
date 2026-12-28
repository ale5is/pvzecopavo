using System;
using SocketSave;

/// <summary>Routes validated client message envelopes to their server-owned handlers.</summary>
public sealed class ServerMessageRouter
{
    public const byte ConnectionMessageType = 0;
    public const byte GameplayMessageType = 1;
    public const byte ChatMessageType = 2;

    public bool TryRoute(
        byte messageType,
        byte messageSubtype,
        string content,
        ulong clientId,
        PlayerInfo authenticatedPlayer,
        Action<ulong, byte, string> connectionHandler,
        Action<byte, string, PlayerInfo, ulong> gameplayHandler,
        Action<byte, string, PlayerInfo, ulong> chatHandler)
    {
        switch (messageType)
        {
            case ConnectionMessageType:
                if (connectionHandler == null)
                    return false;

                connectionHandler(clientId, messageSubtype, content);
                return true;

            case GameplayMessageType:
                if (authenticatedPlayer == null || gameplayHandler == null)
                    return false;

                gameplayHandler(messageSubtype, content, authenticatedPlayer, clientId);
                return true;

            case ChatMessageType:
                if (authenticatedPlayer == null || chatHandler == null)
                    return false;

                chatHandler(messageSubtype, content, authenticatedPlayer, clientId);
                return true;

            default:
                return false;
        }
    }
}
