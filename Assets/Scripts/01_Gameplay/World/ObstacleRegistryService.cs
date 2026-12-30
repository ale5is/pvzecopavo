using System.Collections.Generic;

/// <summary>Maintains the unique active-obstacle list owned by MapManager.</summary>
public static class ObstacleRegistryService
{
    public static List<Obstacle> Register(List<Obstacle> obstacles, Obstacle obstacle)
    {
        if (obstacle == null)
            return obstacles;

        if (obstacles == null)
            obstacles = new List<Obstacle>();

        if (!obstacles.Contains(obstacle))
            obstacles.Add(obstacle);

        return obstacles;
    }

    public static void Unregister(List<Obstacle> obstacles, Obstacle obstacle)
    {
        if (obstacles != null && obstacle != null)
            obstacles.Remove(obstacle);
    }
}
