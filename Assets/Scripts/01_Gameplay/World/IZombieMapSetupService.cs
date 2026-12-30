using System.Collections.Generic;

/// <summary>Applies the start-plant placement boundary used by IZombie maps.</summary>
public static class IZombieMapSetupService
{
    public static int GetStartPlantStripe(IList<List<PlantType>> startPlantData)
    {
        if (startPlantData == null || startPlantData.Count == 0 || startPlantData[0] == null)
            return 0;

        return startPlantData[0].Count - 1;
    }

    public static void ApplyZombiePlacementBoundary(MapBase map, int stripe)
    {
        if (map == null || map.GridList == null)
            return;

        List<Grid> grids = map.GridList;
        for (int i = 0; i < grids.Count; i++)
        {
            Grid grid = grids[i];
            if (grid != null)
                grid.CanPlaceZombie = grid.Point.x > stripe;
        }
    }
}
