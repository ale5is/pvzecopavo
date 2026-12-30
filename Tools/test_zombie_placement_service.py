#!/usr/bin/env python3
"""Guard gameplay ownership of zombie placement checks and commits."""
from pathlib import Path
from seedbank_source import read_seed_bank_source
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


class ZombiePlacementServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = source("Assets/Scripts/01_Gameplay/Zombies/ZombiePlacementService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.context = source("Assets/Scripts/00_Core/IZombiePlacementContext.cs")

    def test_zombie_placement_service_has_no_seedbank_or_card_view_dependency(self):
        self.assertIn("public static class ZombiePlacementService", self.service)
        self.assertNotIn("SeedBank.Instance", self.service)
        self.assertNotIn("GetZombieNc", self.service)
        self.assertNotIn("UIPlantCardNC", self.service)
        self.assertIn("IZombiePlacementContext placementContext", self.service)

    def test_can_place_resolves_cost_checks_currency_grid_and_pvp_preflight(self):
        body = method_body(self.service, "public static bool CanPlaceZombie(")
        cost = body.index("placementContext.ResolveZombieCost(type)")
        funds = body.index("PlayerManager.Instance.GetSunNum(false, placePlayer) < needMoon")
        grid = body.index("!grid.CanPlaceZombie && type != ZombieType.BungiZombie")
        pvp = body.index("LV.Instance.CurrLVType == LVType.PvP && PvPSelector.Instance == null")
        self.assertLess(cost, funds)
        self.assertLess(funds, grid)
        self.assertLess(grid, pvp)

    def test_pvp_team_rules_preserve_bungi_exception_and_all_team_rejection(self):
        body = method_body(self.service, "public static bool CanPlaceZombie(")
        self.assertIn("type == ZombieType.BungiZombie", body)
        self.assertEqual(2, body.count("grid.CurrGridType == TeamType.AllTeam"))
        self.assertIn("grid.CurrGridType == TeamType.BlueTeam", body)
        self.assertIn("grid.CurrGridType == TeamType.RedTeam", body)
        self.assertIn("grid.CurrGridType != TeamType.Normal", body)

    def test_confirm_resolves_cost_before_mutation_and_updates_manager_before_effects(self):
        body = method_body(self.service, "public static bool TryPlaceZombie(")
        cost = body.index("placementContext.ResolveZombieCost(type)")
        assign = body.index("zombie.PlacePlayer = placePlayer")
        update = body.index("ZombieManager.Instance.UpdateZombie(")
        rat = body.index("zombie.RatThis")
        debit = body.index("PlayerManager.Instance.AddSunNum(-needMoon, false, placePlayer)")
        self.assertLess(cost, assign)
        self.assertLess(assign, update)
        self.assertLess(update, rat)
        self.assertLess(rat, debit)

    def test_failed_manager_update_destroys_zombie_and_does_not_debit_currency(self):
        body = method_body(self.service, "public static bool TryPlaceZombie(")
        failure = body.index("if (!ZombieManager.Instance.UpdateZombie(")
        destroy = body.index("Object.Destroy(zombie.gameObject)")
        debit = body.index("PlayerManager.Instance.AddSunNum(-needMoon, false, placePlayer)")
        self.assertLess(failure, destroy)
        self.assertLess(destroy, debit)
        self.assertIn("return false", body[destroy:debit])

    def test_seed_bank_keeps_compatible_facades_and_card_cost_port(self):
        self.assertIn("IZombiePlacementContext", self.seed_bank)
        check = method_body(self.seed_bank, "public bool CheckZombie(")
        confirm = method_body(self.seed_bank, "public bool ZombieConfirm(")
        self.assertIn("ZombiePlacementService.CanPlaceZombie(", check)
        self.assertIn("ZombiePlacementService.TryPlaceZombie(", confirm)
        self.assertNotIn("PvPSelector.Instance.RedTeamNames", check)
        self.assertNotIn("ZombieManager.Instance.UpdateZombie", confirm)
        resolver = method_body(self.seed_bank, "int? IZombiePlacementContext.ResolveZombieCost(")
        self.assertIn("GetZombieNc(zombieType)", resolver)
        self.assertIn("int? ResolveZombieCost(ZombieType zombieType)", self.context)


if __name__ == "__main__":
    unittest.main()
