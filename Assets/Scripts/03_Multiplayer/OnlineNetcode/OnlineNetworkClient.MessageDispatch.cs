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

    private void ProcessMessage(
        byte type1,
        byte type2,
        string content)
    {
        try
        {
        if (type1 == 0)
        {
            ProcessConnection(
                type2,
                content);

            return;
        }

        if (type1 == 1)
        {
            ProcessGame(
                type2,
                content);

            return;
        }

        if (type1 == 2)
        {
            ProcessSpawn(
                type2,
                content);

            return;
        }

        if (type1 == 3)
        {
            ProcessWorld(
                type2,
                content);

            return;
        }

        if (type1 == 4)
        {
            ProcessCommand(
                type2,
                content);
        }
            }
        catch (Exception exception)
        {
            Debug.LogWarning("[OnlineNetworkClient] Rejected malformed server message: " + exception.Message);
        }
    }

}
