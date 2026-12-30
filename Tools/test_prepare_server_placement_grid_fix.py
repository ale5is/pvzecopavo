#!/usr/bin/env python3
"""Source-contract tests for map-bounded authoritative plant/zombie placement."""
import importlib.util
import unittest
from pathlib import Path
from map_manager_source import read_map_manager_source
from online_network_server_source import read_online_network_server_source

MODULE_PATH = Path(__file__).with_name("prepare_server_placement_grid_fix.py")
SPEC = importlib.util.spec_from_file_location("server_placement_grid_fix", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class ServerPlacementGridFixTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        root = MODULE_PATH.resolve().parents[1]
        cls.server = read_online_network_server_source(root)
        cls.map_manager = read_map_manager_source(root)
        cls.map_base = (root / "Assets/Scripts/01_Gameplay/World/MapBase.cs").read_text(encoding="utf-8")

    def test_preparation_tool_reads_combined_server_partials(self):
        source = MODULE_PATH.read_text(encoding="utf-8")
        self.assertIn("read_online_network_server_source(ROOT)", source)
        self.assertNotIn("SERVER.read_text(encoding=\"utf-8\")", source)
        self.assertIn("refusing to emit a misleading single-file patch", source)

    def test_real_map_contract_and_both_server_handlers_transform(self):
        TOOL.validate_map_contract(self.map_manager, self.map_base)
        fixed = TOOL.transform(self.server)
        TOOL.validate_transformed(fixed)
        self.assertEqual(TOOL.transform(fixed), fixed)

        plant = TOOL.method_body(fixed, "private void PlacePlant(")
        zombie = TOOL.method_body(fixed, "private void PlaceZombie(")
        self.assertLess(plant.index("TryResolveServerPlacementGrid("), plant.index("GetNewPlant("))
        self.assertLess(zombie.index("TryResolveServerPlacementGrid("), zombie.index("GetNewZombie("))
        self.assertIn("ReversePvP(", plant)
        self.assertIn("ReversePvP(", zombie)

    def test_rejects_changed_or_ambiguous_placement_source(self):
        with self.assertRaises(ValueError):
            start, end = TOOL.method_span(self.server, "private void PlacePlant(")
            place_plant = self.server[start:end].replace(
                "TryResolveServerPlacementGrid(", "ResolveServerPlacementGrid(", 1
            )
            altered = self.server[:start] + place_plant + self.server[end:]
            TOOL.transform(altered)
        with self.assertRaises(ValueError):
            TOOL.transform(self.server + self.server)

    def test_helper_rejects_outside_map_and_grid_not_owned_by_map(self):
        fixed = TOOL.transform(self.server)
        helper = TOOL.method_body(fixed, "private static bool TryResolveServerPlacementGrid(")
        self.assertIn("GetCurrMap(requestedPosition)", helper)
        self.assertIn("map.GridList == null", helper)
        self.assertIn("!map.GridList.Contains(resolved)", helper)
        self.assertIn("if (!IsFinitePosition(requestedPosition)", helper)


if __name__ == "__main__":
    unittest.main()
