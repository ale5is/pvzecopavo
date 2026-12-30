"""Guards the SeedBank presentation, animation-registry and movement partial."""
import hashlib
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "public void RegisterCardAnimation(UIPlantCardAnimation animation)",
    "public void UnregisterCardAnimation(UIPlantCardAnimation animation)",
    "public void ClearCardAnimations()",
    "public void UpdateSeedBankType(SeedBankType type)",
    "public void UpdateSunNum(string sunNum)",
    "public void UpdateMoonNum(string moonNum)",
    "public void StartMove(SeedBankType type)",
    "public void StartMoveBack(bool fade)",
    "private IEnumerator DoMove(float targetPosY)",
)
BODY_HASHES = (
    "e20dff144235e8736c5ea1b09f289eec199ad9a080ee22cb522d077a81e73734",
    "e2c758540be7aec32f203588ac37a71a0188ad03948e8254d3ba91e842ae5c77",
    "1773045876db5bc89b3e387eb88cb7ea77652306d953014b9596711ab27f0fdd",
    "d94f26ee9bacffdd1d980acfe3369ab46965b1e05ef06a5d49080bb8a82da1a6",
    "c9859bb0c654eb9c1c948f9d4e1993fbf99af22c4f412881d2a96130124a7d8a",
    "d53717d3d14bf798366ca967233b4615f11faea3d3f1300c0a6eb3ee9e6197f4",
    "31c8bc486db4e45a77689a7301a800d9dbbea2c1418b03350ca5ae09b7a955dc",
    "17db17e93f2a20dff6710f0e152b387ebfa1178230a6380d8d504b23b4d08519",
    "4f5291c4a6883008031fa59720458a3e6d3f1703dca020a989cc447bfb0650b3",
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


class SeedBankPresentationPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SeedBank.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SeedBank.Presentation.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SeedBankPresentationPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_presentation_methods_are_on_the_same_partial_component(self):
        self.assertIn("public partial class SeedBank : MonoBehaviour", self.main)
        self.assertIn("public partial class SeedBank", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            name = signature.split("(", 1)[0].split()[-1]
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest(), name)

    def test_presentation_contract_and_migration_registration(self):
        self.assertIn("SeedBankPresentationPartialMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "typeof(SeedBank).GetInterfaceMap(typeof(ISeedBankCardAnimationRegistry))",
            "CardSelectionPresentation.RegisterAnimation(", "CardSelectionPresentation.UnregisterAnimation(",
            "CardSelectionPresentation.ClearAnimations(", "ResourcePresentation?.SetSunAmount(sunNum)",
            "ResourcePresentation?.SetMoonAmount(moonNum)", "AuxiliaryPresentation.StartConveyorMove()",
            "AuxiliaryPresentation.StartSlotMachineMove()", "StartCoroutine(RainCardSpawner())",
        ):
            self.assertIn(marker, self.migration if marker.startswith("typeof(") else self.partial)


if __name__ == "__main__":
    unittest.main()
