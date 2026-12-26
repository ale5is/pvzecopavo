using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Finds valid, ordered grids for host and client portal placement.</summary>
public static class PortalGridQueryService
{
    public static List<Grid> GetAvailableHostGrids(IList<MapBase> maps)
    {
        List<Grid> candidates = new List<Grid>();
        if (maps == null)
            return candidates;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            for (int j = 0; j < map.GridList.Count; j++)
            {
                Grid grid = map.GridList[j];
                if (grid != null && grid.Point.x >= 3 && !grid.isWaterGrid)
                    candidates.Add(grid);
            }
        }

        return candidates;
    }

    public static IEnumerable<Grid> GetUniqueClientGrids(
        IList<Vector2> positions,
        Func<Vector2, Grid> resolveGrid)
    {
        if (positions == null || resolveGrid == null)
            yield break;

        HashSet<Grid> occupiedGrids = new HashSet<Grid>();
        for (int i = 0; i < positions.Count; i++)
        {
            Vector2 position = positions[i];
            if (float.IsNaN(position.x) || float.IsInfinity(position.x) ||
                float.IsNaN(position.y) || float.IsInfinity(position.y))
                continue;

            Grid grid = resolveGrid(position);
            if (grid == null || grid.isWaterGrid || !occupiedGrids.Add(grid))
                continue;

            yield return grid;
        }
    }
}
