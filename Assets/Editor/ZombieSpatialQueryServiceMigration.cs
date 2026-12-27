using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ZombieSpatialQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.cs"));
        string managerSpatialPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.SpatialQueries.cs"));
        string servicePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieSpatialQueryService.cs"));
        string managerSource = File.ReadAllText(managerPath);
        string managerSpatialSource = File.ReadAllText(managerSpatialPath);
        string serviceSource = File.ReadAllText(servicePath);
        string managerFacadeSource = managerSource + managerSpatialSource;

        Require(managerSource.Contains("public partial class ZombieManager : MonoBehaviour") &&
            managerSpatialSource.Contains("public partial class ZombieManager"),
            "ZombieManager must retain one MonoBehaviour identity across its partial source files.");

        string[] facadeCalls =
        {
            "ZombieSpatialQueryService.GetLastZombieByLine(",
            "ZombieSpatialQueryService.GetZombieByLineMinDistance(",
            "ZombieSpatialQueryService.GetZombieByLineMinDisCanNoCollGet(",
            "ZombieSpatialQueryService.GetZombieByLineMinDisNoDir(",
            "ZombieSpatialQueryService.GetZombiesByLine(",
            "ZombieSpatialQueryService.GetZombies(",
            "ZombieSpatialQueryService.GetAllZombies("
        };
        for (int i = 0; i < facadeCalls.Length; i++)
            Require(managerFacadeSource.Contains(facadeCalls[i]), "ZombieManager is missing spatial-query facade: " + facadeCalls[i]);

        string[] partialMethods =
        {
            "GetLastZombieByLine", "GetZombieByLineMinDistance", "GetZombieByLineMinDisCanNoCollGet",
            "GetZombieByLineMinDisNoDir", "GetZombiesByLine", "GetZombies", "GetAllZombies"
        };
        for (int i = 0; i < partialMethods.Length; i++)
        {
            int expectedDeclarations = partialMethods[i] == "GetZombiesByLine" ? 3 : 1;
            int declarations = Regex.Matches(managerSpatialSource,
                @"(?m)^\s*public\s+[^\n]*\b" + Regex.Escape(partialMethods[i]) + @"\s*\(").Count;
            Require(declarations == expectedDeclarations,
                "ZombieManager.SpatialQueries.cs must contain " + expectedDeclarations + " " + partialMethods[i] + " declarations.");
        }

        Require(managerSource.Contains("private List<ZombieBase> zombies = new List<ZombieBase>();") &&
            managerSource.Contains("private List<ZombieBase> hypnoZombies = new List<ZombieBase>();"),
            "ZombieManager must retain ownership of both active and hypnotized zombie collections.");
        Require(!serviceSource.Contains("ZombieManager.Instance") && !serviceSource.Contains("MapManager.Instance"),
            "ZombieSpatialQueryService must not resolve global manager singletons.");

        Require(typeof(ZombieManager).GetMethod("GetLastZombieByLine") != null &&
            typeof(ZombieManager).GetMethod("GetZombieByLineMinDistance") != null &&
            typeof(ZombieManager).GetMethod("GetZombieByLineMinDisNoDir") != null,
            "ZombieManager public spatial-query API changed during extraction.");
        MethodInfo[] compiledMethods = typeof(ZombieManager).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Require(compiledMethods.Count(method => method.Name == "GetZombiesByLine") == 3 &&
            compiledMethods.Count(method => method.Name == "GetAllZombies") == 2,
            "ZombieManager compiled spatial-query overloads changed during extraction.");

        List<ZombieBase> zombies = new List<ZombieBase>();
        List<ZombieBase> hypnoZombies = new List<ZombieBase>();
        Require(ZombieSpatialQueryService.GetLastZombieByLine(zombies, hypnoZombies, 0, Vector3.zero, null, false, false) == null,
            "Empty line query should return no last zombie.");
        Require(ZombieSpatialQueryService.GetZombieByLineMinDistance(zombies, hypnoZombies, 0, Vector3.zero, null, false, false, true) == null,
            "Empty minimum-distance query should return no zombie.");
        Require(ZombieSpatialQueryService.GetZombieByLineMinDisCanNoCollGet(zombies, hypnoZombies, 0, Vector3.zero, null, false, false) == null,
            "Empty no-collision minimum-distance query should return no zombie.");
        Require(ZombieSpatialQueryService.GetZombieByLineMinDisNoDir(zombies, hypnoZombies, 0, Vector3.zero, null, false, true) == null,
            "Empty directionless query should return no zombie.");
        Require(ZombieSpatialQueryService.GetZombies(zombies, hypnoZombies, Vector2.zero, null, 0f, false, false).Count == 0,
            "Non-positive-radius query should return an empty result.");
        Require(ZombieSpatialQueryService.GetAllZombies(zombies, hypnoZombies, Vector2.zero, null, false, false).Count == 0,
            "Empty all-zombies query should return an empty result.");

        Debug.Log("[ZombieSpatialQueryServiceMigration] PASS: manager facades, collection ownership, singleton-free query service and empty-boundary fixtures.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
