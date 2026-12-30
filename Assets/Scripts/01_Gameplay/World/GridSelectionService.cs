using System.Collections.Generic;
using UnityEngine;

/// <summary>Directional and random grid selection over the active map collection.</summary>
public static class GridSelectionService
{
    public static Grid GetFarthestGrid(MapBase map, Vector2 worldPosition, bool getLeft, int line)
    {
        if (map == null || map.GridList == null)
            return null;

        float extremeX = getLeft ? float.MaxValue : float.MinValue;
        Grid result = null;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid == null || grid.Point.y != line || grid.Point.x < 0)
                continue;

            if (getLeft)
            {
                if (grid.Position.x < extremeX)
                {
                    extremeX = grid.Position.x;
                    result = grid;
                }
            }
            else if (grid.Position.x > extremeX)
            {
                extremeX = grid.Position.x;
                result = grid;
            }
        }
        return result;
    }

    public static Grid GetRandomGrid(List<MapBase> maps)
    {
        if (maps == null)
            return null;

        List<MapBase> validMaps = new List<MapBase>();
        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            for (int j = 0; j < map.GridList.Count; j++)
            {
                if (map.GridList[j] != null)
                {
                    validMaps.Add(map);
                    break;
                }
            }
        }
        if (validMaps.Count == 0)
            return null;

        MapBase selectedMap = validMaps[Random.Range(0, validMaps.Count)];
        List<Grid> validGrids = new List<Grid>();
        for (int i = 0; i < selectedMap.GridList.Count; i++)
        {
            if (selectedMap.GridList[i] != null)
                validGrids.Add(selectedMap.GridList[i]);
        }
        return validGrids.Count > 0 ? validGrids[Random.Range(0, validGrids.Count)] : null;
    }

    public static Grid GetRandomNoWaterGrid(List<MapBase> maps, int outLine)
    {
        List<Grid> candidates = new List<Grid>();
        if (maps == null)
            return null;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            for (int j = 0; j < map.GridList.Count; j++)
            {
                Grid grid = map.GridList[j];
                if (grid != null && grid.Point.x >= outLine && !grid.isWaterGrid)
                    candidates.Add(grid);
            }
        }
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }
}
