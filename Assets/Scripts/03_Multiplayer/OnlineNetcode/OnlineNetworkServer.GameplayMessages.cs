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
    private void ProcessGameMessage(
        byte type,
        string msg,
        PlayerInfo player,
        ulong clientId)
    {
        if (player == null)
            return;

        // Spectators may leave spectator mode, but cannot issue gameplay,
        // team, preview, or cooldown messages while spectating in PvP.
        if (LV.Instance?.CurrLVType == LVType.PvP &&
            SpectatorList.Instance != null &&
            SpectatorList.Instance.IsSpectator(player.Name) &&
            type != 13)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a game message from a PvP spectator.");
            return;
        }

        if (type == 0)
        {
            PlacePlant(
                JsonUtility.FromJson<PlantSpawn>(msg),
                player,
                clientId);

            return;
        }

        if (type == 1)
        {
            ApplyTool(
                JsonUtility.FromJson<ToolApply>(msg),
                player,
                clientId);

            return;
        }

        if (type == 2)
        {
            ClickedSun clickedSun = null;
            try
            {
                clickedSun = JsonUtility.FromJson<ClickedSun>(msg);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Invalid sun collection payload: " +
                    exception.Message);
                return;
            }

            // FlyPos is a server-originated tomb absorption instruction,
            // never a valid client request.
            if (clickedSun == null ||
                clickedSun.FlyPos ||
                clickedSun.OnlineSunId <= 0)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected an invalid client sun collection request.");
                return;
            }

            SkyManager.Instance?.OnlineCollectSun(clickedSun, player.Name);
            return;
        }

        if (type == 3)
        {
            ChangeMap(
                JsonUtility.FromJson<PlayerMap>(msg),
                player);

            return;
        }

        if (type == 4)
        {
            SelectCard(
                JsonUtility.FromJson<SelectCard>(msg),
                player);

            return;
        }

        if (type == 5)
        {
            SelectPrepare(
                JsonUtility.FromJson<SelectPrepare>(msg),
                player);

            return;
        }

        if (type == 6)
        {
            // Dropped-card requests instantiate and validate world entities; keep
            // their interaction budget separate from general gameplay traffic.
            if (!ConsumeMessageRate(NetworkMessageRateChannel.Item, clientId, 6, 1f))
                return;

            SynItem item = null;

            try
            {
                item = JsonUtility.FromJson<SynItem>(msg);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Invalid item synchronization payload: " +
                    exception.Message);
                return;
            }

            // Clients may only request collection/use of a dropped card.
            // Plant, zombie, puddle, portal and vase state is server-authoritative.
            if (item == null ||
                item.OnlineId <= 0 ||
                item.Type != SynItemType.Card ||
                item.SynCode == null ||
                item.SynCode.Length < 4 ||
                item.SynCode[0] != 1 ||
                !IsFinitePosition(item.Twofloat))
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected an unauthorized client item synchronization request.");
                return;
            }

            // Never trust a player name supplied inside the payload.
            item.AName = player.Name;
            SynItem(item);

            return;
        }

        if (type == 7)
        {
            var preview =
                JsonUtility.FromJson<PlantPreview>(msg);

            if (preview != null && IsFinitePosition(preview.GridPos))
            {
                // The display name is connection-bound; never trust a client-supplied name.
                preview.PlayerName = player.Name;
                BattlePlayerList.Instance?.PreviewPlant(preview);
                PlacePreview(preview, clientId);
            }

            return;
        }

        if (type == 8)
        {
            // This legacy packet lets clients set their mirrored card cooldown
            // to "ready" at will. There is no server-verifiable proof that the
            // gameplay effect which clears a cooldown actually occurred.
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected client-controlled card cooldown update; online client cooldown clearing is disabled pending an authoritative event.");
            return;
        }

        if (type == 9)
        {
            var preview =
                JsonUtility.FromJson<ShovelPreview>(msg);

            if (preview != null && IsFinitePosition(preview.GridPos))
            {
                // Prevent one client from drawing or clearing another player's preview.
                preview.PlayerName = player.Name;
                BattlePlayerList.Instance?
                    .PreviewShovel(
                        preview.PlayerName,
                        preview.GridPos,
                        preview.isShow);

                ShovelPreview(
                    preview,
                    clientId);
            }

            return;
        }

        if (type == 10)
        {
            PlaceZombie(
                JsonUtility.FromJson<ZombieSpawnApply>(msg),
                player,
                clientId);

            return;
        }

        if (type == 11)
        {
            var preview =
                JsonUtility.FromJson<ZombiePreview>(msg);

            if (preview != null && IsFinitePosition(preview.GridPos))
            {
                // Bind the preview to the authenticated connection identity.
                preview.PlayerName = player.Name;
                BattlePlayerList.Instance?.PreviewZombie(preview);
                ZombiePreview(preview, clientId);
            }

            return;
        }

        if (type == 12)
        {
            // Team assignment is a lobby operation; freeze it once the level is loaded.
            if (LVManager.Instance != null &&
                LVManager.Instance.InGame)
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected a team change after the PvP match started.");
                return;
            }

            var team =
                JsonUtility.FromJson<JoinTeamApply>(msg);

            if (team != null &&
                PvPSelector.Instance != null)
            {
                if (team.isRed)
                    PvPSelector.Instance.JoinRed(player.Name);
                else
                    PvPSelector.Instance.JoinBlue(player.Name);
            }

            return;
        }

        if (type == 13)
        {
            var spectator =
                JsonUtility.FromJson<JoinSpecApply>(msg);

            if (spectator == null ||
                SpectatorList.Instance == null)
            {
                return;
            }

            // Joining spectator mode is allowed during a match. Leaving it is
            // not: otherwise a spectator could clear the server-side spectator
            // flag and immediately regain access to gameplay message types.
            if (LVManager.Instance?.InGame == true &&
                !spectator.isJoin &&
                SpectatorList.Instance.IsSpectator(player.Name))
            {
                Debug.LogWarning(
                    "[OnlineNetworkServer] Rejected a spectator exit during an active match.");
                return;
            }

            SpectatorList.Instance.ClientJoinSpect(
                player.Name,
                spectator.isJoin);

            return;
        }

        if (type == 14)
        {
            // The legacy slot-machine packet contains client-selected outcomes and positions.
            // The legacy server path used a shared pending-spin counter and
            // the host's resource identity, allowing clients to claim prizes
            // without an authoritative per-player spin transaction.
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected client-controlled slot machine result; multiplayer slot machine is disabled pending server-authoritative redesign.");
            return;
        }
    }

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
            seedBankNetworkContext == null ||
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

        if (seedBankNetworkContext.CheckPlant(
                plant,
                grid,
                -1,
                player.Name))
        {
            int needSun = -1;
            cd.OK = false;

            if (spawn.SPcode == 2)
            {
                plant.InitForCreate(
                    false,
                    null,
                    false);

                int? plantCost = seedBankNetworkContext.ResolvePlantCost(plant.GetPlantType());
                if (!plantCost.HasValue)
                {
                    Destroy(plant.gameObject);
                    return;
                }
                needSun = plantCost.Value;
            }

            if (!seedBankNetworkContext.PlantConfirm(
                    plant,
                    grid,
                    needSun,
                    spawn.SPcode,
                    player.Name))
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

            seedBankNetworkContext.PlaceLikeColumn(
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
            seedBankNetworkContext == null ||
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

        if (seedBankNetworkContext.CheckZombie(
                spawn.Type,
                grid,
                -1,
                player.Name))
        {
            cd.OK = false;

            if (!seedBankNetworkContext.ZombieConfirm(
                    spawn.Type,
                    zombie,
                    grid,
                    -1,
                    player.Name,
                    spawn.isRat))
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

            seedBankNetworkContext.PlaceLikeColumn(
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

    private static bool IsFinitePosition(Vector2 position)
    {
        return !float.IsNaN(position.x) &&
               !float.IsInfinity(position.x) &&
               !float.IsNaN(position.y) &&
               !float.IsInfinity(position.y);
    }

    private void ReversePvP(
        ref Vector2 pos,
        string player)
    {
        if (LV.Instance?.CurrLVType == LVType.PvP &&
            PvPSelector.Instance != null &&
            !PvPSelector.Instance.IsSameTeam(player))
        {
            pos.x = -pos.x;
        }
    }

    private void ApplyTool(
        ToolApply apply,
        PlayerInfo player,
        ulong clientId)
    {
        if (apply == null ||
            player == null ||
            MapManager.Instance == null ||
            LVManager.Instance == null ||
            !LVManager.Instance.GameIsStart)
        {
            return;
        }

        // Only the two sound/action variants emitted by the normal shovel UI
        // are valid. Reject undefined enum values and non-finite coordinates
        // before any world-space conversion or scene lookup.
        if (apply.type != ToolType.Shovel &&
            apply.type != ToolType.Glove)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected an unsupported tool action.");
            return;
        }

        if (float.IsNaN(apply.GridPos.x) ||
            float.IsInfinity(apply.GridPos.x) ||
            float.IsNaN(apply.GridPos.y) ||
            float.IsInfinity(apply.GridPos.y))
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a tool action with non-finite coordinates.");
            return;
        }

        if (apply.type == ToolType.Shovel &&
            apply.Sound != 1 &&
            apply.Sound != 2)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected an invalid shovel action variant.");
            return;
        }

        if (apply.type == ToolType.Glove &&
            apply.OnlineId <= 0)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a glove action without a valid entity ID.");
            return;
        }

        // Tool actions mutate world entities. Keep a stricter per-connection
        // budget than the general gameplay-message limit to reduce rapid
        // repeated shovel/glove operations.
        if (!ConsumeMessageRate(
                NetworkMessageRateChannel.Tool,
                clientId,
                6,
                1f))
        {
            return;
        }

        apply.User = player.Name;

        // Match player-side coordinates to the authoritative host map before
        // resolving the target grid (same transform used for plant/zombie placement).
        ReversePvP(
            ref apply.GridPos,
            player.Name);

        var grid =
            MapManager.Instance.GetGridByWorldPos(
                apply.GridPos);

        if (grid == null)
            return;

        if (apply.type == ToolType.Shovel)
        {
            if (Shovel.Instance?.ClearPlant(
                    grid,
                    apply.GridPos,
                    player.Name) != true)
            {
                return;
            }

            BattlePlayerList.Instance?
                .PlayShovelAnimation(
                    grid.Position,
                    apply.Sound,
                    player.Name);

            SendJson(2, 6, apply);
            return;
        }

        Glove.Instance?.SynClient(
            apply.OnlineId,
            apply.GridPos,
            player.Name);
    }

    private void ChangeMap(
        PlayerMap map,
        PlayerInfo player)
    {
        if (map == null ||
            player == null ||
            !IsFinitePosition(map.Pos))
            return;

        map.PlayerName = player.Name;

        ChangeMap(map);

        BattlePlayerList.Instance?
            .UpdateMapSprite(
                map.PlayerName,
                map.Pos);
    }

    private void SelectCard(
        SelectCard card,
        PlayerInfo player)
    {
        // Deck selection and cancellation are lobby-only operations. Without
        // this server-side phase check, a modified client could alter its
        // authoritative selected-card map after gameplay had started.
        if (LVManager.Instance == null ||
            LVManager.Instance.InGame ||
            card == null ||
            player == null ||
            card.cardId < 0)
        {
            Debug.LogWarning(
                "[OnlineNetworkServer] Rejected a card selection without a valid local slot ID.");
            return;
        }

        card.PlayerName = player.Name;

        SelectCard(card);

        if (BattlePlayerList.Instance == null)
            return;

        if (card.isBack)
        {
            BattlePlayerList.Instance.CancelCard(
                card.PlayerName,
                card.cardId);
        }
        else
        {
            BattlePlayerList.Instance.SelectCard(
                card.PlayerName,
                card.plantType,
                card.zombieType,
                card.noAnim,
                card.cardId);
        }
    }

    private void SelectPrepare(
        SelectPrepare prepare,
        PlayerInfo player)
    {
        // Ready state belongs to the lobby. Ignore delayed or forged ready
        // updates after the authoritative level transition has begun.
        if (prepare == null ||
            player == null ||
            LVManager.Instance == null ||
            LVManager.Instance.InGame)
        {
            return;
        }

        prepare.PlayerName = player.Name;

        SelectPrepare(prepare);

        BattlePlayerList.Instance?
            .UpdateState(
                prepare.PlayerName,
                prepare.isPrepare);
    }

    private void HandleChatMessage(
        byte type,
        string msg,
        PlayerInfo player,
        ulong clientId)
    {
        if (type == 0)
        {
            if (msg == null || msg.Length > MaxChatCharacters)
            {
                Debug.LogWarning("[OnlineNetworkServer] Rejected an oversized public chat message.");
                return;
            }

            ChatInput.Instance?.AddMessage(msg);

            SendMessageExcept(
                clientId,
                4,
                0,
                msg);

            return;
        }

        if (type != 1)
            return;

        PrivateChatMsg chat = null;
        try
        {
            chat = JsonUtility.FromJson<PrivateChatMsg>(msg);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[OnlineNetworkServer] Invalid private chat payload: " + exception.Message);
            return;
        }

        if (chat == null ||
            player == null ||
            string.IsNullOrWhiteSpace(chat.PlayerName) ||
            chat.content == null ||
            chat.content.Length > MaxChatCharacters)
        {
            Debug.LogWarning("[OnlineNetworkServer] Rejected an invalid or oversized private chat message.");
            return;
        }

        if (GameManager.Instance?.LocalPlayerSave != null &&
            chat.PlayerName ==
            GameManager.Instance.LocalPlayerSave.playerName)
        {
            ChatInput.Instance?.AddMessage(
                "Jugador" +
                player.Name +
                "Susurro:" +
                chat.content,
                new Color32(
                    123,
                    123,
                    123,
                    255));
        }
        else
        {
            SendPrivateChatMsg(
                chat.PlayerName,
                chat.content,
                player.Name);
        }
    }

}
