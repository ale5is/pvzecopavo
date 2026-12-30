using System;
using System.Reflection;
using SocketSave;
using UnityEngine;

public static class ServerMessageRouterMigration
{
    public static void ValidateCurrentProject()
    {
        string serverPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string ingressPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(serverPath), "OnlineNetworkServer.Ingress.cs");
        string ingress = System.IO.File.ReadAllText(ingressPath);
        string routerPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(serverPath), "ServerMessageRouter.cs");
        string routerSource = System.IO.File.ReadAllText(routerPath);
        FieldInfo field = typeof(OnlineNetworkServer).GetField("serverMessageRouter", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(field != null && field.FieldType == typeof(ServerMessageRouter), "OnlineNetworkServer must own one ServerMessageRouter instance.");
        MethodInfo route = typeof(ServerMessageRouter).GetMethod("TryRoute", BindingFlags.Instance | BindingFlags.Public);
        Require(route != null && route.ReturnType == typeof(bool), "ServerMessageRouter.TryRoute must remain compiled and public.");
        Require(!routerSource.Contains("UnityEngine") && !routerSource.Contains("MonoBehaviour"), "ServerMessageRouter must remain a pure routing service.");
        int connectionRate = ingress.IndexOf("ConsumeMessageRate(NetworkMessageRateChannel.Connection", StringComparison.Ordinal);
        int firstRoute = ingress.IndexOf("serverMessageRouter.TryRoute(", StringComparison.Ordinal);
        int playerLookup = ingress.IndexOf("clientPlayers.TryGetValue(", StringComparison.Ordinal);
        int gameRate = ingress.IndexOf("NetworkMessageRateChannel.Game", StringComparison.Ordinal);
        int chatLength = ingress.IndexOf("content.Length > MaxChatPayloadCharacters", StringComparison.Ordinal);
        int chatRate = ingress.IndexOf("NetworkMessageRateChannel.Chat", StringComparison.Ordinal);
        int secondRoute = ingress.LastIndexOf("serverMessageRouter.TryRoute(", StringComparison.Ordinal);
        int gameHandler = ingress.IndexOf("ProcessGameMessage(", secondRoute, StringComparison.Ordinal);
        int chatHandler = ingress.IndexOf("HandleChatMessage(", secondRoute, StringComparison.Ordinal);
        Require(connectionRate >= 0 && firstRoute > connectionRate && firstRoute < playerLookup, "Connection messages must be rate-limited and routed before player lookup.");
        Require(playerLookup >= 0 && gameRate > playerLookup && secondRoute > gameRate && gameHandler > secondRoute, "Gameplay messages must remain player-bound and rate-limited before dispatch.");
        Require(chatLength >= 0 && chatRate > chatLength && secondRoute > chatRate && chatHandler > secondRoute, "Chat size/rate guards must remain before chat dispatch.");
        Require(ingress.Contains("Rejected malformed game message") && ingress.Contains("Rejected malformed chat message"), "Malformed payload exception boundaries must remain in the server.");

        ServerMessageRouter router = new ServerMessageRouter();
        PlayerInfo player = new PlayerInfo { Name = "RouterGuest" };
        int connectionCalls = 0, gameplayCalls = 0, chatCalls = 0;
        Require(router.TryRoute(ServerMessageRouter.ConnectionMessageType, 255, "heartbeat", 7, null,
            (id, subtype, payload) => { Require(id == 7 && subtype == 255 && payload == "heartbeat", "Connection route changed its envelope."); connectionCalls++; }, null, null), "Connection heartbeat route failed.");
        Require(router.TryRoute(ServerMessageRouter.GameplayMessageType, 6, "game-payload", 8, player, null,
            (subtype, payload, authenticatedPlayer, id) => { Require(id == 8 && subtype == 6 && payload == "game-payload" && authenticatedPlayer == player, "Gameplay route changed its envelope or identity."); gameplayCalls++; }, null), "Gameplay route failed.");
        Require(router.TryRoute(ServerMessageRouter.ChatMessageType, 3, "chat-payload", 9, player, null, null,
            (subtype, payload, authenticatedPlayer, id) => { Require(id == 9 && subtype == 3 && payload == "chat-payload" && authenticatedPlayer == player, "Chat route changed its envelope or identity."); chatCalls++; }), "Chat route failed.");
        Require(connectionCalls == 1 && gameplayCalls == 1 && chatCalls == 1, "Each category must invoke exactly one handler.");
        Require(!router.TryRoute(99, 0, "unknown", 7, player, (id, subtype, payload) => connectionCalls++, (subtype, payload, authenticatedPlayer, id) => gameplayCalls++, (subtype, payload, authenticatedPlayer, id) => chatCalls++), "Unknown categories must fail closed.");
        Require(!router.TryRoute(ServerMessageRouter.GameplayMessageType, 0, "no-player", 7, null, null, (subtype, payload, authenticatedPlayer, id) => gameplayCalls++, null), "Gameplay without an authenticated player must fail closed.");
        Require(!router.TryRoute(ServerMessageRouter.ChatMessageType, 0, "no-handler", 7, player, null, null, null), "Chat without a handler must fail closed.");
        Require(connectionCalls == 1 && gameplayCalls == 1 && chatCalls == 1, "Rejected routes must not invoke handlers.");
        Debug.Log("[ServerMessageRouterMigration] PASS: connection/gameplay/chat envelopes route to original handlers; unknown or unauthenticated routes fail closed and ingress guards remain ahead of dispatch.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
