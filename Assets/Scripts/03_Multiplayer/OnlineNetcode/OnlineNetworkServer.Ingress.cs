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
            if (!ConsumeMessageRate(connectionMessageRates, clientId, 30, 10f))
                return;

            HandleConnectionMessage(
                clientId,
                type2,
                content);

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
                gameMessageRates,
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
                chatMessageRates,
                clientId,
                8,
                10f))
        {
            return;
        }

        if (type1 == 1)
        {
            try
            {
                ProcessGameMessage(type2, content, player, clientId);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[OnlineNetworkServer] Rejected malformed game message: " + exception.Message);
            }
            return;
        }

        if (type1 == 2)
        {
            try
            {
                HandleChatMessage(type2, content, player, clientId);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[OnlineNetworkServer] Rejected malformed chat message: " + exception.Message);
            }
        }
    }

    private bool ConsumeMessageRate(
        Dictionary<ulong, MessageRateWindow> windows,
        ulong clientId,
        int limit,
        float windowSeconds)
    {
        float now = Time.unscaledTime;

        if (!windows.TryGetValue(
                clientId,
                out var window) ||
            now - window.WindowStarted >= windowSeconds ||
            now < window.WindowStarted)
        {
            window = new MessageRateWindow
            {
                WindowStarted = now,
                Count = 0
            };
            windows[clientId] = window;
        }

        if (window.Count >= limit)
        {
            return false;
        }

        window.Count++;
        return true;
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
        if (info == null)
        {
            SendFailConnectMsg(
                "Información del jugador no válida.",
                clientId);

            return false;
        }

        var gm =
            GameManager.Instance;

        if (gm == null)
        {
            SendFailConnectMsg(
                "GameManager no está disponible.",
                clientId);

            return false;
        }

        if (info.VersionCode != gm.VersionCode)
        {
            SendFailConnectMsg(
                "Diferente a la versión del juego del servidor. " +
                "Versión del juego del servidor :v" +
                gm.VersionCode,
                clientId);

            return false;
        }

        if (info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion ||
            info.AuthProtocolVersion > OnlineAuthProtocol.CurrentVersion)
        {
            SendFailConnectMsg(
                "Protocolo de autenticación no compatible con este servidor.",
                clientId);
            return false;
        }

        // Player names are used as identity keys by reconnect, PvP teams,
        // card ownership and private messaging. Validate them before either
        // the new-connection or reconnect path can accept the identity.
        if (string.IsNullOrWhiteSpace(info.Name) ||
            info.Name.Length > 64 ||
            info.Name.Any(char.IsControl))
        {
            SendFailConnectMsg(
                "El nombre del jugador no es válido.",
                clientId);

            return false;
        }

        if (hostPlayer?.Name == info.Name ||
            players.Any(p => p?.Name == info.Name) ||
            clientPlayers.Any(pair =>
                pair.Key != clientId &&
                pair.Value?.Name == info.Name))
        {
            SendFailConnectMsg(
                "El nombre entra en conflicto con el de un jugador en línea; " +
                "no se pudo unir a la partida.",
                clientId);

            return false;
        }

        if (CanReConnect(info))
        {
            if (!HasValidReconnectToken(info))
            {
                SendFailConnectMsg(
                    "Token de reconexión inválido o vencido. Vuelve a unirte a la partida.",
                    clientId);

                return false;
            }

            return true;
        }

        string clientPassword =
            (info.Password ?? "").Trim();

        string serverPassword =
            (hostPassword ?? "").Trim();

        if (!string.IsNullOrEmpty(serverPassword) &&
            !string.Equals(
                clientPassword,
                serverPassword,
                StringComparison.Ordinal))
        {
            SendFailConnectMsg(
                "Contraseña incorrecta; no se pudo unir.",
                clientId);

            return false;
        }

        if (players.Count >= 3)
        {
            SendFailConnectMsg(
                "Server lleno; error al unirse.",
                clientId);

            return false;
        }

        if (hostPlayer?.Name == info.Name)
        {
            SendFailConnectMsg(
                "El nombre entra en conflicto con el de un jugador en línea; " +
                "no se pudo unir a la partida.",
                clientId);

            return false;
        }

        if (LVManager.Instance?.InGame == true)
        {
            SendFailConnectMsg(
                "La partida ya ha comenzado; no se pudo unir.",
                clientId);

            return false;
        }

        if (gm.LocalPlayerSave == null)
        {
            SendFailConnectMsg(
                "No se pudo cargar la información del jugador.",
                clientId);

            return false;
        }

        if (info.CmdEnable !=
            gm.LocalPlayerSave.CmdEnable)
        {
            SendFailConnectMsg(
                info.CmdEnable
                    ? "Has habilitado los comandos, pero el servidor no; no puedes unirte"
                    : "No has habilitado los comandos, pero el servidor sí; no puedes unirte",
                clientId);

            return false;
        }

        if (players.Any(
                p => p?.Name == info.Name))
        {
            SendFailConnectMsg(
                "El nombre entra en conflicto con el de un jugador en línea; " +
                "no se pudo unir a la partida.",
                clientId);

            return false;
        }

        return true;
    }

}
