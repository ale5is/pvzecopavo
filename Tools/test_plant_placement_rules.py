#!/usr/bin/env python3
"""Guard the gameplay-owned plant/grid compatibility rules boundary."""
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


class PlantPlacementRulesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rules = source("Assets/Scripts/01_Gameplay/Plants/PlantPlacementRules.cs")
        cls.service = source("Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.cob_cannon = source("Assets/Scripts/01_Gameplay/Plants/CobCannon.cs")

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

    def test_seed_bank_check_plant_is_a_thin_gameplay_service_facade(self):
        body = method_body(self.seed_bank, "public bool CheckPlant(")
        self.assertIn("PlantPlacementService.CanPlacePlant(", body)
        self.assertNotIn("PlayerManager.Instance", body)
        self.assertNotIn("PvPSelector.Instance", body)
        self.assertNotIn("grid.CurrPlantBase", body)

    def test_can_place_plant_resolves_card_cost_free_day_and_currency_before_grid_rules(self):
        body = method_body(self.service, "public static bool CanPlacePlant(")
        cost = body.index("placementContext.ResolvePlantCost(plant.GetPlantType())")
        free_day = body.index("LVSpState.FreeDay")
        currency = body.index("PlayerManager.Instance.GetSunNum(false, placePlayer) < needSun")
        pvp = body.index("LV.Instance.CurrLVType == LVType.PvP")
        self.assertLess(cost, free_day)
        self.assertLess(free_day, currency)
        self.assertLess(currency, pvp)
        self.assertIn("PlayerManager.Instance.GetSunNum(true, placePlayer) < needSun", body)

    def test_can_place_plant_preserves_pvp_grid_and_existing_plant_team_checks(self):
        body = method_body(self.service, "public static bool CanPlacePlant(")
        for expected in (
            "PvPSelector.Instance == null",
            "PvPSelector.Instance.RedTeamNames.Contains(placePlayer)",
            "grid.CurrGridType == TeamType.BlueTeam",
            "grid.CurrGridType == TeamType.RedTeam",
            "PvPSelector.Instance.IsSameTeam(placePlayer, grid.CurrPlantBase.PlacePlayer)",
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, body)

    def test_can_place_plant_preserves_blockers_and_gravebuster_early_return(self):
        body = method_body(self.service, "public static bool CanPlacePlant(")
        blockers = (
            "grid.IceRoadNum > 0",
            "grid.Vases.Count > 0",
            "grid.HaveCrater",
            "grid.HaveGraveStone",
            "grid.isOccupied",
            "grid.isEmpty",
        )
        for blocker in blockers:
            with self.subTest(blocker=blocker):
                self.assertIn(blocker, body)
        gravebuster = body.index("plant.GetPlantType() == PlantType.Gravebuster")
        base_rules = body.index("if (!plant.isHaveSpecialCheck)")
        self.assertLess(gravebuster, base_rules)
        self.assertIn("grid.HaveGraveStone && grid.CurrPlantBase == null", body)

    def test_can_place_plant_preserves_base_plant_extra_cost_and_special_check(self):
        body = method_body(self.service, "public static bool CanPlacePlant(")
        self.assertIn("plant.BasePlant == PlantType.Nope", body)
        self.assertIn("grid.CurrPlantBase.CarryPlant.GetPlantType() == plant.BasePlant", body)
        self.assertIn("plant.BasePlantSunNum < 0 || needSun == -2", body)
        self.assertIn("needSun + plant.BasePlantSunNum + NoBasePlantExtra", body)
        self.assertIn("plant.SpecialPlantCheck(grid, needSun, placePlayer)", body)

    def test_first_aid_player_permission_is_owned_by_the_gameplay_service(self):
        body = method_body(self.service, "private static bool CanPlaceOnGridWithPlayerPermission(")
        self.assertIn("localSave.SpItems.Contains(SpItem.FirstAidNut)", body)
        self.assertIn("placePlayer != localSave.playerName", body)
        self.assertIn("PlantPlacementRules.CanPlaceOnGrid(plant, grid, allowFirstAidNut)", body)
        self.assertNotIn("SeedBank", body)

    def test_can_place_plant_matches_the_normalized_original_check_plant_logic(self):
        body = method_body(self.service, "public static bool CanPlacePlant(")
        normalized = "".join(body[1:-1].split())
        self.assertEqual(
            "fa6b86d84e5712ea8769821599e2a950460d8684adadd58f90519178eed00587",
            hashlib.sha256(normalized.encode("utf-8")).hexdigest(),
        )

    def test_first_aid_nut_eligibility_remains_limited_to_original_types(self):
        body = method_body(self.rules, "public static bool CanUseFirstAidNut(")
        for plant_type in ("WallNut", "Tallnut", "Pumpkin", "Garlic"):
            self.assertIn(f"PlantType.{plant_type}", body)
        self.assertEqual(body.count("PlantType."), 4)

    def test_cob_cannon_uses_the_gameplay_owned_base_plant_extra_cost(self):
        self.assertIn("public const int NoBasePlantExtra = 50", self.service)
        self.assertIn("noBasePlantExtra => PlantPlacementService.NoBasePlantExtra", self.seed_bank)
        self.assertEqual(self.cob_cannon.count("PlantPlacementService.NoBasePlantExtra"), 2)
        self.assertNotIn("SeedBank.Instance.noBasePlantExtra", self.cob_cannon)


if __name__ == "__main__":
    unittest.main()
