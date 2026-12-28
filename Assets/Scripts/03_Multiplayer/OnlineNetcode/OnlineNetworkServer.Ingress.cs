using SocketSave;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands
{
    private void HandleClientMessage(
        ulong clientId,
        byte type1,
        byte type2,
        string content)
    {
        if (type1 == 0)
        {
            // Connection/authentication packets are also client-controlled. Keep
            // heartbeats working while bounding repeated JSON validation attempts.
            if (!ConsumeMessageRate(NetworkMessageRateChannel.Connection, clientId, 30, 10f))
                return;

            serverMessageRouter.TryRoute(
                type1,
                type2,
                content,
                clientId,
                null,
                HandleConnectionMessage,
                null,
                null);

            return;
        }

        PlayerInfo player;

        if (clientId == NetworkManager.ServerClientId)
        {
            player = hostPlayer;
            if (player == null)
                return;
        }
        else if (!clientPlayers.TryGetValue(
            clientId,
            out player))
        {
            return;
        }

        // Bound client-originated work per connection before JSON parsing,
        // scene lookups, entity operations, or chat fan-out.
        if (type1 == 1 &&
            !ConsumeMessageRate(
                NetworkMessageRateChannel.Game,
                clientId,
                90,
                1f))
        {
            return;
        }

        if (type1 == 2 &&
            content.Length > MaxChatPayloadCharacters)
        {
            Debug.LogWarning("[OnlineNetworkServer] Rejected an oversized chat payload.");
            return;
        }

        if (type1 == 2 &&
            !ConsumeMessageRate(
                NetworkMessageRateChannel.Chat,
                clientId,
                8,
                10f))
        {
            return;
        }

        serverMessageRouter.TryRoute(
            type1,
            type2,
            content,
            clientId,
            player,
            null,
            (messageSubtype, payload, authenticatedPlayer, authenticatedClientId) =>
            {
                try
                {
                    ProcessGameMessage(messageSubtype, payload, authenticatedPlayer, authenticatedClientId);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[OnlineNetworkServer] Rejected malformed game message: " + exception.Message);
                }
            },
            (messageSubtype, payload, authenticatedPlayer, authenticatedClientId) =>
            {
                try
                {
                    HandleChatMessage(messageSubtype, payload, authenticatedPlayer, authenticatedClientId);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[OnlineNetworkServer] Rejected malformed chat message: " + exception.Message);
                }
            });
    }

    private bool ConsumeMessageRate(
        NetworkMessageRateChannel channel,
        ulong clientId,
        int limit,
        float windowSeconds)
    {
        return rateLimitService.TryConsume(
            channel,
            clientId,
            limit,
            windowSeconds,
            Time.unscaledTime);
    }

    private void HandleConnectionMessage(
        ulong clientId,
        byte type,
        string msg)
    {
        if (type == 1)
        {
            PlayerInfo info;

            try
            {
                info =
                    JsonUtility.FromJson<PlayerInfo>(
                        msg);
            }
            catch
            {
                info = null;
            }

            if (!ValidatePlayer(
                    info,
                    clientId))
            {
                DisconnectClient(clientId);
                return;
            }

            info.Heartbeat = true;

            clientPlayers[clientId] = info;

            AddPlayerFromClient(
                clientId,
                info);

            return;
        }

        if (type == 2)
        {
            RemovePlayerByClient(
                clientId,
                true);

            return;
        }

        if (type == byte.MaxValue)
        {
            if (clientPlayers.TryGetValue(
                    clientId,
                    out var player))
            {
                player.Heartbeat = true;
            }

            SendMessageToClient(
                clientId,
                0,
                byte.MaxValue);
        }
    }

    private bool ValidatePlayer(
        PlayerInfo info,
        ulong clientId)
    {
        var gm = GameManager.Instance;
        if (playerAuthenticator.TryValidate(
                info,
                clientId,
                gm != null,
                gm?.VersionCode,
                hostPassword,
                hostPlayer,
                players,
                clientPlayers,
                reConnectPlayer,
                () => LVManager.Instance?.InGame == true,
                () => gm.LocalPlayerSave != null,
                () => gm.LocalPlayerSave.CmdEnable,
                HasValidReconnectToken,
                out string failureMessage))
        {
            return true;
        }

        SendFailConnectMsg(failureMessage, clientId);
        return false;
    }

}
