using System;
using System.Collections.Generic;
using System.Linq;
using SocketSave;

/// <summary>Pure player-identity and fresh-join/reconnect validation for the online server.</summary>
public sealed class PlayerAuthenticator
{
    public bool TryValidate(
        PlayerInfo info,
        ulong clientId,
        bool gameManagerAvailable,
        string serverVersionCode,
        string hostPassword,
        PlayerInfo hostPlayer,
        IList<PlayerInfo> players,
        IDictionary<ulong, PlayerInfo> clientPlayers,
        IList<PlayerInfo> reconnectPlayers,
        Func<bool> isGameInProgress,
        Func<bool> localPlayerSaveAvailable,
        Func<bool> serverCmdEnable,
        Func<PlayerInfo, bool> hasValidReconnectToken,
        out string failureMessage)
    {
        failureMessage = null;

        if (info == null)
        {
            failureMessage = "Informaci\u00f3n del jugador no v\u00e1lida.";
            return false;
        }

        if (!gameManagerAvailable)
        {
            failureMessage = "GameManager no est\u00e1 disponible.";
            return false;
        }

        if (info.VersionCode != serverVersionCode)
        {
            failureMessage =
                "Diferente a la versi\u00f3n del juego del servidor. " +
                "Versi\u00f3n del juego del servidor :v" +
                serverVersionCode;
            return false;
        }

        if (info.AuthProtocolVersion < OnlineAuthProtocol.LegacyVersion ||
            info.AuthProtocolVersion > OnlineAuthProtocol.CurrentVersion)
        {
            failureMessage = "Protocolo de autenticaci\u00f3n no compatible con este servidor.";
            return false;
        }

        // Player names are identity keys for reconnect, PvP teams, card ownership and private messages.
        if (string.IsNullOrWhiteSpace(info.Name) ||
            info.Name.Length > 64 ||
            info.Name.Any(char.IsControl))
        {
            failureMessage = "El nombre del jugador no es v\u00e1lido.";
            return false;
        }

        if (hostPlayer?.Name == info.Name ||
            players.Any(player => player?.Name == info.Name) ||
            clientPlayers.Any(pair => pair.Key != clientId && pair.Value?.Name == info.Name))
        {
            failureMessage = "El nombre entra en conflicto con el de un jugador en l\u00ednea; no se pudo unir a la partida.";
            return false;
        }

        if (reconnectPlayers.Any(player => player?.Name == info.Name))
        {
            if (hasValidReconnectToken == null || !hasValidReconnectToken(info))
            {
                failureMessage = "Token de reconexi\u00f3n inv\u00e1lido o vencido. Vuelve a unirte a la partida.";
                return false;
            }

            return true;
        }

        string clientPassword = (info.Password ?? string.Empty).Trim();
        string normalizedServerPassword = (hostPassword ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(normalizedServerPassword) &&
            !string.Equals(clientPassword, normalizedServerPassword, StringComparison.Ordinal))
        {
            failureMessage = "Contrase\u00f1a incorrecta; no se pudo unir.";
            return false;
        }

        if (players.Count >= 3)
        {
            failureMessage = "Server lleno; error al unirse.";
            return false;
        }

        if (hostPlayer?.Name == info.Name)
        {
            failureMessage = "El nombre entra en conflicto con el de un jugador en l\u00ednea; no se pudo unir a la partida.";
            return false;
        }

        if (isGameInProgress != null && isGameInProgress())
        {
            failureMessage = "La partida ya ha comenzado; no se pudo unir.";
            return false;
        }

        if (localPlayerSaveAvailable == null || !localPlayerSaveAvailable())
        {
            failureMessage = "No se pudo cargar la informaci\u00f3n del jugador.";
            return false;
        }

        if (info.CmdEnable != (serverCmdEnable != null && serverCmdEnable()))
        {
            failureMessage = info.CmdEnable
                ? "Has habilitado los comandos, pero el servidor no; no puedes unirte"
                : "No has habilitado los comandos, pero el servidor s\u00ed; no puedes unirte";
            return false;
        }

        if (players.Any(player => player?.Name == info.Name))
        {
            failureMessage = "El nombre entra en conflicto con el de un jugador en l\u00ednea; no se pudo unir a la partida.";
            return false;
        }

        return true;
    }
}
