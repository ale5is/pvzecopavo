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

    public void SendChatMsg(
        string msg)
    {
        SendMsg(msg, 2, 0);
    }

    public void SendPrivateChatMsg(
        string name,
        string content)
    {
        SendMsg(
            JsonUtility.ToJson(
                new PrivateChatMsg
                {
                    PlayerName = name,
                    content = content
                }),
            2,
            1);
    }

    public void ChangeMap(
        PlayerMap map)
    {
        SendMsg(
            JsonUtility.ToJson(map),
            1,
            3);
    }

    public void SelectCard(
        SelectCard card)
    {
        SendMsg(
            JsonUtility.ToJson(card),
            1,
            4);
    }

    public void SelectPrepare(
        SelectPrepare prepare)
    {
        SendMsg(
            JsonUtility.ToJson(prepare),
            1,
            5);
    }

    public void ApplyTool(
        ToolApply apply)
    {
        SendMsg(
            JsonUtility.ToJson(apply),
            1,
            1);
    }

    public void ClickedSun(
        ClickedSun sun)
    {
        SendMsg(
            JsonUtility.ToJson(sun),
            1,
            2);
    }

    public void ApplyPlacePlant(
        PlantSpawn spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            0);
    }

    public void ApplyPlaceZombie(
        ZombieSpawnApply spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            10);
    }

    public void ApplyPlacePreview(
        PlantPreview spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            7);
    }

    public void ApplyShovelPreview(
        ShovelPreview spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            9);
    }

    public void ApplyZombiePreview(
        ZombiePreview spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            11);
    }

    public void ApplyJoinTeam(
        JoinTeamApply spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            12);
    }

    public void ApplyJoinSpect(
        JoinSpecApply spawn)
    {
        SendMsg(
            JsonUtility.ToJson(spawn),
            1,
            13);
    }

    public void SendSynBag(
        SynItem syn)
    {
        SendMsg(
            JsonUtility.ToJson(syn),
            1,
            6);
    }

}
