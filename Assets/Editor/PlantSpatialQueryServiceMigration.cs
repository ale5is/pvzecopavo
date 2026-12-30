using System;
using System.IO;
using UnityEngine;

public static class PlantSpatialQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("PlantSpatialQueryService.GetMinDistancePlant(currMap, worldPos, line, getHypno);"), "MapManager nearest plant facade no longer delegates.");
        Require(managerSource.Contains("PlantSpatialQueryService.GetMinDistancePlant(currMap, worldPos, line, getLeft, getHypno);"), "MapManager directional nearest plant facade no longer delegates.");
        Require(managerSource.Contains("PlantSpatialQueryService.GetLastPlantGrid(currMap, worldPos, line, getLeft, getHyp);"), "MapManager farthest plant grid facade no longer delegates.");
        Require(managerSource.Contains("PlantSpatialQueryService.GetAllPlant(currMap, getHyp);"), "MapManager all-plants facade no longer delegates.");
        Require(managerSource.Contains("PlantSpatialQueryService.GetAroundPlant(currMap, pos, dis, getHyp);"), "MapManager nearby-plants facade no longer delegates.");
        Require(managerSource.Contains("PlantSpatialQueryService.GetLinePlant(currMap, pos, CurrLine, dis, getHyp);"), "MapManager line-plants facade no longer delegates.");

        GameObject mapObject = new GameObject("PlantSpatialQuery-Map");
        try
        {
            FrontYard map = mapObject.AddComponent<FrontYard>();
            map.GridList.Add(new Grid(new Vector2Int(0, 0), Vector2.zero));
            map.GridList.Add(new Grid(new Vector2Int(1, 0), Vector2.right));
            Require(PlantSpatialQueryService.GetMinDistancePlant(map, Vector2.zero, 0, false) == null &&
                PlantSpatialQueryService.GetMinDistancePlant(map, Vector2.zero, 0, true, false) == null &&
                PlantSpatialQueryService.GetLastPlantGrid(map, Vector2.zero, 0, true, false) == null,
                "Plant target queries should return null when no eligible plants exist.");
            Require(PlantSpatialQueryService.GetAllPlant(map, false).Count == 0 &&
                PlantSpatialQueryService.GetAroundPlant(map, Vector3.zero, 2f, false).Count == 0 &&
                PlantSpatialQueryService.GetLinePlant(map, Vector3.zero, 0, 2f, false).Count == 0,
                "Plant collection queries should return empty results when no plants exist.");
            Require(PlantSpatialQueryService.GetAllPlant(null, false).Count == 0 &&
                PlantSpatialQueryService.GetAroundPlant(null, Vector3.zero, 2f, false).Count == 0 &&
                PlantSpatialQueryService.GetLinePlant(null, Vector3.zero, 0, 2f, false).Count == 0,
                "Plant collection queries should handle a missing map.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
        }

        Debug.Log("[PlantSpatialQueryServiceMigration] PASS: plant target and collection query contracts.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
