import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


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


class GameManagerSeedBankPersistenceContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankPersistenceContext.cs")
        cls.game = (
            read("Assets/Scripts/00_Core/GameManager.cs")
            + read("Assets/Scripts/00_Core/GameManager.Profile.cs")
        )
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.registry = read("Assets/Scripts/00_Core/SeedBankPersistenceContextRegistry.cs")
        cls.editor = read("Assets/Editor/GameManagerSeedBankPersistenceContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_persistence_contract_contains_only_saved_seedbank_state(self):
        self.assertIn("List<CardType> LastSelectCard { get; set; }", self.contract)
        self.assertIn("bool IsCooldownDown { get; set; }", self.contract)
        self.assertIn("bool CardSelector { get; }", self.contract)
        self.assertNotIn("SettingSave", self.contract)

    def test_gamemanager_uses_context_and_resolves_it_from_the_registry(self):
        self.assertIn("[NonSerialized] private ISeedBankPersistenceContext seedBankPersistenceContext", self.game)
        awake = method_body(self.game, "private void Awake()")
        self.assertIn("BindExistingSeedBankPersistenceContext()", awake)
        binding = method_body(self.game, "private void BindExistingSeedBankPersistenceContext()")
        self.assertIn("BindSeedBankPersistenceContext(SeedBankPersistenceContextRegistry.Current)", binding)
        self.assertNotIn("SeedBank.Instance", self.game)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_load_save_and_setting_flows_keep_existing_persistence_shape(self):
        self.assertIn("seedBankPersistenceContext.LastSelectCard =", self.game)
        self.assertIn("LocalPlayerSave.LastSelectedCard =", self.game)
        self.assertIn("new List<CardType>(seedBankPersistenceContext.LastSelectCard)", self.game)
        self.assertIn("LocalPlayerSave.MoreOptions[1] =", self.game)
        self.assertIn("seedBankPersistenceContext.IsCooldownDown", self.game)
        self.assertIn("setting.isCardSelector = seedBankPersistenceContext.CardSelector", self.game)
        self.assertIn("GameSettingsStore.Save(", self.game)
        self.assertIn("if (seedBankPersistenceContext != null)", self.game)

    def test_page_restore_is_forwarded_through_the_bound_persistence_context(self):
        load = method_body(self.game, "public bool TryLoadLastCard()")
        self.assertIn("seedBankPersistenceContext == null", load)
        self.assertIn("seedBankPersistenceContext.LoadLastCard()", load)
        self.assertIn("void LoadLastCard()", self.contract)
        self.assertIn("ISeedBankPersistenceContext.LoadLastCard() => LoadLastCard()", self.seed_bank)
        self.assertIn('"TryLoadLastCard"', self.editor)

    def test_seedbank_binds_and_unbinds_persistence_context(self):
        self.assertIn("ISeedBankPersistenceContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("{", 1)[0])
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("GameManager.Instance.BindSeedBankPersistenceContext(this)", awake)
        self.assertIn("GameManager.Instance.UnbindSeedBankPersistenceContext(this)", destroy)
        self.assertIn("SeedBankPersistenceContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankPersistenceContextRegistry.Unregister(this)", destroy)
        self.assertIn("if (ReferenceEquals(seedBankPersistenceContext, context))", method_body(self.game, "public void UnbindSeedBankPersistenceContext("))

    def test_editor_migration_covers_both_initialization_orders_and_cleanup(self):
        self.assertIn("GameManagerSeedBankPersistenceContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("GameManager composition before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before GameManager composition", self.editor)
        self.assertIn("DestroyImmediate(bankSecondObject)", self.editor)
        self.assertIn("DestroyImmediate(bankFirstObject)", self.editor)
        self.assertNotIn("BindSeedBankPersistenceContext(bankFirst)", self.editor)
        self.assertIn("SeedBankPersistenceContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
