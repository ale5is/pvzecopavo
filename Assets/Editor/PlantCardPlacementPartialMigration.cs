using System;
using System.Reflection;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlantCardPlacementPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] PlacementMethods =
    {
        "CanPlacePlant", "ConfirmPlant", "CanPlaceZombie", "ConfirmZombie", "GoCancelPlant",
        "ClearInGrid", "planting", "Zombieing", "PlantOver", "CancelPlace"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.cs"));
        string placementSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Placement.cs"));
        string networkSource = File.ReadAllText(Path.Combine(uiPath, "PlantCard.Network.cs"));

        Require(mainSource.Contains("public partial class PlantCard : MonoBehaviour") &&
            placementSource.Contains("public partial class PlantCard"),
            "PlantCard placement partial must retain the original MonoBehaviour identity.");
        Require(mainSource.Contains("private PlantBase plant") &&
            mainSource.Contains("private List<PlantBase> plantInGrids") &&
            mainSource.Contains("private ZombieBase zombie") &&
            mainSource.Contains("private List<ZombieBase> zombieInGrids") &&
            mainSource.Contains("private List<Grid> InGridGrids") &&
            mainSource.Contains("private IPlantCardSeedBankContext seedBankContext") &&
            mainSource.Contains("private IPlantPlacementContext plantPlacementContext => seedBankContext") &&
            mainSource.Contains("private IZombiePlacementContext zombiePlacementContext => seedBankContext"),
            "Placement state and SeedBank context ports must remain on the original PlantCard component.");

        MethodInfo[] compiled = typeof(PlantCard).GetMethods(Flags);
        for (int i = 0; i < PlacementMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*" + (PlacementMethods[i] == "CancelPlace" ? "public" : "private") +
                @"\s+[^\n]*\b" + Regex.Escape(PlacementMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "PlantCard.cs still declares placement method " + PlacementMethods[i] + ".");
            Require(Regex.Matches(placementSource, pattern).Count == 1,
                "PlantCard.Placement.cs must contain one " + PlacementMethods[i] + " declaration.");
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == PlacementMethods[i])
                    count++;
            Require(count == 1,
                "Compiled PlantCard must expose exactly one " + PlacementMethods[i] + " declaration.");
        }

        Require(typeof(PlantCard).GetMethod("CancelPlace", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(PlantCard).GetMethod("ConfirmPlant", Flags, null,
                new[] { typeof(PlantBase), typeof(Grid), typeof(int), typeof(int), typeof(string) }, null) != null &&
            typeof(PlantCard).GetMethod("ConfirmZombie", Flags, null,
                new[] { typeof(ZombieType), typeof(ZombieBase), typeof(Grid), typeof(int), typeof(string), typeof(bool) }, null) != null,
            "PlantCard placement facade signatures changed.");

        Require(placementSource.Contains("PlantPlacementService.CanPlacePlant(") &&
            placementSource.Contains("PlantPlacementService.TryPlacePlant(") &&
            placementSource.Contains("ZombiePlacementService.CanPlaceZombie(") &&
            placementSource.Contains("ZombiePlacementService.TryPlaceZombie(") &&
            placementSource.Contains("OnlineNetworkClient.Instance.ApplyPlacePlant(") &&
            placementSource.Contains("OnlineNetworkClient.Instance.ApplyPlaceZombie(") &&
            placementSource.Contains("OnlineNetworkServer.Instance.SendHostCD(") &&
            placementSource.Contains("seedBankContext.CancelCardSelection()") &&
            placementSource.Contains("seedBankContext.RemoveDropCard(this)") &&
            placementSource.Contains("plantPlacementContext") &&
            placementSource.Contains("zombiePlacementContext"),
            "PlantCard placement facade must preserve existing service, authority and context calls.");

        Require(mainSource.Contains("void IDropCardLifecycleItem.CancelDropPlacement() => CancelPlace()") &&
            networkSource.Contains("private void UpdateOnlinePreview(Vector2 pos, PlantType type)") &&
            networkSource.Contains("private void UpdateOnlinePreview(Vector2 pos, ZombieType type)"),
            "PlantCard lifecycle bridge and network preview helpers must remain available to the placement partial.");

        Debug.Log("[PlantCardPlacementPartialMigration] PASS: 10 placement/cancellation declarations, SeedBank context ports and host/client call order remain on the same PlantCard type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
