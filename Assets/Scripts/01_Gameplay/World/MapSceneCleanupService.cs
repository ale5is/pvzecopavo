using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns ordered teardown of transient world objects and runtime maps.</summary>
public static class MapSceneCleanupService
{
    public static void ResetScene(
        List<Iceroad> iceRoads,
        List<Puddle> puddles,
        List<MapBase> maps,
        List<PortalController> portals,
        List<Obstacle> obstacles)
    {
        List<Iceroad> iceRoadSnapshot = new List<Iceroad>(iceRoads);
        for (int i = 0; i < iceRoadSnapshot.Count; i++)
        {
            if (iceRoadSnapshot[i] != null)
                iceRoadSnapshot[i].Dead();
        }
        iceRoads.Clear();

        // Puddle teardown can overlap with its own lifecycle callbacks; iterate a snapshot.
        List<Puddle> puddleSnapshot = new List<Puddle>(puddles);
        for (int i = 0; i < puddleSnapshot.Count; i++)
        {
            if (puddleSnapshot[i] != null)
                puddleSnapshot[i].Destroy();
        }
        puddles.Clear();

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null)
                continue;

            List<Grid> gridList = map.GridList;
            if (gridList != null)
            {
                for (int j = 0; j < gridList.Count; j++)
                {
                    if (gridList[j] != null)
                        gridList[j].DesToryGrid();
                }
            }

            map.StopAllCoroutines();
            Object.Destroy(map.gameObject);
        }
        maps.Clear();

        // Portal objects are children of the maps and are destroyed with them.
        // Clear the registry so repeated resets do not retain stale Unity references.
        portals.Clear();

        List<Obstacle> obstacleSnapshot = new List<Obstacle>(obstacles);
        for (int i = 0; i < obstacleSnapshot.Count; i++)
        {
            if (obstacleSnapshot[i] != null)
                obstacleSnapshot[i].DestroyThis();
        }
        obstacles.Clear();
    }
}
