#!/usr/bin/env python3
"""Guard authoritative plant placement preflight and commit ordering."""
from pathlib import Path
from chat_input_source import read_chat_input_source
from create_panel_source import read_create_panel_source
from plantcard_source import read_plant_card_source
from seedbank_source import read_seed_bank_source
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source
import unittest


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    if relative == "Assets/Scripts/05_UI/SeedBank.cs":
        return read_seed_bank_source(ROOT)
    if relative == "Assets/Scripts/05_UI/PlantCard.cs":
        return read_plant_card_source(ROOT)
    if relative == "Assets/Scripts/05_UI/CreatePanel.cs":
        return read_create_panel_source(ROOT)
    if relative == "Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.cs":
        return (
            (ROOT / relative).read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.Placement.cs").read_text(encoding="utf-8")
        )
    if relative == "Assets/Scripts/03_Multiplayer/ChatInput.cs":
        return read_chat_input_source(ROOT)
    if relative == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs":
        return read_online_network_server_source(ROOT)
    if relative == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs":
        return read_online_network_client_source(ROOT)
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


class PlantPlacementTransactionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.seed_bank = read_seed_bank_source(ROOT)
        cls.plant_base = (
            source("Assets/Scripts/01_Gameplay/Plants/PlantBase.cs")
            + source("Assets/Scripts/01_Gameplay/Plants/PlantBase.Placement.cs")
        )
        cls.placement_service = source("Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs")

    def test_plant_confirm_rejects_unowned_grid_before_mutating_or_publishing(self):
        body = method_body(self.placement_service, "public static bool TryPlacePlant(")
        map_check = body.index("placementMap.GridList.Contains(grid)")
        first_mutation = body.index("plant.PlacePlayer = placePlayer")
        self.assertLess(map_check, first_mutation)
        self.assertIn("MapManager.Instance.GetCurrMap(grid.Position)", body)

    def test_online_pvp_dependencies_are_checked_before_initialization_and_spawn(self):
        body = method_body(self.placement_service, "public static bool TryPlacePlant(")
        guard = body.index("PvPSelector.Instance == null || SpectatorList.Instance == null")
        init = body.index("plant.InitForPlace(")
        spawn = body.index("OnlineNetworkServer.Instance.SpawnPlant(plantSpawn)")
        self.assertLess(guard, init)
        self.assertLess(init, spawn)

    def test_network_spawn_is_published_only_after_grid_commit(self):
        body = method_body(self.placement_service, "public static bool TryPlacePlant(")
        init = body.index("plant.InitForPlace(")
        grid_commit = body.index("ApplyGridInfo(")
        placed_event = body.index("plant.PlaceOverEvent()")
        spawn = body.index("OnlineNetworkServer.Instance.SpawnPlant(plantSpawn)")
        self.assertLess(init, grid_commit)
        self.assertLess(grid_commit, placed_event)
        self.assertLess(placed_event, spawn)

    def test_plant_base_fails_closed_for_grids_outside_the_resolved_map(self):
        resolver = method_body(self.plant_base, "private static bool TryResolveMapForGrid(")
        self.assertIn("GetCurrMap(grid.Position)", resolver)
        self.assertIn("map.GridList.Contains(grid)", resolver)
        init = method_body(self.plant_base, "public bool InitForPlace(")
        self.assertIn("TryResolveMapForGrid(grid, out MapBase targetMap)", init)
        self.assertIn("return false", init)
        move = method_body(self.plant_base, "public void MoveToGrid(")
        self.assertLess(move.index("TryResolveMapForGrid"), move.index("ClearGrid("))

    def test_roof_initial_pots_use_the_plant_manager_context_and_clean_up_failed_placements(self):
        roof = source("Assets/Scripts/01_Gameplay/World/Roof.cs")
        self.assertNotIn("SeedBank.Instance", roof)
        init = method_body(roof, "protected override void InitMap()")
        self.assertIn("plantManager.SeedBankPlantTransformationContext", init)
        self.assertIn("placementContext.PlantConfirm(newPlant, grid, 0, 3, null)", init)
        self.assertIn("Object.Destroy(newPlant.gameObject)", init)

    def test_all_plant_confirm_consumers_handle_failed_placement(self):
        expectations = {
            "Assets/Scripts/00_Core/PlantManager.cs": "!seedBankPlantTransformationContext.PlantConfirm(",
            "Assets/Scripts/01_Gameplay/Plants/Imitater.cs": "bool placed = placementContext.PlantConfirm(",
            "Assets/Scripts/01_Gameplay/Plants/RottenImitater.cs": "bool placed = seedBankContext.PlantConfirm(",
            "Assets/Scripts/01_Gameplay/World/Roof.cs": "!placementContext.PlantConfirm(",
            "Assets/Scripts/03_Multiplayer/ChatInput.cs": "if (seedBankCommandContext.PlantConfirm(",
            "Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.cs": "bool placed = seedBankContext.PlantConfirm(",
            "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs": "!seedBankNetworkContext.PlantConfirm(",
            "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs": "!PlantPlacementService.TryPlacePlant(",
            "Assets/Scripts/05_UI/CreatePanel.cs": "bool placed =",
            "Assets/Scripts/05_UI/PlantCard.cs": "!ConfirmPlant(",
            "Assets/Scripts/05_UI/SeedBank.cs": "if (!PlantConfirm(",
        }
        for path, expected in expectations.items():
            with self.subTest(path=path):
                self.assertIn(expected, source(path))


if __name__ == "__main__":
    unittest.main()
