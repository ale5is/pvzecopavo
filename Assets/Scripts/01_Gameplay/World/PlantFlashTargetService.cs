using System.Collections.Generic;

/// <summary>Finds the plant or carried-plant targets for map-wide flash commands.</summary>
public static class PlantFlashTargetService
{
    public static List<PlantBase> GetTargets(IList<MapBase> maps, PlantType plantType, bool startingFlash)
    {
        List<PlantBase> targets = new List<PlantBase>();
        if (maps == null)
            return targets;

        for (int i = 0; i < maps.Count; i++)
        {
            MapBase map = maps[i];
            if (map == null || map.GridList == null)
                continue;

            List<Grid> grids = map.GridList;
            for (int j = 0; j < grids.Count; j++)
            {
                Grid grid = grids[j];
                PlantBase plant = grid != null ? grid.CurrPlantBase : null;
                if (plant == null)
                    continue;

                if (startingFlash)
                {
                    if (!plant.isHypno && plant.GetPlantType() == plantType)
                        targets.Add(plant);
                    else if (plant.CarryPlant != null &&
                        !plant.CarryPlant.isHypno &&
                        plant.CarryPlant.GetPlantType() == plantType)
                        targets.Add(plant.CarryPlant);
                }
                else
                {
                    if (plant.GetPlantType() == plantType)
                        targets.Add(plant);
                    else if (plant.CarryPlant != null &&
                        plant.CarryPlant.GetPlantType() == plantType)
                        targets.Add(plant.CarryPlant);
                }
            }
        }

        return targets;
    }
}
