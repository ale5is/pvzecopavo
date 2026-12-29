"""Static source contracts for authenticated multiplayer ingress and card authority.

These checks pin source-level ordering and guard presence only. They do not
simulate NGO delivery, prove runtime network behavior, or claim replay
protection; the current wire envelope has no general request sequence/nonce.
"""

from pathlib import Path
import re
import unittest
from online_network_server_source import read_online_network_server_source
from online_seed_bank_source import read_online_seed_bank_source
from battle_player_list_source import read_battle_player_list_source


ROOT = Path(__file__).resolve().parents[1]
SEED_BANK_PATH = Path("Assets/Scripts/03_Multiplayer/OnlineSeedBank.cs")
RECONNECT_STORE_PATH = Path("Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectCredentialStore.cs")


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening + 1:index]
    raise AssertionError(f"Unclosed method body: {signature}")


def compact(source: str) -> str:
    return re.sub(r"\s+", "", source)


class NetworkIngressCardAuthorityContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = read_online_network_server_source(ROOT)
        cls.rate_service = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkMessageRateService.cs").read_text(encoding="utf-8")
        cls.seed_bank = read_online_seed_bank_source(ROOT)
        cls.battle_player_list = read_battle_player_list_source(ROOT)
        cls.reconnect_store = (ROOT / RECONNECT_STORE_PATH).read_text(encoding="utf-8")

    def test_named_message_byte_cap_precedes_client_dispatch(self):
        body = method_body(self.server, "private void ReceiveNamedMessage(")
        self.assertIn("private const int MaxPacket = 1048576", self.server)
        self.assertLess(
            body.index("Encoding.UTF8.GetByteCount(content) > MaxPacket"),
            body.index("ReceiveClientMessage("),
        )

    def test_connection_game_and_chat_limits_precede_message_handlers(self):
        body = compact(method_body(self.server, "private void HandleClientMessage("))
        self.assertIn("ConsumeMessageRate(NetworkMessageRateChannel.Connection,clientId,30,10f)", body)
        self.assertIn("ConsumeMessageRate(NetworkMessageRateChannel.Game,clientId,90,1f)", body)
        self.assertIn("content.Length>MaxChatPayloadCharacters", body)
        self.assertIn("ConsumeMessageRate(NetworkMessageRateChannel.Chat,clientId,8,10f)", body)
        self.assertLess(body.index("ConsumeMessageRate(NetworkMessageRateChannel.Connection"), body.index("HandleConnectionMessage,"))
        self.assertLess(body.index("ConsumeMessageRate(NetworkMessageRateChannel.Game"), body.index("ProcessGameMessage("))
        self.assertLess(body.index("content.Length>MaxChatPayloadCharacters"), body.index("HandleChatMessage("))
        self.assertLess(body.index("ConsumeMessageRate(NetworkMessageRateChannel.Chat"), body.index("HandleChatMessage("))
        self.assertIn("private const int MaxChatPayloadCharacters = 8192", self.server)
        self.assertIn("private const int MaxChatCharacters = 512", self.server)

    def test_rate_windows_refill_and_server_reset_clears_all_connection_state(self):
        consume = method_body(self.rate_service, "public bool TryConsume(")
        self.assertIn("now - window.WindowStarted >= windowSeconds", consume)
        self.assertIn("now < window.WindowStarted", consume)
        self.assertLess(consume.index("window.Count >= limit"), consume.index("window.Count++"))

        clear = method_body(self.server, "private void ClearServerState(")
        self.assertIn("rateLimitService.Clear()", clear)
        remove = method_body(self.server, "private void RemovePlayer(")
        disconnect = method_body(self.server, "public void HandleClientDisconnected(")
        self.assertIn("rateLimitService.RemoveClient(clientId)", remove)
        self.assertIn("rateLimitService.RemoveClient(clientId)", disconnect)
        self.assertIn("reconnectService?.Clear()", clear)

    def test_dropped_card_ingress_is_rate_limited_and_binds_authenticated_owner(self):
        process = method_body(self.server, "private void ProcessGameMessage(")
        start = process.index("if (type == 6)")
        end = process.index("if (type == 7)", start)
        branch = compact(process[start:end])

        self.assertLess(branch.index("ConsumeMessageRate(NetworkMessageRateChannel.Item,clientId,6,1f)"),
                        branch.index("JsonUtility.FromJson<SynItem>(msg)"))
        for guard in (
            "item==null",
            "item.OnlineId<=0",
            "item.Type!=SynItemType.Card",
            "item.SynCode==null",
            "item.SynCode.Length<4",
            "item.SynCode[0]!=1",
            "!IsFinitePosition(item.Twofloat)",
        ):
            with self.subTest(guard=guard):
                self.assertIn(guard, branch)
        self.assertLess(branch.index("item.AName=player.Name"), branch.index("SynItem(item)"))

    def test_plant_placement_requires_selected_card_map_grid_and_confirm_before_success_broadcast(self):
        body = compact(method_body(self.server, "private void PlacePlant("))
        self.assertIn("!IsFinitePosition(spawn.GridPos)", body)
        self.assertIn("(spawn.SPcode!=0&&spawn.SPcode!=2)", body)
        self.assertIn("BattlePlayerList.Instance.CanUsePlantCard(player.Name,spawn.CardId,spawn.plantType,isImitater)", body)
        self.assertIn("TryResolveServerPlacementGrid(spawn.GridPos,outGridgrid)", body)
        self.assertIn("PlantPlacementService.CanPlacePlant(plant,grid,-1,player.Name,placementContext)", body)
        self.assertIn("PlantPlacementService.TryPlacePlant(plant,grid,needSun,spawn.SPcode,player.Name,placementContext)", body)
        self.assertLess(body.index("CanUsePlantCard("), body.index("TryResolveServerPlacementGrid("))
        plant_guard = compact(method_body(self.battle_player_list, "public bool CanUsePlantCard("))
        self.assertIn("show.SeedBank.CanUsePlantCard(cardId,plantType,isImitater)", plant_guard)
        self.assertLess(body.index("TryResolveServerPlacementGrid("), body.index("CanPlacePlant("))
        self.assertLess(body.index("CanPlacePlant("), body.index("TryPlacePlant("))
        self.assertLess(body.index("TryPlacePlant("), body.index("SendJson(2,4,cd)"))

        failed_confirm = body[body.index("if(!PlantPlacementService.TryPlacePlant("):body.index("SendJson(2,4,cd)")]
        self.assertIn("Destroy(plant.gameObject)", failed_confirm)
        self.assertIn("SendJsonToClient(clientId,2,4,cd)", failed_confirm)

    def test_zombie_placement_requires_selected_card_map_grid_and_confirm_before_broadcast(self):
        body = compact(method_body(self.server, "private void PlaceZombie("))
        self.assertIn("!IsFinitePosition(spawn.GridPos)", body)
        self.assertIn("BattlePlayerList.Instance.CanUseZombieCard(player.Name,spawn.CardId,spawn.Type)", body)
        self.assertIn("TryResolveServerPlacementGrid(spawn.GridPos,outGridgrid)", body)
        self.assertIn("ZombiePlacementService.CanPlaceZombie(spawn.Type,grid,-1,player.Name,placementContext)", body)
        self.assertIn("ZombiePlacementService.TryPlaceZombie(spawn.Type,zombie,grid,-1,player.Name,spawn.isRat,placementContext)", body)
        self.assertLess(body.index("CanUseZombieCard("), body.index("TryResolveServerPlacementGrid("))
        zombie_guard = compact(method_body(self.battle_player_list, "public bool CanUseZombieCard("))
        self.assertIn("show.SeedBank.CanUseZombieCard(cardId,zombieType)", zombie_guard)
        self.assertLess(body.index("TryResolveServerPlacementGrid("), body.index("CanPlaceZombie("))
        self.assertLess(body.index("CanPlaceZombie("), body.index("TryPlaceZombie("))
        self.assertLess(body.index("TryPlaceZombie("), body.index("SendJson(2,4,cd)"))

    def test_local_card_ids_resolve_to_selected_remote_slots_and_authoritative_cooldowns(self):
        plant = compact(method_body(self.seed_bank, "public bool CanUsePlantCard("))
        for guard in (
            "localCardId<0",
            "localCardToOnlineSlot.TryGetValue(localCardId,outvarcard)",
            "!card.isChoosed",
            "card.CardPlantType==plantType",
            "card.isImitater==isImitater",
            "card.CanPlace",
            "card.currTimeForCd<=0f",
        ):
            with self.subTest(plant_guard=guard):
                self.assertIn(guard, plant)

        zombie = compact(method_body(self.seed_bank, "public bool CanUseZombieCard("))
        for guard in (
            "localCardId<0",
            "localCardToOnlineSlot.TryGetValue(localCardId,outvarcard)",
            "!card.isChoosed",
            "card.CardZombieType==zombieType",
            "card.CanPlace",
            "card.currTimeForCd<=0f",
        ):
            with self.subTest(zombie_guard=guard):
                self.assertIn(guard, zombie)

    def test_remote_card_cooldown_updates_use_the_local_to_online_slot_mapping(self):
        body = compact(method_body(self.seed_bank, "public void UpdateCD("))
        self.assertIn("localCardToOnlineSlot.TryGetValue(localCardId,outUIPlantCardcard)", body)
        self.assertIn("if(!isClear){card.CDEnter();}", body)
        self.assertIn("card.currTimeForCd=0f", body)

    def test_tool_actions_validate_kind_coordinates_variant_and_id_before_world_lookup(self):
        body = compact(method_body(self.server, "private void ApplyTool("))
        self.assertIn("apply.type!=ToolType.Shovel&&apply.type!=ToolType.Glove", body)
        self.assertIn("float.IsNaN(apply.GridPos.x)", body)
        self.assertIn("float.IsInfinity(apply.GridPos.y)", body)
        self.assertIn("apply.Sound!=1&&apply.Sound!=2", body)
        self.assertIn("apply.OnlineId<=0", body)
        self.assertIn("ConsumeMessageRate(NetworkMessageRateChannel.Tool,clientId,6,1f)", body)
        self.assertLess(body.index("apply.type!=ToolType.Shovel"), body.index("GetGridByWorldPos("))
        self.assertLess(body.index("float.IsNaN(apply.GridPos.x)"), body.index("GetGridByWorldPos("))
        self.assertLess(body.index("ConsumeMessageRate(NetworkMessageRateChannel.Tool"), body.index("GetGridByWorldPos("))

    def test_chat_sender_identity_comes_from_authenticated_player(self):
        body = compact(method_body(self.server, "private void HandleChatMessage("))
        self.assertIn("msg.Length>MaxChatCharacters", body)
        self.assertIn("chat.content.Length>MaxChatCharacters", body)
        self.assertIn("SendPrivateChatMsg(chat.PlayerName,chat.content,player.Name)", body)
        self.assertIn('"Jugador"+player.Name+"Susurro:"+chat.content', body)

    def test_client_cannot_submit_slot_machine_outcomes(self):
        process = method_body(self.server, "private void ProcessGameMessage(")
        start = process.index("if (type == 14)")
        branch = process[start:]
        self.assertIn("Rejected client-controlled slot machine result", branch)
        self.assertIn("return;", branch)

    def test_reconnect_token_is_hashed_expiring_and_rotated_only_after_validation(self):
        issue = compact(method_body(self.reconnect_store, "private string IssueConnected(string playerName, float now)"))
        self.assertIn("byte[]tokenBytes=tokenBytesFactory()", issue)
        self.assertIn("TokenHash=tokenHash", issue)
        self.assertIn("ExpiresAt=float.PositiveInfinity", issue)
        self.assertIn("publicconstfloatDefaultLifetimeSeconds=300f", compact(self.reconnect_store))

        validate = compact(method_body(self.reconnect_store, "private bool HasValidToken(string playerName, string token, float now)"))
        self.assertIn("now>=credential.ExpiresAt", validate)
        self.assertIn("credentials.Remove(playerName)", validate)
        self.assertIn("FixedTimeEquals(credential.TokenHash,HashToken(token))", validate)

        consume = compact(method_body(self.reconnect_store, "public bool TryConsume("))
        self.assertLess(consume.index("HasValidToken(playerName,token,now)"), consume.index("IssueConnected(playerName,now)"))
        self.assertEqual(1, consume.count("ReadClock()"))
        fixed_time = compact(method_body(self.reconnect_store, "private static bool FixedTimeEquals("))
        self.assertIn("difference|=left[index]^right[index]", fixed_time)
        self.assertIn("returndifference==0", fixed_time)


if __name__ == "__main__":
    unittest.main()
