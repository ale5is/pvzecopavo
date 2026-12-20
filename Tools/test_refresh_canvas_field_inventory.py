import csv
import importlib.util
import io
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location(
    "refresh_canvas_field_inventory",
    ROOT / "Tools/refresh_canvas_field_inventory.py",
)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class RefreshCanvasFieldInventoryTests(unittest.TestCase):
    def test_removed_battle_player_animation_arrays_are_pruned_but_player_slots_remain(self):
        raw = TOOL.INVENTORY.read_bytes()
        with TOOL.GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
            graph_rows = list(csv.DictReader(stream))

        original_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        self.assertFalse(any(
            row["source_component"] == "BattlePlayerList"
            and row["source_property"].startswith(("HammerAnims.", "ShovelAnims."))
            for row in original_rows
        ))
        self.assertFalse(any(
            row["scene_path"] == "Assets/Scenes/GameplayUI.unity"
            and row["source_component_type"] == "BattlePlayerList"
            and row["property_path"].startswith(("HammerAnims.", "ShovelAnims."))
            for row in graph_rows
        ))

        host_row = next(
            row for row in original_rows
            if row["source_component"] == "BattlePlayerList" and row["source_property"] == "HostShow"
        )
        stale_arrays = []
        for array_name in ("HammerAnims", "ShovelAnims"):
            for index in range(4):
                stale = dict(host_row)
                stale["source_property"] = "%s.Array.data[%d]" % (array_name, index)
                stale_arrays.append(stale)
        fixture = io.StringIO(newline="")
        writer = csv.DictWriter(fixture, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(original_rows + stale_arrays)

        updated, changed = TOOL.refresh_text(fixture.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        refreshed_rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        self.assertFalse(any(
            row["source_component"] == "BattlePlayerList"
            and row["source_property"].startswith(("HammerAnims.", "ShovelAnims."))
            for row in refreshed_rows
        ))
        self.assertEqual(
            {"HostShow", "Player2Show", "Player3Show", "Player4Show"},
            {
                row["source_property"] for row in refreshed_rows
                if row["source_component"] == "BattlePlayerList"
            },
        )

    def test_removed_array_rows_require_absence_from_exact_scene_graph(self):
        raw = TOOL.INVENTORY.read_bytes()
        with TOOL.GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
            graph_rows = list(csv.DictReader(stream))

        graph_rows.append({
            "scene_path": "Assets/Scenes/GameplayUI.unity",
            "source_component_type": "BattlePlayerList",
            "property_path": "HammerAnims.Array.data[0]",
        })
        with self.assertRaisesRegex(ValueError, "removed runtime property still has a serialized scene binding"):
            TOOL.refresh_text(raw, graph_rows)


if __name__ == "__main__":
    unittest.main()
