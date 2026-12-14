import unittest
from pathlib import Path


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
        cls.server = read("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs")
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.editor = read("Assets/Editor/OnlineNetworkServerSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_contract_covers_authoritative_placement_sync_and_command_state(self):
        for member in (
            "bool IsNoCooldown { get; set; }",
            "bool CheckPlant(",
            "bool PlantConfirm(",
            "void PlaceLikeColumn(",
            "bool CheckZombie(",
            "bool ZombieConfirm(",
            "void SynDropCard(SynItem syn)",
            "IPlantPlacementContext, IZombiePlacementContext",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.contract)

    def test_server_has_only_a_composition_root_seedbank_reference(self):
        self.assertIn("[NonSerialized] private ISeedBankNetworkContext seedBankNetworkContext", self.server)
        awake = method_body(self.server, "private void Awake()")
        self.assertIn("BindSeedBankNetworkContext(SeedBank.Instance)", awake)
        self.assertEqual(2, self.server.count("SeedBank.Instance"))
        self.assertNotIn("SeedBank.Instance", self.server.replace(awake, ""))
        self.assertIn("if (ReferenceEquals(seedBankNetworkContext, context))", method_body(self.server, "public void UnbindSeedBankNetworkContext("))

    def test_seedbank_adapts_existing_authoritative_operations_without_changing_their_facades(self):
        self.assertIn("ISeedBankNetworkContext", self.seed_bank.split("public class SeedBank", 1)[1].split("{", 1)[0])
        for member in (
            "ISeedBankNetworkContext.CheckPlant", "ISeedBankNetworkContext.PlantConfirm",
            "ISeedBankNetworkContext.PlaceLikeColumn", "ISeedBankNetworkContext.CheckZombie",
            "ISeedBankNetworkContext.ZombieConfirm", "public void SynDropCard(SynItem syn)",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.seed_bank)
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("OnlineNetworkServer.Instance.BindSeedBankNetworkContext(this)", awake)
        self.assertIn("OnlineNetworkServer.Instance.UnbindSeedBankNetworkContext(this)", destroy)

    def test_placement_authority_and_wire_actions_remain_in_the_server(self):
        for member in (
            "seedBankNetworkContext.CheckPlant(", "seedBankNetworkContext.ResolvePlantCost(",
            "seedBankNetworkContext.PlantConfirm(", "seedBankNetworkContext.PlaceLikeColumn(",
            "seedBankNetworkContext.CheckZombie(", "seedBankNetworkContext.ZombieConfirm(",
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


if __name__ == "__main__":
    unittest.main()
