#!/usr/bin/env python3
"""Guard the pure LoadLVBag validator and its pre-mutation call sites."""
from pathlib import Path
import unittest
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]
MANAGER = ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.cs"
STARTUP = ROOT / "Assets/Scripts/01_Gameplay/World/LVManager.Startup.cs"
LEVEL = ROOT / "Assets/Scripts/01_Gameplay/World/LV.cs"
CLIENT = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"
RUNNER = ROOT / "Assets/Editor/ProjectAuditRunner.cs"
VALIDATOR = ROOT / "Assets/Scripts/03_Multiplayer/Validation/LoadLVBagValidator.cs"


def method_body(source: str, signature: str) -> str:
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
    raise AssertionError(f"Unclosed method body: {signature}")


class LoadLVBagValidationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = MANAGER.read_text(encoding="utf-8") + STARTUP.read_text(encoding="utf-8")
        cls.level = LEVEL.read_text(encoding="utf-8")
        cls.client = read_online_network_client_source(ROOT)
        cls.runner = RUNNER.read_text(encoding="utf-8")
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_validator_is_pure_and_checks_consumed_payload_fields(self):
        body = method_body(self.validator, "public static bool TryValidate(")
        self.assertNotIn("GameObject", body)
        self.assertNotIn("Instance", body)
        self.assertNotIn("using UnityEngine;", self.validator)
        self.assertNotIn("UnityEngine.", self.validator)
        for field in (
            "LoadType", "LvName", "ReconnectToken", "NameList", "CardNumList",
            "BoolTypes", "dayBgm", "nightBgm", "BankType", "SeedBankType",
            "LoadMapTypes", "LvSpStates", "ZTypesSplit", "ZombieTypes",
        ):
            with self.subTest(field=field):
                self.assertIn("loadBag." + field, body)
        self.assertIn("Enum.IsDefined", body)
        self.assertIn("totalZombieEntries != loadBag.ZombieTypes.Count", body)
        self.assertIn("loadBag.NameList.Count > 3", body)
        self.assertIn("StringComparison.OrdinalIgnoreCase", body)
        self.assertIn("ReconnectToken contiene caracteres no válidos", body)

    def test_start_game_validates_before_any_runtime_or_ui_mutation(self):
        body = method_body(self.manager, "public void StartGame(")
        validation = body.index("LoadLVBagValidator.TryValidate")
        for mutation in ("levelStarting = true", "StopLevelCoroutines()", "CloseSelector()", "OpenBattleUI()", "StartCoroutine("):
            with self.subTest(mutation=mutation):
                self.assertGreater(body.index(mutation), validation)

    def test_client_payload_is_validated_before_reconnect_credentials_change(self):
        body = method_body(self.client, "private void ProcessGame(")
        validation = body.index("LoadLVBagValidator.TryValidate")
        self.assertLess(validation, body.index("reconnectCode = load.ReCntCode"))
        self.assertLess(validation, body.index("reconnectToken = load.ReconnectToken"))
        self.assertIn("LoadLVBagValidator.TryValidate(loadBag", self.level)
        self.assertIn("return LoadLVBagValidator.TryValidate(loadBag, out error);", self.manager)

    def test_editor_audit_executes_valid_and_invalid_payload_cases(self):
        self.assertIn("AuditLoadLVBagValidation();", self.runner)
        self.assertIn("LoadLVBagValidator.TryValidate(bag", self.runner)
        for case in (
            "valid regular level payload", "valid special-mode payload",
            "null payload", "non-start LoadType", "missing player list",
            "negative card count", "incomplete BoolTypes", "empty map enum",
            "negative zombie split", "unknown zombie enum", "unknown bank enum",
            "duplicate player identity", "overlong player identity",
            "invalid reconnect token alphabet", "custom content sentinel level id",
        ):
            with self.subTest(case=case):
                self.assertIn(case, self.runner)
        self.assertIn("loadLVBagValidationFailures > 0", self.runner)


if __name__ == "__main__":
    unittest.main()
