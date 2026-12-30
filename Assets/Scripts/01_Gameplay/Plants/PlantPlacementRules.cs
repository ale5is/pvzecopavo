/// <summary>
/// Gameplay rules for placing plants on a grid. UI components may provide
/// player-specific permissions, but the compatibility rules live here.
/// </summary>
public static class PlantPlacementRules
{
    public static bool CanPlaceOnGrid(
        PlantBase plant,
        Grid grid,
        bool allowFirstAidNut)
    {
        if (plant == null || grid == null)
            return false;

        PlantBase current = grid.CurrPlantBase;
        if (current != null)
        {
            if (current.isHypno)
                return false;

            if (allowFirstAidNut && CanUseFirstAidNut(plant.GetPlantType()))
            {
                if (current.GetPlantType() == plant.GetPlantType() &&
                    current.Hp <= current.MaxHp / 3f * 2f)
                    return true;

                if (current.CarryPlant != null &&
                    current.CarryPlant.GetPlantType() == plant.GetPlantType() &&
                    current.CarryPlant.Hp <= current.CarryPlant.MaxHp / 3f * 2f)
                    return true;

                if (current.ProtectPlant != null &&
                    current.ProtectPlant.GetPlantType() == plant.GetPlantType() &&
                    current.ProtectPlant.Hp <= current.ProtectPlant.MaxHp / 3f * 2f)
                    return true;
            }

            if (!plant.CanCarryed && !plant.isProtectPlant)
                return false;

            if (current.CanPlaceOnWater &&
                current.CanCarryOtherPlant &&
                !plant.CanPlaceOnWaterCarry)
                return false;

            if (current.CanCarryOtherPlant &&
                !plant.CanCarryOtherPlant &&
                current.CarryPlant == null &&
                !plant.isProtectPlant)
                return true;

            if (plant.isProtectPlant &&
                current.CanProtect &&
                current.ProtectPlant == null &&
                (current.CarryPlant == null || current.CarryPlant.CanProtect))
                return true;

            if (current.isProtectPlant &&
                plant.CanProtect &&
                plant.CanPlaceOnGrass)
                return true;

            if (!current.CanCarryOtherPlant &&
                plant.CanCarryOtherPlant &&
                current.CanCarryed &&
                current.GetPlantType() != PlantType.CobCannon)
            {
                if (plant.CanPlaceOnWater &&
                    (grid.isHavePuddle || grid.isWaterGrid) &&
                    !current.CanPlaceOnWater &&
                    current.GetPlantType() != PlantType.PotatoMine)
                    return true;

                if (plant.CanPlaceOnGrass && !grid.isWaterGrid)
                    return true;
            }
        }
        else
        {
            if (!grid.isWaterGrid &&
                !grid.isHavePuddle &&
                !grid.isHardGrid &&
                plant.CanPlaceOnGrass)
                return true;

            if (grid.isWaterGrid && !grid.IsIce && plant.CanPlaceOnWater)
                return true;

            if ((grid.isHardGrid || (grid.isWaterGrid && grid.IsIce)) &&
                plant.CanPlaceOnHardGround)
                return true;

            if (grid.isHavePuddle && plant.CanPlaceOnPuddle)
                return true;
        }

        return false;
    }

    public static bool CanUseFirstAidNut(PlantType type)
    {
        return type == PlantType.WallNut ||
               type == PlantType.Tallnut ||
               type == PlantType.Pumpkin ||
               type == PlantType.Garlic;
    }
}
