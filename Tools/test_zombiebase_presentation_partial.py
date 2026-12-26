#!/usr/bin/env python3
"""Guards the source-only ZombieBase presentation partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ZOMBIES = ROOT / "Assets/Scripts/01_Gameplay/Zombies"
METHOD_COUNTS = {
    "ResetAnimationSpeed": 1, "ResetColor": 1, "SetAnimatorChange": 1, "SetAllColor": 1,
    "SetAlpha": 1, "SetAllBrightness": 1, "BrightnessEffect": 1, "DoorBrightnessEffect": 1,
    "AnimFailSound": 1, "GetEquipSprite": 1, "FrameChangeEvent": 1, "OnBurnEvent": 1,
    "OnAttackEvent": 1, "SpriteChangeEvent": 2, "CurrGridChangeEvent": 1,
    "InWaterChangeEvent": 1, "OutInWaterEvent": 1, "ChangeFacingEvent": 1,
    "SpecialAnimEvent1": 1, "SpecialAnimEvent2": 1, "SpecialAnimEvent3": 1,
    "SpecialAnimEvent4": 1, "SpecialAnimEvent5": 1, "SpecialAnimEvent6": 1,
}


class ZombieBasePresentationPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ZOMBIES / "ZombieBase.cs").read_text(encoding="utf-8")
        cls.presentation = (ZOMBIES / "ZombieBase.Presentation.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ZombieBasePresentationPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_same_monobehaviour_and_presentation_overloads_moved(self):
        self.assertIn("public abstract partial class ZombieBase : MonoBehaviour", self.main)
        self.assertIn("public abstract partial class ZombieBase", self.presentation)
        for name, expected in METHOD_COUNTS.items():
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{re.escape(name)}\s*\("
            self.assertEqual(0, len(re.findall(pattern, self.main)), name)
            self.assertEqual(expected, len(re.findall(pattern, self.presentation)), name)

    def test_editor_contract_checks_compiled_overloads(self):
        self.assertIn("ZombieBasePresentationPartialMigration.ValidateCurrentProject()", self.runner)
        for name in METHOD_COUNTS:
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn('PresentationMethods[i] == "SpriteChangeEvent" ? 2 : 1', self.migration)


if __name__ == "__main__":
    unittest.main()
