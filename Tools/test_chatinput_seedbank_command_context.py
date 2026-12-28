import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source
from chat_input_source import read_chat_input_source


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


class ChatInputSeedBankCommandContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCommandContext.cs")
        cls.chat = read_chat_input_source(ROOT)
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.registry = read("Assets/Scripts/00_Core/SeedBankCommandContextRegistry.cs")
        cls.editor = read("Assets/Editor/ChatInputSeedBankCommandContextMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_command_contract_is_limited_to_chat_commands_seedbank_operations(self):
        for member in (
            "bool IsNoCooldown { get; set; }",
            "void ClearAllCooldowns()",
            "bool CheckPlant(PlantBase plant, Grid grid, int needSun, string playerName)",
            "bool PlantConfirm(PlantBase plant, Grid grid, int needSun, int spCode, string playerName)",
            "void ChangeCard(int plantId, int cardId)",
        ):
            with self.subTest(member=member):
                self.assertIn(member, self.contract)

    def test_chatinput_resolves_the_command_context_from_the_registry(self):
        self.assertIn("[NonSerialized] private ISeedBankCommandContext seedBankCommandContext", self.chat)
        awake = method_body(self.chat, "private void Awake()")
        self.assertIn("BindSeedBankCommandContext(SeedBankCommandContextRegistry.Current)", awake)
        self.assertNotIn("SeedBank.Instance", self.chat)
        self.assertIn("ReferenceEquals(Current, context)", self.registry)
        self.assertIn("SubsystemRegistration", self.registry)

    def test_reset_cd_plant_and_change_commands_use_context_without_changing_actions(self):
        reset = method_body(self.chat, "public void ResetAllCmd()")
        cd = method_body(self.chat, "private void CDCommand(string[] str)")
        self.assertIn("seedBankCommandContext.IsNoCooldown = false", reset)
        self.assertIn("seedBankCommandContext.IsNoCooldown = true", reset)
        self.assertIn("seedBankCommandContext.ClearAllCooldowns()", cd)
        self.assertIn("seedBankCommandContext.IsNoCooldown = !seedBankCommandContext.IsNoCooldown", cd)
        self.assertIn("OnlineNetworkServer.Instance.SendCommandBag()", cd)
        self.assertIn("seedBankCommandContext.CheckPlant(", self.chat)
        self.assertIn("seedBankCommandContext.PlantConfirm(", self.chat)
        self.assertIn("seedBankCommandContext.ChangeCard(result2, result)", self.chat)
        self.assertNotIn("SeedBank.Instance", self.chat.replace(method_body(self.chat, "private void Awake()"), ""))

    def test_seedbank_binds_and_unbinds_command_context_in_both_awake_orders(self):
        self.assertIn("ISeedBankCommandContext", self.seed_bank.split("public partial class SeedBank", 1)[1].split("{", 1)[0])
        awake = method_body(self.seed_bank, "private void Awake()")
        destroy = method_body(self.seed_bank, "private void OnDestroy()")
        self.assertIn("ChatInput.Instance.BindSeedBankCommandContext(this)", awake)
        self.assertIn("ChatInput.Instance.UnbindSeedBankCommandContext(this)", destroy)
        self.assertIn("SeedBankCommandContextRegistry.Register(this)", awake)
        self.assertIn("SeedBankCommandContextRegistry.Unregister(this)", destroy)
        self.assertIn("if (ReferenceEquals(seedBankCommandContext, context))", method_body(self.chat, "public void UnbindSeedBankCommandContext("))

    def test_editor_migration_covers_both_orders_and_cleanup(self):
        self.assertIn("ChatInputSeedBankCommandContextMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ChatInput Awake before SeedBank Awake", self.editor)
        self.assertIn("SeedBank Awake before ChatInput Awake", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankSecond, null)", self.editor)
        self.assertIn("seedBankOnDestroy.Invoke(bankFirst, null)", self.editor)
        self.assertIn("SeedBankCommandContextRegistry.Current", self.editor)


if __name__ == "__main__":
    unittest.main()
