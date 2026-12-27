using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using SocketSave;
using UnityEngine;

public static class SkyManagerWorldSystemsPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] TimeMethods =
    {
        "StartTime", "StopTime", "TimeAdd", "DirectSetTime", "GetIsDay"
    };
    private static readonly string[] WindMethods =
    {
        "SetWindScale", "UpdateWind", "SetWindToward", "WindScaleReSet",
        "AffectWind", "WaitLightning", "NormalLightningLight", "ClientLightningThis"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "SkyManager.cs"));
        string timeSource = File.ReadAllText(Path.Combine(worldPath, "SkyManager.Time.cs"));
        string windSource = File.ReadAllText(Path.Combine(worldPath, "SkyManager.Wind.cs"));

        Require(mainSource.Contains("public partial class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState") &&
            timeSource.Contains("public partial class SkyManager") &&
            windSource.Contains("public partial class SkyManager"),
            "SkyManager time/wind partials must retain the original component identity.");
        Require(mainSource.Contains("private Coroutine TimeCoroutine") &&
            mainSource.Contains("private int windScale") &&
            mainSource.Contains("private int time") &&
            mainSource.Contains("public int WindScale") &&
            mainSource.Contains("public Lightning lightning") &&
            mainSource.Contains("private GameObject NormalLightning"),
            "Time, wind and lightning state must remain owned by the original SkyManager component.");

        MethodInfo[] compiled = typeof(SkyManager).GetMethods(Flags);
        ValidateMethods(mainSource, timeSource, compiled, TimeMethods, 6, "time");
        ValidateMethods(mainSource, windSource, compiled, WindMethods, 8, "wind");

        Require(typeof(SkyManager).GetMethod("StartTime", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(SkyManager).GetMethod("StopTime", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(SkyManager).GetMethod("TimeAdd", Flags, null, Type.EmptyTypes, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(SkyManager).GetMethod("DirectSetTime", Flags, null, new[] { typeof(int), typeof(bool) }, null) != null &&
            typeof(SkyManager).GetMethod("GetIsDay", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(SkyManager).GetMethod("GetIsDay", Flags, null, new[] { typeof(int) }, null) != null,
            "SkyManager time API signatures changed.");

        Require(typeof(SkyManager).GetMethod("SetWindScale", Flags, null, new[] { typeof(int) }, null) != null &&
            typeof(SkyManager).GetMethod("SetWindToward", Flags, null, new[] { typeof(bool), typeof(bool) }, null) != null &&
            typeof(SkyManager).GetMethod("AffectWind", Flags, null, new[] { typeof(bool), typeof(int) }, null) != null &&
            typeof(SkyManager).GetMethod("WaitLightning", Flags, null, Type.EmptyTypes, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(SkyManager).GetMethod("NormalLightningLight", Flags, null, Type.EmptyTypes, null)?.ReturnType == typeof(IEnumerator) &&
            typeof(SkyManager).GetMethod("ClientLightningThis", Flags, null, new[] { typeof(Grid) }, null) != null,
            "SkyManager wind/lightning API signatures changed.");

        Require(timeSource.Contains("lvManager.PassTime++") &&
            timeSource.Contains("lvManager.LvTotalTime--") &&
            timeSource.Contains("NetworkCommands.SendTimeCmd(timeCmd)") &&
            timeSource.Contains("timeCmd.time =") &&
            timeSource.Contains("10000 + num") &&
            timeSource.Contains("GlobalLightContextRegistry.Current?.InitIntensity()") &&
            timeSource.Contains("SkyWeatherPolicy.IsDay(time)"),
            "Time partial must preserve level clock accounting, host time payloads and global-light refresh.");

        Require(windSource.Contains("weatherChange.type =") &&
            windSource.Contains("WeatherType.Wind") &&
            windSource.Contains("NetworkCommands.SendWeatherCmd(") &&
            windSource.Contains("WeatherAudio?.SetWindVolume(") &&
            windSource.Contains("WeatherAudio?.PlayEFAudio(") &&
            windSource.Contains("gameManager.isClient") &&
            windSource.Contains("lightningPresentation.LightGrid(") &&
            windSource.Contains("new WaitForSeconds(0.8f)") &&
            windSource.Contains("new WaitForSeconds(0.6f)"),
            "Wind/lightning partial must preserve host/client authority, WeatherChange payloads, audio and flash timing.");

        Debug.Log("[SkyManagerWorldSystemsPartialMigration] PASS: 14 time/wind declarations, host/client payloads and lightning presentation remain on the same SkyManager type.");
    }

    private static void ValidateMethods(
        string mainSource,
        string partialSource,
        MethodInfo[] compiled,
        string[] methodNames,
        int expectedDeclarations,
        string groupName)
    {
        int total = 0;
        for (int i = 0; i < methodNames.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(methodNames[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SkyManager.cs still declares " + groupName + " method " + methodNames[i] + ".");
            int declarations = Regex.Matches(partialSource, pattern).Count;
            int compiledCount = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == methodNames[i])
                    compiledCount++;
            Require(declarations == compiledCount && declarations > 0,
                "SkyManager " + groupName + " partial declaration count changed for " + methodNames[i] + ".");
            total += declarations;
        }

        Require(total == expectedDeclarations,
            "SkyManager " + groupName + " partial expected " + expectedDeclarations + " declarations, found " + total + ".");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
