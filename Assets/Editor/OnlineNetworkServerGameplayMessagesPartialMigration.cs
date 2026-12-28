using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class OnlineNetworkServerGameplayMessagesPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "ProcessGameMessage",
        "TryResolveServerPlacementGrid",
        "PlacePlant",
        "PlaceZombie",
        "IsFinitePosition",
        "ReversePvP",
        "ApplyTool",
        "ChangeMap",
        "SelectCard",
        "SelectPrepare",
        "HandleChatMessage",
    };

    private static readonly string[] StaticMethodNames =
    {
        "TryResolveServerPlacementGrid",
        "IsFinitePosition",
    };

    public static void ValidateCurrentProject()
    {
        string serverPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string serverSource = File.ReadAllText(serverPath);
        string partialPath = Path.Combine(Path.GetDirectoryName(serverPath), "OnlineNetworkServer.GameplayMessages.cs");
        string partialSource = File.ReadAllText(partialPath);
        const string declaration = "public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands";
        Require(serverSource.Contains(declaration) && partialSource.Contains(declaration),
            "Gameplay message handlers must remain on the original OnlineNetworkServer NetworkBehaviour partial.");

        MethodInfo[] compiledMethods = typeof(OnlineNetworkServer).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        int compiledCount = 0;
        foreach (MethodInfo method in compiledMethods)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0)
                continue;
            compiledCount++;
            bool expectedStatic = Array.IndexOf(StaticMethodNames, method.Name) >= 0;
            Require(method.IsPrivate && method.IsStatic == expectedStatic,
                method.Name + " must retain its original private/static component signature.");
        }
        Require(compiledCount == MethodNames.Length,
            "The compiled OnlineNetworkServer must preserve all 11 private gameplay message handlers.");

        foreach (string methodName in MethodNames)
        {
            string pattern = @"(?m)^\s*private\s+(?:static\s+)?[\w<>,\[\]?]+\s+" + Regex.Escape(methodName) + @"\s*\(";
            Require(Regex.IsMatch(partialSource, pattern), methodName + " must have one declaration in the gameplay partial.");
            Require(!Regex.IsMatch(serverSource, pattern), methodName + " must not remain declared in the main server source.");
        }

        Debug.Log("[OnlineNetworkServerGameplayMessagesPartialMigration] PASS: all 11 private authoritative gameplay message handlers remain on the original compiled OnlineNetworkServer component.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
