using UnityEngine;

/// <summary>
/// Applies the gameplay relationships between a plant and the other plants
/// already occupying its grid. UI-facing components remain compatibility
/// facades, while the actual grid mutation lives in gameplay.
/// </summary>
public static class PlantPlacementService
{
    private const int NoBasePlantExtra = 50;

    public static void ApplyGridInfo(
        PlantBase plant,
        Grid grid,
        int needSun,
        string placePlayer,
        bool isLocalPlayer)
    {
        if (plant == null || grid == null || MapManager.Instance == null)
            return;

        if (plant.isHaveSpecialCheck)
        {
            plant.SpCheckInitPlace();
        }
        else if (plant.BasePlant != PlantType.Nope)
        {
            bool flag = true;

            MapManager.Instance.PlantnoFlash(plant.BasePlant);

            if (grid.CurrPlantBase != null &&
                grid.CurrPlantBase.CanCarryOtherPlant &&
                grid.CurrPlantBase.GetPlantType() != plant.BasePlant)
            {
                if (grid.CurrPlantBase.CarryPlant != null)
                {
                    grid.CurrPlantBase.CarryPlant.Dead();
                    flag = false;
                }

                plant.transform.SetParent(grid.CurrPlantBase.transform);
                grid.CurrPlantBase.CarryPlant = plant;
            }
            else if (grid.CurrPlantBase != null)
            {
                if (grid.CurrPlantBase.GetPlantType() != plant.BasePlant &&
                    grid.CurrPlantBase.isProtectPlant)
                {
                    plant.ProtectPlant = grid.CurrPlantBase;
                    plant.ProtectPlant.transform.SetParent(plant.transform);
                }
                else if (grid.CurrPlantBase.ProtectPlant != null)
                {
                    plant.ProtectPlant = grid.CurrPlantBase.ProtectPlant;
                    grid.CurrPlantBase.ProtectPlant = null;
                    plant.ProtectPlant.transform.SetParent(plant.transform);
                    grid.CurrPlantBase.Dead();
                    flag = false;
                }
                else
                {
                    grid.CurrPlantBase.Dead();
                    flag = false;
                }

                grid.CurrPlantBase = plant;
            }
            else
            {
                grid.CurrPlantBase = plant;
            }

            if (flag && plant.BasePlantSunNum >= 0 && needSun != -2)
            {
                PlayerManager.Instance.AddSunNum(
                    -(plant.BasePlantSunNum + NoBasePlantExtra),
                    true,
                    placePlayer);
            }
        }
        else if (grid.CurrPlantBase != null)
        {
            if (PlantPlacementRules.CanUseFirstAidNut(plant.GetPlantType()) &&
                grid.CurrPlantBase.GetPlantType() == plant.GetPlantType())
            {
                plant.ProtectPlant = grid.CurrPlantBase.ProtectPlant;
                grid.CurrPlantBase.Dead();
                grid.CurrPlantBase = plant;

                if (plant.ProtectPlant != null)
                {
                    plant.ProtectPlant.transform.SetParent(plant.transform);
                }

                if (isLocalPlayer)
                {
                    StatsRecorder.AddStatsNum(StatsEnum.NutFirstAidNum);
                }
            }
            else if (
                PlantPlacementRules.CanUseFirstAidNut(plant.GetPlantType()) &&
                grid.CurrPlantBase.CarryPlant != null &&
                grid.CurrPlantBase.CarryPlant.GetPlantType() == plant.GetPlantType())
            {
                grid.CurrPlantBase.CarryPlant.Dead();
                plant.transform.SetParent(grid.CurrPlantBase.transform);
                grid.CurrPlantBase.CarryPlant = plant;

                if (isLocalPlayer)
                {
                    StatsRecorder.AddStatsNum(StatsEnum.NutFirstAidNum);
                }
            }
            else if (
                plant.isProtectPlant &&
                PlantPlacementRules.CanUseFirstAidNut(plant.GetPlantType()) &&
                grid.CurrPlantBase.ProtectPlant != null &&
                grid.CurrPlantBase.ProtectPlant.GetPlantType() == plant.GetPlantType())
            {
                grid.CurrPlantBase.ProtectPlant.Dead();
                plant.transform.SetParent(grid.CurrPlantBase.transform);
                grid.CurrPlantBase.ProtectPlant = plant;

                if (isLocalPlayer)
                {
                    StatsRecorder.AddStatsNum(StatsEnum.NutFirstAidNum);
                }
            }
            else if (grid.CurrPlantBase.CanCarryOtherPlant && !plant.isProtectPlant)
            {
                plant.transform.SetParent(grid.CurrPlantBase.transform);
                grid.CurrPlantBase.CarryPlant = plant;
            }
            else if (plant.isProtectPlant)
            {
                grid.CurrPlantBase.ProtectPlant = plant;
                plant.transform.SetParent(grid.CurrPlantBase.transform);
            }
            else if (grid.CurrPlantBase.isProtectPlant && !plant.CanCarryOtherPlant)
            {
                grid.CurrPlantBase.transform.SetParent(plant.transform);
                plant.ProtectPlant = grid.CurrPlantBase;
                grid.CurrPlantBase = plant;
            }
            else if (!grid.CurrPlantBase.CanCarryOtherPlant && plant.CanCarryOtherPlant)
            {
                grid.CurrPlantBase.transform.SetParent(plant.transform);

                if (grid.CurrPlantBase.isProtectPlant)
                {
                    plant.ProtectPlant = grid.CurrPlantBase;
                }
                else
                {
                    plant.CarryPlant = grid.CurrPlantBase;
                }

                grid.CurrPlantBase.transform.position +=
                    new Vector3(plant.CarryOffset.x, plant.CarryOffset.y);

                if (grid.CurrPlantBase.ProtectPlant != null)
                {
                    plant.ProtectPlant = grid.CurrPlantBase.ProtectPlant;
                    plant.ProtectPlant.transform.SetParent(plant.transform);
                    grid.CurrPlantBase.ProtectPlant = null;
                }

                grid.CurrPlantBase = plant;
            }
        }
        else
        {
            grid.CurrPlantBase = plant;
        }
    }
}
