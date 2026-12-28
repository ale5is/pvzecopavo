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
        string managerSource = MapManagerSource.Read(managerPath);
        string servicePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapZombieSpawnQueryService.cs"));
        string serviceSource = File.ReadAllText(servicePath);
        Require(serviceSource.Contains("List<Grid> candidates = GetWaterSpawnCandidates(map);"),
            "Water-spawn request planning must retain one candidate snapshot per map.");
        Require(managerSource.Contains("GetGraveStoneSpawnRequests(") && managerSource.Contains("level.GraveZombie)"),
            "MapManager grave-spawn selection no longer delegates to MapZombieSpawnQueryService.");
        Require(managerSource.Contains("GetWaterSpawnRequests(") && managerSource.Contains("level.WaterZombieNum, level.WaterZombie)"),
            "MapManager water-spawn selection no longer delegates to MapZombieSpawnQueryService.");
        Require(managerSource.Contains("zombieManager.OutGround("),
            "MapManager must retain ownership of the authoritative zombie spawn operation.");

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
            Grid waterCandidateSecond = new Grid(new Vector2Int(5, 1), new Vector2(5f, -1f)) { isWaterGrid = true };
            Grid waterTooFarLeft = new Grid(new Vector2Int(3, 1), new Vector2(3f, -1f)) { isWaterGrid = true };
            Grid frozenWater = new Grid(new Vector2Int(6, 2), new Vector2(6f, -2f)) { isWaterGrid = true, IsIce = true };
            Grid land = new Grid(new Vector2Int(7, 3), new Vector2(7f, -3f));
            secondMap.GridList.AddRange(new[] { waterCandidate, waterCandidateSecond, waterTooFarLeft, frozenWater, land });

            List<Grid> waterCandidates = MapZombieSpawnQueryService.GetWaterSpawnCandidates(secondMap);
            Require(waterCandidates.Count == 2 && waterCandidates[0] == waterCandidate && waterCandidates[1] == waterCandidateSecond &&
                MapZombieSpawnQueryService.GetWaterSpawnCandidates(null).Count == 0,
                "Water-zombie query changed no-ice-water or x>3 filtering.");

            UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
            try
            {
                List<ZombieType> graveTypes = new List<ZombieType> { ZombieType.NormalZombie, ZombieType.ConeZombie };
                List<ZombieType> waterTypes = new List<ZombieType> { ZombieType.BucketZombie, ZombieType.DoorZombie };
                const int seed = 47321;

                List<MapZombieSpawnQueryService.SpawnRequest> expectedGraveRequests =
                    new List<MapZombieSpawnQueryService.SpawnRequest>();
                UnityEngine.Random.InitState(seed);
                for (int i = 0; i < graveCandidates.Count; i++)
                {
                    ZombieType type = graveTypes[UnityEngine.Random.Range(0, graveTypes.Count)];
                    expectedGraveRequests.Add(new MapZombieSpawnQueryService.SpawnRequest(graveCandidates[i], type));
                    UnityEngine.Random.Range(0, 1000); // Simulate Random use inside OutGround between yields.
                }

                UnityEngine.Random.InitState(seed);
                using (IEnumerator<MapZombieSpawnQueryService.SpawnRequest> iterator =
                    MapZombieSpawnQueryService.GetGraveStoneSpawnRequests(
                        new List<MapBase> { firstMap, secondMap }, graveTypes).GetEnumerator())
                {
                    for (int i = 0; i < expectedGraveRequests.Count; i++)
                    {
                        Require(iterator.MoveNext() && iterator.Current.Grid == expectedGraveRequests[i].Grid &&
                            iterator.Current.ZombieType == expectedGraveRequests[i].ZombieType,
                            "Grave spawn requests changed selection order or eager/lazy RNG interleaving.");
                        UnityEngine.Random.Range(0, 1000);
                    }
                    Require(!iterator.MoveNext(), "Grave spawn request count changed.");
                }

                List<MapZombieSpawnQueryService.SpawnRequest> expectedWaterRequests =
                    new List<MapZombieSpawnQueryService.SpawnRequest>();
                UnityEngine.Random.InitState(seed);
                List<MapBase> maps = new List<MapBase> { firstMap, null, secondMap };
                for (int i = 0; i < maps.Count; i++)
                {
                    MapBase map = maps[i];
                    if (map == null || map.GridList == null)
                        continue;
                    List<Grid> candidates = MapZombieSpawnQueryService.GetWaterSpawnCandidates(map);
                    for (int k = 0; k < 2 && candidates.Count > 0; k++)
                    {
                        ZombieType type = waterTypes[UnityEngine.Random.Range(0, waterTypes.Count)];
                        Grid grid = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                        expectedWaterRequests.Add(new MapZombieSpawnQueryService.SpawnRequest(grid, type));
                        UnityEngine.Random.Range(0, 1000); // Simulate Random use inside OutGround between yields.
                    }
                }

                UnityEngine.Random.InitState(seed);
                using (IEnumerator<MapZombieSpawnQueryService.SpawnRequest> iterator =
                    MapZombieSpawnQueryService.GetWaterSpawnRequests(maps, 2, waterTypes).GetEnumerator())
                {
                    for (int i = 0; i < expectedWaterRequests.Count; i++)
                    {
                        Require(iterator.MoveNext() && iterator.Current.Grid == expectedWaterRequests[i].Grid &&
                            iterator.Current.ZombieType == expectedWaterRequests[i].ZombieType,
                            "Water spawn requests changed per-map candidate snapshots, order or RNG interleaving.");
                        UnityEngine.Random.Range(0, 1000);
                    }
                    Require(!iterator.MoveNext(), "Water spawn request count changed.");
                }
                Require(new List<MapZombieSpawnQueryService.SpawnRequest>(
                    MapZombieSpawnQueryService.GetWaterSpawnRequests(maps, -1, waterTypes)).Count == 0,
                    "Non-positive water spawn counts should not produce requests.");
            }
            finally
            {
                UnityEngine.Random.state = previousRandomState;
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(firstMapObject);
            UnityEngine.Object.DestroyImmediate(secondMapObject);
        }

        Debug.Log("[MapZombieSpawnQueryServiceMigration] PASS: grave/water filters, request order, lazy RNG interleaving and null handling.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
