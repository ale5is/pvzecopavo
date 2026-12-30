using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class PlantFactoryMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/PlantManager.cs"));
        string factoryPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/PlantFactory.cs"));
        string managerSource = File.ReadAllText(managerPath);
        string factorySource = File.ReadAllText(factoryPath);

        Require(managerSource.Contains("return PlantFactory.Create(config, PoolManager.Instance, RuntimeObjectsRoot, type)"),
            "PlantManager.GetNewPlant must remain a compatibility facade to PlantFactory.");
        Require(factorySource.Contains("PlantCatalog.GetPrefab(config, type)") &&
            factorySource.Contains("poolManager.GetRuntimeObj(prefab)"),
            "PlantFactory must use the catalog and runtime-aware pool getter.");
        Require(factorySource.Contains("type == PlantType.ExplodeNut || type == PlantType.HugeNut || type == PlantType.WallNut") &&
            factorySource.Contains("wallNut.SetType(type)") &&
            factorySource.Contains("type == PlantType.Repeater || type == PlantType.RepeaterReverse") &&
            factorySource.Contains("repeater.SetType(type)"),
            "PlantFactory must preserve special WallNut and Repeater variant initialization.");
        Require(factorySource.Contains("component.PlacePlayer = null") &&
            factorySource.Contains("component.transform.SetParent(runtimeObjectsRoot)") &&
            factorySource.Contains("component.SetPlantType(type)"),
            "PlantFactory must preserve pooled plant reset, parenting and type initialization.");
        Require(!factorySource.Contains("GameManager.Instance") && !factorySource.Contains("PoolManager.Instance"),
            "PlantFactory must use the supplied configuration and pool dependencies.");

        MethodInfo create = typeof(PlantFactory).GetMethod("Create", BindingFlags.Public | BindingFlags.Static);
        Require(create != null && create.ReturnType == typeof(PlantBase),
            "PlantFactory.Create public contract is missing.");
        Require(PlantFactory.Create(null, null, null, PlantType.WallNut) == null &&
            PlantFactory.Create(null, null, null, PlantType.Nope) == null,
            "PlantFactory must fail closed for missing dependencies and the Nope type.");

        Debug.Log("[PlantFactoryMigration] PASS: manager facade, catalog/pool boundary, special variants, parenting and fail-closed fixtures.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
