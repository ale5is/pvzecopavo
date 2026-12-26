#!/usr/bin/env python3
"""Guards extraction of total planned level duration from LVManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class WaveDurationCalculatorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.calculator = (ASSETS / "Scripts/01_Gameplay/World/WaveDurationCalculator.cs").read_text(encoding="utf-8")
        cls.manager = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Waves.cs").read_text(encoding="utf-8")
        )
        cls.editor = (ASSETS / "Editor/WaveDurationCalculatorMigration.cs").read_text(encoding="utf-8")

    def test_lv_manager_delegates_and_keeps_total_time_assignment(self):
        self.assertIn("WaveDurationCalculator.Calculate(", self.manager)
        self.assertIn("LvTotalTime = result.TotalTime", self.manager)
        self.assertNotIn("int waveCount = LV.Instance.Weights[0].Count", self.manager)

    def test_duration_keeps_setup_big_wave_and_per_wave_offsets(self):
        self.assertIn("currentSubLevel == 0 ? (int)setupTimeSeconds : 0", self.calculator)
        self.assertIn("bigWaveNumbers.Count * 4", self.calculator)
        self.assertIn("waveCount * 5", self.calculator)
        self.assertIn("WaveTimingPolicy.CalculateAutoTime(waveWeights, nextWaveLossTime)", self.calculator)

    def test_editor_validator_covers_valid_and_invalid_level_data(self):
        for phrase in ("first sublevel includes setup time", "later sublevel excludes setup time",
                       "missing big-wave list", "zero active maps", "Missing/invalid level weight data"):
            with self.subTest(phrase=phrase):
                self.assertIn(phrase, self.editor)


if __name__ == "__main__":
    unittest.main()
