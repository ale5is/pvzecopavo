using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class MapSceneCleanupServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        string servicePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapSceneCleanupService.cs"));
        string serviceSource = File.ReadAllText(servicePath);

        Require(managerSource.Contains("MapSceneCleanupService.ResetScene(iceroads, puddles, mapList, portalCs, obstacles);"),
            "MapManager.ResetScence no longer delegates the ordered world teardown.");
        Require(managerSource.IndexOf("MapFocusRegistry.SetFocusedMap(null);", StringComparison.Ordinal) <
            managerSource.IndexOf("MapSceneCleanupService.ResetScene(", StringComparison.Ordinal),
            "Map focus must be cleared before the focused map is destroyed.");
        Require(serviceSource.Contains("new List<Iceroad>(iceRoads)") &&
            serviceSource.Contains("new List<Puddle>(puddles)") &&
            serviceSource.Contains("new List<Obstacle>(obstacles)"),
            "Mutating lifecycle callbacks require snapshots of their live registries.");
        Require(serviceSource.Contains("gridList[j].DesToryGrid()") &&
            serviceSource.Contains("map.StopAllCoroutines()") &&
            serviceSource.Contains("portals.Clear()") && serviceSource.Contains("maps.Clear()"),
            "Map cleanup must retain grid teardown, map coroutine stop and registry clearing.");

        MapManager previousManager = MapManager.Instance;
        MapBase previousFocusedMap = MapFocusRegistry.FocusedMap;
        GameObject managerObject = new GameObject("MapSceneCleanupMigration-Manager");
        managerObject.SetActive(false);
        MapManager testManager = managerObject.AddComponent<MapManager>();
        List<GameObject> temporaryObjects = new List<GameObject> { managerObject };

        try
        {
            MapManager.Instance = testManager;

            GameObject roadObjectA = CreateInactive("MapSceneCleanupMigration-RoadA", temporaryObjects);
            GameObject roadObjectB = CreateInactive("MapSceneCleanupMigration-RoadB", temporaryObjects);
            Iceroad roadA = roadObjectA.AddComponent<Iceroad>();
            Iceroad roadB = roadObjectB.AddComponent<Iceroad>();
            testManager.iceroads = new List<Iceroad> { roadA, null, roadB };

            GameObject puddleObjectA = CreateInactive("MapSceneCleanupMigration-PuddleA", temporaryObjects);
            GameObject puddleObjectB = CreateInactive("MapSceneCleanupMigration-PuddleB", temporaryObjects);
            Puddle puddleA = puddleObjectA.AddComponent<Puddle>();
            Puddle puddleB = puddleObjectB.AddComponent<Puddle>();
            testManager.puddles = new List<Puddle> { puddleA, null, puddleB };

            GameObject mapObject = CreateInactive("MapSceneCleanupMigration-Map", temporaryObjects);
            FrontYard map = mapObject.AddComponent<FrontYard>();
            map.GridList.Add(null);
            map.GridList.Add(new Grid(new Vector2Int(0, 0), Vector2.zero));
            testManager.mapList = new List<MapBase> { null, map };

            GameObject portalObject = CreateInactive("MapSceneCleanupMigration-Portal", temporaryObjects);
            PortalController portal = portalObject.AddComponent<PortalController>();
            testManager.portalCs = new List<PortalController> { null, portal };

            GameObject obstacleObjectA = CreateInactive("MapSceneCleanupMigration-ObstacleA", temporaryObjects);
            GameObject obstacleObjectB = CreateInactive("MapSceneCleanupMigration-ObstacleB", temporaryObjects);
            obstacleObjectA.AddComponent<BoxCollider2D>();
            obstacleObjectB.AddComponent<BoxCollider2D>();
            Obstacle obstacleA = obstacleObjectA.AddComponent<Obstacle>();
            Obstacle obstacleB = obstacleObjectB.AddComponent<Obstacle>();
            List<Obstacle> obstacleRegistry = new List<Obstacle> { obstacleA, null, obstacleB };
            FieldInfo obstaclesField = typeof(MapManager).GetField("obstacles", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(obstaclesField != null, "MapManager obstacle registry field was not found.");
            obstaclesField.SetValue(testManager, obstacleRegistry);

            FieldInfo roadDeadField = typeof(Iceroad).GetField("isDead", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo puddleDisappearingField = typeof(Puddle).GetField("isDisappearing", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(roadDeadField != null && puddleDisappearingField != null,
                "Lifecycle state fields were not found for teardown verification.");

            MapSceneCleanupService.ResetScene(
                testManager.iceroads,
                testManager.puddles,
                testManager.mapList,
                testManager.portalCs,
                obstacleRegistry);

            Require(testManager.iceroads.Count == 0 &&
                (bool)roadDeadField.GetValue(roadA) && (bool)roadDeadField.GetValue(roadB),
                "Ice-road teardown must visit every snapshot entry even when Dead removes itself from the live registry.");
            Require(testManager.puddles.Count == 0 &&
                (bool)puddleDisappearingField.GetValue(puddleA) && (bool)puddleDisappearingField.GetValue(puddleB),
                "Puddle teardown must visit every snapshot entry and clear its registry.");
            Require(testManager.mapList.Count == 0 && testManager.portalCs.Count == 0,
                "Map and portal registries must be cleared after map teardown.");
            Require(obstacleRegistry.Count == 0,
                "Obstacle teardown must tolerate self-removal from the live registry and clear the registry.");
        }
        finally
        {
            for (int i = temporaryObjects.Count - 1; i >= 0; i--)
            {
                if (temporaryObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(temporaryObjects[i]);
            }
            MapManager.Instance = previousManager;
            MapFocusRegistry.SetFocusedMap(previousFocusedMap);
        }

        Debug.Log("[MapSceneCleanupServiceMigration] PASS: snapshot teardown, grid/map cleanup and registry lifecycle.");
    }

    private static GameObject CreateInactive(string name, List<GameObject> temporaryObjects)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.SetActive(false);
        temporaryObjects.Add(gameObject);
        return gameObject;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
