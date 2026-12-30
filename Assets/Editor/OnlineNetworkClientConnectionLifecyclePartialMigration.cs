using System;
using System.Reflection;
using UnityEngine;

public static class OnlineNetworkClientConnectionLifecyclePartialMigration
{
    private static readonly string[] PublicMethods = { "JoinGame", "JoinRelay", "JoinRelayGame", "CloseClient", "CancelPendingClientJoin", "ReConnectGiveUp" };
    private static readonly string[] PrivateMethods =
    {
        "IsRelayJoinCurrent",
        "PrepareConnection",
        "OnClientConnected",
        "SendConnectionInfo",
        "OnClientDisconnect",
        "SendHeartbeat",
        "CheckConnect",
        "WaitLog",
        "ConnectSuccess",
        "ConnectOver",
        "StopWaitConnect",
        "CleanupFailedClientStart",
        "ConnectOverDone"
    };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.ConnectionLifecycle.cs"));
        string transport = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.Transport.cs"));
        const string declaration = "public partial class OnlineNetworkClient : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration), "Connection lifecycle methods must remain on the original OnlineNetworkClient MonoBehaviour.");
        Require(main.Contains("private void Awake(") && main.Contains("private void OnDestroy(") && main.Contains("public void CancelRelayJoin() => CancelPendingClientJoin();"),
            "Unity lifecycle and the legacy CancelRelayJoin facade must remain in the main component.");

        MethodInfo[] methods = typeof(OnlineNetworkClient).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (Array.IndexOf(PublicMethods, method.Name) >= 0)
            {
                count++;
                Require(method.IsPublic && !method.IsStatic, method.Name + " must preserve its public instance API.");
                if (method.Name == "JoinGame") Require(method.ReturnType == typeof(bool), "JoinGame must keep returning bool.");
                else if (method.Name == "JoinRelayGame") Require(method.ReturnType == typeof(System.Threading.Tasks.Task<bool>), "JoinRelayGame must keep returning Task<bool>.");
                else if (method.Name != "JoinRelay") Require(method.ReturnType == typeof(void), method.Name + " must keep returning void.");
                continue;
            }
            if (Array.IndexOf(PrivateMethods, method.Name) < 0) continue;
            count++;
            Require(method.IsPrivate && !method.IsStatic, method.Name + " must preserve its private instance signature.");
        }
        Require(count == PublicMethods.Length + PrivateMethods.Length, "All 19 connection lifecycle methods must remain compiled on the original client component.");

        foreach (string name in PublicMethods)
        {
            string signature = "public " + (name == "JoinRelayGame" ? "async System.Threading.Tasks.Task<bool> " : name == "JoinGame" ? "bool " : "void ") + name + "(";
            Require(partial.Contains(signature), name + " must be declared in the connection partial.");
            Require(!main.Contains(signature), name + " must not remain declared in the main source file.");
        }
        foreach (string name in PrivateMethods)
        {
            Require(partial.Contains(name + "("), name + " must be declared in the connection partial.");
            Require(!main.Contains("private " + name + "("), name + " must not remain declared in the main source file.");
        }
        Require(partial.Contains("AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion") && partial.Contains("ReconnectToken"),
            "Connection handshake must preserve protocol version and private reconnect-token fields.");
        Require(main.Contains("TransportConnectionTimeoutSeconds") && main.Contains("ConnectionResponseTimeoutSeconds") &&
                partial.Contains("TransportConnectionTimeoutSeconds") && partial.Contains("ConnectionResponseTimeoutSeconds"),
            "Connection and response timeout constants must remain declared and used.");
        Require(transport.Contains("private void RegisterNetworkCallbacks(") && transport.Contains("private void RegisterMessageHandler(") &&
                partial.Contains("RegisterNetworkCallbacks();") && partial.Contains("RegisterMessageHandler();"),
            "The extracted connection lifecycle must continue registering the original transport callbacks and message handler.");

        Debug.Log("[OnlineNetworkClientConnectionLifecyclePartialMigration] PASS: nineteen join, reconnect, timeout and connection lifecycle methods moved to a partial; public API and original client component remain intact.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
