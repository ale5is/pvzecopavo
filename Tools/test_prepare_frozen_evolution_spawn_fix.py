#!/usr/bin/env python3
"""Source-contract tests for the FrozenEvolution multiplayer spawn mismatch."""
import importlib.util
import unittest
from pathlib import Path
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source

MODULE_PATH = Path(__file__).with_name("prepare_frozen_evolution_spawn_fix.py")
SPEC = importlib.util.spec_from_file_location("frozen_evolution_fix", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


CLIENT = """private void ProcessSpawn(byte type, string content)
{
    if (type == 0)
    {
        var plant = JsonUtility.FromJson<PlantSpawn>(content);
        if (plant == null ||
            plant.OnlineId <= 0 ||
            (plant.SPcode != 0 && plant.SPcode != 2) ||
            PlantManager.Instance == null)
            return;

        var obj = PlantManager.Instance.GetNewPlant(plant.plantType);
        if (obj == null) return;
        if (plant.SPcode == 2)
        {
            obj.InitForCreate(false, null, false);
        }
        if (!SeedBank.Instance.PlantConfirm(
                obj,
                grid,
                -1,
                plant.SPcode,
                plant.PlacePlayer) &&
            obj != null)
        {
            Destroy(obj.gameObject);
        }
    }
}"""


class FrozenEvolutionSpawnFixTests(unittest.TestCase):
    def test_accepts_host_originated_spcode_three_and_preserves_no_cost(self):
        result = TOOL.transform(CLIENT)
        self.assertIn(
            "(plant.SPcode != 0 && plant.SPcode != 2 && plant.SPcode != 3)",
            result,
        )
        self.assertIn("int needSun = plant.SPcode == 3 ? -2 : -1;", result)
        self.assertIn("grid,\n                needSun,\n                plant.SPcode", result)

    def test_preserves_imitater_path_and_other_spawn_codes(self):
        result = TOOL.transform(CLIENT)
        self.assertIn("if (plant.SPcode == 2)", result)
        self.assertIn("obj.InitForCreate(false, null, false);", result)
        self.assertIn("plant.SPcode != 0", result)
        self.assertIn("plant.SPcode != 2", result)

    def test_rejects_unexpected_or_ambiguous_client_source(self):
        with self.assertRaises(ValueError):
            TOOL.transform(CLIENT.replace("plant.SPcode != 2", "plant.SPcode != 4"))
        with self.assertRaises(ValueError):
            TOOL.transform(CLIENT + CLIENT)

    def test_preparation_tool_reads_combined_server_partials(self):
        source = MODULE_PATH.read_text(encoding="utf-8")
        self.assertIn("read_online_network_server_source(ROOT)", source)
        self.assertNotIn("SERVER.read_text(encoding=\"utf-8\")", source)

    def test_real_repository_contract_and_server_authority(self):
        root = MODULE_PATH.resolve().parents[1]
        plant_base = (root / "Assets/Scripts/01_Gameplay/Plants/PlantBase.cs").read_text(encoding="utf-8")
        seed_bank = (root / "Assets/Scripts/05_UI/SeedBank.Placement.cs").read_text(encoding="utf-8")
        placement_service = (root / "Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs").read_text(encoding="utf-8")
        client = read_online_network_client_source(root)
        server = read_online_network_server_source(root)
        TOOL.validate_producer_and_authority(plant_base, seed_bank, placement_service, client, server)
        fixed = TOOL.transform(client)
        TOOL.validate_producer_and_authority(plant_base, seed_bank, placement_service, fixed, server)
        self.assertEqual(TOOL.transform(fixed), fixed)


if __name__ == "__main__":
    unittest.main()
