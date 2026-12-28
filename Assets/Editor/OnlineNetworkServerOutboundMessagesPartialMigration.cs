using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class OnlineNetworkServerOutboundMessagesPartialMigration
{
    private static readonly string[] MethodNames =
    {
        "SendFailConnectMsg",
        "SendHostCD",
        "SendChatMsg",
        "SendPrivateChatMsg",
        "KickPlayer",
        "LoadLv",
        "SendAddCard",
        "StartRunLv",
        "BigWaveComing",
        "UpdateSunNum",
        "SendSynBag",
        "ChangeMap",
        "SelectCard",
        "SelectPrepare",
        "GameOver",
        "SynTeamList",
        "SynPvPMode",
        "SynSpectList",
        "SynFlagMeter",
        "SynTimeTable",
        "SpawnSun",
        "ClickedSun",
        "SpawnPlant",
        "PlacePreview",
        "ZombiePreview",
        "ShovelPreview",
        "SpawnZombie",
        "SpawnGraveStone",
        "SpawnPuddle",
        "SpawnPortal",
        "SpawnVase",
        "SpawnDropCard",
        "SpawnMelt",
        "SpawnFallHail",
        "SpawnLightning",
        "SendShovelAnim",
        "SendGridState",
        "SendWeatherCmd",
        "SendTimeCmd",
        "SendMapSyn",
        "SendSynBooty",
        "SendAcvmentGet",
        "SendCommandBag",
    };

    public static void ValidateCurrentProject()
    {
        string serverPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string serverSource = File.ReadAllText(serverPath);
        string outboundPath = Path.Combine(Path.GetDirectoryName(serverPath), "OnlineNetworkServer.OutboundMessages.cs");
        string outboundSource = File.ReadAllText(outboundPath);
        const string declaration = "public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands";
        Require(serverSource.Contains(declaration) && outboundSource.Contains(declaration),
            "Outbound message methods must remain on the original OnlineNetworkServer NetworkBehaviour partial.");

        MethodInfo[] compiledMethods = typeof(OnlineNetworkServer).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        int compiledCount = 0;
        foreach (MethodInfo method in compiledMethods)
        {
            if (Array.IndexOf(MethodNames, method.Name) >= 0)
                compiledCount++;
        }
        Require(compiledCount == MethodNames.Length,
            "The compiled OnlineNetworkServer must preserve all 43 public outbound message methods.");

        foreach (string methodName in MethodNames)
        {
            string pattern = @"(?m)^\s*public\s+[\w<>,\[\]?]+\s+" + Regex.Escape(methodName) + @"\s*\(";
            Require(Regex.IsMatch(outboundSource, pattern), methodName + " must have one declaration in the outbound partial.");
            Require(!Regex.IsMatch(serverSource, pattern), methodName + " must not remain declared in the main server source.");
            bool foundCompiled = false;
            foreach (MethodInfo method in compiledMethods)
                if (method.Name == methodName)
                    foundCompiled = true;
            Require(foundCompiled, methodName + " is missing from the compiled OnlineNetworkServer component.");
        }

        Debug.Log("[OnlineNetworkServerOutboundMessagesPartialMigration] PASS: all 43 public outbound message methods remain on the original compiled OnlineNetworkServer component.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
