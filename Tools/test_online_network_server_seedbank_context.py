import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from online_network_server_source import read_online_network_server_source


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


class OnlineNetworkServerSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankNetworkContext.cs")
        cls.placement_contract = read("Assets/Scripts/00_Core/IOnlinePlacementContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankNetworkContextRegistry.cs")
        cls.server = read_online_network_server_source(ROOT)
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.editor = read("Assets/Editor/OnlineNetworkServerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_contract_covers_authoritative_placement_sync_and_command_state(self):
        for member in (
            "bool IsNoCooldown { get; set; }",
            "bool CheckPlant(",
            "bool PlantConfirm(",
            "bool CheckZombie(",
            "bool ZombieConfirm(",
            "void SynDropCard(SynItem syn)",
            ": IOnlinePlacementContext",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.contract)
        self.assertIn("IPlantPlacementContext, IZombiePlacementContext", self.placement_contract)
        self.assertIn("void PlaceLikeColumn(", self.placement_contract)

    def test_server_resolves_seedbank_network_context_from_registry(self):
        self.assertIn("[NonSerialized] private ISeedBankNetworkContext seedBankNetworkContext", self.server)
        self.assertIn("[NonSerialized] private IOnlinePlacementContext placementContext", self.server)
        awake = method_body(self.server, "private void Awake()")
        self.assertIn("BindSeedBankNetworkContext(SeedBankNetworkContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", self.server)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        unbind = method_body(self.server, "public void UnbindSeedBankNetworkContext(")
        self.assertIn("if (ReferenceEquals(seedBankNetworkContext, context))", unbind)
        self.assertIn("placementContext = null", unbind)
        destroy = method_body(self.server, "public override void OnDestroy()")
        self.assertIn("seedBankNetworkContext = null", destroy)
        self.assertIn("placementContext = null", destroy)
        self.assertIn("Instance = null", destroy)

    def test_seedbank_adapts_existing_authoritative_operations_without_changing_their_facades(self):
        self.assertIn("ISeedBankNetworkContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("{", 1)[0])
        for member in (
            "ISeedBankNetworkContext.CheckPlant", "ISeedBankNetworkContext.PlantConfirm",
            "IOnlinePlacementContext.PlaceLikeColumn", "ISeedBankNetworkContext.CheckZombie",
            "ISeedBankNetworkContext.ZombieConfirm", "public void SynDropCard(SynItem syn)",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.seed_bank)
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("OnlineNetworkServer.Instance.BindSeedBankNetworkContext(this)", awake)
        self.assertIn("OnlineNetworkServer.Instance.UnbindSeedBankNetworkContext(this)", destroy)
        self.assertIn("SeedBankNetworkContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankNetworkContextRegistry.Unregister(this)", destroy)

    def test_placement_authority_and_wire_actions_remain_in_the_server(self):
        for member in (
            "PlantPlacementService.CanPlacePlant(", "placementContext.ResolvePlantCost(",
            "PlantPlacementService.TryPlacePlant(", "placementContext.PlaceLikeColumn(",
            "ZombiePlacementService.CanPlaceZombie(", "ZombiePlacementService.TryPlaceZombie(",
            "seedBankNetworkContext?.SynDropCard(syn)", "CdCle = seedBankNetworkContext.IsNoCooldown",
            "SendJson(2, 4, cd)", "SendJsonToClient(",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.server)
        self.assertIn("OnlineNetworkServerSeedBankContextMigration.ValidateCurrentProject()", self.runner)

    def test_editor_migration_checks_both_awake_orders_and_unbinding(self):
        self.assertIn("OnlineNetworkServer Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before OnlineNetworkServer Awake", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)
        self.assertIn("SeedBankNetworkContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
