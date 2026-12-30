using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GridSpatialQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("GridSpatialQueryService.FindNearestGrid(map, worldPos);"), "MapManager nearest-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.FindNearestGridOnLine(map, worldPos, line);"), "MapManager line-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.FindGridByCoordinates(map, x, y);"), "MapManager coordinate-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetColumnGrids(map, x);"), "MapManager column-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetLineY(currMap, line);"), "MapManager line-height facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetUpperGrid(GetCurrMap(grid.Position), grid);"), "MapManager upper-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetNextGrid(GetCurrMap(grid.Position), grid, isRight);"), "MapManager next-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetAroundGrid(GetCurrMap(grid.Position), grid, radius);"), "MapManager around-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetLineGrids(GetCurrMap(pos), lineNum);"), "MapManager line-grid facade no longer delegates to GridSpatialQueryService.");
        Require(managerSource.Contains("GridSpatialQueryService.GetGridsAtX(mapList, 0)"), "MapManager IZombie brain spawn query no longer delegates to GridSpatialQueryService.");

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
            Require(GridSpatialQueryService.GetUpperGrid(map, fourth) == second &&
                GridSpatialQueryService.GetUpperGrid(map, first) == null &&
                GridSpatialQueryService.GetNextGrid(map, first, true) == second &&
                GridSpatialQueryService.GetNextGrid(map, second, false) == first &&
                GridSpatialQueryService.GetNextGrid(map, second, true) == null,
                "Adjacent-grid queries changed vertical/horizontal neighbor selection.");
            List<Grid> around = GridSpatialQueryService.GetAroundGrid(map, second, 1);
            Require(around.Count == 4 && around[0] == first && around[1] == second &&
                around[2] == third && around[3] == fourth &&
                GridSpatialQueryService.GetAroundGrid(map, second, 0).Count == 1 &&
                GridSpatialQueryService.GetAroundGrid(map, second, -1).Count == 0,
                "Around-grid query changed square bounds or map-list ordering.");
            List<Grid> line = GridSpatialQueryService.GetLineGrids(map, 1);
            Require(line.Count == 2 && line[0] == third && line[1] == fourth,
                "Line-grid query changed row filtering or ordering.");
            List<Grid> zeroColumn = new List<Grid>(GridSpatialQueryService.GetGridsAtX(
                new List<MapBase> { null, map }, 0));
            Require(zeroColumn.Count == 2 && zeroColumn[0] == first && zeroColumn[1] == third &&
                new List<Grid>(GridSpatialQueryService.GetGridsAtX(null, 0)).Count == 0,
                "Cross-map column enumeration changed map/grid order or null handling.");
            Require(GridSpatialQueryService.FindNearestGrid(null, Vector2.zero) == null &&
                GridSpatialQueryService.FindNearestGridOnLine(null, Vector2.zero, 0) == null &&
                GridSpatialQueryService.FindGridByCoordinates(null, 0, 0) == null &&
                GridSpatialQueryService.GetColumnGrids(null, 0f).Count == 0 &&
                GridSpatialQueryService.GetLineY(null, 0) == 0f &&
                GridSpatialQueryService.GetUpperGrid(null, fourth) == null &&
                GridSpatialQueryService.GetNextGrid(null, first, true) == null &&
                GridSpatialQueryService.GetAroundGrid(null, first, 1).Count == 0 &&
                GridSpatialQueryService.GetLineGrids(null, 0).Count == 0 &&
                new List<Grid>(GridSpatialQueryService.GetGridsAtX(null, 0)).Count == 0,
                "Grid spatial queries no longer handle a missing map.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
        }

        Debug.Log("[GridSpatialQueryServiceMigration] PASS: nearest, line, coordinate, column, adjacency, around-grid and line-height queries.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
