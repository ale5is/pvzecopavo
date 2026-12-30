using System;
using System.Reflection;
using SocketSave;
using UnityEngine;

public static class ReconnectServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string serverPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string server = System.IO.File.ReadAllText(serverPath);
        string servicePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(serverPath), "ReconnectService.cs");
        string serviceSource = System.IO.File.ReadAllText(servicePath);

        FieldInfo field = typeof(OnlineNetworkServer).GetField("reconnectService", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(field != null && field.FieldType == typeof(ReconnectService), "OnlineNetworkServer must own a ReconnectService, not the credential store directly.");
        PropertyInfo property = typeof(OnlineNetworkServer).GetProperty("Reconnect", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(property != null && property.PropertyType == typeof(ReconnectService), "The server must lazily create the reconnect service.");
        foreach (string methodName in new[] { "IssueReconnectToken", "StartReconnectTokenExpiry", "HasValidReconnectToken", "TryConsumeReconnectToken" })
            Require(typeof(OnlineNetworkServer).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic) != null, methodName + " adapter is missing.");
        Require(server.Contains("new ReconnectService(") && server.Contains("Time.realtimeSinceStartup") && server.Contains("OnlineAuthProtocol.CurrentVersion"),
            "Server reconnect service must retain the original realtime clock and current protocol version.");
        Require(server.Contains("reconnectService?.Clear()") && server.Contains("reconnectService?.Remove(player.Name)"),
            "Server reset/disconnect must clear and remove reconnect credentials.");
        Require(!serviceSource.Contains("UnityEngine") && !serviceSource.Contains("MonoBehaviour"),
            "ReconnectService must remain independent of Unity singletons and scene components.");
        Require(serviceSource.Contains("new ReconnectCredentialStore(") && serviceSource.Contains("info.AuthProtocolVersion") && serviceSource.Contains("info.ReconnectToken"),
            "ReconnectService must map the authenticated PlayerInfo protocol and token into the hash-only store.");

        float now = 10f;
        int tokenSequence = 0;
        Func<byte[]> tokenFactory = () => { byte[] bytes = new byte[32]; bytes[0] = (byte)++tokenSequence; return bytes; };
        ReconnectService service = new ReconnectService(() => now, OnlineAuthProtocol.CurrentVersion, tokenFactory, 300f);
        string firstToken = service.IssueConnected("Alice");
        PlayerInfo info = new PlayerInfo { Name = "Alice", AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion, ReconnectToken = firstToken };
        Require(service.HasValidToken(info), "Newly issued player token must validate.");
        Require(service.StartExpiry("Alice"), "Disconnect must start the reconnect expiry window.");
        now = 309.999f;
        Require(service.HasValidToken(info), "Token must remain valid immediately before expiry.");
        now = 310f;
        Require(!service.HasValidToken(info), "Token must expire at the exact expiry boundary.");

        string secondToken = service.IssueConnected("Alice");
        info.ReconnectToken = secondToken;
        Require(service.TryConsumeToken(info, out string rotatedToken), "A valid reconnect token must be consumed.");
        Require(!string.IsNullOrEmpty(rotatedToken) && rotatedToken != secondToken, "Successful reconnect must rotate the token.");
        info.ReconnectToken = rotatedToken;
        Require(service.HasValidToken(info), "Rotated token must be the only valid connected credential.");
        info.AuthProtocolVersion = OnlineAuthProtocol.LegacyVersion;
        Require(!service.HasValidToken(info), "Legacy protocol must not resume a current reconnect session.");
        info.AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion;
        info.ReconnectToken = "invalid";
        Require(!service.TryConsumeToken(info, out rotatedToken) && rotatedToken == null, "Invalid token must fail closed without producing a replacement.");
        Require(!service.HasValidToken(null) && !service.TryConsumeToken(null, out rotatedToken), "Null player information must fail closed.");

        info.ReconnectToken = secondToken;
        Require(service.Remove("Alice"), "Remove must delete the player's credential.");
        Require(!service.HasValidToken(info), "Removed credential must no longer validate.");
        service.IssueConnected("Bob");
        service.Clear();
        Require(!service.HasValidToken(new PlayerInfo { Name = "Bob", AuthProtocolVersion = OnlineAuthProtocol.CurrentVersion, ReconnectToken = "not-present" }),
            "Clear must remove all stored credentials.");

        Debug.Log("[ReconnectServiceMigration] PASS: server owns the orchestration service; player protocol/token mapping, issue, expiry, single-use rotation, remove and clear remain valid.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
