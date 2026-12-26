using System;
using System.IO;
using System.Reflection;
using SocketSave;
using UnityEngine;

public static class SkyManagerSunPartialMigration
{
    public static void ValidateCurrentProject()
    {
        string mainPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/SkyManager.cs"));
        string sunPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/SkyManager.Suns.cs"));
        string mainSource = File.ReadAllText(mainPath);
        string sunSource = File.ReadAllText(sunPath);

        Require(mainSource.Contains("public partial class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState"),
            "SkyManager must remain the single MonoBehaviour type across partial source files.");
        Require(mainSource.Contains("private readonly List<Sun> sunList = new List<Sun>();") &&
            mainSource.Contains("private int onlineSunId;"),
            "Sun collection and online ID state must remain owned by the primary SkyManager component.");
        Require(!sunSource.Contains(": MonoBehaviour"),
            "The sun partial must not introduce another Unity component type.");

        RequireMethod(sunSource, "public void RemoveSun(Sun sun)", "RemoveSun", typeof(Sun));
        RequireMethod(sunSource, "public Sun GetARandomSun(\n        MapBase map)", "GetARandomSun", typeof(MapBase));
        RequireMethod(sunSource, "public void CollectAllSun()", "CollectAllSun");
        RequireMethod(sunSource, "public void OnlineCollectSun(\n        ClickedSun sun,", "OnlineCollectSun", typeof(ClickedSun), typeof(string));
        RequireMethod(sunSource, "public void ClientSpawnSun(\n        SunSpawn spawn)", "ClientSpawnSun", typeof(SunSpawn));
        RequireMethod(sunSource, "public void CreateSkySun(\n        Vector2 SpawnPos,", "CreateSkySun", typeof(Vector2), typeof(float), typeof(SunType));
        RequireMethod(sunSource, "public void CreatePlantSun(\n        Vector2 pos,", "CreatePlantSun", typeof(Vector2), typeof(float), typeof(SunType), typeof(string));

        Debug.Log("[SkyManagerSunPartialMigration] PASS: seven sun lifecycle APIs remain on the same SkyManager component and state owner.");
    }

    private static void RequireMethod(string source, string signature, string methodName, params Type[] parameterTypes)
    {
        Require(source.Contains(signature), "Sun partial is missing source signature: " + methodName);
        MethodInfo method = typeof(SkyManager).GetMethod(methodName,
            BindingFlags.Instance | BindingFlags.Public, null, parameterTypes, null);
        Require(method != null, "SkyManager compiled API is missing after partial extraction: " + methodName);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
