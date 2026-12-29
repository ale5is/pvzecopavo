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
            if (!ClientMessageRouter.TryResolve(type1, out ClientMessageRoute route))
                return;

            switch (route)
            {
                case ClientMessageRoute.Connection:
                    ProcessConnection(type2, content);
                    break;
                case ClientMessageRoute.Gameplay:
                    ProcessGame(type2, content);
                    break;
                case ClientMessageRoute.Spawn:
                    ProcessSpawn(type2, content);
                    break;
                case ClientMessageRoute.World:
                    ProcessWorld(type2, content);
                    break;
                case ClientMessageRoute.Command:
                    ProcessCommand(type2, content);
                    break;
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[OnlineNetworkClient] Rejected malformed server message: " + exception.Message);
        }
    }

}
