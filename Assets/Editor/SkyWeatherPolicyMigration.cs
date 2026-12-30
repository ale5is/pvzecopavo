using System;
using System.IO;
using UnityEngine;

public static class SkyWeatherPolicyMigration
{
    public static void ValidateCurrentProject()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/SkyManager.cs"));
        string source = File.ReadAllText(path) + "\n" + File.ReadAllText(
            Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/SkyManager.Weather.cs")) + "\n" + File.ReadAllText(
            Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/SkyManager.Time.cs"));
        Require(source.Contains("SkyWeatherPolicy.GetTemperatureContribution(RainScale, SnowScale, HailScale)"),
            "SkyManager.GetWeatherTempt must delegate to SkyWeatherPolicy.");
        Require(source.Contains("SkyWeatherPolicy.GetShadowCount(GetIsDay(), RainScale, grid.isShadow)"),
            "SkyManager.GetShadowNum must delegate to SkyWeatherPolicy after its null guard.");
        Require(source.Contains("return SkyWeatherPolicy.IsDay(time);"),
            "SkyManager.GetIsDay(int) must delegate to SkyWeatherPolicy.");

        Require(SkyWeatherPolicy.GetTemperatureContribution(3, 8, 10) == -3,
            "Rain must retain priority over snow and hail.");
        Require(SkyWeatherPolicy.GetTemperatureContribution(0, 8, 10) == -18,
            "Snow contribution must retain its additional -10 offset and priority over hail.");
        Require(SkyWeatherPolicy.GetTemperatureContribution(0, 0, 9) == -4,
            "Hail contribution must retain integer division by two.");
        Require(SkyWeatherPolicy.GetTemperatureContribution(0, 0, 0) == 0,
            "Clear weather must contribute zero temperature.");
        Require(SkyWeatherPolicy.GetTemperatureContribution(-1, -1, -1) == 0,
            "Non-positive weather scales must not contribute temperature.");

        Require(!SkyWeatherPolicy.IsDay(360) && SkyWeatherPolicy.IsDay(361) &&
            SkyWeatherPolicy.IsDay(1109) && !SkyWeatherPolicy.IsDay(1110),
            "Daytime must retain strict bounds (360, 1110).");

        Require(SkyWeatherPolicy.GetShadowCount(true, 6, false) == 1,
            "Daytime without heavy rain or grid shadow must retain base shadow count.");
        Require(SkyWeatherPolicy.GetShadowCount(true, 7, false) == 2,
            "Rain scale greater than six must add one shadow.");
        Require(SkyWeatherPolicy.GetShadowCount(false, 0, false) == 3,
            "Night must add two shadows.");
        Require(SkyWeatherPolicy.GetShadowCount(false, 7, true) == 6,
            "Night, heavy rain and shadow grid must add five to the base count.");

        Debug.Log("[SkyWeatherPolicyMigration] PASS: weather priority, integer contribution, strict day bounds and shadow-count rules.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
