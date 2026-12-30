using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class MapManagerZombieSpawningPartialMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = File.ReadAllText(managerPath);
        string combinedSource = MapManagerSource.Read(managerPath);
        string spawningPath = Path.Combine(Path.GetDirectoryName(managerPath), "MapManager.ZombieSpawning.cs");
        string spawningSource = File.ReadAllText(spawningPath);

        Require(managerSource.Contains("public partial class MapManager : MonoBehaviour") &&
            spawningSource.Contains("public partial class MapManager : MonoBehaviour"),
            "Zombie spawn orchestration must remain on the original MapManager partial MonoBehaviour.");
        Require(!managerSource.Contains("public void AllGraveOutZombie()") &&
            !managerSource.Contains("public void AllMapWaterOutZombie()"),
            "Zombie spawn facade methods must have one source declaration in the dedicated partial.");
        Require(combinedSource.Contains("public void AllGraveOutZombie()") &&
            combinedSource.Contains("public void AllMapWaterOutZombie()") &&
            spawningSource.Contains("public void AllGraveOutZombie()") &&
            spawningSource.Contains("MapZombieSpawnQueryService.GetGraveStoneSpawnRequests(mapList, level.GraveZombie)") &&
            spawningSource.Contains("public void AllMapWaterOutZombie()") &&
            spawningSource.Contains("MapZombieSpawnQueryService.GetWaterSpawnRequests(mapList, level.WaterZombieNum, level.WaterZombie)"),
            "MapManager zombie spawn facade methods must preserve their query-service handoffs.");

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Require(typeof(MapManager).GetMethod("AllGraveOutZombie", flags, null, Type.EmptyTypes, null) != null &&
            typeof(MapManager).GetMethod("AllMapWaterOutZombie", flags, null, Type.EmptyTypes, null) != null,
            "The compiled MapManager component must preserve both public zombie spawn facade methods.");

        Debug.Log("[MapManagerZombieSpawningPartialMigration] PASS: grave and water zombie spawn facades remain on the original compiled MapManager component.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
