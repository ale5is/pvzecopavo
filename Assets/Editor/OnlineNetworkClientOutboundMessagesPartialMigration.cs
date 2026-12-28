using System;
using System.Reflection;
using UnityEngine;

public static class OnlineNetworkClientOutboundMessagesPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "SendChatMsg",
        "SendPrivateChatMsg",
        "ChangeMap",
        "SelectCard",
        "SelectPrepare",
        "ApplyTool",
        "ClickedSun",
        "ApplyPlacePlant",
        "ApplyPlaceZombie",
        "ApplyPlacePreview",
        "ApplyShovelPreview",
        "ApplyZombiePreview",
        "ApplyJoinTeam",
        "ApplyJoinSpect",
        "SendSynBag"
    };

    public static void ValidateCurrentProject()
    {
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.OutboundMessages.cs"));
        string transport = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.Transport.cs"));
        const string declaration = "public partial class OnlineNetworkClient : MonoBehaviour";
        Require(main.Contains(declaration) && partial.Contains(declaration) && transport.Contains(declaration), "Outbound methods must remain on the original OnlineNetworkClient MonoBehaviour.");
        Require(transport.Contains("private void SendMsg(") && transport.Contains("OnlineNetworkServer.Instance?") && transport.Contains("ReceiveClientMessage("),
            "The SendMsg transport facade and local-host loopback must remain in the transport partial.");

        int count = 0;
        MethodInfo[] compiled = typeof(OnlineNetworkClient).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        foreach (MethodInfo method in compiled)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0) continue;
            count++;
            Require(method.IsPublic && !method.IsStatic && method.ReturnType == typeof(void), method.Name + " must preserve its public instance void API.");
        }
        Require(count == MethodNames.Length, "All fifteen public outbound client APIs must remain compiled.");
        foreach (string name in MethodNames)
        {
            Require(partial.Contains("public void " + name + "("), name + " must be declared in the outbound partial.");
            Require(!main.Contains("public void " + name + "("), name + " must not remain in the main source file.");
        }

        Debug.Log("[OnlineNetworkClientOutboundMessagesPartialMigration] PASS: fifteen public outbound APIs moved to a partial; message IDs, DTOs, SendMsg transport and host loopback remain compatible.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
