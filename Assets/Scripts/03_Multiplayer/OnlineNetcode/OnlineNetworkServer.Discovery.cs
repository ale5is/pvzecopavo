using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Unity.Netcode;
using UnityEngine;

public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands
{

    private void StartDiscovery()
    {
        StopDiscovery();

        discoveryRunning = true;

        discoveryThread =
            new Thread(DiscoveryLoop)
            {
                IsBackground = true
            };

        discoveryThread.Start();
    }

    private void DiscoveryLoop()
    {
        try
        {
            using UdpClient socket =
                new(DiscoveryPort);

            socket.EnableBroadcast = true;
            socket.Client.ReceiveTimeout = 500;
            discoverySocket = socket;

            while (discoveryRunning)
            {
                try
                {
                    IPEndPoint endpoint =
                        new(
                            IPAddress.Any,
                            0);

                    byte[] data =
                        socket.Receive(
                            ref endpoint);

                    string message =
                        Encoding.UTF8.GetString(data);

                    if (message != DiscoveryRequest)
                        continue;

                    string json =
                        "{\"name\":\"" +
                        EscapeJson(discoveryHostName) +
                        "\",\"version\":\"" +
                        EscapeJson(discoveryVersion) +
                        "\",\"port\":" +
                        discoveryGamePort +
                        ",\"passwordRequired\":" +
                        (discoveryPasswordRequired
                            ? "true"
                            : "false") +
                        "}";

                    byte[] response =
                        Encoding.UTF8.GetBytes(
                            DiscoveryResponse +
                            "|" +
                            json);

                    socket.Send(
                        response,
                        response.Length,
                        endpoint);
                }
                catch (SocketException)
                {
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            if (discoveryRunning)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Error en descubrimiento: " +
                    ex.Message);
            }
        }
        finally
        {
            discoverySocket = null;
            discoveryRunning = false;
        }
    }

    private static string EscapeJson(
        string value)
    {
        return (value ?? "")
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"");
    }

    private void StopDiscovery()
    {
        discoveryRunning = false;

        try
        {
            discoverySocket?.Close();
        }
        catch
        {
        }

        discoverySocket = null;

        if (discoveryThread != null &&
            discoveryThread.IsAlive)
        {
            try
            {
                discoveryThread.Join(150);
            }
            catch
            {
            }
        }

        discoveryThread = null;
    }
}
