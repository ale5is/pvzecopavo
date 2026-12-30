using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class OnlineNetworkServerAuthoritativePlacementPartialMigration
{
    private static readonly string[] MethodNames = { "TryResolveServerPlacementGrid", "PlacePlant", "PlaceZombie" };
    private static readonly string[] StaticMethodNames = { "TryResolveServerPlacementGrid" };

    public static void ValidateCurrentProject()
    {
        string serverPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string directory = Path.GetDirectoryName(serverPath);
        string server = File.ReadAllText(serverPath);
        string gameplay = File.ReadAllText(Path.Combine(directory, "OnlineNetworkServer.GameplayMessages.cs"));
        string placementPath = Path.Combine(directory, "OnlineNetworkServer.AuthoritativePlacement.cs");
        string placement = File.ReadAllText(placementPath);
        string narrowContext = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/IOnlinePlacementContext.cs")));
        string networkContext = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ISeedBankNetworkContext.cs")));
        string seedBank = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/05_UI/SeedBank.cs")));
        string seedBankPlacement = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/05_UI/SeedBank.Placement.cs")));

        const string declaration = "public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands";
        Require(server.Contains(declaration) && placement.Contains(declaration), "Authoritative placement handlers must remain on the original OnlineNetworkServer component.");
        FieldInfo field = typeof(OnlineNetworkServer).GetField("placementContext", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(field != null && field.IsNotSerialized && field.FieldType == typeof(IOnlinePlacementContext), "Server placement context must remain nonserialized and narrowly typed.");
        Require(typeof(IOnlinePlacementContext).IsAssignableFrom(typeof(ISeedBankNetworkContext)) && typeof(ISeedBankNetworkContext).IsAssignableFrom(typeof(SeedBank)),
            "SeedBank network context must provide the narrow authoritative placement capability.");

        MethodInfo[] compiled = typeof(OnlineNetworkServer).GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        int compiledCount = 0;
        foreach (MethodInfo method in compiled)
        {
            if (Array.IndexOf(MethodNames, method.Name) < 0) continue;
            compiledCount++;
            bool expectedStatic = Array.IndexOf(StaticMethodNames, method.Name) >= 0;
            Require(method.IsPrivate && method.IsStatic == expectedStatic, method.Name + " must retain its original private/static signature.");
        }
        Require(compiledCount == MethodNames.Length, "The compiled server must retain all three authoritative placement helpers.");
        foreach (string name in MethodNames)
        {
            string pattern = @"(?m)^\s*private\s+(?:static\s+)?[\w<>,\[\]?]+\s+" + Regex.Escape(name) + @"\s*\(";
            Require(Regex.IsMatch(placement, pattern), name + " must be declared in the authoritative placement partial.");
            Require(!Regex.IsMatch(gameplay, pattern) && !Regex.IsMatch(server, pattern), name + " must not remain in the gameplay/main source files.");
        }

        string plant = ExtractMethod(placement, "private void PlacePlant(");
        string zombie = ExtractMethod(placement, "private void PlaceZombie(");
        Require(plant.Contains("PlantPlacementService.CanPlacePlant(") && plant.Contains("PlantPlacementService.TryPlacePlant("),
            "Server plant placement must call the existing authoritative PlantPlacementService directly.");
        Require(zombie.Contains("ZombiePlacementService.CanPlaceZombie(") && zombie.Contains("ZombiePlacementService.TryPlaceZombie("),
            "Server zombie placement must call the existing authoritative ZombiePlacementService directly.");
        Require(plant.Contains("placementContext.ResolvePlantCost(") && plant.Contains("placementContext.PlaceLikeColumn("),
            "Plant placement must use the narrow cost/order and card-column context.");
        Require(zombie.Contains("placementContext.PlaceLikeColumn("), "Zombie placement must use the narrow card-column context.");
        Require(!plant.Contains("seedBankNetworkContext") && !zombie.Contains("seedBankNetworkContext"),
            "Authoritative placement handlers must not depend on the broad SeedBank network/UI interface.");
        string tool = ExtractMethod(gameplay, "private void ApplyTool(");
        Require(gameplay.Contains("PlacePlant(") && gameplay.Contains("PlaceZombie(") &&
                plant.Contains("TryResolveServerPlacementGrid(") && zombie.Contains("TryResolveServerPlacementGrid("),
            "Gameplay dispatch must continue using the extracted authoritative placement handlers and grid resolver.");
        Require(tool.Contains("ReversePvP(") && tool.Contains("GetGridByWorldPos("),
            "Tool actions must retain their existing authoritative map-coordinate resolution.");
        Require(narrowContext.Contains("IPlantPlacementContext, IZombiePlacementContext") && narrowContext.Contains("PlaceLikeColumn("),
            "IOnlinePlacementContext must expose only placement cost/order and card-column capabilities.");
        Require(networkContext.Contains(": IOnlinePlacementContext"), "ISeedBankNetworkContext must inherit the narrow placement context.");
        Require(seedBank.Contains("IOnlinePlacementContext.PlaceLikeColumn"), "SeedBank must implement the narrow placement capability.");
        Require(seedBankPlacement.Contains("PlantPlacementService.CanPlacePlant(") && seedBankPlacement.Contains("PlantPlacementService.TryPlacePlant(") &&
                seedBankPlacement.Contains("ZombiePlacementService.CanPlaceZombie(") && seedBankPlacement.Contains("ZombiePlacementService.TryPlaceZombie("),
            "Existing local placement must continue using the same authoritative gameplay services.");
        Require(server.Contains("placementContext = context") && server.Contains("placementContext = null"),
            "The narrow placement context must follow SeedBank bind/unbind lifecycle.");

        Debug.Log("[OnlineNetworkServerAuthoritativePlacementPartialMigration] PASS: plant/zombie handlers use existing placement services through the narrow context and remain on the original server component.");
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
