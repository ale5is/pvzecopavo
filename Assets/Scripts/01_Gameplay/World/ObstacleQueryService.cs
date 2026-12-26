using System.Collections.Generic;
using UnityEngine;

/// <summary>Read-only filtering of the active obstacle registry.</summary>
public static class ObstacleQueryService
{
    public static List<Obstacle> GetAllOnMap(IList<Obstacle> obstacles, MapBase map)
    {
        List<Obstacle> result = new List<Obstacle>();
        if (map == null || obstacles == null)
            return result;

        for (int i = 0; i < obstacles.Count; i++)
        {
            Obstacle obstacle = obstacles[i];
            if (obstacle != null && obstacle.CurrMap == map)
                result.Add(obstacle);
        }

        return result;
    }

    public static List<Obstacle> GetWithinDistance(IList<Obstacle> obstacles, Vector2 position, float distance)
    {
        List<Obstacle> result = new List<Obstacle>();
        if (obstacles == null || distance <= 0f)
            return result;

        float maxSqrDistance = distance * distance;
        for (int i = 0; i < obstacles.Count; i++)
        {
            Obstacle obstacle = obstacles[i];
            if (obstacle == null)
                continue;

            Vector2 obstaclePosition = obstacle.transform.position;
            if ((position - obstaclePosition).sqrMagnitude < maxSqrDistance)
                result.Add(obstacle);
        }

        return result;
    }
}
