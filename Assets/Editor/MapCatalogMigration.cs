using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

public static class MapCatalogMigration
{
    public static void ValidateCurrentProject()
    {
        string catalogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapCatalog.cs"));
        string catalogSource = File.ReadAllText(catalogPath);
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);

        Require(managerSource.Contains("return MapCatalog.GetSeriesName(type);"), "MapManager series-name facade no longer delegates to MapCatalog.");
        Require(managerSource.Contains("return MapCatalog.GetTypeName(type);"), "MapManager type-name facade no longer delegates to MapCatalog.");
        Require(managerSource.Contains("return MapCatalog.GetPrefab(GameManager.Instance.GameConf, type);"), "MapManager prefab facade no longer delegates to MapCatalog.");

        string seriesSource = catalogSource.Split(new[] { "public static string GetSeriesName" }, StringSplitOptions.None)[1]
            .Split(new[] { "public static string GetTypeName" }, StringSplitOptions.None)[0];
        string typeSource = catalogSource.Split(new[] { "public static string GetTypeName" }, StringSplitOptions.None)[1]
            .Split(new[] { "public static GameObject GetPrefab" }, StringSplitOptions.None)[0];
        string prefabSource = catalogSource.Split(new[] { "public static GameObject GetPrefab" }, StringSplitOptions.None)[1];
        Require(Regex.Matches(seriesSource, @"case\s+MapSeries\.\w+\s*:").Count == 3,
            "Map series catalog no longer contains the exact three legacy labels.");
        Require(Regex.Matches(typeSource, @"case\s+MapType\.\w+\s*:").Count == 8,
            "Map type catalog no longer contains the exact eight legacy labels.");
        Require(Regex.Matches(prefabSource, @"case\s+MapType\.\w+\s*:").Count == 8,
            "Map prefab catalog no longer contains the exact eight legacy mappings.");

        GameConf config = ScriptableObject.CreateInstance<GameConf>();
        GameObject frontYard = new GameObject("MapCatalog-FrontYard");
        GameObject backSwamp = new GameObject("MapCatalog-BackSwamp");
        GameObject pvpYard = new GameObject("MapCatalog-PvPYard");
        GameObject customYard = new GameObject("MapCatalog-CustomYard");
        try
        {
            config.FrontYard = frontYard;
            config.BackSwamp = backSwamp;
            config.PvPYard = pvpYard;
            config.CustomYard = customYard;
            Require(MapCatalog.GetPrefab(config, MapType.FrontYard) == frontYard &&
                MapCatalog.GetPrefab(config, MapType.Basement) == backSwamp &&
                MapCatalog.GetPrefab(config, MapType.PvPYard) == pvpYard &&
                MapCatalog.GetPrefab(config, MapType.CustomYard) == customYard &&
                MapCatalog.GetPrefab(null, MapType.FrontYard) == null,
                "Map prefab catalog changed representative mappings or null fallback.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(frontYard);
            UnityEngine.Object.DestroyImmediate(backSwamp);
            UnityEngine.Object.DestroyImmediate(pvpYard);
            UnityEngine.Object.DestroyImmediate(customYard);
            UnityEngine.Object.DestroyImmediate(config);
        }

        Require(MapCatalog.GetSeriesName(MapSeries.Yard) == "庭院" &&
            MapCatalog.GetSeriesName(MapSeries.Swamp) == "沼泽" &&
            MapCatalog.GetTypeName(MapType.FrontYard) == "前院" &&
            MapCatalog.GetTypeName(MapType.Basement) == "沼泽地下" &&
            MapCatalog.GetTypeName((MapType)(-1)) == "",
            "Map series/type labels changed.");

        Debug.Log("[MapCatalogMigration] PASS: 3 series labels, 8 map labels and 8 prefab mappings.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
