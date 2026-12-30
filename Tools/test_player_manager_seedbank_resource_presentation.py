import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from player_manager_source import read_player_manager_source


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


class PlayerManagerSeedBankResourcePresentationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.player = read_player_manager_source(ROOT)
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.composite = read("Assets/Scripts/00_Core/IPlayerManagerSeedBankContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/PlayerManagerSeedBankContextRegistry.cs")
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankResourcePresentation.cs")
        cls.adapter = read("Assets/Scripts/05_UI/SeedBankAuxiliaryPresentationAdapter.cs")
        cls.editor = read("Assets/Editor/PlayerManagerSeedBankPresentationMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_player_manager_uses_nonserialized_resource_presentation(self):
        self.assertIn(
            "[System.NonSerialized] private ISeedBankResourcePresentation seedBankResourcePresentation",
            self.player,
        )
        awake = method_body(self.player, "private void Awake()")
        self.assertIn("IPlayerManagerSeedBankContext context = PlayerManagerSeedBankContextRegistry.Current", awake)
        self.assertIn("context.ResourcePresentation", awake)
        self.assertIn("BindSeedBankCardInventoryContext(context)", awake)
        self.assertNotIn("SeedBank.Instance", self.player)
        self.assertIn("ISeedBankCardInventoryContext", self.composite)
        self.assertIn("ISeedBankResourcePresentation ResourcePresentation", self.composite)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_all_resource_hud_writes_use_the_existing_presentation_contract(self):
        self.assertNotIn("SeedBank.Instance.UpdateSunNum(", self.player)
        self.assertNotIn("SeedBank.Instance.UpdateMoonNum(", self.player)
        self.assertEqual(0, self.player.count("SeedBank.Instance.Update"))
        for method in ("SetSunAmount", "SetMoonAmount"):
            with self.subTest(method=method):
                self.assertIn(method, self.contract)
                self.assertIn(method, self.adapter)
                self.assertIn("seedBankResourcePresentation?." + method, self.player)

    def test_seedbank_binds_and_unbinds_the_same_presentation_instance(self):
        self.assertIn(
            "public ISeedBankResourcePresentation ResourceCounterPresentation => ResourcePresentation",
            self.seed_bank,
        )
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("IPlayerManagerSeedBankContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("{", 1)[0])
        self.assertIn("PlayerManagerSeedBankContextRegistry.Register(this)", awake)
        self.assertIn("PlayerManagerSeedBankContextRegistry.Unregister(this)", destroy)
        self.assertIn("PlayerManager.Instance.BindSeedBankResourcePresentation(ResourceCounterPresentation)", awake)
        self.assertIn("PlayerManager.Instance.UnbindSeedBankResourcePresentation(ResourceCounterPresentation)", destroy)
        self.assertIn("PlayerManager.Instance.BindSeedBankCardInventoryContext(this)", awake)
        self.assertIn("PlayerManager.Instance.UnbindSeedBankCardInventoryContext(this)", destroy)
        self.assertIn("if (ReferenceEquals(seedBankResourcePresentation, presentation))", method_body(self.player, "public void UnbindSeedBankResourcePresentation("))

    def test_editor_migration_covers_both_awake_orders_and_cleanup(self):
        self.assertIn("PlayerManagerSeedBankPresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("PlayerManager Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before PlayerManager Awake", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)
        self.assertIn("AssertBoundCardInventoryContext", self.editor)
        self.assertIn("PlayerManagerSeedBankContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
