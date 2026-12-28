using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ObstacleQueryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("ObstacleQueryService.GetAllOnMap(obstacles, map);"), "MapManager map-obstacle facade no longer delegates to ObstacleQueryService.");
        Require(managerSource.Contains("ObstacleQueryService.GetWithinDistance(obstacles, pos, dis);"), "MapManager radius-obstacle facade no longer delegates to ObstacleQueryService.");

        GameObject mapObject = new GameObject("ObstacleQuery-Map");
        GameObject otherMapObject = new GameObject("ObstacleQuery-OtherMap");
        GameObject firstObject = new GameObject("ObstacleQuery-First");
        GameObject secondObject = new GameObject("ObstacleQuery-Second");
        GameObject distantObject = new GameObject("ObstacleQuery-Distant");
        try
        {
            MapBase map = mapObject.AddComponent<FrontYard>();
            MapBase otherMap = otherMapObject.AddComponent<FrontYard>();
            Obstacle first = firstObject.AddComponent<Obstacle>();
            Obstacle second = secondObject.AddComponent<Obstacle>();
            Obstacle distant = distantObject.AddComponent<Obstacle>();
            first.CurrMap = map;
            second.CurrMap = map;
            distant.CurrMap = otherMap;
            firstObject.transform.position = new Vector3(2f, 0f, 0f);
            secondObject.transform.position = new Vector3(3f, 0f, 0f);
            distantObject.transform.position = new Vector3(1f, 0f, 0f);

            List<Obstacle> obstacles = new List<Obstacle> { null, first, second, distant };
            List<Obstacle> onMap = ObstacleQueryService.GetAllOnMap(obstacles, map);
            Require(onMap.Count == 2 && onMap[0] == first && onMap[1] == second,
                "Map obstacle query changed registry order or map filtering.");
            List<Obstacle> around = ObstacleQueryService.GetWithinDistance(obstacles, Vector2.zero, 3f);
            Require(around.Count == 2 && around[0] == first && around[1] == distant,
                "Radius obstacle query changed strict-radius filtering or registry order.");
            Require(ObstacleQueryService.GetWithinDistance(obstacles, Vector2.zero, 0f).Count == 0 &&
                ObstacleQueryService.GetWithinDistance(null, Vector2.zero, 3f).Count == 0 &&
                ObstacleQueryService.GetAllOnMap(obstacles, null).Count == 0,
                "Obstacle queries no longer handle empty inputs.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
            UnityEngine.Object.DestroyImmediate(otherMapObject);
            UnityEngine.Object.DestroyImmediate(firstObject);
            UnityEngine.Object.DestroyImmediate(secondObject);
            UnityEngine.Object.DestroyImmediate(distantObject);
        }

        Debug.Log("[ObstacleQueryServiceMigration] PASS: map filter, strict radius, order and null handling.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
