using System;
using System.Reflection;
using UnityEngine;

public static class OnlineNetworkClientTransportPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "RegisterMessageHandler", "UnregisterMessageHandler", "RegisterNetworkCallbacks",
        "UnregisterNetworkCallbacks", "ConfigureTransport", "SendMsg"
    };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.Transport.cs"));
        const string declaration = "public partial class OnlineNetworkClient : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration), "Transport methods must remain on the original OnlineNetworkClient MonoBehaviour.");

        MethodInfo[] methods = typeof(OnlineNetworkClient).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0) continue;
            count++;
            Require(method.IsPrivate && !method.IsStatic, method.Name + " must preserve its private instance visibility.");
            Require(method.ReturnType == (method.Name == "ConfigureTransport" ? typeof(bool) : typeof(void)), method.Name + " must preserve its return type.");
        }
        Require(count == MethodNames.Length, "All six transport methods must remain compiled on the original client component.");
        foreach (string name in MethodNames)
        {
            Require(partial.Contains(name + "("), name + " must be declared in the transport partial.");
            Require(!System.Text.RegularExpressions.Regex.IsMatch(main, @"(?m)^\s*private\s+(?:bool|void)\s+" + name + @"\s*\("), name + " must not remain declared in the main source file.");
        }

        string register = ExtractMethod(partial, "private void RegisterMessageHandler(");
        string unregister = ExtractMethod(partial, "private void UnregisterMessageHandler(");
        string callbacks = ExtractMethod(partial, "private void RegisterNetworkCallbacks(");
        string uncallbacks = ExtractMethod(partial, "private void UnregisterNetworkCallbacks(");
        string configure = ExtractMethod(partial, "private bool ConfigureTransport(");
        string send = ExtractMethod(partial, "private void SendMsg(");
        Require(register.Contains("RegisterNamedMessageHandler(") && register.Contains("ReceiveMessage"), "Named-message registration must target the original receive callback.");
        Require(unregister.Contains("UnregisterNamedMessageHandler(MessageName)"), "Named-message cleanup must use the same message name.");
        Require(callbacks.Contains("OnClientConnectedCallback += OnClientConnected") && callbacks.Contains("OnClientDisconnectCallback += OnClientDisconnect"), "Connection callbacks must remain registered exactly once.");
        Require(uncallbacks.Contains("OnClientConnectedCallback -= OnClientConnected") && uncallbacks.Contains("OnClientDisconnectCallback -= OnClientDisconnect"), "Connection callbacks must remain symmetrically unregistered.");
        Require(configure.Contains("transport.SetConnectionData(") && configure.Contains("port > ushort.MaxValue"), "LAN transport must keep direct UDP configuration and port bounds.");
        Require(send.Contains("OnlineNetworkServer.Instance?") && send.Contains("ReceiveClientMessage(") && send.Contains("SendNamedMessage("), "SendMsg must retain local-host loopback and NGO transport handoff.");
        Require(main.Contains("public void ReceiveMessage(") && main.Contains("senderClientId != NetworkManager.ServerClientId") && main.Contains("MaxPacket"), "The original server-origin/packet-size receive boundary must remain intact.");

        Debug.Log("[OnlineNetworkClientTransportPartialMigration] PASS: six transport methods moved to a partial; direct UDP, callback symmetry, server-origin receive guard, message size and host loopback remain intact.");
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing method: " + signature);
        int opening = source.IndexOf('{', start);
        int depth = 0;
        for (int index = opening; index < source.Length; index++)
        {
            if (source[index] == '{') depth++;
            else if (source[index] == '}' && --depth == 0) return source.Substring(start, index - start + 1);
        }
        throw new InvalidOperationException("Unclosed method: " + signature);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
