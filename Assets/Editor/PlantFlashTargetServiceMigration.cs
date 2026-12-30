using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PlantFlashTargetServiceMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        Require(managerSource.Contains("PlantFlashTargetService.GetTargets(mapList, plantType, startingFlash: true);"),
            "MapManager PlantFlash facade no longer delegates to PlantFlashTargetService.");
        Require(managerSource.Contains("PlantFlashTargetService.GetTargets(mapList, plantType, startingFlash: false);"),
            "MapManager PlantnoFlash facade no longer delegates to PlantFlashTargetService.");

        GameObject mapObject = new GameObject("PlantFlashTarget-Map");
        GameObject parentAObject = new GameObject("PlantFlashTarget-ParentA");
        GameObject carryAObject = new GameObject("PlantFlashTarget-CarryA");
        GameObject parentBObject = new GameObject("PlantFlashTarget-ParentB");
        GameObject carryBObject = new GameObject("PlantFlashTarget-CarryB");
        GameObject parentCObject = new GameObject("PlantFlashTarget-ParentC");
        try
        {
            FrontYard map = mapObject.AddComponent<FrontYard>();
            PeaShooter parentA = parentAObject.AddComponent<PeaShooter>();
            PeaShooter carryA = carryAObject.AddComponent<PeaShooter>();
            PeaShooter parentB = parentBObject.AddComponent<PeaShooter>();
            PeaShooter carryB = carryBObject.AddComponent<PeaShooter>();
            PeaShooter parentC = parentCObject.AddComponent<PeaShooter>();

            parentA.SetPlantType(PlantType.SunFlower);
            carryA.SetPlantType(PlantType.SunFlower);
            parentB.SetPlantType(PlantType.SunFlower);
            carryB.SetPlantType(PlantType.PeaShooter);
            parentC.SetPlantType(PlantType.PeaShooter);
            parentB.isHypno = true;
            parentC.isHypno = true;
            parentA.CarryPlant = carryA;
            parentB.CarryPlant = carryB;

            Grid firstGrid = new Grid(new Vector2Int(0, 0), Vector2.zero) { CurrPlantBase = parentA };
            Grid secondGrid = new Grid(new Vector2Int(1, 0), Vector2.right) { CurrPlantBase = parentB };
            Grid thirdGrid = new Grid(new Vector2Int(2, 0), Vector2.right * 2f) { CurrPlantBase = parentC };
            map.GridList.AddRange(new Grid[] { null, firstGrid, secondGrid, thirdGrid });

            List<PlantBase> startTargets = PlantFlashTargetService.GetTargets(
                new List<MapBase> { null, map }, PlantType.SunFlower, startingFlash: true);
            Require(startTargets.Count == 1 && startTargets[0] == parentA,
                "Starting flash changed parent priority or hypno filtering.");

            startTargets = PlantFlashTargetService.GetTargets(new List<MapBase> { map }, PlantType.PeaShooter, startingFlash: true);
            Require(startTargets.Count == 1 && startTargets[0] == carryB,
                "Starting flash changed carried-plant fallback or hypno filtering.");

            List<PlantBase> stopTargets = PlantFlashTargetService.GetTargets(new List<MapBase> { map }, PlantType.PeaShooter, startingFlash: false);
            Require(stopTargets.Count == 2 && stopTargets[0] == carryB && stopTargets[1] == parentC,
                "Stopping flash changed carried-plant fallback, hypno handling or grid order.");

            Require(PlantFlashTargetService.GetTargets(null, PlantType.PeaShooter, true).Count == 0 &&
                PlantFlashTargetService.GetTargets(new List<MapBase> { null }, PlantType.PeaShooter, false).Count == 0,
                "Flash target lookup should handle missing maps.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mapObject);
            UnityEngine.Object.DestroyImmediate(parentAObject);
            UnityEngine.Object.DestroyImmediate(carryAObject);
            UnityEngine.Object.DestroyImmediate(parentBObject);
            UnityEngine.Object.DestroyImmediate(carryBObject);
            UnityEngine.Object.DestroyImmediate(parentCObject);
        }

        Debug.Log("[PlantFlashTargetServiceMigration] PASS: map order, parent/carried plant priority and start/stop hypno rules.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
