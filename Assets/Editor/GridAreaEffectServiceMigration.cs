using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GridAreaEffectServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("GridAreaEffectService.ApplyLight(currMap, Gridpos, x, y, isLight, noCorner, lvl);"),
            "MapManager light-area facade no longer delegates to GridAreaEffectService.");
        Require(managerSource.Contains("GridAreaEffectService.ApplyHeat(currMap, Gridpos, x, y, isAdd);"),
            "MapManager heat-area facade no longer delegates to GridAreaEffectService.");
        Require(managerSource.Contains("GridAreaEffectService.ApplyCover(currMap, Gridpos, x, y, isCover, noCorner);"),
            "MapManager cover-area facade no longer delegates to GridAreaEffectService.");

        GameObject mapObject = new GameObject("GridAreaEffect-Map");
        try
        {
            FrontYard map = mapObject.AddComponent<FrontYard>();
            Grid[,] grids = new Grid[3, 3];
            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    grids[x, y] = new Grid(new Vector2Int(x, y), new Vector2(x, y));
                    map.GridList.Add(grids[x, y]);
                }
            }

            GridAreaEffectService.ApplyLight(map, new Vector2Int(1, 1), 1, 1, true, true, 2);
            Require(grids[1, 1].LightNum == 2 && grids[0, 0].LightNum == 0 && grids[1, 0].LightNum == 2,
                "Light area changed level increments or corner exclusion.");
            GridAreaEffectService.ApplyLight(map, new Vector2Int(1, 1), 1, 1, false, false, 1);
            Require(grids[0, 0].LightNum == -1 && grids[1, 1].LightNum == 1,
                "Light removal changed the original decrement behavior.");

            GridAreaEffectService.ApplyHeat(map, new Vector2Int(1, 1), 1, 1, true);
            Require(grids[0, 0].HotNum == 1 && grids[2, 2].HotNum == 1 && grids[1, 1].HotNum == 1,
                "Heat area did not include every grid in the rectangle.");
            GridAreaEffectService.ApplyHeat(map, new Vector2Int(1, 1), 1, 1, false);
            Require(grids[1, 1].HotNum == 0 && grids[2, 0].HotNum == 0,
                "Heat removal changed counter behavior.");

            GridAreaEffectService.ApplyCover(map, new Vector2Int(1, 1), 1, 1, true, true);
            Require(grids[0, 0].CoverNum == 0 && grids[1, 0].CoverNum == 1 && grids[1, 1].CoverNum == 1,
                "Cover area changed corner exclusion.");
            GridAreaEffectService.ApplyCover(map, new Vector2Int(1, 1), 1, 1, false, false);
            Require(grids[0, 0].CoverNum == -1 && grids[1, 1].CoverNum == 0,
                "Cover removal changed the original decrement behavior.");

            GridAreaEffectService.ApplyLight(null, Vector2Int.zero, 1, 1, true, false);
            GridAreaEffectService.ApplyHeat(null, Vector2Int.zero, 1, 1, true);
            GridAreaEffectService.ApplyCover(null, Vector2Int.zero, 1, 1, true, false);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
        }

        Debug.Log("[GridAreaEffectServiceMigration] PASS: light/heat/cover counters, rectangular bounds, corner rules and null maps.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
