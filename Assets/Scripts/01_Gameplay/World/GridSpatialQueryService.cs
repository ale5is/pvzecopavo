using System.Collections.Generic;
using UnityEngine;

/// <summary>Grid-list lookup and spatial selection rules independent from MapManager scene state.</summary>
public static class GridSpatialQueryService
{
    public static Grid FindNearestGrid(MapBase map, Vector2 worldPosition)
    {
        if (map == null || map.GridList == null)
            return null;

        List<Grid> grids = map.GridList;
        float minSqrDistance = 99999f * 99999f;
        Grid result = null;
        for (int i = 0; i < grids.Count; i++)
        {
            Grid grid = grids[i];
            if (grid == null)
                continue;

            float sqrDistance = (worldPosition - grid.Position).sqrMagnitude;
            if (sqrDistance < minSqrDistance)
            {
                minSqrDistance = sqrDistance;
                result = grid;
            }
        }

        return result;
    }

    public static Grid FindNearestGridOnLine(MapBase map, Vector2 worldPosition, int line)
    {
        if (map == null || map.GridList == null)
            return null;

        List<Grid> grids = map.GridList;
        float minDistance = float.MaxValue;
        Grid result = null;
        for (int i = 0; i < grids.Count; i++)
        {
            Grid grid = grids[i];
            if (grid == null || grid.Point.y != line)
                continue;

            float distance = Mathf.Abs(worldPosition.x - grid.Position.x);
            if (distance < minDistance)
            {
                minDistance = distance;
                result = grid;
            }
        }

        return result;
    }

    public static Grid FindGridByCoordinates(MapBase map, int x, int y)
    {
        if (map == null || map.GridList == null)
            return null;

        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid != null && grid.Point.x == x && grid.Point.y == y)
                return grid;
        }

        return null;
    }

    public static List<Grid> GetColumnGrids(MapBase map, float worldX)
    {
        List<Grid> column = new List<Grid>();
        if (map == null || map.GridList == null || map.GridList.Count == 0)
            return column;

        Grid referenceGrid = null;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            if (map.GridList[i] != null)
            {
                referenceGrid = map.GridList[i];
                break;
            }
        }
        if (referenceGrid == null)
            return column;

        Grid nearestGrid = FindNearestGrid(map, new Vector2(worldX, referenceGrid.Position.y));
        if (nearestGrid == null)
            return column;

        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid != null && grid.Point.x == nearestGrid.Point.x)
                column.Add(grid);
        }

        return column;
    }

    public static float GetLineY(MapBase map, int line)
    {
        if (map == null || line < 0 || line >= map.MapGridNum.y || map.GridList == null)
            return 0f;

        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid != null && grid.Point.y == line)
                return grid.Position.y;
        }

        return 0f;
    }
}
