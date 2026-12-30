using System;
using System.IO;
using UnityEngine;

public static class MapEnvironmentObjectFactoryMigration
{
    public static void ValidateCurrentProject()
    {
        string managerPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapManager.cs"));
        string managerSource = MapManagerSource.Read(managerPath);
        string servicePath = Path.GetFullPath(Path.Combine(Application.dataPath, "Scripts/01_Gameplay/World/MapEnvironmentObjectFactory.cs"));
        string serviceSource = File.ReadAllText(servicePath);

        Require(managerSource.Contains("MapEnvironmentObjectFactory.CreateGraveStone(prefab, grid, map)"),
            "MapManager grave-stone facade no longer delegates to MapEnvironmentObjectFactory.");
        Require(managerSource.Contains("MapEnvironmentObjectFactory.CreateCrater(GameManager.Instance.GameConf.Crater, grid)"),
            "MapManager crater facade no longer delegates to MapEnvironmentObjectFactory.");

        int graveInit = serviceSource.IndexOf("graveStone.CreateInit(grid)", StringComparison.Ordinal);
        int graveParent = serviceSource.IndexOf("graveStone.transform.SetParent(ownerMap.transform)", StringComparison.Ordinal);
        Require(graveInit >= 0 && graveParent > graveInit,
            "Grave-stone initialization must occur before parenting, matching the previous order.");

        int craterLookup = serviceSource.IndexOf("instance.GetComponent<Crater>()", StringComparison.Ordinal);
        int craterPosition = serviceSource.IndexOf("instance.transform.position = grid.Position + new Vector2(0f, -0.3f)", StringComparison.Ordinal);
        int craterInit = serviceSource.IndexOf("crater.CreateInit(grid.isWaterGrid, grid)", StringComparison.Ordinal);
        Require(craterLookup >= 0 && craterPosition > craterLookup && craterInit > craterPosition,
            "Crater component lookup, offset and initialization order changed.");
        Require(serviceSource.Contains("Object.Destroy(instance)") &&
            serviceSource.Contains("Crater prefab has no Crater component"),
            "A malformed crater prefab must still be rejected and destroyed.");

        Require(MapEnvironmentObjectFactory.CreateGraveStone(null, null, null) == null &&
            MapEnvironmentObjectFactory.CreateCrater(null, null) == null,
            "Environment object factories must safely reject missing prefab/grid/map inputs.");

        Debug.Log("[MapEnvironmentObjectFactoryMigration] PASS: prefab guards, grave-stone parenting order and crater initialization contract.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
