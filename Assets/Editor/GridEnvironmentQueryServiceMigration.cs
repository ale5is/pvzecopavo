using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GridEnvironmentQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("GridEnvironmentQueryService.GetRandomWaterGrid(mapList);"),
            "MapManager global water-grid facade no longer delegates.");
        Require(managerSource.Contains("GridEnvironmentQueryService.GetRandomWaterGrid(currMap);"),
            "MapManager map water-grid facade no longer delegates.");
        Require(managerSource.Contains("GridEnvironmentQueryService.GetRandomNonWaterLine(currMap, moveOnIce);"),
            "MapManager non-water line facade no longer delegates.");
        Require(managerSource.Contains("GridEnvironmentQueryService.GetRandomGridWithPlant(currMap);"),
            "MapManager planted-grid facade no longer delegates.");
        Require(managerSource.Contains("GridEnvironmentQueryService.GetRandomIceAffectedGrid(currMap, pos);"),
            "MapManager ice-affected grid facade no longer delegates.");

        GameObject emptyMapObject = new GameObject("GridEnvironment-EmptyMap");
        GameObject waterMapObject = new GameObject("GridEnvironment-WaterMap");
        GameObject lineMapObject = new GameObject("GridEnvironment-LineMap");
        GameObject plantMapObject = new GameObject("GridEnvironment-PlantMap");
        GameObject iceMapObject = new GameObject("GridEnvironment-IceMap");
        GameObject plantObject = new GameObject("GridEnvironment-TestPlant");
        try
        {
            FrontYard emptyMap = emptyMapObject.AddComponent<FrontYard>();
            FrontYard waterMap = waterMapObject.AddComponent<FrontYard>();
            Grid waterGrid = new Grid(new Vector2Int(0, 0), Vector2.zero) { isWaterGrid = true };
            waterMap.GridList.Add(waterGrid);
            Require(GridEnvironmentQueryService.GetRandomWaterGrid(new List<MapBase> { null, emptyMap, waterMap }) == waterGrid &&
                GridEnvironmentQueryService.GetRandomWaterGrid(waterMap) == waterGrid &&
                GridEnvironmentQueryService.GetRandomWaterGrid(emptyMap) == null &&
                GridEnvironmentQueryService.GetRandomWaterGrid((IList<MapBase>)null) == null &&
                GridEnvironmentQueryService.GetRandomWaterGrid((MapBase)null) == null,
                "Water-grid selection changed first-map ordering or empty/null handling.");

            FrontYard lineMap = lineMapObject.AddComponent<FrontYard>();
            Grid row0 = new Grid(new Vector2Int(0, 0), new Vector2(0f, 0f)) { isWaterGrid = true };
            Grid row1 = new Grid(new Vector2Int(0, 1), new Vector2(0f, 1f)) { isWaterGrid = true };
            Grid row3 = new Grid(new Vector2Int(0, 3), new Vector2(0f, 3f)) { isWaterGrid = true };
            Grid row4 = new Grid(new Vector2Int(0, 4), new Vector2(0f, 4f)) { isWaterGrid = true, IsIce = true };
            lineMap.GridList.AddRange(new[] { row0, row1, row3, row4 });
            Require(GridEnvironmentQueryService.GetRandomNonWaterLine(lineMap, false) == 2,
                "Non-water line selection changed complete water-line filtering.");
            int iceAwareLine = GridEnvironmentQueryService.GetRandomNonWaterLine(lineMap, true);
            Require((iceAwareLine == 2 || iceAwareLine == 4) &&
                GridEnvironmentQueryService.GetRandomNonWaterLine(null, false) == -1,
                "Ice-aware line selection changed its stop-at-first-ice behavior.");

            FrontYard plantMap = plantMapObject.AddComponent<FrontYard>();
            Grid emptyGrid = new Grid(new Vector2Int(0, 0), Vector2.zero);
            Grid plantedGrid = new Grid(new Vector2Int(1, 0), Vector2.right);
            plantedGrid.CurrPlantBase = plantObject.AddComponent<PeaShooter>();
            plantMap.GridList.AddRange(new[] { null, emptyGrid, plantedGrid });
            Require(GridEnvironmentQueryService.GetRandomGridWithPlant(plantMap) == plantedGrid &&
                GridEnvironmentQueryService.GetRandomGridWithPlant(emptyMap) == null &&
                GridEnvironmentQueryService.GetRandomGridWithPlant(null) == null,
                "Planted-grid selection changed null filtering or empty results.");

            FrontYard iceMap = iceMapObject.AddComponent<FrontYard>();
            Grid left = new Grid(new Vector2Int(0, 0), new Vector2(0f, 0f));
            Grid middle = new Grid(new Vector2Int(1, 0), new Vector2(1f, 0f));
            Grid farthest = new Grid(new Vector2Int(2, 0), new Vector2(2f, 0f));
            Grid iceColumn = new Grid(new Vector2Int(2, 1), new Vector2(2f, -1f)) { IceRoadNum = 1 };
            iceMap.GridList.AddRange(new[] { left, middle, farthest, iceColumn });
            Require(GridEnvironmentQueryService.GetRandomIceAffectedGrid(iceMap, Vector2.zero) == iceColumn &&
                GridEnvironmentQueryService.GetRandomIceAffectedGrid(null, Vector2.zero) == null,
                "Ice-affected grid selection changed farthest-column or hazard filtering.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(plantObject);
            UnityEngine.Object.DestroyImmediate(emptyMapObject);
            UnityEngine.Object.DestroyImmediate(waterMapObject);
            UnityEngine.Object.DestroyImmediate(lineMapObject);
            UnityEngine.Object.DestroyImmediate(plantMapObject);
            UnityEngine.Object.DestroyImmediate(iceMapObject);
        }

        Debug.Log("[GridEnvironmentQueryServiceMigration] PASS: water grids, non-water lines, planted grids and ice-affected column selection.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
