using System.Collections.Generic;
using UnityEngine;

public partial class SeedBank
{
    public void LikeColumnPlace(
        Grid grid,
        PlantType plantType,
        ZombieType zombieType,
        int SPCode,
        string Name,
        bool isRat)
    {
        if (grid == null ||
            LV.Instance == null ||
            LV.Instance.LvSpStates == null ||
            !LV.Instance.LvSpStates.Contains(LVSpState.PlantLikeColumn) ||
            MapManager.Instance == null)
            return;

        List<Grid> columnGrids =
            MapManager.Instance.GetColumnGrids(
                grid.Position
            );

        if (columnGrids == null)
            return;

        for (int i = 0; i < columnGrids.Count; i++)
        {
            Grid candidateGrid = columnGrids[i];
            if (candidateGrid == null || candidateGrid == grid)
                continue;

            if (plantType != PlantType.Nope)
            {
                if (PlantManager.Instance == null)
                    return;

                PlantBase newPlant =
                    PlantManager.Instance.GetNewPlant(
                        plantType
                    );

                if (newPlant == null)
                    continue;

                if (CheckPlant(
                        newPlant,
                        candidateGrid,
                        -1,
                        Name))
                {
                    if (!PlantConfirm(
                        newPlant,
                        candidateGrid,
                        -1,
                        SPCode,
                        Name
                    ))
                    {
                        Object.Destroy(newPlant.gameObject);
                    }
                }
                else
                {
                    Object.Destroy(newPlant.gameObject);
                }
            }
            else if (zombieType != ZombieType.Nope)
            {
                if (ZombieManager.Instance == null)
                    return;

                ZombieBase newZombie =
                    ZombieManager.Instance.GetNewZombie(
                        zombieType
                    );

                if (newZombie == null)
                    continue;

                newZombie.CreateInit(
                    false,
                    null,
                    isRat
                );

                if (CheckZombie(
                        zombieType,
                        candidateGrid,
                        -1,
                        Name))
                {
                    ZombieConfirm(
                        zombieType,
                        newZombie,
                        candidateGrid,
                        -1,
                        Name,
                        isRat
                    );
                }
                else
                {
                    Object.Destroy(newZombie.gameObject);
                }
            }
        }
    }

    public bool CheckPlant(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        string PlacePlayer)
    {
        return PlantPlacementService.CanPlacePlant(
            plant,
            grid,
            NeedSun,
            PlacePlayer,
            this);
    }

    public bool PlantConfirm(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        int SPcode,
        string PlacePlayer)
    {
        return PlantPlacementService.TryPlacePlant(
            plant,
            grid,
            NeedSun,
            SPcode,
            PlacePlayer,
            this);
    }

    int IPlantPlacementContext.CurrentOrderNum => CurrOrderNum;

    int? IPlantPlacementContext.ResolvePlantCost(PlantType plantType)
    {
        UIPlantCardNC card = GetPlantNc(plantType);
        return card != null ? (int?)card.NeedNum : null;
    }

    void IPlantPlacementContext.AdvanceOrder()
    {
        CurrOrderNum++;
    }

    public void SetGridInfo(
        PlantBase plant,
        Grid grid,
        int NeedSun,
        string PlacePlayer)
    {
        GameManager gameManager = GameManager.Instance;
        var localSave = gameManager != null ? gameManager.LocalPlayerSave : null;
        bool isLocalPlayer = localSave != null &&
            PlacePlayer == localSave.playerName;

        PlantPlacementService.ApplyGridInfo(
            plant,
            grid,
            NeedSun,
            PlacePlayer,
            isLocalPlayer);
    }

    public bool CheckZombie(
        ZombieType type2,
        Grid grid,
        int NeedMoon,
        string PlacePlayer)
    {
        return ZombiePlacementService.CanPlaceZombie(
            type2,
            grid,
            NeedMoon,
            PlacePlayer,
            this);
    }

    public bool ZombieConfirm(
        ZombieType type,
        ZombieBase zombie,
        Grid grid,
        int NeedMoon,
        string PlacePlayer,
        bool ratZombie)
    {
        return ZombiePlacementService.TryPlaceZombie(
            type,
            zombie,
            grid,
            NeedMoon,
            PlacePlayer,
            ratZombie,
            this);
    }

    int? IZombiePlacementContext.ResolveZombieCost(ZombieType zombieType)
    {
        UIPlantCardNC card = GetZombieNc(zombieType);
        return card != null ? (int?)card.NeedNum : null;
    }

    public enum PlantReplaceResult
    {
        NotStarted,
        Replaced,
        OldPlantRemoved
    }

    public void ReplacePlant(
        PlantBase plant,
        PlantType type)
    {
        TryReplacePlant(plant, type);
    }

    public PlantReplaceResult TryReplacePlant(
        PlantBase plant,
        PlantType type)
    {
        PlantPlacementService.PlantReplaceResult result =
            PlantPlacementService.TryReplacePlant(plant, type, this);

        switch (result)
        {
            case PlantPlacementService.PlantReplaceResult.Replaced:
                return PlantReplaceResult.Replaced;
            case PlantPlacementService.PlantReplaceResult.OldPlantRemoved:
                return PlantReplaceResult.OldPlantRemoved;
            default:
                return PlantReplaceResult.NotStarted;
        }
    }
}
