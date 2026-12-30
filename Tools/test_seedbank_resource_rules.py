import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
    start = text.index(signature)
    opening = text.index("{", start)
    depth = 0
    for index in range(opening, len(text)):
        if text[index] == "{":
            depth += 1
        elif text[index] == "}":
            depth -= 1
            if depth == 0:
                return text[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class SeedBankResourceRulesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rules = source("Assets/Scripts/01_Gameplay/SeedBankResourceRules.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.runner = source("Assets/Editor/ProjectAuditRunner.cs")
        cls.editor_migration = source("Assets/Editor/SeedBankResourceRulesMigration.cs")

    def test_resource_rules_are_a_pure_gameplay_service(self):
        self.assertIn("public static class SeedBankResourceRules", self.rules)
        self.assertNotIn("SeedBank.Instance", self.rules)
        self.assertNotIn("UIPlantCardNC", self.rules)
        self.assertNotIn("MonoBehaviour", self.rules)

    def test_sun_rule_requires_normal_or_slotmachine_and_sun_or_combined_bank(self):
        body = method_body(self.rules, "public static bool NeedsSun(BankType bankType,")
        self.assertIn("IsResourceBank(bankType)", body)
        self.assertIn("seedBankType == SeedBankType.SunBank", body)
        self.assertIn("seedBankType == SeedBankType.SunAndMoonBank", body)

    def test_moon_rule_requires_normal_or_slotmachine_and_moon_or_combined_bank(self):
        body = method_body(self.rules, "public static bool NeedsMoon(BankType bankType,")
        self.assertIn("IsResourceBank(bankType)", body)
        self.assertIn("seedBankType == SeedBankType.MoonBank", body)
        self.assertIn("seedBankType == SeedBankType.SunAndMoonBank", body)

    def test_resource_bank_gate_excludes_nope_and_conveyor(self):
        body = method_body(self.rules, "private static bool IsResourceBank(")
        self.assertIn("bankType == BankType.Normal", body)
        self.assertIn("bankType == BankType.SlotMachine", body)
        self.assertNotIn("ConveryorBelt", body)
        self.assertNotIn("BankType.Nope", body)

    def test_legacy_seedbank_properties_delegate_to_rules_and_preserve_null_lv(self):
        self.assertIn("get => SeedBankResourceRules.NeedsSun(LV.Instance)", self.seed_bank)
        self.assertIn("get => SeedBankResourceRules.NeedsMoon(LV.Instance)", self.seed_bank)
        for signature in ("public static bool NeedsSun(LV level)", "public static bool NeedsMoon(LV level)"):
            body = method_body(self.rules, signature)
            self.assertIn("level != null", body)

    def test_world_sun_spawn_and_collection_callers_no_longer_depend_on_seedbank_rule_properties(self):
        paths = (
            "Assets/Scripts/00_Core/Sun.cs",
            "Assets/Scripts/01_Gameplay/World/BackYard.cs",
            "Assets/Scripts/01_Gameplay/World/CustomYard.cs",
            "Assets/Scripts/01_Gameplay/World/FrontYard.cs",
            "Assets/Scripts/01_Gameplay/World/Roof.cs",
            "Assets/Scripts/03_Multiplayer/PvpYard.cs",
        )
        for path in paths:
            text = source(path)
            with self.subTest(path=path):
                self.assertNotIn("SeedBank.Instance.NeedSummonSun", text)
                self.assertNotIn("SeedBank.Instance.NeedSummonMoon", text)
                self.assertIn("SeedBankResourceRules.NeedsSun(LV.Instance)", text)
                self.assertIn("SeedBankResourceRules.NeedsMoon(LV.Instance)", text)

    def test_editor_audit_exhaustively_checks_bank_modes_and_null_level(self):
        self.assertIn("SeedBankResourceRulesMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("BankType.ConveryorBelt", self.editor_migration)
        self.assertIn("BankType.SlotMachine", self.editor_migration)
        self.assertIn("SeedBankResourceRules.NeedsSun((LV)null)", self.editor_migration)
        self.assertIn("SeedBankResourceRules.NeedsMoon((LV)null)", self.editor_migration)


if __name__ == "__main__":
    unittest.main()
