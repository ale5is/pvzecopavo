using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class OnlineNetworkServerDiscoveryPartialMigration
{
    public static void ValidateCurrentProject()
    {
        string serverPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string serverSource = File.ReadAllText(serverPath);
        string discoveryPath = Path.Combine(Path.GetDirectoryName(serverPath), "OnlineNetworkServer.Discovery.cs");
        string discoverySource = File.ReadAllText(discoveryPath);

        Require(serverSource.Contains("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands") &&
            discoverySource.Contains("public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands"),
            "UDP discovery must remain on the original OnlineNetworkServer NetworkBehaviour partial.");
        Require(!serverSource.Contains("private void StartDiscovery()") &&
            !serverSource.Contains("private void DiscoveryLoop()") &&
            !serverSource.Contains("private static string EscapeJson(") &&
            !serverSource.Contains("private void StopDiscovery()"),
            "UDP discovery methods must have one source declaration in the dedicated partial.");
        Require(discoverySource.Contains("private void StartDiscovery()") &&
            discoverySource.Contains("private void DiscoveryLoop()") &&
            discoverySource.Contains("private static string EscapeJson(") &&
            discoverySource.Contains("private void StopDiscovery()") &&
            discoverySource.Contains("using UdpClient socket =") &&
            discoverySource.Contains("new(DiscoveryPort);") &&
            discoverySource.Contains("DiscoveryRequest") &&
            discoverySource.Contains("DiscoveryResponse +"),
            "The discovery partial must retain the existing UDP request/response implementation.");
        Require(serverSource.Contains("private UdpClient discoverySocket;") &&
            serverSource.Contains("private Thread discoveryThread;") &&
            serverSource.Contains("private volatile bool discoveryRunning;") &&
            serverSource.Contains("private int discoveryGamePort = 7777;") &&
            serverSource.Contains("private string discoveryHostName = \"Host\";") &&
            serverSource.Contains("private string discoveryVersion = \"\";") &&
            serverSource.Contains("private bool discoveryPasswordRequired;"),
            "Discovery socket/thread state must remain owned by the original server component.");

        const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Require(typeof(OnlineNetworkServer).GetMethod("StartDiscovery", instanceFlags, null, Type.EmptyTypes, null) != null &&
            typeof(OnlineNetworkServer).GetMethod("DiscoveryLoop", instanceFlags, null, Type.EmptyTypes, null) != null &&
            typeof(OnlineNetworkServer).GetMethod("EscapeJson", staticFlags, null, new[] { typeof(string) }, null) != null &&
            typeof(OnlineNetworkServer).GetMethod("StopDiscovery", instanceFlags, null, Type.EmptyTypes, null) != null,
            "The compiled OnlineNetworkServer component must preserve all four private discovery method signatures.");

        Debug.Log("[OnlineNetworkServerDiscoveryPartialMigration] PASS: UDP discovery lifecycle remains on the original compiled OnlineNetworkServer component.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
