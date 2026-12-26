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

    public static Grid GetUpperGrid(MapBase map, Grid grid)
    {
        if (grid == null || grid.Point.y == 0)
            return null;

        return FindGridByCoordinates(map, grid.Point.x, grid.Point.y - 1);
    }

    public static Grid GetNextGrid(MapBase map, Grid grid, bool isRight)
    {
        if (grid == null || map == null || map.GridList == null)
            return null;

        List<Grid> grids = map.GridList;
        int index = grids.IndexOf(grid);
        int offset = isRight ? 1 : -1;
        int nextIndex = index + offset;
        if (nextIndex < grids.Count && nextIndex >= 0 &&
            grids[nextIndex] != null && grids[nextIndex].Point.y == grid.Point.y)
            return grids[nextIndex];

        return null;
    }

    public static List<Grid> GetAroundGrid(MapBase map, Grid grid, int radius)
    {
        List<Grid> result = new List<Grid>();
        if (grid == null || map == null || map.GridList == null)
            return result;

        Vector2 min = grid.Point - new Vector2Int(radius, radius);
        int size = 2 * radius + 1;
        List<Vector2> coordinates = new List<Vector2>();
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
                coordinates.Add(min + new Vector2Int(x, y));
        }

        List<Grid> grids = map.GridList;
        for (int i = 0; i < grids.Count; i++)
        {
            Grid candidate = grids[i];
            if (candidate != null && coordinates.Contains(candidate.Point))
            {
                result.Add(candidate);
                coordinates.Remove(candidate.Point);
            }
        }

        return result;
    }

    public static List<Grid> GetLineGrids(MapBase map, int line)
    {
        List<Grid> result = new List<Grid>();
        if (map == null || map.GridList == null)
            return result;

        List<Grid> grids = map.GridList;
        for (int i = 0; i < grids.Count; i++)
        {
            Grid grid = grids[i];
            if (grid != null && grid.Point.y == line)
                result.Add(grid);
        }

        return result;
    }

    public static IEnumerable<Grid> GetGridsAtX(IList<MapBase> maps, int x)
    {
        if (maps == null)
            yield break;

        for (int mapIndex = 0; mapIndex < maps.Count; mapIndex++)
        {
            MapBase map = maps[mapIndex];
            if (map == null || map.GridList == null)
                continue;

            List<Grid> grids = map.GridList;
            for (int gridIndex = 0; gridIndex < grids.Count; gridIndex++)
            {
                Grid grid = grids[gridIndex];
                if (grid != null && grid.Point.x == x)
                    yield return grid;
            }
        }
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
