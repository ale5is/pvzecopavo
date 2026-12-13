#!/usr/bin/env python3
"""Static source tests for result-aware FrozenEvolution replacement."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("prepare_frozen_replace_result_fix.py")
SPEC = importlib.util.spec_from_file_location("frozen_replace_result_fix", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class FrozenReplaceResultTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        root = MODULE_PATH.resolve().parents[1]
        cls.plant_base = (root / "Assets/Scripts/01_Gameplay/Plants/PlantBase.cs").read_text(encoding="utf-8")
        cls.seed_bank = (root / "Assets/Scripts/05_UI/SeedBank.cs").read_text(encoding="utf-8")

    def test_real_source_is_migrated_and_generator_is_idempotent(self):
        seed = TOOL.transform_seed_bank(self.seed_bank)
        plant = TOOL.transform_plant_base(self.plant_base)
        self.assertEqual(seed, self.seed_bank)
        self.assertEqual(plant, self.plant_base)
        TOOL.validate_contract(plant, seed)

        wrapper = TOOL.method_body(seed, "public void ReplacePlant(")
        self.assertIn("TryReplacePlant(plant, type);", wrapper)

        frozen = TOOL.method_body(
            plant,
            "public void Frozen(Vector2 dirction, bool isAudio = true, int frozenLvl = 1)",
        )
        self.assertIn(
            'Debug.LogWarning("[PlantBase] Cannot replace frozen plant because SeedBank is unavailable.", this);',
            frozen,
        )
        self.assertNotIn("r'Debug\\.", frozen)
        self.assertLess(
            frozen.index("result != SeedBank.PlantReplaceResult.NotStarted"),
            frozen.index("synItem2.SynCode[1] = 3"),
        )

    def test_pvp_preflight_occurs_before_old_plant_is_consumed(self):
        seed = TOOL.transform_seed_bank(self.seed_bank)
        method = TOOL.method_body(seed, "public PlantReplaceResult TryReplacePlant(")
        self.assertLess(method.index("SpectatorList.Instance == null"), method.index("plant.Dead();"))
        self.assertLess(method.index("GetNewPlant(type)"), method.index("plant.Dead();"))
        plant_confirm = TOOL.method_body(seed, "public bool PlantConfirm(")
        self.assertIn("SpectatorList.Instance != null", plant_confirm)

    def test_rejects_unexpected_frozen_callsite(self):
        altered = self.plant_base.replace(
            "SeedBank.Instance.TryReplacePlant(",
            "SeedBank.Instance.OtherMethod(",
            1,
        )
        with self.assertRaises(ValueError):
            TOOL.transform_plant_base(altered)

    def test_rejects_duplicate_or_preexisting_result_api(self):
        with self.assertRaises(ValueError):
            TOOL.transform_seed_bank(self.seed_bank + self.seed_bank)
        with self.assertRaises(ValueError):
            TOOL.transform_seed_bank(self.seed_bank + "\npublic enum PlantReplaceResult { Replaced }")


if __name__ == "__main__":
    unittest.main()
