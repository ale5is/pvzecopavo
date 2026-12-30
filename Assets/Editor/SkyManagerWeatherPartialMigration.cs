using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using SocketSave;
using UnityEngine;

public static class SkyManagerWeatherPartialMigration
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly string[] WeatherMethods =
    {
        "TryGetCurrentTemperature", "UpdateWeatherReport", "RefreshGlobalEffects", "OnFocusedMapChanged",
        "RefreshPerformanceWeatherParticles", "GetWeatherTempt", "SetRainScale", "ChangeRain",
        "SetSnowScale", "ChangeSnow", "SetHailScale", "ChangeHail", "ClientSynWeather",
        "ClearAllWeather", "PlayWeather", "GetShadowNum"
    };

    public static void ValidateCurrentProject()
    {
        string worldPath = Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World");
        string mainSource = File.ReadAllText(Path.Combine(worldPath, "SkyManager.cs"));
        string weatherSource = File.ReadAllText(Path.Combine(worldPath, "SkyManager.Weather.cs"));

        Require(mainSource.Contains("public partial class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState") &&
            weatherSource.Contains("public partial class SkyManager"),
            "SkyManager weather partial must retain the original MonoBehaviour and interface identity.");
        Require(mainSource.Contains("private int rainScale") &&
            mainSource.Contains("private int snowScale") &&
            mainSource.Contains("private int hailScale") &&
            mainSource.Contains("private ISkyWeatherAudioCommands WeatherAudio => AudioManager.Instance") &&
            mainSource.Contains("private IWeatherPresentation WeatherPresentation => WeatherPresentationRegistry.Current") &&
            mainSource.Contains("WeatherStateRegistry.Register(this)") &&
            mainSource.Contains("WeatherStateRegistry.Unregister(this)"),
            "Weather state, audio/presentation ports and registry lifetime must remain on the original SkyManager component.");

        MethodInfo[] compiled = typeof(SkyManager).GetMethods(Flags);
        for (int i = 0; i < WeatherMethods.Length; i++)
        {
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(WeatherMethods[i]) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SkyManager.cs still declares weather method " + WeatherMethods[i] + ".");
            Require(Regex.Matches(weatherSource, pattern).Count == 1,
                "SkyManager.Weather.cs must contain one " + WeatherMethods[i] + " declaration.");
            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == WeatherMethods[i])
                    count++;
            Require(count == 1,
                "Compiled SkyManager must expose exactly one " + WeatherMethods[i] + " declaration.");
        }

        Require(typeof(SkyManager).GetMethod("TryGetCurrentTemperature", Flags, null,
            new[] { typeof(float).MakeByRefType() }, null) != null &&
            typeof(SkyManager).GetMethod("GetWeatherTempt", Flags, null, Type.EmptyTypes, null) != null &&
            typeof(SkyManager).GetMethod("ClientSynWeather", Flags, null, new[] { typeof(WeatherChange) }, null) != null &&
            typeof(SkyManager).GetMethod("ClearAllWeather", Flags, null, new[] { typeof(bool), typeof(bool) }, null) != null &&
            typeof(SkyManager).GetMethod("PlayWeather", Flags, null, new[] { typeof(FutureWeather) }, null) != null &&
            typeof(SkyManager).GetMethod("GetShadowNum", Flags, null, new[] { typeof(Grid) }, null) != null,
            "SkyManager weather/network public API signatures changed.");

        InterfaceMapping weatherMap = typeof(SkyManager).GetInterfaceMap(typeof(IWeatherStateProvider));
        InterfaceMapping focusMap = typeof(SkyManager).GetInterfaceMap(typeof(IMapFocusWorldState));
        Require(HasTarget(weatherMap, "TryGetCurrentTemperature") && HasTarget(focusMap, "OnFocusedMapChanged"),
            "SkyManager weather provider or map-focus interface mapping changed.");

        Require(weatherSource.Contains("SkyWeatherPolicy.GetTemperatureContribution(RainScale, SnowScale, HailScale)") &&
            weatherSource.Contains("SkyWeatherPolicy.GetShadowCount(GetIsDay(), RainScale, grid.isShadow)") &&
            weatherSource.Contains("WeatherAudio.SetRainVolume(") &&
            weatherSource.Contains("WeatherAudio.SetHailVolume(") &&
            weatherSource.Contains("WeatherChange weatherChange") &&
            weatherSource.Contains("WeatherChange bag") &&
            weatherSource.Contains("RainChangeCoroutine =") &&
            weatherSource.Contains("ChangeRain(scale)") &&
            weatherSource.Contains("SnowChangeCoroutine =") &&
            weatherSource.Contains("ChangeSnow(") &&
            weatherSource.Contains("HailChangeCoroutine =") &&
            weatherSource.Contains("ChangeHail(num)") &&
            weatherSource.Contains("WeatherPresentation?.UpdateWeatherReport()"),
            "Weather partial must preserve weather policy, particle transitions, audio ports and network payload construction.");

        Debug.Log("[SkyManagerWeatherPartialMigration] PASS: 16 weather/network declarations, provider interfaces and existing weather policy/audio calls remain on the same SkyManager type.");
    }

    private static bool HasTarget(InterfaceMapping map, string methodName)
    {
        for (int i = 0; i < map.InterfaceMethods.Length; i++)
        {
            if (map.InterfaceMethods[i].Name == methodName)
                return map.TargetMethods[i] != null && map.TargetMethods[i].DeclaringType == typeof(SkyManager);
        }
        return false;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
