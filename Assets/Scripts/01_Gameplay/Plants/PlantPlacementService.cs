using System.Collections.Generic;
using SocketSave;
using UnityEngine;

/// <summary>
/// Owns plant placement validation, transaction, replacement and grid mutation.
/// UI-facing components remain compatibility facades and supply only the
/// legacy card-cost and render-order context through IPlantPlacementContext.
/// </summary>
public static class PlantPlacementService
{
    private const int NoBasePlantExtra = 50;

    public enum PlantReplaceResult
    {
        NotStarted,
        Replaced,
        OldPlantRemoved
    }

    public static bool CanPlacePlant(
        PlantBase plant,
        Grid grid,
        int needSun,
        string placePlayer,
        IPlantPlacementContext placementContext)
    {
        if (plant == null || grid == null || LV.Instance == null ||
            PlayerManager.Instance == null)
            return false;

        if (needSun == -1)
        {
            int? resolvedCost = placementContext != null
                ? placementContext.ResolvePlantCost(plant.GetPlantType())
                : null;
            if (!resolvedCost.HasValue)
                return false;

            needSun = resolvedCost.Value;
        }

        if (LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(LVSpState.FreeDay))
        {
            needSun = 0;
        }

        if (plant.IsZombiePlant)
        {
            if (PlayerManager.Instance.GetSunNum(false, placePlayer) < needSun)
            {
                return false;
            }
        }
        else if (PlayerManager.Instance.GetSunNum(true, placePlayer) < needSun)
        {
            return false;
        }

        if (LV.Instance.CurrLVType == LVType.PvP)
        {
            if (PvPSelector.Instance == null)
                return false;

            if (grid.CurrGridType != TeamType.Normal)
            {
                bool isRedTeam = PvPSelector.Instance.RedTeamNames.Contains(placePlayer);
                if (isRedTeam && grid.CurrGridType == TeamType.BlueTeam)
                {
                    return false;
                }

                if (!isRedTeam && grid.CurrGridType == TeamType.RedTeam)
                {
                    return false;
                }
            }

            if (grid.CurrPlantBase != null &&
                !PvPSelector.Instance.IsSameTeam(placePlayer, grid.CurrPlantBase.PlacePlayer))
            {
                return false;
            }
        }

        if (grid.IceRoadNum > 0 ||
            (grid.Vases != null && grid.Vases.Count > 0) ||
            grid.HaveCrater ||
            grid.isOccupied ||
            grid.isEmpty)
        {
            return false;
        }

        if (plant.GetPlantType() == PlantType.Gravebuster)
        {
            return grid.HaveGraveStone && grid.CurrPlantBase == null;
        }

        if (grid.HaveGraveStone)
            return false;

        if (!plant.isHaveSpecialCheck)
        {
            if (plant.BasePlant == PlantType.Nope)
                return CanPlaceOnGridWithPlayerPermission(plant, grid, placePlayer);

            if (grid.CurrPlantBase != null)
            {
                if (grid.CurrPlantBase.GetPlantType() == plant.BasePlant &&
                    grid.CurrPlantBase.CarryPlant == null)
                {
                    return true;
                }

                if (grid.CurrPlantBase.CarryPlant != null &&
                    grid.CurrPlantBase.CarryPlant.GetPlantType() == plant.BasePlant)
                {
                    return true;
                }
            }

            if (plant.BasePlantSunNum < 0 || needSun == -2)
            {
                return CanPlaceOnGridWithPlayerPermission(plant, grid, placePlayer);
            }

            int requiredSun = needSun + plant.BasePlantSunNum + NoBasePlantExtra;
            if (PlayerManager.Instance.GetSunNum(true, placePlayer) >= requiredSun)
            {
                return CanPlaceOnGridWithPlayerPermission(plant, grid, placePlayer);
            }
        }
        else if (plant.SpecialPlantCheck(grid, needSun, placePlayer))
        {
            return true;
        }

        return false;
    }

    private static bool CanPlaceOnGridWithPlayerPermission(
        PlantBase plant,
        Grid grid,
        string placePlayer)
    {
        GameManager gameManager = GameManager.Instance;
        var localSave = gameManager != null ? gameManager.LocalPlayerSave : null;
        bool allowFirstAidNut = localSave != null &&
            ((localSave.SpItems != null &&
              localSave.SpItems.Contains(SpItem.FirstAidNut)) ||
             placePlayer != localSave.playerName);

        return PlantPlacementRules.CanPlaceOnGrid(plant, grid, allowFirstAidNut);
    }

    public static bool TryPlacePlant(
        PlantBase plant,
        Grid grid,
        int needSun,
        int spCode,
        string placePlayer,
        IPlantPlacementContext placementContext)
    {
        if (plant == null || grid == null || placementContext == null ||
            PlantManager.Instance == null || PlayerManager.Instance == null ||
            LV.Instance == null || GameManager.Instance == null ||
            MapManager.Instance == null)
            return false;

        MapBase placementMap = MapManager.Instance.GetCurrMap(grid.Position);
        if (placementMap == null || placementMap.GridList == null ||
            !placementMap.GridList.Contains(grid))
        {
            Debug.LogWarning(
                "[PlantPlacement] Rejected a grid that is not owned by the map resolved from its world position.",
                plant);
            return false;
        }

        plant.PlacePlayer = placePlayer;

        bool sendOnlineSpawn =
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null;
        if (sendOnlineSpawn && LV.Instance.CurrLVType == LVType.PvP &&
            (PvPSelector.Instance == null || SpectatorList.Instance == null))
        {
            Debug.LogError(
                "[PlantPlacement] Refusing online PvP placement because PvPSelector or SpectatorList is not initialized.",
                plant);
            return false;
        }

        int onlineId = sendOnlineSpawn
            ? OnlineNetworkServer.Instance.ItemId
            : 0;
        PlantType spawnedPlantType = plant.GetPlantType();

        if (spCode == 2)
        {
            PlantBase imitaterBase = PlantManager.Instance.GetNewPlant(PlantType.Imitater);
            Imitater component = imitaterBase != null ? imitaterBase.GetComponent<Imitater>() : null;
            if (component == null)
            {
                if (imitaterBase != null)
                    Object.Destroy(imitaterBase.gameObject);
                Object.Destroy(plant.gameObject);
                return false;
            }

            component.CopyPlantInfo(plant);
            component.PlacePlayer = placePlayer;
            // Preserve the network identity when the temporary selected plant
            // is replaced by the Imitater instance on host and remote clients.
            component.OnlineId = plant.OnlineId;
            plant.Dead(false, 0f, true, false);
            plant = component;
        }

        if (sendOnlineSpawn)
            plant.OnlineId = onlineId;

        if (needSun == -1)
        {
            int? resolvedCost = placementContext.ResolvePlantCost(plant.GetPlantType());
            if (resolvedCost.HasValue)
                needSun = resolvedCost.Value;
        }

        if (LV.Instance.LvSpStates != null &&
            LV.Instance.LvSpStates.Contains(LVSpState.FreeDay))
            needSun = 0;

        if (!plant.InitForPlace(grid, placementContext.CurrentOrderNum, spCode != 3))
        {
            Debug.LogWarning(
                "[PlantPlacement] Initialization failed; the placement was not committed or published.",
                plant);
            return false;
        }

        if (PlantManager.Instance.plants == null)
            PlantManager.Instance.plants = new List<PlantBase>();
        if (!PlantManager.Instance.plants.Contains(plant))
            PlantManager.Instance.plants.Add(plant);

        GameManager gameManager = GameManager.Instance;
        var localSave = gameManager != null ? gameManager.LocalPlayerSave : null;
        bool isLocalPlayer = localSave != null && placePlayer == localSave.playerName;
        ApplyGridInfo(plant, grid, needSun, placePlayer, isLocalPlayer);

        placementContext.AdvanceOrder();

        if (needSun == -2)
            needSun = 0;

        PlayerManager.Instance.AddSunNum(
            -needSun,
            !plant.IsZombiePlant,
            placePlayer);

        if (spCode == 1)
            plant.OpenBlackAndWhite(true);

        if (LV.Instance.CurrLVType == LVType.PvP &&
            PvPSelector.Instance != null &&
            SpectatorList.Instance != null &&
            !PvPSelector.Instance.IsSameTeam(placePlayer))
        {
            plant.RatThis(true);
        }

        plant.PlaceOverEvent();

        if (sendOnlineSpawn)
        {
            // Publish only after map membership, plant initialization and grid
            // ownership have all succeeded on the authoritative host.
            PlantSpawn plantSpawn = new PlantSpawn
            {
                OnlineId = onlineId,
                plantType = spawnedPlantType,
                PlacePlayer = placePlayer,
                GridPos = grid.Position,
                SPcode = spCode
            };

            if (LV.Instance.CurrLVType == LVType.PvP &&
                !PvPSelector.Instance.IsSameTeam(placePlayer))
            {
                plantSpawn.GridPos = new Vector2(-grid.Position.x, grid.Position.y);
            }

            OnlineNetworkServer.Instance.SpawnPlant(plantSpawn);
        }

        return true;
    }

    public static PlantReplaceResult TryReplacePlant(
        PlantBase plant,
        PlantType type,
        IPlantPlacementContext placementContext)
    {
        if (plant == null ||
            !plant.gameObject.activeInHierarchy ||
            plant.currGrid == null ||
            placementContext == null ||
            PlantManager.Instance == null ||
            PlayerManager.Instance == null ||
            LV.Instance == null ||
            GameManager.Instance == null ||
            MapManager.Instance == null)
        {
            return PlantReplaceResult.NotStarted;
        }

        bool sendOnlineSpawn =
            GameManager.Instance.isServer &&
            OnlineNetworkServer.Instance != null;

        if (sendOnlineSpawn &&
            LV.Instance.CurrLVType == LVType.PvP &&
            (PvPSelector.Instance == null || SpectatorList.Instance == null))
        {
            return PlantReplaceResult.NotStarted;
        }

        PlantBase newPlant = PlantManager.Instance.GetNewPlant(type);
        if (newPlant == null)
            return PlantReplaceResult.NotStarted;

        newPlant.PlacePlayer = plant.PlacePlayer;
        Grid currentGrid = plant.currGrid;

        // From this point the old plant is consumed, even if placement later fails.
        plant.Dead();

        if (!TryPlacePlant(
                newPlant,
                currentGrid,
                -2,
                3,
                newPlant.PlacePlayer,
                placementContext))
        {
            if (newPlant != null)
                Object.Destroy(newPlant.gameObject);

            Debug.LogError(
                "[PlantPlacement] Frozen evolution removed the old plant but failed to place its replacement.",
                plant);
            return PlantReplaceResult.OldPlantRemoved;
        }

        return PlantReplaceResult.Replaced;
    }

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
