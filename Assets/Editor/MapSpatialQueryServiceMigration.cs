using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class MapSpatialQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = File.ReadAllText(managerPath);
        Require(managerSource.Contains("MapSpatialQueryService.FindMapAtPosition(mapList, pos);"), "MapManager map lookup facade no longer delegates to MapSpatialQueryService.");
        Require(managerSource.Contains("MapSpatialQueryService.IsPositionInsideMap(map, pos);"), "MapManager containment facade no longer delegates to MapSpatialQueryService.");
        Require(managerSource.Contains("MapSpatialQueryService.GetMapIndex(mapList, map);"), "MapManager index facade no longer delegates to MapSpatialQueryService.");
        Require(managerSource.Contains("MapSpatialQueryService.GetNearestMap(mapList, pos);"), "MapManager nearest-map facade no longer delegates to MapSpatialQueryService.");
        Require(managerSource.Contains("MapSpatialQueryService.GetMapHighestY(currMap);"), "MapManager map-height facade no longer delegates to MapSpatialQueryService.");
        Require(managerSource.Contains("MapSpatialQueryService.GetMapPosition(currMap);"), "MapManager map-position facade no longer delegates to MapSpatialQueryService.");

        GameObject firstObject = new GameObject("MapSpatialQuery-First");
        GameObject secondObject = new GameObject("MapSpatialQuery-Second");
        GameObject outsideObject = new GameObject("MapSpatialQuery-Outside");
        try
        {
            FrontYard first = firstObject.AddComponent<FrontYard>();
            FrontYard second = secondObject.AddComponent<FrontYard>();
            FrontYard outside = outsideObject.AddComponent<FrontYard>();
            firstObject.transform.position = Vector3.zero;
            secondObject.transform.position = new Vector3(40f, 0f, 0f);
            outsideObject.transform.position = new Vector3(100f, 0f, 0f);

            List<MapBase> maps = new List<MapBase> { null, first, second };
            Require(MapSpatialQueryService.FindMapAtPosition(maps, Vector3.zero) == first &&
                MapSpatialQueryService.FindMapAtPosition(maps, new Vector3(40f, 0f, 0f)) == second &&
                MapSpatialQueryService.FindMapAtPosition(maps, new Vector3(14.3f, 0f, 0f)) == null &&
                MapSpatialQueryService.FindMapAtPosition(null, Vector3.zero) == null,
                "Map containment lookup changed strict boundaries, list order or null handling.");
            Require(MapSpatialQueryService.IsPositionInsideMap(first, new Vector3(14.29f, 0f, 0f)) &&
                !MapSpatialQueryService.IsPositionInsideMap(first, new Vector3(14.3f, 0f, 0f)) &&
                !MapSpatialQueryService.IsPositionInsideMap(null, Vector3.zero),
                "Map containment predicate changed strict edge behavior.");
            Require(MapSpatialQueryService.GetMapIndex(maps, first) == 1 &&
                MapSpatialQueryService.GetMapIndex(maps, outside) == -1 &&
                MapSpatialQueryService.GetMapIndex(null, first) == -1,
                "Map index lookup changed or accepted an absent map.");
            Require(MapSpatialQueryService.GetNearestMap(maps, new Vector3(32f, 0f, 0f)) == second &&
                MapSpatialQueryService.GetNearestMap(maps, Vector3.zero) == first &&
                MapSpatialQueryService.GetNearestMap(null, Vector3.zero) == null,
                "Nearest-map query changed squared-distance ordering or null handling.");
            Require(Mathf.Approximately(MapSpatialQueryService.GetMapHighestY(first), 6.2f) &&
                Mathf.Approximately(MapSpatialQueryService.GetMapHighestY(second), 6.2f) &&
                MapSpatialQueryService.GetMapHighestY(null) == -1f &&
                MapSpatialQueryService.GetMapPosition(second) == new Vector2(40f, 0f) &&
                MapSpatialQueryService.GetMapPosition(null) == Vector2.zero,
                "Map height/position queries changed their original values or null sentinels.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(firstObject);
            UnityEngine.Object.DestroyImmediate(secondObject);
            UnityEngine.Object.DestroyImmediate(outsideObject);
        }

        Debug.Log("[MapSpatialQueryServiceMigration] PASS: map containment, strict bounds, index and nearest-map selection.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
