#!/usr/bin/env python3
"""Guard the gameplay-owned authoritative plant placement transaction."""
from pathlib import Path
from seedbank_source import read_seed_bank_source
import re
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


class PlantPlacementTransactionServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = source("Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.context = source("Assets/Scripts/00_Core/IPlantPlacementContext.cs")
        cls.card_context = source("Assets/Scripts/05_UI/IPlantCardSeedBankContext.cs")

    def test_transaction_is_gameplay_owned_and_uses_only_a_small_context_port(self):
        self.assertIn("public static bool TryPlacePlant(", self.service)
        self.assertIn("IPlantPlacementContext placementContext", self.service)
        self.assertNotIn("SeedBank.Instance", self.service)
        self.assertNotIn("GetPlantNc", self.service)
        self.assertNotIn("UIPlantCardNC", self.service)

    def test_map_ownership_and_all_runtime_dependencies_are_checked_before_mutation(self):
        body = method_body(self.service, "public static bool TryPlacePlant(")
        guard = body.index("PlantManager.Instance == null")
        map_check = body.index("placementMap.GridList.Contains(grid)")
        first_mutation = body.index("plant.PlacePlayer = placePlayer")
        self.assertLess(guard, map_check)
        self.assertLess(map_check, first_mutation)
        self.assertIn("GameManager.Instance == null", body)
        self.assertIn("MapManager.Instance == null", body)

    def test_imitater_identity_cost_and_initialization_order_are_preserved(self):
        body = method_body(self.service, "public static bool TryPlacePlant(")
        self.assertIn("if (spCode == 2)", body)
        self.assertIn("component.CopyPlantInfo(plant)", body)
        self.assertIn("component.OnlineId = plant.OnlineId", body)
        cost = body.index("placementContext.ResolvePlantCost(plant.GetPlantType())")
        initialize = body.index("plant.InitForPlace(grid, placementContext.CurrentOrderNum, spCode != 3)")
        self.assertLess(cost, initialize)
        self.assertIn("LVSpState.FreeDay", body)

    def test_grid_commit_advances_order_then_debits_the_correct_resource(self):
        body = method_body(self.service, "public static bool TryPlacePlant(")
        grid_commit = body.index("ApplyGridInfo(plant, grid, needSun, placePlayer, isLocalPlayer)")
        advance_order = body.index("placementContext.AdvanceOrder()")
        resource_debit = body.index("PlayerManager.Instance.AddSunNum(")
        self.assertLess(grid_commit, advance_order)
        self.assertLess(advance_order, resource_debit)
        self.assertIn("if (needSun == -2)", body)
        self.assertIn("!plant.IsZombiePlant", body)

    def test_pvp_effects_and_network_spawn_happen_after_successful_placement(self):
        body = method_body(self.service, "public static bool TryPlacePlant(")
        pvp_guard = body.index("PvPSelector.Instance == null || SpectatorList.Instance == null")
        initialize = body.index("plant.InitForPlace(")
        placed_event = body.index("plant.PlaceOverEvent()")
        spawn = body.index("OnlineNetworkServer.Instance.SpawnPlant(plantSpawn)")
        self.assertLess(pvp_guard, initialize)
        self.assertLess(initialize, placed_event)
        self.assertLess(placed_event, spawn)
        self.assertIn("new Vector2(-grid.Position.x, grid.Position.y)", body)

    def test_frozen_replacement_preflights_pvp_and_prefab_before_consuming_old_plant(self):
        body = method_body(self.service, "public static PlantReplaceResult TryReplacePlant(")
        pvp_guard = body.index("SpectatorList.Instance == null")
        get_new = body.index("PlantManager.Instance.GetNewPlant(type)")
        consume_old = body.index("plant.Dead()")
        self.assertLess(pvp_guard, consume_old)
        self.assertLess(get_new, consume_old)
        self.assertIn("!plant.gameObject.activeInHierarchy", body)
        self.assertIn("plant.currGrid == null", body)

    def test_frozen_replacement_uses_free_spcode_three_and_reports_old_plant_removal(self):
        body = method_body(self.service, "public static PlantReplaceResult TryReplacePlant(")
        match = re.search(
            r"TryPlacePlant\(\s*newPlant,\s*currentGrid,\s*-2,\s*3,\s*newPlant\.PlacePlayer,\s*placementContext\s*\)",
            body,
        )
        self.assertIsNotNone(match)
        call = match.start()
        failure = body.index("PlantReplaceResult.OldPlantRemoved")
        success = body.index("PlantReplaceResult.Replaced")
        destroy = body.index("Object.Destroy(newPlant.gameObject)")
        self.assertLess(call, failure)
        self.assertLess(destroy, failure)
        self.assertLess(failure, success)

    def test_seed_bank_replacement_api_maps_gameplay_results_without_owning_transaction(self):
        wrapper = method_body(self.seed_bank, "public PlantReplaceResult TryReplacePlant(")
        self.assertIn("PlantPlacementService.TryReplacePlant(plant, type, this)", wrapper)
        self.assertIn("PlantPlacementService.PlantReplaceResult.OldPlantRemoved", wrapper)
        self.assertNotIn("plant.Dead()", wrapper)
        replace_compatibility = method_body(self.seed_bank, "public void ReplacePlant(")
        self.assertIn("TryReplacePlant(plant, type)", replace_compatibility)

    def test_seed_bank_facade_and_context_retain_card_lookup_and_order_ownership(self):
        self.assertIn("MonoBehaviour, IPlantCardSeedBankContext", self.seed_bank)
        self.assertIn("IPlantCardSeedBankContext : IPlantPlacementContext, IZombiePlacementContext", self.card_context)
        facade = method_body(self.seed_bank, "public bool PlantConfirm(")
        self.assertIn("PlantPlacementService.TryPlacePlant(", facade)
        self.assertNotIn("plant.InitForPlace", facade)
        self.assertNotIn("SpawnPlant", facade)
        self.assertIn("int? ResolvePlantCost(PlantType plantType)", self.context)
        self.assertIn("void AdvanceOrder()", self.context)
        resolve = method_body(self.seed_bank, "int? IPlantPlacementContext.ResolvePlantCost(")
        advance = method_body(self.seed_bank, "void IPlantPlacementContext.AdvanceOrder(")
        self.assertIn("GetPlantNc(plantType)", resolve)
        self.assertIn("CurrOrderNum++", advance)


if __name__ == "__main__":
    unittest.main()
