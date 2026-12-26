using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GridSpatialQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = File.ReadAllText(managerPath);
        Require(managerSource.Contains("GridSpatialQueryService.FindNearestGrid(map, worldPos);"), "MapManager nearest-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.FindNearestGridOnLine(map, worldPos, line);"), "MapManager line-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.FindGridByCoordinates(map, x, y);"), "MapManager coordinate-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetColumnGrids(map, x);"), "MapManager column-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetLineY(currMap, line);"), "MapManager line-height facade no longer delegates to GridSpatialQueryService.");

        GameObject mapObject = new GameObject("GridSpatialQuery-Map");
        try
        {
            FrontYard map = mapObject.AddComponent<FrontYard>();
            Grid first = new Grid(new Vector2Int(0, 0), new Vector2(0f, 0f));
            Grid second = new Grid(new Vector2Int(1, 0), new Vector2(1f, 0f));
            Grid third = new Grid(new Vector2Int(0, 1), new Vector2(0f, 1f));
            Grid fourth = new Grid(new Vector2Int(1, 1), new Vector2(1f, 1f));
            map.GridList.AddRange(new[] { first, second, third, fourth });

            Require(GridSpatialQueryService.FindNearestGrid(map, new Vector2(0.8f, 0.2f)) == second &&
                GridSpatialQueryService.FindNearestGridOnLine(map, new Vector2(0.9f, 0.9f), 1) == fourth &&
                GridSpatialQueryService.FindGridByCoordinates(map, 0, 1) == third,
                "Nearest, line-constrained or coordinate grid selection changed.");
            List<Grid> column = GridSpatialQueryService.GetColumnGrids(map, 0.8f);
            Require(column.Count == 2 && column[0] == second && column[1] == fourth,
                "Column-grid selection changed nearest-column or row ordering.");
            Require(GridSpatialQueryService.GetLineY(map, 1) == 1f &&
                GridSpatialQueryService.GetLineY(map, -1) == 0f &&
                GridSpatialQueryService.GetLineY(map, map.MapGridNum.y) == 0f,
                "Line-height lookup changed valid/invalid line behavior.");
            Require(GridSpatialQueryService.FindNearestGrid(null, Vector2.zero) == null &&
                GridSpatialQueryService.FindNearestGridOnLine(null, Vector2.zero, 0) == null &&
                GridSpatialQueryService.FindGridByCoordinates(null, 0, 0) == null &&
                GridSpatialQueryService.GetColumnGrids(null, 0f).Count == 0 &&
                GridSpatialQueryService.GetLineY(null, 0) == 0f,
                "Grid spatial queries no longer handle a missing map.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
        }

        Debug.Log("[GridSpatialQueryServiceMigration] PASS: nearest, line, coordinate, column and line-height queries.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
