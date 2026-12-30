import unittest
from pathlib import Path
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


class OnlineNetworkClientSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.client = read_online_network_client_source(ROOT)
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankNetworkContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankNetworkContextRegistry.cs")
        cls.editor = read("Assets/Editor/OnlineNetworkClientSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_client_uses_nonserialized_context_resolved_from_registry(self):
        self.assertIn("[NonSerialized] private ISeedBankNetworkContext seedBankNetworkContext", self.client)
        awake = method_body(self.client, "private void Awake()")
        self.assertIn("BindSeedBankNetworkContext(SeedBankNetworkContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", self.client)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertIn("seedBankNetworkContext = null", method_body(self.client, "private void OnDestroy()"))

    def test_all_client_seedbank_operations_use_the_network_context(self):
        for member in (
            "seedBankNetworkContext?.AddCards(",
            "seedBankNetworkContext.PlantConfirm(",
            "seedBankNetworkContext?.PlantFailClearCD(",
            "seedBankNetworkContext?.ClientSpawnCard(",
            "seedBankNetworkContext.IsNoCooldown =",
            "seedBankNetworkContext?.SynDropCard(syn)",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.client)
        self.assertNotIn("SeedBank.Instance.AddCards", self.client)
        self.assertNotIn("SeedBank.Instance.PlantConfirm", self.client)

    def test_shared_contract_supports_client_and_server_network_operations(self):
        for member in (
            "bool IsNoCooldown { get; set; }",
            "void AddCards(List<CardType> cardTypes, bool canAddSlot)",
            "void PlantFailClearCD(int cardId)",
            "void ClientSpawnCard(CardSpawn cardSpawn)",
            "void SynDropCard(SynItem syn)",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.contract)
        self.assertIn("ISeedBankNetworkContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("{", 1)[0])

    def test_seedbank_binds_and_unbinds_client_context_in_either_order(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("OnlineNetworkClient.Instance.BindSeedBankNetworkContext(this)", awake)
        self.assertIn("OnlineNetworkClient.Instance.UnbindSeedBankNetworkContext(this)", destroy)
        self.assertIn("SeedBankNetworkContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankNetworkContextRegistry.Unregister(this)", destroy)
        self.assertIn("OnlineNetworkClientSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("OnlineNetworkClient Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before OnlineNetworkClient Awake", self.editor)
        self.assertIn("SeedBankNetworkContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
