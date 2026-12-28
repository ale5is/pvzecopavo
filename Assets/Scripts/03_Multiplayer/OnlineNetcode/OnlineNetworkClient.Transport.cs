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

    private void RegisterMessageHandler()
    {
        var manager = NetworkManager.Singleton;

        if (manager?.CustomMessagingManager == null)
            return;

        try
        {
            manager.CustomMessagingManager
                .UnregisterNamedMessageHandler(MessageName);
        }
        catch
        {
        }

        manager.CustomMessagingManager.RegisterNamedMessageHandler(
            MessageName,
            ReceiveMessage);
    }

    private void UnregisterMessageHandler()
    {
        var manager = NetworkManager.Singleton;

        if (manager?.CustomMessagingManager == null)
            return;

        try
        {
            manager.CustomMessagingManager
                .UnregisterNamedMessageHandler(MessageName);
        }
        catch
        {
        }
    }

    private void RegisterNetworkCallbacks()
    {
        var manager = NetworkManager.Singleton;

        if (manager == null)
            return;

        manager.OnClientConnectedCallback -= OnClientConnected;
        manager.OnClientDisconnectCallback -= OnClientDisconnect;

        manager.OnClientConnectedCallback += OnClientConnected;
        manager.OnClientDisconnectCallback += OnClientDisconnect;

        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_CALLBACK_REGISTERED owner=" + GetInstanceID() +
                " singleton=" + (Instance != null ? Instance.GetInstanceID().ToString() : "missing") +
                " manager=" + manager.GetInstanceID() + " active=" + isActiveAndEnabled +
                " isServer=" + manager.IsServer + " isClient=" + manager.IsClient +
                " localId=" + manager.LocalClientId);
    }

    private void UnregisterNetworkCallbacks()
    {
        var manager = NetworkManager.Singleton;

        if (LanNetworkSmokeOptions.Current != null)
            Debug.Log("[PAVO_LAN_SMOKE] ONLINE_CLIENT_CALLBACK_UNREGISTER owner=" + GetInstanceID() +
                " singleton=" + (Instance != null ? Instance.GetInstanceID().ToString() : "missing") +
                " manager=" + (manager != null ? manager.GetInstanceID().ToString() : "missing") +
                " stack=" + System.Environment.StackTrace);

        if (manager == null)
            return;

        manager.OnClientConnectedCallback -= OnClientConnected;
        manager.OnClientDisconnectCallback -= OnClientDisconnect;
    }

    private bool ConfigureTransport(
        IPAddress ip,
        int port)
    {
        LastLocalError = string.Empty;
        var manager = NetworkManager.Singleton;

        if (manager == null)
        {
            LastLocalError = "NetworkManager no encontrado.";
            return false;
        }

        var transport =
            manager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            LastLocalError = "UnityTransport no encontrado.";
            Debug.LogError(
                "[OnlineNetworkClient] No se encontró UnityTransport.");

            return false;
        }

        if (ip == null)
        {
            LastLocalError = "IP del servidor inválida.";
            Debug.LogError(
                "[OnlineNetworkClient] IP del servidor inválida.");

            return false;
        }

        if (port < 1 ||
            port > ushort.MaxValue)
        {
            LastLocalError = "Puerto inválido: " + port;
            Debug.LogError(
                $"[OnlineNetworkClient] Puerto inválido: {port}");

            return false;
        }
        transport.SetConnectionData(
            ip.ToString(),
            (ushort)port,
            "0.0.0.0");
        return true;
    }

    private void SendMsg(
        string content,
        byte type1,
        byte type2)
    {
        var manager = NetworkManager.Singleton;

        if (manager == null ||
            !manager.IsListening)
        {
            return;
        }

        content ??= "";

        int size =
            Encoding.UTF8.GetByteCount(content) +
            256;

        if (size > MaxPacket)
            return;

        using var writer =
            new FastBufferWriter(
                size,
                Allocator.Temp);

        writer.WriteValueSafe(type1);
        writer.WriteValueSafe(type2);
        writer.WriteValueSafe(content);

        if (manager.IsServer)
        {
            OnlineNetworkServer.Instance?
                .ReceiveClientMessage(
                    NetworkManager.ServerClientId,
                    type1,
                    type2,
                    content);

            return;
        }

        if (manager.CustomMessagingManager == null)
            return;

        manager.CustomMessagingManager.SendNamedMessage(
            MessageName,
            NetworkManager.ServerClientId,
            writer);
    }

}
