#!/usr/bin/env python3
"""Guards extraction of non-big-wave spawn weight calculation from LVManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class WaveWeightCalculatorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.calculator = (ASSETS / "Scripts/01_Gameplay/World/WaveWeightCalculator.cs").read_text(encoding="utf-8")
        cls.manager = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Waves.cs").read_text(encoding="utf-8")
        )
        cls.editor = (ASSETS / "Editor/WaveWeightCalculatorMigration.cs").read_text(encoding="utf-8")

    def test_lv_manager_delegates_and_keeps_only_error_presentation(self):
        self.assertIn("WaveWeightCalculator.Calculate(", self.manager)
        self.assertIn("AllWeight = result.TotalWeight", self.manager)
        self.assertIn("Debug.LogError(result.Error)", self.manager)
        self.assertNotIn("int bigWave = 0", self.manager)

    def test_calculator_preserves_big_wave_exclusion_and_nonnegative_sums(self):
        self.assertIn("wave == bigWaveNumbers[bigWave]", self.calculator)
        self.assertIn("bigWave++", self.calculator)
        self.assertIn("weight > 0 ? weight : 0", self.calculator)
        self.assertIn("weights[i].Count < waveCount", self.calculator)

    def test_editor_validator_covers_valid_and_malformed_rows(self):
        for phrase in ("skip one big-wave column", "negative weights clamp to zero",
                       "Short weight rows must reset the total", "Missing level weight inputs"):
            with self.subTest(phrase=phrase):
                self.assertIn(phrase, self.editor)


if __name__ == "__main__":
    unittest.main()
