import unittest
from pathlib import Path
from battle_player_list_source import read_battle_player_list_source
from online_network_server_source import read_online_network_server_source
from plantcard_source import read_plant_card_source
from seedbank_source import read_seed_bank_source
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class SeedBankSelectionMessageFactoryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.factory = read("Assets/Scripts/01_Gameplay/SeedBankSelectionMessageFactory.cs")
        cls.dto = read("Assets/Scripts/03_Multiplayer/Messages/SelectCard.cs")
        cls.seed_bank = read_seed_bank_source(ROOT) + read("Assets/Scripts/05_UI/SeedBank.Selection.cs")
        cls.plant_card = read_plant_card_source(ROOT)
        cls.card_info = read("Assets/Scripts/05_UI/UIPlantCardNC.cs")
        cls.battle_players = read_battle_player_list_source(ROOT)
        cls.editor = read("Assets/Editor/SeedBankSelectionMessageFactoryMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.client = read_online_network_client_source(ROOT)
        cls.server = read_online_network_server_source(ROOT)

    def test_factory_is_pure_and_owns_only_dto_construction(self):
        self.assertIn("public static class SeedBankSelectionMessageFactory", self.factory)
        for forbidden in ("UnityEngine", "SeedBank.Instance", "GameManager.Instance", "OnlineNetworkClient", "OnlineNetworkServer"):
            self.assertNotIn(forbidden, self.factory)
        self.assertIn("public static SelectCard CreateClientMessage(", self.factory)
        self.assertIn("public static SelectCard CreateHostMessage(", self.factory)

    def test_client_and_host_factories_set_exact_dto_fields(self):
        client = method_body(self.factory, "public static SelectCard CreateClientMessage(")
        host = method_body(self.factory, "public static SelectCard CreateHostMessage(")
        for field in ("plantType = plantType", "zombieType = zombieType", "isBack = isBack", "noAnim = noAnim", "cardId = cardId"):
            self.assertIn(field, client)
            self.assertIn(field, host)
        self.assertNotIn("PlayerName", client)
        self.assertIn("PlayerName = playerName", host)

    def test_all_selection_producers_use_factory_without_moving_authority_or_transport(self):
        self.assertIn("CreateClientMessage(", method_body(self.seed_bank, "private void SendSelect("))
        self.assertIn("CreateHostMessage(", method_body(self.seed_bank, "private void SendSelect("))
        self.assertIn("CreateClientMessage(", method_body(self.card_info, "public void ClickThis("))
        self.assertIn("CreateClientMessage(", method_body(self.plant_card, "public void ClearChoose()"))
        self.assertIn("CreateHostMessage(", method_body(self.plant_card, "public void ClearChoose()"))
        battle_select = method_body(self.battle_players, "public void SelectCard(")
        battle_cancel = method_body(self.battle_players, "public void CancelCard(")
        self.assertIn("CreateHostMessage(", battle_select)
        self.assertIn("CreateHostMessage(", battle_cancel)
        self.assertIn("OnlineNetworkClient.Instance.SelectCard(", self.card_info)
        self.assertIn("OnlineNetworkClient.Instance.SelectCard(", self.plant_card)
        self.assertIn("OnlineNetworkServer.Instance.SelectCard(", self.battle_players)

    def test_selectcard_dto_and_network_transport_contract_are_unchanged(self):
        for field in ("public bool isBack;", "public bool noAnim;", "public string PlayerName;", "public PlantType plantType;", "public ZombieType zombieType;", "public int cardId;"):
            self.assertIn(field, self.dto)
        self.assertIn("JsonUtility.ToJson(card)", method_body(self.client, "public void SelectCard("))
        self.assertIn("SendMsg(", method_body(self.client, "public void SelectCard("))
        self.assertIn("SendJson(1, 4, card)", method_body(self.server, "public void SelectCard("))

    def test_editor_migration_covers_both_routes_and_json_roundtrip(self):
        self.assertIn("SeedBankSelectionMessageFactoryMigration.ValidateCurrentProject()", self.runner)
        for marker in ("CreateClientMessage", "CreateHostMessage", "clientBack", "hostBack", "JsonUtility.ToJson", "FromJson<SelectCard>"):
            self.assertIn(marker, self.editor)


if __name__ == "__main__":
    unittest.main()
