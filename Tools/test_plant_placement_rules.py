#!/usr/bin/env python3
"""Guard the gameplay-owned plant/grid compatibility rules boundary."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
    start = text.index(signature)
    opening = text.index("{", start)
    depth = 0
    for index in range(opening, len(text)):
        if text[index] == "{":
            depth += 1
        elif text[index] == "}":
            depth -= 1
            if depth == 0:
                return text[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class PlantPlacementRulesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rules = source("Assets/Scripts/01_Gameplay/Plants/PlantPlacementRules.cs")
        cls.seed_bank = source("Assets/Scripts/05_UI/SeedBank.cs")

    def test_gameplay_rules_have_no_ui_or_singleton_dependency(self):
        self.assertNotIn("SeedBank", self.rules)
        self.assertNotIn("GameManager.Instance", self.rules)
        self.assertNotIn("PlayerManager.Instance", self.rules)
        self.assertIn("public static bool CanPlaceOnGrid(", self.rules)

    def test_occupied_grid_rules_preserve_hypno_first_aid_and_carrier_guards(self):
        body = method_body(self.rules, "public static bool CanPlaceOnGrid(")
        for expected in (
            "current.isHypno",
            "allowFirstAidNut && CanUseFirstAidNut(plant.GetPlantType())",
            "current.CarryPlant.Hp <= current.CarryPlant.MaxHp / 3f * 2f",
            "current.ProtectPlant.Hp <= current.ProtectPlant.MaxHp / 3f * 2f",
            "!plant.CanCarryed && !plant.isProtectPlant",
            "current.CanPlaceOnWater &&",
            "plant.isProtectPlant &&",
            "PlantType.CobCannon",
            "PlantType.PotatoMine",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, body)

    def test_empty_grid_rules_cover_grass_water_hard_ground_and_puddle(self):
        body = method_body(self.rules, "public static bool CanPlaceOnGrid(")
        for expected in (
            "plant.CanPlaceOnGrass",
            "plant.CanPlaceOnWater",
            "plant.CanPlaceOnHardGround",
            "plant.CanPlaceOnPuddle",
            "grid.IsIce",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, body)

    def test_seed_bank_only_resolves_player_permission_and_delegates_rules(self):
        body = method_body(self.seed_bank, "private bool NormalCheck(")
        self.assertIn("localSave.SpItems.Contains(SpItem.FirstAidNut)", body)
        self.assertIn("PlacePlayer != localSave.playerName", body)
        self.assertIn("PlantPlacementRules.CanPlaceOnGrid(", body)
        self.assertNotIn("grid.CurrPlantBase", body)

    def test_first_aid_nut_eligibility_remains_limited_to_original_types(self):
        body = method_body(self.rules, "public static bool CanUseFirstAidNut(")
        for plant_type in ("WallNut", "Tallnut", "Pumpkin", "Garlic"):
            self.assertIn(f"PlantType.{plant_type}", body)
        self.assertEqual(body.count("PlantType."), 4)


if __name__ == "__main__":
    unittest.main()
