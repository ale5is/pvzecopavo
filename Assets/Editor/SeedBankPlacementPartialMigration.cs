using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SeedBankPlacementPartialMigration
{
    private static readonly string[] PlacementMethods =
    {
        "LikeColumnPlace", "CheckPlant", "PlantConfirm", "SetGridInfo",
        "CheckZombie", "ZombieConfirm", "ReplacePlant", "TryReplacePlant"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.cs"));
        string placementSource = File.ReadAllText(Path.Combine(uiPath, "SeedBank.Placement.cs"));

        Require(mainSource.Contains("public partial class SeedBank : MonoBehaviour") &&
            placementSource.Contains("public partial class SeedBank"),
            "SeedBank placement partial must retain the existing MonoBehaviour identity.");

        MethodInfo[] methods = typeof(SeedBank).GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < PlacementMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*public\s+[^\n]*\b" +
                Regex.Escape(PlacementMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SeedBank.cs still declares placement method " + PlacementMethods[i] + ".");
            Require(Regex.Matches(placementSource, pattern).Count == 1,
                "SeedBank.Placement.cs must contain one " + PlacementMethods[i] + " declaration.");

            int compiledCount = 0;
            for (int j = 0; j < methods.Length; j++)
                if (methods[j].Name == PlacementMethods[i])
                    compiledCount++;
            Require(compiledCount == 1,
                "Compiled SeedBank must expose exactly one " + PlacementMethods[i] + " method.");
        }

        Require(placementSource.Contains("PlantPlacementService.TryPlacePlant(") &&
            placementSource.Contains("ZombiePlacementService.TryPlaceZombie(") &&
            placementSource.Contains("PlantPlacementService.TryReplacePlant(") &&
            placementSource.Contains("IPlantPlacementContext.AdvanceOrder()") &&
            placementSource.Contains("IZombiePlacementContext.ResolveZombieCost("),
            "Placement partial must preserve the existing plant/zombie placement services and context bridges.");

        Require(placementSource.Contains("public enum PlantReplaceResult") &&
            placementSource.Contains("OldPlantRemoved"),
            "Plant replacement result compatibility contract is missing.");

        Debug.Log("[SeedBankPlacementPartialMigration] PASS: placement facade, context bridges and replacement result remain on the same compiled SeedBank type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
