using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using SocketSave;
using UnityEngine;

public static class PlantCardNetworkPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] NetworkMethods =
    {
        "OnlineSyn", "UpdateOnlinePreview", "DestroyCardSlot"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.cs"));
        string networkSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Network.cs"));

        Require(mainSource.Contains("public partial class PlantCard : MonoBehaviour") &&
            networkSource.Contains("public partial class PlantCard"),
            "PlantCard network partial must retain the original MonoBehaviour identity.");

        MethodInfo[] compiled = typeof(PlantCard).GetMethods(Flags);
        for (int i = 0; i < NetworkMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private)\s+[^\n]*\b" +
                Regex.Escape(NetworkMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "PlantCard.cs still declares network method " + NetworkMethods[i] + ".");
            int expected = NetworkMethods[i] == "UpdateOnlinePreview" ? 2 : 1;
            Require(Regex.Matches(networkSource, pattern).Count == expected,
                "PlantCard.Network.cs must contain " + expected + " declaration(s) of " + NetworkMethods[i] + ".");
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == NetworkMethods[i])
                    count++;
            Require(count == expected,
                "Compiled PlantCard must expose " + expected + " declaration(s) of " + NetworkMethods[i] + ".");
        }

        Require(typeof(PlantCard).GetMethod("OnlineSyn", Flags, null, new[] { typeof(SynItem) }, null) != null &&
            typeof(PlantCard).GetMethod("DestroyCardSlot", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(PlantCard).GetMethod("UpdateOnlinePreview", Flags, null,
                new[] { typeof(Vector2), typeof(PlantType) }, null) != null &&
            typeof(PlantCard).GetMethod("UpdateOnlinePreview", Flags, null,
                new[] { typeof(Vector2), typeof(ZombieType) }, null) != null,
            "PlantCard network/drop lifecycle signatures changed.");

        InterfaceMapping lifecycleMap = typeof(PlantCard).GetInterfaceMap(typeof(IDropCardLifecycleItem));
        string[] lifecycleTargets = { "ApplyDropSynchronization", "DestroyDropCard" };
        for (int i = 0; i < lifecycleTargets.Length; i++)
        {
            bool found = false;
            for (int j = 0; j < lifecycleMap.InterfaceMethods.Length; j++)
            {
                if (lifecycleMap.InterfaceMethods[j].Name != lifecycleTargets[i])
                    continue;
                Require(lifecycleMap.TargetMethods[j] != null &&
                    lifecycleMap.TargetMethods[j].DeclaringType == typeof(PlantCard),
                    "PlantCard drop lifecycle interface target changed for " + lifecycleTargets[i] + ".");
                found = true;
            }
            Require(found, "PlantCard must continue implementing drop lifecycle callback " + lifecycleTargets[i] + ".");
        }

        Require(mainSource.Contains("void IDropCardLifecycleItem.ApplyDropSynchronization(SynItem syn) => OnlineSyn(syn)") &&
            mainSource.Contains("void IDropCardLifecycleItem.DestroyDropCard() => DestroyCardSlot()") &&
            networkSource.Contains("syn.SynCode[0] == 2") &&
            networkSource.Contains("syn.SynCode[0] != 1") &&
            networkSource.Contains("OnlineNetworkClient.Instance.ApplyPlacePreview(") &&
            networkSource.Contains("OnlineNetworkServer.Instance.PlacePreview(") &&
            networkSource.Contains("OnlineNetworkClient.Instance.ApplyZombiePreview(") &&
            networkSource.Contains("OnlineNetworkServer.Instance.ZombiePreview(") &&
            networkSource.Contains("OnlineNetworkServer.Instance.SendSynBag(synItem)"),
            "Network/drop lifecycle partial must preserve existing message codes, host authority and LAN/Relay callsites.");

        Debug.Log("[PlantCardNetworkPartialMigration] PASS: 4 network/drop lifecycle declarations, existing SynItem codes and interface callbacks remain on the same PlantCard type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
