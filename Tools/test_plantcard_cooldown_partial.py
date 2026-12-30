"""Guards PlantCard's cooldown timer and state partial extraction."""
import hashlib
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "private void CDEnter()",
    "private IEnumerator CalCD()",
    "private void CheckState()",
    "public void CDTo(float cd)",
)
BODY_HASHES = (
    "980e572d1afaa7dcd22fc56530165b8ca92e02660b6f43655bd546c3e8d96301",
    "10b5a856d18fdfbd561d75cb98b2b44fac51461cca5822b3c824ee1631450156",
    "92697dc41cbaeb36ada84227c7ef07de8cbe6ae51a2761e3a71698d42ba58066",
    "a4106f647591034c45083aaa26bc76c6937df317b45be1b764ec98a85e9bca2a",
)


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
                return "".join(source[opening:index + 1].split())
    raise AssertionError(f"Unclosed method: {signature}")


class PlantCardCooldownPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "PlantCard.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "PlantCard.Cooldown.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantCardCooldownPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_cooldown_methods_moved_without_changing_their_bodies(self):
        self.assertIn("public partial class PlantCard : MonoBehaviour", self.main)
        self.assertIn("public partial class PlantCard", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_editor_migration_preserves_cooldown_interface_and_timer_contracts(self):
        self.assertIn("PlantCardCooldownPartialMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("typeof(PlantCard).GetInterfaceMap(typeof(ISeedBankCooldownCard))", self.migration)
        for marker in ("StartCoroutine(CalCD())", "LVManager.Instance.IsRestTime",
                       "PlayerManager.Instance.GetSunNum(", "currTimeForCd = cd"):
            self.assertIn(marker, self.partial)


if __name__ == "__main__":
    unittest.main()
