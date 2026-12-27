import unittest
from pathlib import Path
from create_panel_source import read_create_panel_source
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


class CreatePanelSeedBankCommandContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.panel = read_create_panel_source(ROOT)
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCommandContext.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankCommandContextRegistry.cs")
        cls.editor = read("Assets/Editor/CreatePanelSeedBankCommandContextMigration.cs")
        cls.test_view = read("Assets/Editor/CreatePanelSeedBankContextTestView.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_panel_context_is_runtime_only_and_resolved_from_registry_in_awake(self):
        self.assertIn("[System.NonSerialized] private ISeedBankCommandContext seedBankCommandContext", self.panel)
        awake = method_body(self.panel, "private void Awake()")
        self.assertIn("BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", self.panel)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertIn("CreatePanelSeedBankCommandContextMigration.ValidateCurrentProject()", self.runner)

    def test_seedbank_completes_binding_when_panel_is_initialized_first(self):
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("CreatePanel.Instance.BindSeedBankCommandContext(this)", awake)
        self.assertIn("CreatePanel.Instance.UnbindSeedBankCommandContext(this)", destroy)
        self.assertIn("SeedBankCommandContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankCommandContextRegistry.Unregister(this)", destroy)

    def test_normal_page_and_cooldown_button_use_existing_command_contract(self):
        self.assertIn("bool IsNoCooldown { get; set; }", self.contract)
        refresh = method_body(self.panel, "public void RefreshNormalPage()")
        toggle = method_body(self.panel, "public void CDInfiniteBtnEvent()")
        self.assertIn("seedBankCommandContext.IsNoCooldown", refresh)
        self.assertIn("seedBankCommandContext.IsNoCooldown = !seedBankCommandContext.IsNoCooldown", toggle)
        self.assertNotIn("SeedBank.Instance", refresh + toggle)

    def test_plant_creation_preserves_legacy_validation_and_confirmation_arguments(self):
        place = method_body(self.panel, "private void PlacePlant(PlantType type)")
        self.assertIn("seedBankCommandContext.CheckPlant(newPlant, grid, -2, null)", place)
        self.assertIn("seedBankCommandContext.PlantConfirm(newPlant, grid, -2, 3, null)", place)
        self.assertNotIn("SeedBank.Instance", place)
        self.assertIn("Object.Destroy(newPlant.gameObject)", place)

    def test_editor_migration_checks_both_awake_orders_and_identity_safe_unbind(self):
        self.assertIn("CreatePanel Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before CreatePanel Awake", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)
        self.assertIn("SeedBankCommandContextRegistry.Current", self.editor)
        self.assertIn("panelFirstObject.AddComponent<CreatePanelSeedBankContextTestView>()", self.editor)
        self.assertIn("panelSecondObject.AddComponent<CreatePanelSeedBankContextTestView>()", self.editor)
        self.assertIn("ICreatePanelView", self.test_view)
        self.assertIn("if (ReferenceEquals(seedBankCommandContext, context))", method_body(self.panel, "public void UnbindSeedBankCommandContext("))


if __name__ == "__main__":
    unittest.main()
