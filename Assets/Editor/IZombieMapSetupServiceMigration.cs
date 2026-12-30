using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class IZombieMapSetupServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("IZombieMapSetupService.GetStartPlantStripe(list);"),
            "MapManager IZombie setup no longer delegates stripe calculation.");
        Require(managerSource.Contains("IZombieMapSetupService.ApplyZombiePlacementBoundary(map, num);"),
            "MapManager IZombie setup no longer delegates grid placement flags.");
        Require(managerSource.Contains("map.SetStripe(num);"),
            "MapManager must retain map-specific stripe presentation.");

        GameObject mapObject = new GameObject("IZombieMapSetup-Map");
        try
        {
            FrontYard map = mapObject.AddComponent<FrontYard>();
            Grid left = new Grid(new Vector2Int(0, 0), Vector2.zero);
            Grid boundary = new Grid(new Vector2Int(1, 0), Vector2.right);
            Grid allowed = new Grid(new Vector2Int(2, 0), Vector2.right * 2f);
            Grid farther = new Grid(new Vector2Int(3, 0), Vector2.right * 3f);
            map.GridList.AddRange(new Grid[] { null, left, boundary, allowed, farther });

            List<List<PlantType>> startPlantData = new List<List<PlantType>>
            {
                new List<PlantType> { PlantType.SunFlower, PlantType.PeaShooter }
            };
            int stripe = IZombieMapSetupService.GetStartPlantStripe(startPlantData);
            IZombieMapSetupService.ApplyZombiePlacementBoundary(map, stripe);
            Require(stripe == 1 && !left.CanPlaceZombie && !boundary.CanPlaceZombie &&
                allowed.CanPlaceZombie && farther.CanPlaceZombie,
                "IZombie start-plant boundary changed inclusive/exclusive grid behavior.");

            Require(IZombieMapSetupService.GetStartPlantStripe(null) == 0 &&
                IZombieMapSetupService.GetStartPlantStripe(new List<List<PlantType>>()) == 0 &&
                IZombieMapSetupService.GetStartPlantStripe(new List<List<PlantType>> { null }) == 0 &&
                IZombieMapSetupService.GetStartPlantStripe(new List<List<PlantType>> { new List<PlantType>() }) == -1,
                "IZombie stripe calculation changed null, empty or zero-width data behavior.");
            IZombieMapSetupService.ApplyZombiePlacementBoundary(null, 0);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
        }

        Debug.Log("[IZombieMapSetupServiceMigration] PASS: start-plant stripe and zombie placement boundary.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
