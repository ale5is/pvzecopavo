using System;
using System.Reflection;
using UnityEngine;

public static class OnlineNetworkClientConnectionMessagesPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "ProcessConnection", "ProcessPendingOnlinePlayerInfo", "ClearPendingPlayerInfo"
    };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.ConnectionMessages.cs"));
        string dispatchSource = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.MessageDispatch.cs"));
        const string declaration = "public partial class OnlineNetworkClient : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration), "Connection response handlers must remain on the original OnlineNetworkClient MonoBehaviour.");

        MethodInfo[] methods = typeof(OnlineNetworkClient).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0) continue;
            count++;
            Require(method.IsPrivate && !method.IsStatic && method.ReturnType == typeof(void), method.Name + " must preserve its private instance void signature.");
        }
        Require(count == MethodNames.Length, "All three connection response/pending-player handlers must remain compiled.");
        foreach (string name in MethodNames)
        {
            Require(partial.Contains("private void " + name + "("), name + " must be declared in the connection messages partial.");
            Require(!main.Contains("private void " + name + "("), name + " must not remain declared in the main source file.");
        }

        string dispatch = ExtractMethod(dispatchSource, "private void ProcessMessage(");
        string update = ExtractMethod(main, "private void Update(");
        string connection = ExtractMethod(partial, "private void ProcessConnection(");
        string pending = ExtractMethod(partial, "private void ProcessPendingOnlinePlayerInfo(");
        string clear = ExtractMethod(partial, "private void ClearPendingPlayerInfo(");
        Require(dispatch.Contains("ProcessConnection("), "Type-0 message dispatch must continue to reach ProcessConnection.");
        Require(update.Contains("ProcessPendingOnlinePlayerInfo("), "Deferred player-list delivery must remain on the client Update loop.");
        Require(connection.Contains("ConnectSuccess()") && connection.Contains("ReconnectToken") && connection.Contains("ReConnect.Instance.LoadPlayerList("),
            "Connection responses must preserve connect success, reconnect token rotation and reconnect player-list delivery.");
        Require(pending.Contains("PlayerList.Instance.UpdatePlayerList(") && pending.Contains("BattlePlayerList.Instance.UpdatePlayerList(") && pending.Contains("ClearPendingPlayerInfo()"),
            "Pending online player data must still be delivered independently to both player lists before clearing.");
        foreach (string field in new[] { "pendingOnlinePlayerInfo = null", "hasPendingOnlinePlayerInfo = false", "pendingPlayerListDone = false", "pendingBattlePlayerListDone = false" })
            Require(clear.Contains(field), "Pending connection state cleanup lost " + field + ".");

        Debug.Log("[OnlineNetworkClientConnectionMessagesPartialMigration] PASS: three connection response/player-list handlers moved to a partial; type-0 dispatch, deferred Update delivery, reconnect and both player lists remain intact.");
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
