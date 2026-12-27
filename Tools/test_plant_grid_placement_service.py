#!/usr/bin/env python3
"""Guard gameplay ownership of plant/grid relationship mutations."""
from pathlib import Path
from seedbank_source import read_seed_bank_source
import hashlib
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


class PlantGridPlacementServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = source("Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.plant_base = (
            source("Assets/Scripts/01_Gameplay/Plants/PlantBase.cs")
            + source("Assets/Scripts/01_Gameplay/Plants/PlantBase.Placement.cs")
        )

    def test_grid_relationship_service_has_no_seedbank_or_ui_dependency(self):
        self.assertIn("public static class PlantPlacementService", self.service)
        self.assertIn("public static void ApplyGridInfo(", self.service)
        self.assertNotIn("SeedBank", self.service)
        self.assertNotIn("PlantCard", self.service)
        self.assertNotIn("UIPlantCard", self.service)

    def test_service_preserves_special_base_carry_protect_and_empty_grid_paths(self):
        body = method_body(self.service, "public static void ApplyGridInfo(")
        for expected in (
            "plant.isHaveSpecialCheck",
            "plant.SpCheckInitPlace()",
            "plant.BasePlant != PlantType.Nope",
            "MapManager.Instance.PlantnoFlash(plant.BasePlant)",
            "grid.CurrPlantBase.CarryPlant = plant",
            "plant.ProtectPlant = grid.CurrPlantBase",
            "grid.CurrPlantBase.ProtectPlant = plant",
            "grid.CurrPlantBase = plant",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, body)

    def test_service_preserves_first_aid_statistics_and_base_plant_cost_rules(self):
        body = method_body(self.service, "public static void ApplyGridInfo(")
        self.assertEqual(3, body.count("StatsRecorder.AddStatsNum(StatsEnum.NutFirstAidNum)"))
        self.assertIn("if (isLocalPlayer)", body)
        self.assertIn("plant.BasePlantSunNum >= 0 && needSun != -2", body)
        self.assertIn("plant.BasePlantSunNum + NoBasePlantExtra", body)
        self.assertIn("public const int NoBasePlantExtra = 50;", self.service)

    def test_service_body_matches_the_baselined_original_grid_mutation_logic(self):
        body = method_body(self.service, "public static void ApplyGridInfo(")
        normalized = "".join(body[1:-1].split())
        self.assertEqual(
            "459639c0fdbff680ca5316404b1fa4875a6fa65e1c53ca43acd885227918bb20",
            hashlib.sha256(normalized.encode("utf-8")).hexdigest(),
        )

    def test_seed_bank_keeps_only_a_compatible_facade_for_grid_application(self):
        body = method_body(self.seed_bank, "public void SetGridInfo(")
        self.assertIn("PlacePlayer == localSave.playerName", body)
        self.assertIn("PlantPlacementService.ApplyGridInfo(", body)
        self.assertNotIn("grid.CurrPlantBase", body)
        self.assertNotIn("StatsRecorder.AddStatsNum", body)

    def test_plant_base_applies_grid_relationships_without_routing_through_seedbank(self):
        body = method_body(self.plant_base, "public void MoveToGrid(")
        self.assertIn("PlantPlacementService.ApplyGridInfo(this, grid, -2, PlacePlayer, isLocalPlayer)", body)
        self.assertNotIn("SeedBank.Instance.SetGridInfo", body)
        self.assertLess(body.index("PlaceOn(grid, targetMap"), body.index("PlantPlacementService.ApplyGridInfo"))
        self.assertLess(body.index("PlantPlacementService.ApplyGridInfo"), body.index("OnlineNetworkServer.Instance.SendSynBag"))


if __name__ == "__main__":
    unittest.main()
