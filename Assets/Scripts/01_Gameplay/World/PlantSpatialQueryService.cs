using System.Collections.Generic;
using UnityEngine;

/// <summary>Plant selection and spatial query rules over a map's current grid state.</summary>
public static class PlantSpatialQueryService
{
    public static PlantBase GetMinDistancePlant(MapBase map, Vector2 worldPosition, int line, bool getHypno)
    {
        return GetMinDistancePlant(map, worldPosition, line, false, getHypno, false);
    }

    public static PlantBase GetMinDistancePlant(MapBase map, Vector2 worldPosition, int line, bool getLeft, bool getHypno)
    {
        return GetMinDistancePlant(map, worldPosition, line, getLeft, getHypno, true);
    }

    private static PlantBase GetMinDistancePlant(MapBase map, Vector2 worldPosition, int line, bool getLeft, bool getHypno, bool filterDirection)
    {
        if (map == null || map.GridList == null)
            return null;

        float minSqrDistance = float.MaxValue;
        Grid nearestGrid = null;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid candidate = map.GridList[i];
            if (candidate == null || candidate.Point.y != line)
                continue;

            PlantBase plant = candidate.CurrPlantBase;
            if (plant == null || !plant.ZombieCanEat || plant.isHypno != getHypno)
                continue;

            if (filterDirection)
            {
                bool isInDirection = getLeft
                    ? candidate.Position.x < worldPosition.x
                    : candidate.Position.x >= worldPosition.x;
                if (!isInDirection)
                    continue;
            }

            float sqrDistance = (worldPosition - candidate.Position).sqrMagnitude;
            if (sqrDistance < minSqrDistance)
            {
                minSqrDistance = sqrDistance;
                nearestGrid = candidate;
            }
        }

        return nearestGrid != null ? nearestGrid.CurrPlantBase : null;
    }

    public static Grid GetLastPlantGrid(MapBase map, Vector2 worldPosition, int line, bool getLeft, bool getHypno)
    {
        if (map == null || map.GridList == null)
            return null;

        float maxSqrDistance = 0f;
        Grid result = null;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid candidate = map.GridList[i];
            if (candidate == null || candidate.Point.y != line)
                continue;

            PlantBase plant = candidate.CurrPlantBase;
            if (plant == null || !plant.ZombieCanEat || plant.isHypno != getHypno)
                continue;

            bool isInDirection = getLeft
                ? candidate.Position.x < worldPosition.x
                : candidate.Position.x >= worldPosition.x;
            if (!isInDirection)
                continue;

            float sqrDistance = (worldPosition - candidate.Position).sqrMagnitude;
            if (sqrDistance > maxSqrDistance)
            {
                maxSqrDistance = sqrDistance;
                result = candidate;
            }
        }
        return result;
    }

    public static List<PlantBase> GetAllPlant(MapBase map, bool getHypno)
    {
        List<PlantBase> result = new List<PlantBase>();
        if (map == null || map.GridList == null)
            return result;

        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid == null)
                continue;

            PlantBase plant = grid.CurrPlantBase;
            if (plant != null && plant.isHypno == getHypno)
                result.Add(plant);
        }
        return result;
    }

    public static List<PlantBase> GetAroundPlant(MapBase map, Vector3 position, float distance, bool getHypno)
    {
        List<PlantBase> result = new List<PlantBase>();
        if (distance <= 0f || map == null || map.GridList == null)
            return result;

        float maxSqrDistance = distance * distance;
        Vector2 queryPosition = position;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid == null)
                continue;

            PlantBase plant = grid.CurrPlantBase;
            if (plant == null || plant.isHypno != getHypno)
                continue;

            if ((grid.Position - queryPosition).sqrMagnitude < maxSqrDistance)
                result.Add(plant);
        }
        return result;
    }

    public static List<PlantBase> GetLinePlant(MapBase map, Vector3 position, int line, float distance, bool getHypno)
    {
        List<PlantBase> result = new List<PlantBase>();
        if (distance <= 0f || map == null || map.GridList == null)
            return result;

        float maxSqrDistance = distance * distance;
        Vector2 queryPosition = position;
        for (int i = 0; i < map.GridList.Count; i++)
        {
            Grid grid = map.GridList[i];
            if (grid == null || grid.Point.y != line)
                continue;

            PlantBase plant = grid.CurrPlantBase;
            if (plant == null || plant.isHypno != getHypno)
                continue;

            if ((grid.Position - queryPosition).sqrMagnitude < maxSqrDistance)
                result.Add(plant);
        }
        return result;
    }
}
