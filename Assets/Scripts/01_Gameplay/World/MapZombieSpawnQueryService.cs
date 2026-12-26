using System.Collections.Generic;

/// <summary>Finds map grids eligible for grave and water zombie spawn commands.</summary>
public static class MapZombieSpawnQueryService
{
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
}
