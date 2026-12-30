using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class NetworkMessageRateServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string serverPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string server = File.ReadAllText(serverPath);
        string ingress = File.ReadAllText(Path.Combine(Path.GetDirectoryName(serverPath), "OnlineNetworkServer.Ingress.cs"));
        string gameplay = File.ReadAllText(Path.Combine(Path.GetDirectoryName(serverPath), "OnlineNetworkServer.GameplayMessages.cs"));
        FieldInfo field = typeof(OnlineNetworkServer).GetField("rateLimitService", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(field != null && field.FieldType == typeof(NetworkMessageRateService),
            "OnlineNetworkServer must own exactly one NetworkMessageRateService instance.");
        MethodInfo wrapper = typeof(OnlineNetworkServer).GetMethod("ConsumeMessageRate", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(wrapper != null, "The server compatibility facade must retain ConsumeMessageRate.");
        Require(ingress.Contains("rateLimitService.TryConsume(") && ingress.Contains("Time.unscaledTime"),
            "The server facade must pass Unity unscaled time into the pure rate-limit service.");
        Require(!server.Contains("MessageRateWindow") && !server.Contains("connectionMessageRates") &&
                !server.Contains("gameMessageRates") && !server.Contains("chatMessageRates") &&
                !server.Contains("toolMessageRates") && !server.Contains("itemMessageRates"),
            "Rate-window state must be owned by NetworkMessageRateService, not the server facade.");

        string compactIngress = Regex.Replace(ingress, @"\s+", string.Empty);
        string compactGameplay = Regex.Replace(gameplay, @"\s+", string.Empty);
        Require(compactIngress.Contains("NetworkMessageRateChannel.Connection,clientId,30,10f") &&
                compactIngress.Contains("NetworkMessageRateChannel.Game,clientId,90,1f") &&
                compactIngress.Contains("NetworkMessageRateChannel.Chat,clientId,8,10f"),
            "Connection, gameplay and chat rate thresholds/channels changed.");
        Require(compactGameplay.Contains("NetworkMessageRateChannel.Item,clientId,6,1f") &&
                compactGameplay.Contains("NetworkMessageRateChannel.Tool,clientId,6,1f"),
            "Item or tool rate thresholds/channels changed.");
        Require(server.Contains("rateLimitService.Clear();") && server.Contains("rateLimitService.RemoveClient(clientId);"),
            "Server reset and disconnect paths must clear per-client rate state.");

        NetworkMessageRateService service = new NetworkMessageRateService();
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 7, 2, 10f, 1f), "First connection message should pass.");
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 7, 2, 10f, 1.1f), "Second connection message should pass.");
        Require(!service.TryConsume(NetworkMessageRateChannel.Connection, 7, 2, 10f, 1.2f), "Third message must be rate limited.");
        Require(service.TryConsume(NetworkMessageRateChannel.Game, 7, 1, 10f, 1.2f), "Different channels must have independent windows.");
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 8, 1, 10f, 1.2f), "Different clients must have independent windows.");
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 7, 2, 10f, 11f), "Exact window boundary must refill.");
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 7, 2, 10f, 2f), "Clock rollback must reset the affected window.");
        service.RemoveClient(7);
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 7, 1, 10f, 2.1f), "RemoveClient must clear the connection channel.");
        Require(service.TryConsume(NetworkMessageRateChannel.Game, 7, 1, 10f, 2.1f), "RemoveClient must clear every channel.");
        service.Clear();
        Require(service.TryConsume(NetworkMessageRateChannel.Connection, 8, 1, 10f, 1.3f), "Clear must reset every client window.");

        Debug.Log("[NetworkMessageRateServiceMigration] PASS: five independent channels preserve per-client fixed windows, thresholds, rollback handling and disconnect/reset cleanup.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
