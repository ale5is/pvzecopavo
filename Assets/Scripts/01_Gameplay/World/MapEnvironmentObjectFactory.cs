using UnityEngine;

/// <summary>Creates map-owned grave stones and crater world objects from configured prefabs.</summary>
public static class MapEnvironmentObjectFactory
{
    public static GraveStone CreateGraveStone(GraveStone prefab, Grid grid, MapBase ownerMap)
    {
        if (prefab == null || grid == null || ownerMap == null)
            return null;

        GraveStone graveStone = Object.Instantiate(prefab);
        if (graveStone == null)
            return null;

        graveStone.CreateInit(grid);
        graveStone.transform.SetParent(ownerMap.transform);
        return graveStone;
    }

    public static GameObject CreateCrater(GameObject prefab, Grid grid)
    {
        if (prefab == null || grid == null)
            return null;

        GameObject instance = Object.Instantiate(prefab);
        if (instance == null)
            return null;

        Crater crater = instance.GetComponent<Crater>();
        if (crater == null)
        {
            Debug.LogError("[MapManager] Crater prefab has no Crater component.");
            Object.Destroy(instance);
            return null;
        }

        instance.transform.position = grid.Position + new Vector2(0f, -0.3f);
        crater.CreateInit(grid.isWaterGrid, grid);
        return instance;
    }
}
