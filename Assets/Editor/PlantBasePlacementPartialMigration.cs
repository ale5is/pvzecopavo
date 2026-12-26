using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEngine;

public static class PlantBasePlacementPartialMigration
{
    private static readonly string[] PlacementMethods =
    {
        "InitForAll", "SetPlantType", "UpdateForCreate", "InitForAlmanac", "InitForCreate",
        "TryResolveMapForGrid", "InitForPlace", "SpCheckInitPlace", "PlaceOn"
    };

    public static void ValidateCurrentProject()
    {
        string plantsPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/Plants");
        string mainSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.cs"));
        string placementSource = File.ReadAllText(Path.Combine(plantsPath, "PlantBase.Placement.cs"));

        Require(mainSource.Contains("public abstract partial class PlantBase : MonoBehaviour") &&
            placementSource.Contains("public abstract partial class PlantBase"),
            "PlantBase must remain one MonoBehaviour split across partial source files.");

        for (int i = 0; i < PlacementMethods.Length; i++)
        {
            string declarationPattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(PlacementMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, declarationPattern),
                "PlantBase.cs still declares placement method " + PlacementMethods[i] + ".");
            Require(Regex.Matches(placementSource, declarationPattern).Count == 1,
                "PlantBase.Placement.cs must contain exactly one " + PlacementMethods[i] + " declaration.");
        }

        HashSet<string> compiledMethods = new HashSet<string>();
        MethodInfo[] methods = typeof(PlantBase).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
            compiledMethods.Add(methods[i].Name);
        for (int i = 0; i < PlacementMethods.Length; i++)
            Require(compiledMethods.Contains(PlacementMethods[i]),
                "Compiled PlantBase is missing placement method " + PlacementMethods[i] + ".");

        Debug.Log("[PlantBasePlacementPartialMigration] PASS: 9 initialization/placement methods remain on the same compiled PlantBase type.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
