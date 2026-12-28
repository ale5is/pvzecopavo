using System;
using System.IO;
using UnityEngine;

public static class GridSelectionServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("GridSelectionService.GetFarthestGrid(currMap, worldPos, getLeft, line);"), "MapManager farthest-grid facade no longer delegates.");
        Require(managerSource.Contains("GridSelectionService.GetRandomGrid(mapList);"), "MapManager random-grid facade no longer delegates.");
        Require(managerSource.Contains("GridSelectionService.GetRandomNoWaterGrid(mapList, outLine);"), "MapManager non-water random-grid facade no longer delegates.");

        Require(GridSelectionService.GetFarthestGrid(null, Vector2.zero, true, 0) == null &&
            GridSelectionService.GetFarthestGrid(null, Vector2.zero, false, 0) == null &&
            GridSelectionService.GetRandomGrid(null) == null &&
            GridSelectionService.GetRandomNoWaterGrid(null, 0) == null,
            "Grid selection methods should handle missing maps.");

        GameObject mapObject = new GameObject("GridSelection-Map");
        try
        {
            FrontYard map = mapObject.AddComponent<FrontYard>();
            map.GridList.Add(new Grid(new Vector2Int(0, 0), new Vector2(-1f, 0f)));
            map.GridList.Add(new Grid(new Vector2Int(1, 0), new Vector2(1f, 0f)));
            Require(GridSelectionService.GetFarthestGrid(map, Vector2.zero, true, 0) == map.GridList[0] &&
                GridSelectionService.GetFarthestGrid(map, Vector2.zero, false, 0) == map.GridList[1],
                "Directional farthest-grid selection changed.");
            Require(GridSelectionService.GetFarthestGrid(map, Vector2.zero, true, 1) == null,
                "Farthest-grid lookup should remain constrained to the requested line.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
        }

        Debug.Log("[GridSelectionServiceMigration] PASS: directional, random and non-water grid selection contracts.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
