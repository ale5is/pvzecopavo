using System;
using System.Reflection;
using System.IO;
using UnityEngine;

public static class OnlineNetworkServerIngressPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "HandleClientMessage",
        "ConsumeMessageRate",
        "HandleConnectionMessage",
        "ValidatePlayer"
    };

    public static void ValidateCurrentProject()
    {
        string serverPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string serverSource = File.ReadAllText(serverPath);
        string ingressPath = Path.Combine(Path.GetDirectoryName(serverPath), "OnlineNetworkServer.Ingress.cs");
        string ingressSource = File.ReadAllText(ingressPath);
        const string declaration = "public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands";
        Require(serverSource.Contains(declaration) && ingressSource.Contains(declaration),
            "Ingress handlers must remain on the original OnlineNetworkServer NetworkBehaviour partial.");
        MethodInfo[] compiled = typeof(OnlineNetworkServer).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        foreach (string name in MethodNames)
        {
            string pattern = @"(?m)^\s*private\s+[\w<>,\[\]?]+\s+" + RegexEscape(name) + @"\s*\(";
            Require(System.Text.RegularExpressions.Regex.IsMatch(ingressSource, pattern), name + " must be declared in the ingress partial.");
            Require(!System.Text.RegularExpressions.Regex.IsMatch(serverSource, pattern), name + " must not remain in the main server source.");
            bool found = false;
            foreach (MethodInfo method in compiled)
                if (method.Name == name && !method.IsStatic) found = true;
            Require(found, name + " must remain a private compiled instance method on OnlineNetworkServer.");
        }
        Debug.Log("[OnlineNetworkServerIngressPartialMigration] PASS: all four ingress, rate-limit and player-authentication handlers remain on the original compiled server component.");
    }

    private static string RegexEscape(string value)
    {
        return System.Text.RegularExpressions.Regex.Escape(value);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
