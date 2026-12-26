#!/usr/bin/env python3
"""Guards the pure automatic-wave timing formula extracted from LVManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class WaveTimingPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.policy = (ASSETS / "Scripts/01_Gameplay/World/WaveTimingPolicy.cs").read_text(encoding="utf-8")
        cls.manager = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Waves.cs").read_text(encoding="utf-8")
        )
        cls.editor = (ASSETS / "Editor/WaveTimingPolicyMigration.cs").read_text(encoding="utf-8")

    def test_lv_manager_delegates_without_changing_loss_time_input(self):
        self.assertIn("WaveTimingPolicy.CalculateAutoTime(waveWeights, LV.Instance.NextWaveLossTime)", self.manager)
        self.assertNotIn("GetAutoTime(", self.manager)

    def test_formula_preserves_weight_surcharge_minimum_and_clamps(self):
        self.assertIn("foreach (int weight in waveWeights)", self.policy)
        self.assertIn("totalWeight += totalWeight / 2 + nextWaveLossTime", self.policy)
        self.assertIn("int minimumTime = 50 + nextWaveLossTime", self.policy)
        self.assertIn("if (selectedTime < 10)", self.policy)
        self.assertIn("return selectedTime > 85 ? 85 : selectedTime", self.policy)

    def test_editor_validator_covers_normal_and_boundary_cases(self):
        self.assertIn("normal weights", self.editor)
        self.assertIn("upper clamp", self.editor)
        self.assertIn("lower clamp", self.editor)
        self.assertIn("negative weights", self.editor)


if __name__ == "__main__":
    unittest.main()
