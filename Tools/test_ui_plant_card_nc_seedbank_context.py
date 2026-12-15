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


class UIPlantCardNCSeedBankContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.card = read("Assets/Scripts/05_UI/UIPlantCardNC.cs")
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.seed_chooser = read("Assets/Scripts/05_UI/SeedChooser.cs")
        cls.zombie_chooser = read("Assets/Scripts/05_UI/ZombieChooser.cs")
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardChooserContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankCardChooserContextRegistry.cs")
        cls.editor = read("Assets/Editor/UIPlantCardNCSeedBankContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_card_context_is_runtime_only_and_resolved_from_registry(self):
        self.assertIn("[System.NonSerialized] private ISeedBankCardChooserContext seedBankContext", self.card)
        awake = method_body(self.card, "private void Awake()")
        self.assertIn("BindSeedBankContext(SeedBankCardChooserContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", self.card)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)

    def test_unlock_state_uses_injected_placeholder_sprite(self):
        unlock = method_body(self.card, "public bool IsUnLock")
        self.assertIn("seedBankContext.NoCardSprite", unlock)
        self.assertNotIn("SeedBank.Instance", unlock)

    def test_card_selection_preserves_capacity_check_choose_and_card_id(self):
        click = method_body(self.card, "public void ClickThis(bool haveSound)")
        self.assertIn("!seedBankContext.IsFull", click)
        self.assertIn("seedBankContext.ChooseCard(this)", click)
        self.assertIn("seedBankContext.LastChosenCardId", click)
        self.assertNotIn("SeedBank.Instance", click)

    def test_both_chooser_components_bind_cards_when_created_after_seedbank(self):
        seed_awake = method_body(self.seed_chooser, "private void Awake()")
        zombie_awake = method_body(self.zombie_chooser, "private void Awake()")
        zombie_destroy = method_body(self.zombie_chooser, "private void OnDestroy()")
        self.assertIn("SeedBankCardChooserContextRegistry.Current as SeedBank", seed_awake)
        self.assertIn("BindSeedBankContext(seedBank != null", seed_awake)
        self.assertIn("BindSeedBankContext(SeedBankCardChooserContextRegistry.Current)", zombie_awake)
        self.assertIn("UnbindSeedBankContext(seedBankContext)", zombie_destroy)

    def test_zombie_chooser_uses_context_for_card_views_and_seedbank_world_position(self):
        start_move = method_body(self.zombie_chooser, "public void StartMove()")
        bind = method_body(self.zombie_chooser, "public void BindSeedBankContext(")
        unbind = method_body(self.zombie_chooser, "public void UnbindSeedBankContext(")
        self.assertIn("seedBankContext == null", start_move)
        self.assertIn("seedBankContext.WorldPosition", start_move)
        self.assertNotIn("SeedBank.Instance", start_move)
        self.assertIn("ReferenceEquals(seedBankContext, context)", unbind)
        self.assertIn("seedBankContext = context", bind)

    def test_seedbank_binds_and_unbinds_existing_plant_and_zombie_chooser_cards(self):
        bind = method_body(self.seed_bank, "private void BindCardChooserContexts(")
        unbind = method_body(self.seed_bank, "private void UnbindCardChooserContexts(")
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("BindCardChooserContexts(this)", awake)
        self.assertIn("UnbindCardChooserContexts(this)", destroy)
        self.assertIn("SeedBankCardChooserContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankCardChooserContextRegistry.Unregister(this)", destroy)
        self.assertIn("SeedChooser.Instance.BindSeedBankContext(context)", bind)
        self.assertIn("SeedChooser.Instance.UnbindSeedBankContext(context)", unbind)
        self.assertIn("ZombieChooser.Instance.BindSeedBankContext(context)", bind)
        self.assertIn("ZombieChooser.Instance.UnbindSeedBankContext(context)", unbind)

    def test_contract_and_editor_migration_cover_both_initialization_orders(self):
        self.assertIn("Sprite NoCardSprite { get; }", self.contract)
        self.assertIn("Vector3 WorldPosition { get; }", self.contract)
        self.assertIn("bool IsFull { get; }", self.contract)
        self.assertIn("bool ChooseCard(UIPlantCardNC card)", self.contract)
        self.assertIn("int LastChosenCardId { get; }", self.contract)
        self.assertIn("UIPlantCardNCSeedBankContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("chooser Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before chooser Awake", self.editor)
        self.assertIn("AssertUnboundContext", self.editor)
        self.assertIn("SeedBankCardChooserContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
