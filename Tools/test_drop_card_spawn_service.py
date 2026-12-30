import unittest
from pathlib import Path
from plantcard_source import read_plant_card_source
from seedbank_source import read_seed_bank_source
from online_network_server_source import read_online_network_server_source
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


class DropCardSpawnServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = read("Assets/Scripts/01_Gameplay/DropCardSpawnService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.plant_card = read_plant_card_source(ROOT)
        cls.editor = read("Assets/Editor/DropCardSpawnServiceMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.message = read("Assets/Scripts/03_Multiplayer/Messages/CardSpawn.cs")
        cls.server = read_online_network_server_source(ROOT)
        cls.client = read_online_network_client_source(ROOT)

    def test_service_is_independent_of_unity_singletons_and_transport(self):
        self.assertIn("public sealed class DropCardSpawnService", self.service)
        for forbidden in ("SeedBank.Instance", "GameManager.Instance", "OnlineNetworkServer.Instance", "Object.Instantiate"):
            self.assertNotIn(forbidden, self.service)
        self.assertIn("IDropCardSpawnReceiver", self.service)
        self.assertIn("IDropCardSpawnedCard", self.service)

    def test_outbound_factories_preserve_all_three_wire_shapes(self):
        drop = method_body(self.service, "public CardSpawn CreateDropSpawn(")
        sky = method_body(self.service, "public CardSpawn CreateSkySpawn(")
        belt = method_body(self.service, "public CardSpawn CreateConveyorSpawn(")
        self.assertIn("SpawnCardType.Drop", drop)
        self.assertIn("TwoFloat = new Vector2(isLeft ? 0f : 1f, jumpOffset)", drop)
        self.assertIn("SpaPos = position", drop)
        self.assertIn("SpawnCardType.FromSky", sky)
        self.assertIn("SpaPos = position", sky)
        self.assertIn("SpawnCardType.ConveyerBelt", belt)
        self.assertNotIn("SpaPos", belt)
        self.assertNotIn("TwoFloat", belt)

    def test_receive_validates_payload_routes_and_sets_online_id_after_creation(self):
        body = method_body(self.service, "public bool Receive(")
        self.assertIn("spawn == null || spawn.cardType == null || receiver == null", body)
        for route in ("SpawnCardType.Drop", "SpawnCardType.FromSky", "SpawnCardType.ConveyerBelt"):
            self.assertIn(route, body)
        self.assertIn("default:\n                return false", body)
        self.assertIn("if (card == null)\n            return false", body)
        self.assertIn("card.OnlineId = spawn.OnlineId", body)
        self.assertLess(body.index("card.OnlineId = spawn.OnlineId"), body.index("return true"))

    def test_seedbank_keeps_public_facade_and_owns_only_creation_adapter(self):
        self.assertIn("public partial class SeedBank : MonoBehaviour, IPlantCardSeedBankContext, ILevelSeedBankContext, ISeedBankSettingsContext, ISeedBankNetworkContext, ISeedBankCommandContext, ISeedBankPersistenceContext, ISeedBankCardInventoryContext, IPlayerManagerSeedBankContext, IGloveSeedBankContext, IGuestPlayerSeedBankContext, ISeedBankCardChooserContext, IPlantManagerSeedBankContext, ISeedBankCardAnimationRegistry, ISeedBankVaseContext, ISeedBankResourceAnchorContext, IDropCardSpawnReceiver", self.seed_bank)
        self.assertIn("dropCardSpawns.Receive(cardSpawn, this)", method_body(self.seed_bank, "public void ClientSpawnCard("))
        self.assertIn("SpawnBeltCard(plantType, zombieType, true)", self.seed_bank)
        self.assertIn("CreateDropSpawn(card.OnlineId", self.seed_bank)
        self.assertIn("CreateSkySpawn(card.OnlineId", self.seed_bank)
        self.assertIn("CreateConveyorSpawn(card.OnlineId", self.seed_bank)
        self.assertEqual(self.seed_bank.count("OnlineNetworkServer.Instance.SpawnDropCard("), 3)
        for signature, factory in (
            ("public void SpawnDropCard(", "CreateDropSpawn(card.OnlineId"),
            ("public void SpawnSkyCard(", "CreateSkySpawn(card.OnlineId"),
            ("public PlantCard SpawnBeltCard(", "CreateConveyorSpawn(card.OnlineId"),
        ):
            body = method_body(self.seed_bank, signature)
            transport_call = body.index("OnlineNetworkServer.Instance.SpawnDropCard(")
            self.assertLess(body.index("card.OnlineId = OnlineNetworkServer.Instance.ItemId"), transport_call)
            self.assertIn(factory, body[transport_call:])

    def test_plantcard_adapts_online_id_without_changing_serialized_field(self):
        self.assertIn("public int OnlineId;", self.plant_card)
        self.assertIn("int IDropCardSpawnedCard.OnlineId", self.plant_card)
        self.assertIn("set => OnlineId = value", self.plant_card)

    def test_wire_dto_shape_is_unchanged_and_editor_migration_is_wired(self):
        for field in ("public int OnlineId;", "public SpawnCardType spawnType;", "public CardType cardType;", "public Vector2 SpaPos;", "public Vector2 TwoFloat;"):
            self.assertIn(field, self.message)
        self.assertIn("DropCardSpawnServiceMigration.ValidateCurrentProject()", self.runner)
        for marker in ("CreateDropSpawn", "CreateSkySpawn", "CreateConveyorSpawn", "service.Receive(drop", "service.Receive(sky", "service.Receive(conveyor"):
            self.assertIn(marker, self.editor)

    def test_existing_network_transport_and_client_entrypoint_remain_unchanged(self):
        send = method_body(self.server, "public void SpawnDropCard(")
        self.assertIn("SendJson(3, 10, spawn)", send)
        self.assertIn("seedBankNetworkContext?.ClientSpawnCard(", self.client)
        self.assertIn("JsonUtility.FromJson<CardSpawn>(", self.client)


if __name__ == "__main__":
    unittest.main()
