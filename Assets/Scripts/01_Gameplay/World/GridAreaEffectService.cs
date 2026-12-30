using System.Collections.Generic;
using UnityEngine;

/// <summary>Applies light, heat and cover counters to rectangular regions of a map.</summary>
public static class GridAreaEffectService
{
    public static void ApplyLight(MapBase map, Vector2Int center, int radiusX, int radiusY, bool add, bool excludeCorners, int level = 1)
    {
        if (map == null || map.GridList == null)
            return;

        Vector2Int min = center - new Vector2Int(radiusX, radiusY);
        int width = 2 * radiusX + 1;
        int height = 2 * radiusY + 1;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (!IsInArea(grid, min, width, height, excludeCorners))
                continue;

            if (add)
                grid.LightNum += level;
            else
                grid.LightNum -= level;
        }
    }

    public static void ApplyHeat(MapBase map, Vector2Int center, int radiusX, int radiusY, bool add)
    {
        if (map == null || map.GridList == null)
            return;

        Vector2Int min = center - new Vector2Int(radiusX, radiusY);
        int width = 2 * radiusX + 1;
        int height = 2 * radiusY + 1;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid == null || !IsInside(grid.Point, min, width, height))
                continue;

            if (add)
                grid.HotNum++;
            else
                grid.HotNum--;
        }
    }

    public static void ApplyCover(MapBase map, Vector2Int center, int radiusX, int radiusY, bool add, bool excludeCorners)
    {
        if (map == null || map.GridList == null)
            return;

        Vector2Int min = center - new Vector2Int(radiusX, radiusY);
        int width = 2 * radiusX + 1;
        int height = 2 * radiusY + 1;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (!IsInArea(grid, min, width, height, excludeCorners))
                continue;

            if (add)
                grid.CoverNum++;
            else
                grid.CoverNum--;
        }
    }

    private static bool IsInArea(Grid grid, Vector2Int min, int width, int height, bool excludeCorners)
    {
        if (grid == null || !IsInside(grid.Point, min, width, height))
            return false;

        if (!excludeCorners)
            return true;

        int maxX = min.x + width - 1;
        int maxY = min.y + height - 1;
        Vector2Int point = grid.Point;
        return !((point.x == min.x || point.x == maxX) &&
            (point.y == min.y || point.y == maxY));
    }

    private static bool IsInside(Vector2Int point, Vector2Int min, int width, int height)
    {
        return point.x >= min.x && point.x < min.x + width &&
            point.y >= min.y && point.y < min.y + height;
    }
}
