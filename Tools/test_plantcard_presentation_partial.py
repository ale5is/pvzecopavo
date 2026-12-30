"""Guards PlantCard's sky/drop expiry and jump presentation coroutines."""
import hashlib
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "private IEnumerator SkyDown(float downTargetPosY)",
    "private IEnumerator Disappear()",
    "private IEnumerator DoJump(bool isLeft, float x)",
)
BODY_HASHES = (
    "07a48174f2396fdfb47e8b052065a1e9bc2dd01b6d20db2fbdda80a27b49a6df",
    "58ebc1506a0e1ec52171f3c1e9c28a613be6cccb436749df4c85e9f2daed1776",
    "aca3f75a9d3f5db056c649a35ab9f6f378de9f2e71ec603bc9d7d57c917ae7cd",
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


class PlantCardPresentationPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "PlantCard.cs").read_text(encoding="utf-8")
        cls.initialization = (UI / "PlantCard.Initialization.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "PlantCard.Presentation.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantCardPresentationPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_presentation_coroutines_keep_their_original_bodies(self):
        self.assertIn("public partial class PlantCard : MonoBehaviour", self.main)
        self.assertIn("public partial class PlantCard", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_expiry_and_jump_behavior_remains_registered(self):
        self.assertIn("PlantCardPresentationPartialMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "yield return new WaitForSeconds(15f)", "DropNeedDes = true",
            "ZombieManager.Instance.OutGround(", "seedBankContext.RemoveDropCard(this)",
            "boxCollider.enabled = false", "boxCollider.enabled = true", "Time.timeScale > 0f",
        ):
            self.assertIn(marker, self.partial)
        self.assertIn("StartCoroutine(SkyDown(downTargetPosY))", self.initialization)
        self.assertIn("StartCoroutine(DoJump(isLeft, x))", self.initialization)


if __name__ == "__main__":
    unittest.main()
