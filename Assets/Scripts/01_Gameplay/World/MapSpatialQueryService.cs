using System.Collections.Generic;
using UnityEngine;

/// <summary>Pure map-list queries for containment, index lookup and nearest-map selection.</summary>
public static class MapSpatialQueryService
{
    public static MapBase FindMapAtPosition(IList<MapBase> maps, Vector3 position)
    {
        if (maps == null)
            return null;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null)
                continue;

            Vector3 mapPosition = map.transform.position;
            Vector2 halfSize = map.MapHalfLengthWidth;
            if (position.x > mapPosition.x - halfSize.x &&
                position.x < mapPosition.x + halfSize.x &&
                position.y > mapPosition.y - halfSize.y &&
                position.y < mapPosition.y + halfSize.y)
            {
                return map;
            }
        }

        return null;
    }

    public static bool IsPositionInsideMap(MapBase map, Vector3 position)
    {
        if (map == null)
            return false;

        Vector3 mapPosition = map.transform.position;
        Vector2 halfSize = map.MapHalfLengthWidth;
        return position.x > mapPosition.x - halfSize.x &&
            position.x < mapPosition.x + halfSize.x &&
            position.y > mapPosition.y - halfSize.y &&
            position.y < mapPosition.y + halfSize.y;
    }

    public static int GetMapIndex(IList<MapBase> maps, MapBase map)
    {
        if (map == null || maps == null)
            return -1;

        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i] == map)
                return i;
        }

        return -1;
    }

    public static MapBase GetNearestMap(IList<MapBase> maps, Vector3 position)
    {
        if (maps == null)
            return null;

        Vector2 queryPosition = position;
        float minSqrDistance = float.MaxValue;
        MapBase result = null;
        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null)
                continue;

            Vector2 mapPosition = map.transform.position;
            float sqrDistance = (mapPosition - queryPosition).sqrMagnitude;
            if (sqrDistance < minSqrDistance)
            {
                minSqrDistance = sqrDistance;
                result = map;
            }
        }

        return result;
    }

    public static float GetMapHighestY(MapBase map)
    {
        if (map == null)
            return -1f;

        return map.transform.position.y + map.MapHalfLengthWidth.y;
    }

    public static Vector2 GetMapPosition(MapBase map)
    {
        return map != null ? (Vector2)map.transform.position : Vector2.zero;
    }
}
