using SocketSave;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class OnlineNetworkServer : NetworkBehaviour, ISkyManagerNetworkCommands
{
    private static bool TryResolveServerPlacementGrid(
        Vector2 requestedPosition,
        out Grid grid)
    {
        grid = null;

        if (!IsFinitePosition(requestedPosition) ||
            MapManager.Instance == null)
        {
            return false;
        }

        MapBase map =
            MapManager.Instance.GetCurrMap(requestedPosition);

        if (map == null ||
            map.GridList == null ||
            map.GridList.Count == 0)
        {
            return false;
        }

        Grid resolved =
            MapManager.Instance.GetGridByWorldPos(
                map,
                requestedPosition);

        if (resolved == null ||
            !map.GridList.Contains(resolved))
        {
            return false;
        }

        grid = resolved;
        return true;
    }

    private void PlacePlant(
        PlantSpawn spawn,
        PlayerInfo player,
        ulong clientId)
    {
        if (spawn == null ||
            player == null ||
            PlantManager.Instance == null ||
            MapManager.Instance == null ||
            placementContext == null ||
            !IsFinitePosition(spawn.GridPos))
        {
            return;
        }

        bool isImitater = spawn.SPcode == 2;
        if ((spawn.SPcode != 0 && spawn.SPcode != 2) ||
            BattlePlayerList.Instance == null ||
            !BattlePlayerList.Instance.CanUsePlantCard(
                player.Name,
                spawn.CardId,
                spawn.plantType,
                isImitater))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a plant placement from an unselected or cooling-down card.");
            return;
        }

        var cd =
            new UpdateCardCD
            {
                CardId = spawn.CardId,
                name = player.Name
            };

        ReversePvP(
            ref spawn.GridPos,
            player.Name);

        if (!TryResolveServerPlacementGrid(
            spawn.GridPos,
            out Grid grid))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected placement outside a map.");
            return;
        }

        var plant =
            PlantManager.Instance.GetNewPlant(
                spawn.plantType);

        if (plant == null)
            return;

        if (PlantPlacementService.CanPlacePlant(
                plant,
                grid,
                -1,
                player.Name,
                placementContext))
        {
            int needSun = -1;
            cd.OK = false;

            if (spawn.SPcode == 2)
            {
                plant.InitForCreate(
                    false,
                    null,
                    false);

                int? plantCost = placementContext.ResolvePlantCost(plant.GetPlantType());
                if (!plantCost.HasValue)
                {
                    Destroy(plant.gameObject);
                    return;
                }
                needSun = plantCost.Value;
            }

            if (!PlantPlacementService.TryPlacePlant(
                    plant,
                    grid,
                    needSun,
                    spawn.SPcode,
                    player.Name,
                    placementContext))
            {
                if (plant != null)
                    Destroy(plant.gameObject);

                cd.OK = true;
                SendJsonToClient(
                    clientId,
                    2,
                    4,
                    cd);
                return;
            }

            SendJson(2, 4, cd);

            BattlePlayerList.Instance?
                .UpdateCardCD(
                    cd.name,
                    cd.CardId,
                    cd.OK);

            placementContext.PlaceLikeColumn(
                grid,
                spawn.plantType,
                ZombieType.Nope,
                -1,
                player.Name,
                false);
        }
        else
        {
            cd.OK = true;

            SendJsonToClient(
                clientId,
                2,
                4,
                cd);

            Destroy(plant.gameObject);
        }
    }

    private void PlaceZombie(
        ZombieSpawnApply spawn,
        PlayerInfo player,
        ulong clientId)
    {
        if (spawn == null ||
            player == null ||
            ZombieManager.Instance == null ||
            MapManager.Instance == null ||
            placementContext == null ||
            !IsFinitePosition(spawn.GridPos))
        {
            return;
        }

        if (BattlePlayerList.Instance == null ||
            !BattlePlayerList.Instance.CanUseZombieCard(
                player.Name,
                spawn.CardId,
                spawn.Type))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a zombie placement from an unselected or cooling-down card.");
            return;
        }

        var cd =
            new UpdateCardCD
            {
                CardId = spawn.CardId,
                name = player.Name
            };

        ReversePvP(
            ref spawn.GridPos,
            player.Name);

        if (!TryResolveServerPlacementGrid(
            spawn.GridPos,
            out Grid grid))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected placement outside a map.");
            return;
        }

        var zombie =
            ZombieManager.Instance.GetNewZombie(
                spawn.Type);

        if (zombie == null)
            return;

        if (ZombiePlacementService.CanPlaceZombie(
                spawn.Type,
                grid,
                -1,
                player.Name,
                placementContext))
        {
            cd.OK = false;

            if (!ZombiePlacementService.TryPlaceZombie(
                    spawn.Type,
                    zombie,
                    grid,
                    -1,
                    player.Name,
                    spawn.isRat,
                    placementContext))
            {
                if (zombie != null)
                    Destroy(zombie.gameObject);

                cd.OK = true;
                SendJsonToClient(
                    clientId,
                    2,
                    4,
                    cd);
                return;
            }

            SendJson(2, 4, cd);

            BattlePlayerList.Instance?
                .UpdateCardCD(
                    cd.name,
                    cd.CardId,
                    cd.OK);

            placementContext.PlaceLikeColumn(
                grid,
                PlantType.Nope,
                spawn.Type,
                -1,
                player.Name,
                spawn.isRat);
        }
        else
        {
            cd.OK = true;

            SendJsonToClient(
                clientId,
                2,
                4,
                cd);

            Destroy(zombie.gameObject);
        }
    }

}
