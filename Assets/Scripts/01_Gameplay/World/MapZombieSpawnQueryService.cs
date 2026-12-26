using System.Collections.Generic;
using UnityEngine;

/// <summary>Finds map grids eligible for grave and water zombie spawn commands.</summary>
public static class MapZombieSpawnQueryService
{
    public struct SpawnRequest
    {
        public readonly Grid Grid;
        public readonly ZombieType ZombieType;

        public SpawnRequest(Grid grid, ZombieType zombieType)
        {
            Grid = grid;
            ZombieType = zombieType;
        }
    }

    public static IEnumerable<Grid> GetGraveStoneSpawnGrids(IList<MapBase> maps)
    {
        if (maps == null)
            yield break;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            for (int j = 0; j < map.GridList.Count; j++)
            {
                Grid grid = map.GridList[j];
                if (grid != null && grid.HaveGraveStone)
                    yield return grid;
            }
        }
    }

    public static List<Grid> GetWaterSpawnCandidates(MapBase map)
    {
        List<Grid> candidates = new List<Grid>();
        if (map == null || map.GridList == null)
            return candidates;

        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid != null && grid.isNoIceWater && grid.Point.x > 3)
                candidates.Add(grid);
        }

        return candidates;
    }

    public static IEnumerable<SpawnRequest> GetGraveStoneSpawnRequests(
        IList<MapBase> maps,
        IList<ZombieType> zombieTypes)
    {
        if (zombieTypes == null || zombieTypes.Count == 0)
            yield break;

        foreach (Grid grid in GetGraveStoneSpawnGrids(maps))
        {
            ZombieType zombieType = zombieTypes[Random.Range(0, zombieTypes.Count)];
            yield return new SpawnRequest(grid, zombieType);
        }
    }

    public static IEnumerable<SpawnRequest> GetWaterSpawnRequests(
        IList<MapBase> maps,
        int spawnCountPerMap,
        IList<ZombieType> zombieTypes)
    {
        if (maps == null || zombieTypes == null || zombieTypes.Count == 0)
            yield break;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            // Keep one candidate snapshot per map, as the original MapManager loop did.
            List<Grid> candidates = GetWaterSpawnCandidates(map);
            for (int k = 0; k < spawnCountPerMap && candidates.Count > 0; k++)
            {
                ZombieType zombieType = zombieTypes[Random.Range(0, zombieTypes.Count)];
                Grid grid = candidates[Random.Range(0, candidates.Count)];
                // Lazy yield preserves interleaving with ZombieManager.OutGround and its RNG use.
                yield return new SpawnRequest(grid, zombieType);
            }
        }
    }
}
