using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class MapZombieSpawnQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = File.ReadAllText(managerPath);
        Require(managerSource.Contains("foreach (Grid grid in MapZombieSpawnQueryService.GetGraveStoneSpawnGrids(mapList))"),
            "MapManager grave-spawn query no longer delegates to MapZombieSpawnQueryService.");
        Require(managerSource.Contains("MapZombieSpawnQueryService.GetWaterSpawnCandidates(map);"),
            "MapManager water-spawn query no longer delegates to MapZombieSpawnQueryService.");

        GameObject firstMapObject = new GameObject("MapZombieSpawnQuery-FirstMap");
        GameObject secondMapObject = new GameObject("MapZombieSpawnQuery-SecondMap");
        try
        {
            FrontYard firstMap = firstMapObject.AddComponent<FrontYard>();
            FrontYard secondMap = secondMapObject.AddComponent<FrontYard>();
            Grid graveGridA = new Grid(new Vector2Int(0, 0), Vector2.zero);
            Grid graveGridB = new Grid(new Vector2Int(1, 0), Vector2.right);
            Grid nonGraveGrid = new Grid(new Vector2Int(2, 0), Vector2.right * 2f);
            FieldInfo graveField = typeof(Grid).GetField("haveGraveStone", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(graveField != null, "Grid grave-state backing field was not found.");
            graveField.SetValue(graveGridA, true);
            graveField.SetValue(graveGridB, true);
            firstMap.GridList.AddRange(new Grid[] { null, graveGridA, nonGraveGrid });
            secondMap.GridList.Add(graveGridB);

            List<Grid> graveCandidates = new List<Grid>(MapZombieSpawnQueryService.GetGraveStoneSpawnGrids(
                new List<MapBase> { null, firstMap, secondMap }));
            Require(graveCandidates.Count == 2 && graveCandidates[0] == graveGridA && graveCandidates[1] == graveGridB,
                "Grave-spawn query changed map/grid ordering or null filtering.");
            Require(new List<Grid>(MapZombieSpawnQueryService.GetGraveStoneSpawnGrids(null)).Count == 0,
                "Grave-spawn query should return an empty list for missing maps.");

            Grid waterCandidate = new Grid(new Vector2Int(4, 0), new Vector2(4f, 0f)) { isWaterGrid = true };
            Grid waterTooFarLeft = new Grid(new Vector2Int(3, 1), new Vector2(3f, -1f)) { isWaterGrid = true };
            Grid frozenWater = new Grid(new Vector2Int(5, 2), new Vector2(5f, -2f)) { isWaterGrid = true, IsIce = true };
            Grid land = new Grid(new Vector2Int(6, 3), new Vector2(6f, -3f));
            secondMap.GridList.AddRange(new[] { waterCandidate, waterTooFarLeft, frozenWater, land });

            List<Grid> waterCandidates = MapZombieSpawnQueryService.GetWaterSpawnCandidates(secondMap);
            Require(waterCandidates.Count == 1 && waterCandidates[0] == waterCandidate &&
                MapZombieSpawnQueryService.GetWaterSpawnCandidates(null).Count == 0,
                "Water-zombie query changed no-ice-water or x>3 filtering.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(firstMapObject);
            UnityEngine.Object.DestroyImmediate(secondMapObject);
        }

        Debug.Log("[MapZombieSpawnQueryServiceMigration] PASS: grave-grid order and no-ice-water spawn filtering.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
