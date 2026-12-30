using SocketSave;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public partial class OnlineNetworkClient : MonoBehaviour
{

    private void ProcessConnection(
        byte type,
        string content)
    {
        connectionResponseReceived = true;

        if (type == byte.MaxValue)
        {
            onlineCheck = true;
            return;
        }

        if (type == 1)
        {
            isHandOver = true;
            needLog = false;

            var info =
                JsonUtility.FromJson<ConnectInfo>(
                    content);

            if (info == null)
                return;

            bool inGame = LVManager.Instance?.InGame == true;
            ConnectionMessageRequested?.Invoke(
                inGame ? "Por favor, inténtelo de nuevo." : info.msg ?? "",
                !inGame);

            CloseClient();
            return;
        }

        if (type == 2)
        {
            var info =
                JsonUtility.FromJson<OnlinePlayerInfo>(
                    content);

            if (info == null ||
                GameManager.Instance == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(info.ReconnectToken))
                reconnectToken = info.ReconnectToken;

            ConnectSuccess();

            pendingOnlinePlayerInfo = info;
            hasPendingOnlinePlayerInfo = true;
            pendingPlayerListDone = false;
            pendingBattlePlayerListDone = false;

            ProcessPendingOnlinePlayerInfo();
            return;
        }

        if (type == 3)
        {
            var info =
                JsonUtility.FromJson<ReConnectInfo>(
                    content);

            if (info == null ||
                GameManager.Instance == null)
            {
                return;
            }

            ConnectSuccess();

            if (ReConnect.Instance == null)
            {
                CloseClient();
                return;
            }

            if (info.isWait)
                ReConnect.Instance.OpenInit(false);
            else
                ReConnect.Instance.OverClose();

            ReConnect.Instance.LoadPlayerList(
                info.names ??
                new List<string>());
        }
    }

    private void ProcessPendingOnlinePlayerInfo()
    {
        if (!hasPendingOnlinePlayerInfo ||
            pendingOnlinePlayerInfo == null)
        {
            return;
        }

        var info = pendingOnlinePlayerInfo;

        var players =
            info.players ??
            new List<PlayerInfo>();

        if (!pendingPlayerListDone &&
            PlayerList.Instance != null)
        {
            PlayerList.Instance.UpdatePlayerList(
                info.HostPlayer,
                players);

            pendingPlayerListDone = true;
        }

        if (!pendingBattlePlayerListDone &&
            BattlePlayerList.Instance != null)
        {
            BattlePlayerList.Instance.UpdatePlayerList(
                info.HostPlayer,
                players);

            pendingBattlePlayerListDone = true;
        }

        if (pendingPlayerListDone &&
            pendingBattlePlayerListDone)
        {
            ClearPendingPlayerInfo();
        }
    }

    private void ClearPendingPlayerInfo()
    {
        pendingOnlinePlayerInfo = null;
        hasPendingOnlinePlayerInfo = false;
        pendingPlayerListDone = false;
        pendingBattlePlayerListDone = false;
    }

}
