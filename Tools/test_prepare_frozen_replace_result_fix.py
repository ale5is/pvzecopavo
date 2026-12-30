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
        cls.plant_placement = (root / "Assets/Scripts/01_Gameplay/Plants/PlantBase.Placement.cs").read_text(encoding="utf-8")
        cls.seed_bank = (root / "Assets/Scripts/05_UI/SeedBank.Placement.cs").read_text(encoding="utf-8")
        cls.placement_service = (root / "Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs").read_text(encoding="utf-8")

    def test_real_source_is_migrated_and_generator_is_idempotent(self):
        service = TOOL.transform_placement_service(self.placement_service)
        seed = TOOL.transform_seed_bank(self.seed_bank, service)
        plant = TOOL.transform_plant_base(self.plant_base)
        self.assertEqual(seed, self.seed_bank)
        self.assertEqual(service, self.placement_service)
        self.assertEqual(plant, self.plant_base)
        TOOL.validate_contract(plant, seed, service, self.plant_placement)

        wrapper = TOOL.method_body(seed, "public void ReplacePlant(")
        self.assertIn("TryReplacePlant(plant, type);", wrapper)

        frozen = TOOL.method_body(
            plant,
            "public void Frozen(Vector2 dirction, bool isAudio = true, int frozenLvl = 1)",
        )
        self.assertIn(
            'Debug.LogWarning("[PlantBase] Cannot replace frozen plant because the placement context is unavailable.", this);',
            frozen,
        )
        self.assertNotIn("r'Debug\\.", frozen)
        self.assertLess(
            frozen.index("result != PlantPlacementService.PlantReplaceResult.NotStarted"),
            frozen.index("synItem2.SynCode[1] = 3"),
        )

    def test_pvp_preflight_occurs_before_old_plant_is_consumed(self):
        service = TOOL.transform_placement_service(self.placement_service)
        seed = TOOL.transform_seed_bank(self.seed_bank, service)
        method = TOOL.method_body(service, "public static PlantReplaceResult TryReplacePlant(")
        self.assertLess(method.index("SpectatorList.Instance == null"), method.index("plant.Dead();"))
        self.assertLess(method.index("GetNewPlant(type)"), method.index("plant.Dead();"))
        plant_confirm = TOOL.method_body(self.placement_service, "public static bool TryPlacePlant(")
        self.assertIn("SpectatorList.Instance != null", plant_confirm)

    def test_rejects_unexpected_frozen_callsite(self):
        altered = self.plant_base.replace(
            "PlantPlacementService.TryReplacePlant(",
            "PlantPlacementService.OtherMethod(",
            1,
        )
        with self.assertRaises(ValueError):
            TOOL.transform_plant_base(altered)

    def test_rejects_duplicate_or_preexisting_result_api(self):
        with self.assertRaises(ValueError):
            TOOL.transform_seed_bank(self.seed_bank + self.seed_bank, self.placement_service)
        with self.assertRaises(ValueError):
            TOOL.transform_seed_bank(self.seed_bank + "\npublic enum PlantReplaceResult { Replaced }", self.placement_service)


if __name__ == "__main__":
    unittest.main()
