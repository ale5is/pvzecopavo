using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlantCatalogMigration
{
    public static void ValidateCurrentProject()
    {
        string catalogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/PlantCatalog.cs"));
        string catalogSource = File.ReadAllText(catalogPath);
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/00_Core/PlantManager.cs"));
        string managerSource = File.ReadAllText(managerPath);

        Require(managerSource.Contains("AllType.AddRange(PlantCatalog.CreateRandomPool());"),
            "PlantManager random pool no longer delegates to PlantCatalog.");
        Require(managerSource.Contains("return PlantCatalog.IsZombiePlant(type);"),
            "PlantManager zombie-plant classification no longer delegates to PlantCatalog.");
        Require(managerSource.Contains("return PlantCatalog.GetPrefab(GameManager.Instance.GameConf, type);"),
            "PlantManager prefab facade no longer delegates to PlantCatalog.");
        Require(managerSource.Contains("return PlantCatalog.GetName(plantType);"),
            "PlantManager name facade no longer delegates to PlantCatalog.");

        List<PlantType> expectedPool = new List<PlantType>((PlantType[])Enum.GetValues(typeof(PlantType)));
        expectedPool.Remove(PlantType.Nope);
        expectedPool.Remove(PlantType.Hepatica);
        expectedPool.Remove(PlantType.MoonTombStone);
        Require(PlantCatalog.CreateRandomPool().SequenceEqual(expectedPool),
            "Plant random pool changed enum order or excluded plant types.");
        Require(PlantCatalog.IsZombiePlant(PlantType.MoonTombStone) &&
            !PlantCatalog.IsZombiePlant(PlantType.PeaShooter) &&
            !PlantCatalog.IsZombiePlant(PlantType.Hepatica),
            "Zombie-plant classification changed.");

        string prefabSource = catalogSource.Split(new[] { "public static GameObject GetPrefab" }, StringSplitOptions.None)[1]
            .Split(new[] { "public static string GetName" }, StringSplitOptions.None)[0];
        string nameSource = catalogSource.Split(new[] { "public static string GetName" }, StringSplitOptions.None)[1];
        int prefabEntries = Regex.Matches(prefabSource, @"PlantType\.\w+\s*=>").Count;
        int nameEntries = Regex.Matches(nameSource, @"case\s+PlantType\.\w+\s*:").Count;
        Require(prefabEntries == 62, "Plant prefab catalog no longer contains the exact 62 legacy mappings.");
        Require(nameEntries == 62, "Plant display catalog no longer contains the exact 62 legacy mappings.");

        GameConf testConfig = ScriptableObject.CreateInstance<GameConf>();
        GameObject sunflowerPrefab = new GameObject("PlantCatalog-Sunflower");
        GameObject wallNutPrefab = new GameObject("PlantCatalog-WallNut");
        GameObject repeaterPrefab = new GameObject("PlantCatalog-Repeater");
        GameObject tombstonePrefab = new GameObject("PlantCatalog-Tombstone");
        try
        {
            testConfig.SunFlower = sunflowerPrefab;
            testConfig.WallNut = wallNutPrefab;
            testConfig.Repeater = repeaterPrefab;
            testConfig.MoonTombStone = tombstonePrefab;
            Require(PlantCatalog.GetPrefab(testConfig, PlantType.SunFlower) == sunflowerPrefab &&
                PlantCatalog.GetPrefab(testConfig, PlantType.ExplodeNut) == wallNutPrefab &&
                PlantCatalog.GetPrefab(testConfig, PlantType.RepeaterReverse) == repeaterPrefab &&
                PlantCatalog.GetPrefab(testConfig, PlantType.MoonTombStone) == tombstonePrefab &&
                PlantCatalog.GetPrefab(testConfig, PlantType.Nope) == null &&
                PlantCatalog.GetPrefab(null, PlantType.SunFlower) == null,
                "Plant prefab catalog changed representative mappings or null fallbacks.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sunflowerPrefab);
            UnityEngine.Object.DestroyImmediate(wallNutPrefab);
            UnityEngine.Object.DestroyImmediate(repeaterPrefab);
            UnityEngine.Object.DestroyImmediate(tombstonePrefab);
            UnityEngine.Object.DestroyImmediate(testConfig);
        }

        Require(PlantCatalog.GetName(PlantType.SunFlower) == "向日葵" &&
            PlantCatalog.GetName(PlantType.PeaShooter) == "豌豆射手" &&
            PlantCatalog.GetName((PlantType)(-1)) == "???",
            "Plant display catalog changed representative names or fallback.");

        Debug.Log("[PlantCatalogMigration] PASS: random pool, zombie-plant classification, 62 prefab mappings and 62 display names.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
