using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ZombieCatalogMigration
{
    public static void ValidateCurrentProject()
    {
        string catalogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieCatalog.cs"));
        string catalogSource = File.ReadAllText(catalogPath);
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieManager.cs"));
        string managerSource = File.ReadAllText(managerPath);
        string factoryPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/ZombieFactory.cs"));
        string factorySource = File.ReadAllText(factoryPath);

        int weightEntries = Regex.Matches(catalogSource.Split(new[] { "public static string GetName" }, StringSplitOptions.None)[0],
            @"ZombieType\.\w+\s*=>").Count;
        string nameCatalogSource = catalogSource.Split(new[] { "public static string GetName" }, StringSplitOptions.None)[1];
        int nameEntries = Regex.Matches(nameCatalogSource, @"case\s+ZombieType\.\w+\s*:").Count;
        Require(weightEntries == 82, "Zombie weight catalog no longer contains the exact 82 legacy mappings.");
        Require(nameEntries == 90, "Zombie display catalog no longer contains the exact 90 legacy mappings.");

        Require(managerSource.Contains("return ZombieCatalog.GetWeight(type);"), "ZombieManager weight facade no longer delegates to the catalog.");
        Require(managerSource.Contains("return ZombieCatalog.GetName(zombieType);"), "ZombieManager name facade no longer delegates to the catalog.");
        Require(managerSource.Contains("return ZombieCatalog.IsGargantuar(type);"), "ZombieManager gargantuar facade no longer delegates to the catalog.");
        Require(factorySource.Contains("ZombieCatalog.GetComponentType(Type)"), "ZombieFactory component-type lookup no longer delegates to the catalog.");
        Require(factorySource.Contains("ZombieCatalog.GetPrefab(gameManager.GameConf, Type)"), "ZombieFactory prefab lookup no longer delegates to the catalog.");

        Require(ZombieCatalog.GetWeight(ZombieType.NormalZombie) == 1 &&
            ZombieCatalog.GetWeight(ZombieType.DoorAndBucket) == 6 &&
            ZombieCatalog.GetWeight(ZombieType.GargantuarHelmetRedeye) == 19 &&
            ZombieCatalog.GetWeight(ZombieType.RoadrollerZombie) == 10 &&
            ZombieCatalog.GetWeight(ZombieType.SwampGargantuarBlueEye) == 15 &&
            ZombieCatalog.GetWeight((ZombieType)(-1)) == 1,
            "Zombie spawn-weight catalog changed representative or fallback values.");

        Require(ZombieCatalog.GetName(ZombieType.NormalZombie) == "普通僵尸" &&
            ZombieCatalog.GetName(ZombieType.DoorAndBucket) == "铁门铁桶僵尸" &&
            ZombieCatalog.GetName(ZombieType.Crocodile) == "僵尸鳄鱼" &&
            ZombieCatalog.GetName(ZombieType.RoadrollerZombie) == "压路机僵尸" &&
            ZombieCatalog.GetName((ZombieType)(-1)) == "???",
            "Zombie display catalog changed representative names or fallback value.");

        Require(ZombieCatalog.IsGargantuar(ZombieType.Gargantuar) &&
            ZombieCatalog.IsGargantuar(ZombieType.SwampGargantuarBlueEyeNoCro) &&
            ZombieCatalog.IsGargantuar(ZombieType.GargantuarHelmetRedeye) &&
            !ZombieCatalog.IsGargantuar(ZombieType.NormalZombie),
            "Gargantuar classification changed.");

        List<ZombieType> expectedRottenPool = new List<ZombieType>((ZombieType[])Enum.GetValues(typeof(ZombieType)));
        ZombieType[] excludedFromRottenPool =
        {
            ZombieType.Nope, ZombieType.PvPTarget, ZombieType.IZombieBrain,
            ZombieType.SwampGargantuarBlueEyeNoCro, ZombieType.SwampGargantuarNoCro,
            ZombieType.GargantuarHelmetRedeye, ZombieType.TubeBucketZombie,
            ZombieType.TubeConeZombie, ZombieType.TubeDoorZombie,
            ZombieType.BobsledZombieHelmetSled, ZombieType.BobsledZombieSled,
            ZombieType.BungiZombie, ZombieType.FlagBucketSwampZombie
        };
        for (int i = 0; i < excludedFromRottenPool.Length; i++)
            expectedRottenPool.Remove(excludedFromRottenPool[i]);
        Require(ZombieCatalog.CreateRottenPool().SequenceEqual(expectedRottenPool),
            "Rotten zombie pool no longer preserves enum order or the exact excluded types.");

        string componentCatalogSource = catalogSource.Split(new[] { "public static Type GetComponentType" }, StringSplitOptions.None)[1]
            .Split(new[] { "public static GameObject GetPrefab" }, StringSplitOptions.None)[0];
        int componentEntries = Regex.Matches(componentCatalogSource, @"ZombieType\.\w+\s*=>").Count;
        Require(componentEntries == 86, "Zombie component-type catalog no longer contains the exact 86 legacy mappings.");
        Require(ZombieCatalog.GetComponentType(ZombieType.PvPTarget) == typeof(ZombieBase) &&
            ZombieCatalog.GetComponentType(ZombieType.NormalZombie) == typeof(Zombie) &&
            ZombieCatalog.GetComponentType(ZombieType.BobsledZombieHelmetSled) == typeof(BobsledZombie) &&
            ZombieCatalog.GetComponentType(ZombieType.GargantuarHelmetRedeye) == typeof(Gargantuar) &&
            ZombieCatalog.GetComponentType(ZombieType.PeaShooterZombie) == typeof(PlantZombie) &&
            ZombieCatalog.GetComponentType(ZombieType.Nope) == null,
            "Zombie component-type catalog changed representative or fallback mappings.");

        string prefabCatalogSource = catalogSource.Split(new[] { "public static GameObject GetPrefab" }, StringSplitOptions.None)[1];
        int prefabEntries = Regex.Matches(prefabCatalogSource, @"ZombieType\.\w+\s*=>").Count;
        Require(prefabEntries == 86, "Zombie prefab catalog no longer contains the exact 86 legacy mappings.");
        GameConf testConfig = ScriptableObject.CreateInstance<GameConf>();
        GameObject normalPrefab = new GameObject("ZombieCatalog-Normal");
        GameObject gargantuarPrefab = new GameObject("ZombieCatalog-Gargantuar");
        GameObject swampGargantuarPrefab = new GameObject("ZombieCatalog-SwampGargantuar");
        GameObject plantZombiePrefab = new GameObject("ZombieCatalog-Plant");
        try
        {
            testConfig.Zombie = normalPrefab;
            testConfig.Gargantuar = gargantuarPrefab;
            testConfig.SwampGargantuar = swampGargantuarPrefab;
            testConfig.PeaShooterZombie = plantZombiePrefab;
            Require(ZombieCatalog.GetPrefab(testConfig, ZombieType.NormalZombie) == normalPrefab &&
                ZombieCatalog.GetPrefab(testConfig, ZombieType.GargantuarHelmetRedeye) == gargantuarPrefab &&
                ZombieCatalog.GetPrefab(testConfig, ZombieType.SwampGargantuarBlueEye) == swampGargantuarPrefab &&
                ZombieCatalog.GetPrefab(testConfig, ZombieType.PeaShooterZombie) == plantZombiePrefab &&
                ZombieCatalog.GetPrefab(testConfig, ZombieType.Nope) == null &&
                ZombieCatalog.GetPrefab(null, ZombieType.NormalZombie) == null,
                "Zombie prefab catalog changed representative mappings or null fallbacks.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(normalPrefab);
            UnityEngine.Object.DestroyImmediate(gargantuarPrefab);
            UnityEngine.Object.DestroyImmediate(swampGargantuarPrefab);
            UnityEngine.Object.DestroyImmediate(plantZombiePrefab);
            UnityEngine.Object.DestroyImmediate(testConfig);
        }

        Debug.Log("[ZombieCatalogMigration] PASS: 82 weights, 90 names, 86 component mappings, 86 prefab mappings, gargantuar classification and rotten-pool eligibility.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
