using System.Collections.Generic;
using UnityEngine;

/// <summary>Environmental grid selection rules independent from MapManager's scene lookup.</summary>
public static class GridEnvironmentQueryService
{
    public static Grid GetRandomWaterGrid(IList<MapBase> maps)
    {
        if (maps == null)
            return null;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            List<Grid> waterGrids = new List<Grid>();
            for (int j = 0; j < map.GridList.Count; j++)
            {
                Grid grid = map.GridList[j];
                if (grid != null && grid.isWaterGrid)
                    waterGrids.Add(grid);
            }

            if (waterGrids.Count > 0)
                return waterGrids[Random.Range(0, waterGrids.Count)];
        }

        return null;
    }

    public static Grid GetRandomWaterGrid(MapBase map)
    {
        if (map == null || map.GridList == null)
            return null;

        List<Grid> waterGrids = new List<Grid>();
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid != null && grid.isWaterGrid)
                waterGrids.Add(grid);
        }

        return waterGrids.Count > 0
            ? waterGrids[Random.Range(0, waterGrids.Count)]
            : null;
    }

    public static int GetRandomNonWaterLine(MapBase map, bool moveOnIce)
    {
        if (map == null || map.GridList == null)
            return -1;

        List<int> waterLines = new List<int>();
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid == null || !grid.isWaterGrid)
                continue;

            if (moveOnIce && grid.IsIce)
                break;

            if (!waterLines.Contains(grid.Point.y))
                waterLines.Add(grid.Point.y);
        }

        List<int> availableLines = new List<int>();
        for (int line = 0; line < map.MapGridNum.y; line++)
        {
            if (!waterLines.Contains(line))
                availableLines.Add(line);
        }

        return availableLines.Count > 0
            ? availableLines[Random.Range(0, availableLines.Count)]
            : -1;
    }

    public static Grid GetRandomGridWithPlant(MapBase map)
    {
        if (map == null || map.GridList == null)
            return null;

        List<Grid> plantedGrids = new List<Grid>();
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid != null && grid.CurrPlantBase != null)
                plantedGrids.Add(grid);
        }

        // Preserve the original Random.Range-before-empty-check sequence.
        int index = Random.Range(0, plantedGrids.Count);
        if (plantedGrids.Count <= 0)
            return null;
        return plantedGrids[index];
    }

    public static Grid GetRandomIceAffectedGrid(MapBase map, Vector2 worldPosition)
    {
        if (map == null)
            return null;

        Grid farthestGrid = GridSelectionService.GetFarthestGrid(map, worldPosition, false, 0);
        if (farthestGrid == null)
            return null;

        List<Grid> columnGrids = GridSpatialQueryService.GetColumnGrids(map, farthestGrid.Position.x);
        List<Grid> candidates = new List<Grid>();
        for (int i = 0; i < columnGrids.Count; i++)
        {
            Grid grid = columnGrids[i];
            if (grid.IceRoadNum > 0 || grid.SnowLvl > 0 || grid.IsIce)
                candidates.Add(grid);
        }

        return candidates.Count > 0
            ? candidates[Random.Range(0, candidates.Count)]
            : null;
    }
}
