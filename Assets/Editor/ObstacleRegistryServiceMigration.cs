using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class ObstacleRegistryServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("obstacles = ObstacleRegistryService.Register(obstacles, obstacle);"),
            "MapManager AddObstacle no longer delegates to ObstacleRegistryService.");
        Require(managerSource.Contains("ObstacleRegistryService.Unregister(obstacles, obstacle);"),
            "MapManager RemoveObstacle no longer delegates to ObstacleRegistryService.");

        GameObject firstObject = new GameObject("ObstacleRegistry-First");
        GameObject secondObject = new GameObject("ObstacleRegistry-Second");
        try
        {
            firstObject.AddComponent<BoxCollider2D>();
            secondObject.AddComponent<BoxCollider2D>();
            Obstacle first = firstObject.AddComponent<Obstacle>();
            Obstacle second = secondObject.AddComponent<Obstacle>();

            Require(ObstacleRegistryService.Register(null, null) == null,
                "Registering a null obstacle should not allocate a registry.");
            List<Obstacle> registry = ObstacleRegistryService.Register(null, first);
            Require(registry != null && registry.Count == 1 && registry[0] == first,
                "Register should initialize a missing registry and add its first obstacle.");
            registry = ObstacleRegistryService.Register(registry, first);
            registry = ObstacleRegistryService.Register(registry, second);
            Require(registry.Count == 2 && registry[0] == first && registry[1] == second,
                "Register should preserve insertion order and reject duplicates.");

            ObstacleRegistryService.Unregister(registry, first);
            ObstacleRegistryService.Unregister(registry, null);
            ObstacleRegistryService.Unregister(null, second);
            Require(registry.Count == 1 && registry[0] == second,
                "Unregister should remove only the requested live obstacle.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(firstObject);
            UnityEngine.Object.DestroyImmediate(secondObject);
        }

        Debug.Log("[ObstacleRegistryServiceMigration] PASS: lazy registry creation, insertion order, duplicate rejection and safe removal.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
