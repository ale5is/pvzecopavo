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
    public void SendFailConnectMsg(
        string msg,
        ulong clientId)
    {
        SendJsonToClient(
            clientId,
            0,
            1,
            new ConnectInfo
            {
                msg = msg
            });
    }

    public void SendHostCD(
        int cardID,
        bool isOK)
    {
        var save =
            GameManager.Instance?.LocalPlayerSave;

        if (save == null)
            return;

        SendJson(
            2,
            4,
            new UpdateCardCD
            {
                name = save.playerName,
                CardId = cardID,
                OK = isOK
            });
    }

    public void SendChatMsg(
        string content)
    {
        SendMessage(
            4,
            0,
            content);
    }

    public void SendPrivateChatMsg(
        string name,
        string content,
        string sender)
    {
        var clientId =
            GetClientIdByPlayer(name);

        if (clientId == ulong.MaxValue)
            return;

        SendJsonToClient(
            clientId,
            4,
            2,
            new PrivateChatMsg
            {
                PlayerName = sender,
                content = content
            });
    }

    public void KickPlayer(
        string name)
    {
        var player =
            players.FirstOrDefault(
                p => p?.Name == name);

        if (player == null)
            return;

        if (!handQuitPlayer.Any(
                p => p?.Name == player.Name))
        {
            handQuitPlayer.Add(player);
        }

        var clientId =
            GetClientIdByPlayer(name);

        if (clientId == ulong.MaxValue)
            return;

        SendFailConnectMsg(
            "Has sido expulsado de la partida",
            clientId);

        DisconnectClient(clientId);
    }

    public void LoadLv(
        LoadLVBag loadLV)
    {
        if (!IsServer ||
            loadLV == null)
            return;

        // Issue a distinct high-entropy token to each player and send it only
        // through that player's private NGO message. Legacy integer fields are
        // left at zero; new servers never accept them for reconnect auth.
        foreach (var pair in clientPlayers.ToList())
        {
            string playerName = pair.Value?.Name;
            if (string.IsNullOrEmpty(playerName))
                continue;

            LoadLVBag playerLoad = JsonUtility.FromJson<LoadLVBag>(
                JsonUtility.ToJson(loadLV));
            if (playerLoad == null)
                continue;

            playerLoad.ReCntCode = 0;
            playerLoad.ReconnectToken = IssueReconnectToken(playerName);

            SendJsonToClient(
                pair.Key,
                1,
                0,
                playerLoad);
        }
    }

    public void SendAddCard(
        AddCardBag bag,
        string playerName)
    {
        var clientId =
            GetClientIdByPlayer(playerName);

        if (clientId == ulong.MaxValue)
            return;

        SendJsonToClient(
            clientId,
            1,
            12,
            bag);
    }

    public void StartRunLv()
    {
        SendMessage(1, 1);
    }

    public void BigWaveComing(
        WaveComing wave)
    {
        SendJson(1, 2, wave);
    }

    public void UpdateSunNum(
        SunNumBag sun)
    {
        SendJson(1, 3, sun);
    }

    public void SendSynBag(
        SynItem syn)
    {
        SendJson(1, 6, syn);
    }

    public void ChangeMap(
        PlayerMap map)
    {
        SendJson(1, 7, map);
    }

    public void SelectCard(
        SelectCard card)
    {
        SendJson(1, 4, card);
    }

    public void SelectPrepare(
        SelectPrepare prepare)
    {
        SendJson(1, 5, prepare);
    }

    public void GameOver(
        GameOver over)
    {
        SendJson(1, 8, over);
    }

    public void SynTeamList(
        PvPTeamList list)
    {
        SendJson(1, 9, list);
    }

    public void SynPvPMode(
        PvPModeSyn syn,
        ulong clientId = ulong.MaxValue)
    {
        if (clientId == ulong.MaxValue)
            SendJson(1, 10, syn);
        else
            SendJsonToClient(
                clientId,
                1,
                10,
                syn);
    }

    public void SynSpectList(
        SpectList list)
    {
        SendJson(1, 11, list);
    }

    public void SynFlagMeter(
        FlagMeterSyn syn)
    {
        SendJson(1, 13, syn);
    }

    public void SynTimeTable(
        TimetableSyn syn)
    {
        SendJson(1, 14, syn);
    }

    public void SpawnSun(
        SunSpawn spawn)
    {
        SendJson(2, 1, spawn);
    }

    public void ClickedSun(
        ClickedSun sun)
    {
        SendJson(2, 2, sun);
    }

    public void SpawnPlant(
        PlantSpawn spawn)
    {
        SendJson(2, 0, spawn);
    }

    public void PlacePreview(
        PlantPreview preview,
        ulong? clientId)
    {
        ulong excludedClientId =
            clientId ??
            NetworkManager.Singleton?.LocalClientId ??
            ulong.MaxValue;

        SendJsonExcept(
            excludedClientId,
            2,
            3,
            preview);
    }

    public void ZombiePreview(
        ZombiePreview preview,
        ulong? clientId)
    {
        ulong excludedClientId =
            clientId ??
            NetworkManager.Singleton?.LocalClientId ??
            ulong.MaxValue;

        SendJsonExcept(
            excludedClientId,
            3,
            5,
            preview);
    }

    public void ShovelPreview(
        ShovelPreview preview,
        ulong? clientId)
    {
        ulong excludedClientId =
            clientId ??
            NetworkManager.Singleton?.LocalClientId ??
            ulong.MaxValue;

        SendJsonExcept(
            excludedClientId,
            2,
            5,
            preview);
    }

    public void SpawnZombie(
        ZombieSpawn spawn)
    {
        SendJson(3, 0, spawn);
    }

    public void SpawnGraveStone(
        GraveStoneSpawn spawn)
    {
        SendJson(3, 1, spawn);
    }

    public void SpawnPuddle(
        PuddleSpawn spawn)
    {
        SendJson(3, 2, spawn);
    }

    public void SpawnPortal(
        PortalSpawn spawn)
    {
        SendJson(3, 6, spawn);
    }

    public void SpawnVase(
        VaseSpawn spawn)
    {
        SendJson(3, 9, spawn);
    }

    public void SpawnDropCard(
        CardSpawn spawn)
    {
        SendJson(3, 10, spawn);
    }

    public void SpawnMelt(
        MeltSpawn spawn)
    {
        SendJson(3, 11, spawn);
    }

    public void SpawnFallHail(
        FallHailSpawn spawn)
    {
        SendJson(3, 12, spawn);
    }

    public void SpawnLightning(
        LightingSpawn spawn)
    {
        SendJson(3, 3, spawn);
    }

    public void SendShovelAnim(
        ToolApply apply)
    {
        SendJson(2, 6, apply);
    }

    public void SendGridState(
        SynGrid grid)
    {
        SendJson(3, 7, grid);
    }

    public void SendWeatherCmd(
        WeatherChange cmd)
    {
        SendJson(4, 4, cmd);
    }

    public void SendTimeCmd(
        TimeCmd cmd)
    {
        SendJson(4, 5, cmd);
    }

    public void SendMapSyn(
        SynMap map)
    {
        SendJson(3, 4, map);
    }

    public void SendSynBooty(
        SynBooty booty)
    {
        SendJson(3, 8, booty);
    }

    public void SendAcvmentGet(
        Acvname acv,
        string playerName)
    {
        var clientId =
            GetClientIdByPlayer(playerName);

        if (clientId == ulong.MaxValue)
            return;

        SendJsonToClient(
            clientId,
            4,
            6,
            new GetAcvment
            {
                acv = acv
            });
    }

    public void SendCommandBag(
        ulong clientId = ulong.MaxValue)
    {
        if (PlantManager.Instance == null ||
            ZombieManager.Instance == null ||
            SkyManager.Instance == null ||
            PlayerManager.Instance == null ||
            seedBankNetworkContext == null ||
            LvItemManager.Instance == null)
            return;

        var bag =
            new CommandBag
            {
                Pinv = PlantManager.Instance.PlantInvincible,
                Zinv = ZombieManager.Instance.ZombieInvincible,
                DLiCy = SkyManager.Instance.DayLightCycle,
                SnInf = PlayerManager.Instance.SunInfinite,
                CdCle = seedBankNetworkContext.IsNoCooldown,
                ZomStop = ZombieManager.Instance.ZombieDontMove,
                VaseXray = LvItemManager.Instance.VaseAlwaysLight
            };

        if (clientId == ulong.MaxValue)
            SendJson(4, 3, bag);
        else
            SendJsonToClient(
                clientId,
                4,
                3,
                bag);
    }

}
