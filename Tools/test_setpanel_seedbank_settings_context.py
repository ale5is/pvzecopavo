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


class SetPanelSeedBankSettingsContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankSettingsContext.cs")
        cls.panel = (
            read("Assets/Scripts/05_UI/SetPanel.cs")
            + read("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs")
            + read("Assets/Scripts/05_UI/SetPanel.MoreOptions.cs")
        )
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.ui_manager = read("Assets/Scripts/00_Core/UIManager.cs") + read("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs")
        cls.registry = read("Assets/Scripts/00_Core/SeedBankSettingsContextRegistry.cs")
        cls.editor = read("Assets/Editor/SetPanelSeedBankSettingsContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_contract_contains_only_the_two_settings_owned_by_seedbank(self):
        self.assertIn("bool CardSelector { get; set; }", self.contract)
        self.assertIn("bool IsCooldownDown { get; set; }", self.contract)

    def test_setpanel_no_longer_depends_on_seedbank_singleton(self):
        self.assertNotIn("SeedBank.Instance", self.panel)
        self.assertIn("[System.NonSerialized] private ISeedBankSettingsContext seedBankSettingsContext", self.panel)
        for member in (
            "seedBankSettingsContext.CardSelector = save.isCardSelector",
            "seedBankSettingsContext.IsCooldownDown = bools[1]",
            "!seedBankSettingsContext.IsCooldownDown",
            "!seedBankSettingsContext.CardSelector",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.panel)

    def test_seedbank_implements_and_binds_settings_context_through_existing_ui_root(self):
        self.assertIn("ISeedBankSettingsContext", self.seed_bank)
        self.assertIn("bool ISeedBankSettingsContext.CardSelector", self.seed_bank)
        self.assertIn("bool ISeedBankSettingsContext.IsCooldownDown", self.seed_bank)
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("UIManager.Instance.SetPanel.BindSeedBankSettingsContext(this)", awake)
        self.assertIn("UIManager.Instance.SetPanel.UnbindSeedBankSettingsContext(this)", destroy)
        self.assertIn("SetPanel.BindSeedBankSettingsContext(SeedBankSettingsContextRegistry.Current)", method_body(self.ui_manager, "private void Awake()"))
        self.assertNotIn("SeedBank.Instance", self.ui_manager)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertIn("SeedBankSettingsContextRegistry.Register(this)", method_body(self.seed_bank, "private void Awake()"))
        self.assertIn("SeedBankSettingsContextRegistry.Unregister(this)", method_body(self.seed_bank, "private void OnDestroy()"))
        self.assertIn("if (ReferenceEquals(seedBankSettingsContext, context))", method_body(self.panel, "public void UnbindSeedBankSettingsContext("))

    def test_editor_migration_exercises_both_initialization_orders_and_cleanup(self):
        self.assertIn("SetPanelSeedBankSettingsContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ResolveSetPanel", self.editor)
        self.assertIn("panelFirstObject.transform.SetParent(uiFirstObject.transform, false)", self.editor)
        self.assertIn("panelSecondObject.transform.SetParent(uiSecondObject.transform, false)", self.editor)
        self.assertNotIn("uiFirst.SetPanel =", self.editor)
        self.assertNotIn("uiSecond.SetPanel =", self.editor)
        self.assertIn("UIManager/SetPanel Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before UIManager/SetPanel Awake", self.editor)
        self.assertIn("bankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("bankOnDestroy.Invoke(bankFirst, null)", self.editor)


if __name__ == "__main__":
    unittest.main()
