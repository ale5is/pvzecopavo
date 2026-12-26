using System;
using System.IO;
using UnityEngine;

public static class MapTemperaturePolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string mapBasePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapBase.cs"));
        string mapBaseSource = File.ReadAllText(mapBasePath);
        Require(mapBaseSource.Contains("MapTemperaturePolicy.MoveTowardsTarget(CurrTempt, targetTempt)"),
            "MapBase temperature coroutine no longer delegates current-temperature movement.");
        Require(mapBaseSource.Contains("MapTemperaturePolicy.AdvanceFade(CurrTempt, FadeTempt)"),
            "MapBase temperature coroutine no longer delegates fade progression.");
        Require(mapBaseSource.Contains("MapTemperaturePolicy.CalculateTargets(") &&
            !mapBaseSource.Contains("private float CalculateTemperature("),
            "MapBase should retain state ownership but not duplicate the extracted temperature formulas.");

        RequireClose(MapTemperaturePolicy.CalculateContribution(5f, true), 5f, "small fade contribution");
        RequireClose(MapTemperaturePolicy.CalculateContribution(5f, false), 2.5f, "small entity contribution");
        RequireClose(MapTemperaturePolicy.CalculateContribution(15f, true), 12.5f, "mid fade contribution");
        RequireClose(MapTemperaturePolicy.CalculateContribution(15f, false), 15f, "mid entity contribution");
        RequireClose(MapTemperaturePolicy.CalculateContribution(25f, true), 16f, "high fade contribution");
        RequireClose(MapTemperaturePolicy.CalculateContribution(-35f, false), -17f, "negative capped contribution");

        MapTemperaturePolicy.Targets normal = MapTemperaturePolicy.CalculateTargets(10f, 20f, 0f);
        RequireClose(normal.Manmade, 25f, "normal manmade target");
        RequireClose(normal.Target, 25f, "normal target");
        MapTemperaturePolicy.Targets high = MapTemperaturePolicy.CalculateTargets(40f, 40f, 0f);
        RequireClose(high.Manmade, 34f, "high manmade target");
        RequireClose(high.Target, 2.4f, "high target adjustment");
        MapTemperaturePolicy.Targets low = MapTemperaturePolicy.CalculateTargets(-40f, -40f, 0f);
        RequireClose(low.Manmade, -34f, "low manmade target");
        RequireClose(low.Target, -2.4f, "low target adjustment");

        RequireClose(MapTemperaturePolicy.MoveTowardsTarget(0f, 0f), 0f, "unchanged temperature");
        RequireClose(MapTemperaturePolicy.MoveTowardsTarget(0f, 0.1f), 0.1f, "small-difference snap");
        RequireClose(MapTemperaturePolicy.MoveTowardsTarget(0f, 1f), 0.1f, "minimum positive step");
        RequireClose(MapTemperaturePolicy.MoveTowardsTarget(0f, -1f), -0.1f, "minimum negative step");
        RequireClose(MapTemperaturePolicy.MoveTowardsTarget(0f, 3f), 0.15f, "normal positive step");

        RequireClose(MapTemperaturePolicy.AdvanceFade(0f, 10f), 9f, "positive fade step");
        RequireClose(MapTemperaturePolicy.AdvanceFade(0f, -10f), -9f, "negative fade step");
        RequireClose(MapTemperaturePolicy.AdvanceFade(50f, 10f), 9.8f, "positive fade minimum clamp");
        RequireClose(MapTemperaturePolicy.AdvanceFade(-50f, -10f), -9.8f, "negative fade minimum clamp");

        Debug.Log("[MapTemperaturePolicyMigration] PASS: contribution curves, target clamps, current-temperature steps and fade progression.");
    }

    private static void RequireClose(float actual, float expected, string contract)
    {
        if (float.IsNaN(actual) || Mathf.Abs(actual - expected) > 0.0001f)
            throw new InvalidOperationException(contract + " changed: expected " + expected + ", got " + actual + ".");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
