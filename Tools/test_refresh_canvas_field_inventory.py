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
    @staticmethod
    def read_current_graph_rows():
        with TOOL.GRAPH.open("r", encoding="utf-8-sig", newline="") as stream:
            return list(csv.DictReader(stream))

    def test_four_connection_presenters_are_added_to_the_inventory_once(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()
        old_sources = {
            migration["old_source"] for migration in TOOL.MIGRATIONS
            if migration["new_source"][0] in {
                "LocalHostConnectionFormPresenter", "LocalJoinConnectionFormPresenter",
                "RelayHostConnectionFormPresenter", "RelayJoinConnectionFormPresenter",
            }
        }
        old_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        legacy_free = io.StringIO(newline="")
        writer = csv.DictWriter(legacy_free, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(
            row for row in old_rows
            if (row["source_component"], row["source_property"]) not in old_sources
            and not row["source_component"].endswith("ConnectionFormPresenter")
        )

        updated, changed = TOOL.refresh_text(legacy_free.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        presenter_rows = [
            row for row in rows
            if row["source_component"] in {
                "LocalHostConnectionFormPresenter", "LocalJoinConnectionFormPresenter",
                "RelayHostConnectionFormPresenter", "RelayJoinConnectionFormPresenter",
            }
        ]
        self.assertEqual(13, len(presenter_rows))
        self.assertFalse(any(row["source_component"] == "MultiplayerConnectionFormsAdapter" for row in rows))
        self.assertEqual(
            {
                "LocalHostConnectionFormPresenter": {"root", "addressInput", "portInput", "passwordInput"},
                "LocalJoinConnectionFormPresenter": {"root", "addressInput", "portInput", "passwordInput"},
                "RelayHostConnectionFormPresenter": {"root", "passwordInput"},
                "RelayJoinConnectionFormPresenter": {"root", "codeInput", "passwordInput"},
            },
            {
                name: {row["source_property"] for row in presenter_rows if row["source_component"] == name}
                for name in {
                    "LocalHostConnectionFormPresenter", "LocalJoinConnectionFormPresenter",
                    "RelayHostConnectionFormPresenter", "RelayJoinConnectionFormPresenter",
                }
            },
        )

        second, changed_again = TOOL.refresh_text(updated, graph_rows)
        self.assertFalse(changed_again)
        self.assertEqual(updated, second)

    def test_four_connection_presenters_replace_existing_adapter_rows_without_duplicates(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()
        original_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        old_source_by_new = {
            migration["new_source"]: migration["old_source"]
            for migration in TOOL.MIGRATIONS
            if migration["new_source"][0].endswith("ConnectionFormPresenter")
        }
        duplicates = []
        for row in original_rows:
            old_source = old_source_by_new.get((row["source_component"], row["source_property"]))
            if old_source:
                duplicate = dict(row)
                duplicate["source_component"], duplicate["source_property"] = old_source
                duplicates.append(duplicate)
        self.assertEqual(13, len(duplicates))
        fixture = io.StringIO(newline="")
        writer = csv.DictWriter(fixture, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(original_rows + duplicates)

        updated, changed = TOOL.refresh_text(fixture.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        presenter_rows = [
            row for row in rows
            if row["source_component"].endswith("ConnectionFormPresenter")
        ]
        self.assertEqual(13, len(presenter_rows))
        self.assertFalse(any(row["source_component"] == "MultiplayerConnectionFormsAdapter" for row in rows))

        second, changed_again = TOOL.refresh_text(updated, graph_rows)
        self.assertFalse(changed_again)
        self.assertEqual(updated, second)

    def test_battle_entry_adapter_move_internalizes_shovel_and_rebases_other_targets(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()

        original_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        for row in original_rows:
            if row["source_component"] == "BattleEntryPresentationAdapter":
                row["source_subtree"] = "<CanvasRoot>"
                row["source_gameobject_path"] = "Canvas"
                row["source_gameobject_file_id"] = "914"
                row["dependency_class"] = "other Canvas subtree"
        fixture = io.StringIO(newline="")
        writer = csv.DictWriter(fixture, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(original_rows)

        updated, changed = TOOL.refresh_text(fixture.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        adapter_rows = {
            row["source_property"]: row
            for row in rows if row["source_component"] == "BattleEntryPresentationAdapter"
        }
        self.assertEqual({"shovel", "glove", "createPanel", "lastStandButton"}, set(adapter_rows))
        expected = {
            "shovel": ("Canvas/Battle/Shovel", "4912", "Battle/Shovel", "same Canvas subtree"),
            "glove": ("Canvas/Inicio/Glove", "5019", "Inicio/Glove", "other Canvas subtree"),
            "createPanel": ("Canvas/CreatePanel", "5274", "CreatePanel", "other Canvas subtree"),
            "lastStandButton": ("Canvas/Battle/LastStandBtn", "1022", "Battle", "same Canvas subtree"),
        }
        for field, (target_path, target_id, target_subtree, dependency_class) in expected.items():
            row = adapter_rows[field]
            self.assertEqual("Battle", row["source_subtree"])
            self.assertEqual("Canvas/Battle", row["source_gameobject_path"])
            self.assertEqual("1153", row["source_gameobject_file_id"])
            self.assertEqual(target_path, row["target_paths"])
            self.assertEqual(target_id, row["target_fileids"])
            self.assertEqual(target_subtree, row["target_canvas_subtree_candidates"])
            self.assertEqual(dependency_class, row["dependency_class"])

        second, changed_again = TOOL.refresh_text(updated, graph_rows)
        self.assertFalse(changed_again)
        self.assertEqual(updated, second)
        current, current_changed = TOOL.refresh_text(raw, graph_rows)
        self.assertFalse(current_changed)
        self.assertEqual(raw, current)

    def test_focus_overlay_self_root_binding_becomes_internal_to_backpanel(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()

        original_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        for row in original_rows:
            if row["source_component"] == "UIFocusOverlayAdapter" and row["source_property"] == "overlayRoot":
                row["source_subtree"] = "<CanvasRoot>"
                row["source_gameobject_path"] = "Canvas"
                row["source_gameobject_file_id"] = "914"
                row["dependency_class"] = "other Canvas subtree"
        fixture = io.StringIO(newline="")
        writer = csv.DictWriter(fixture, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(original_rows)

        updated, changed = TOOL.refresh_text(fixture.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        overlay_rows = [row for row in rows
                        if row["source_component"] == "UIFocusOverlayAdapter" and row["source_property"] == "overlayRoot"]
        self.assertEqual(1, len(overlay_rows))
        row = overlay_rows[0]
        self.assertEqual("BackPanel", row["source_subtree"])
        self.assertEqual("Canvas/BackPanel", row["source_gameobject_path"])
        self.assertEqual("1243", row["source_gameobject_file_id"])
        self.assertEqual("Canvas/BackPanel", row["target_paths"])
        self.assertEqual("1243", row["target_fileids"])
        self.assertEqual("BackPanel", row["target_canvas_subtree_candidates"])
        self.assertEqual("same Canvas subtree", row["dependency_class"])

        second, changed_again = TOOL.refresh_text(updated, graph_rows)
        self.assertFalse(changed_again)
        self.assertEqual(updated, second)
        current, current_changed = TOOL.refresh_text(raw, graph_rows)
        self.assertFalse(current_changed)
        self.assertEqual(raw, current)

    def test_chooser_adapter_move_reclassifies_its_two_edges_as_internal_battle_bindings(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()

        original_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        for row in original_rows:
            if row["source_component"] == "ChooserPresentationAdapter":
                row["source_subtree"] = "<CanvasRoot>"
                row["source_gameobject_path"] = "Canvas"
                row["source_gameobject_file_id"] = "914"
                row["dependency_class"] = "other Canvas subtree"
        fixture = io.StringIO(newline="")
        writer = csv.DictWriter(fixture, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(original_rows)

        updated, changed = TOOL.refresh_text(fixture.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        chooser_rows = {
            row["source_property"]: row
            for row in rows if row["source_component"] == "ChooserPresentationAdapter"
        }
        self.assertEqual({"seedChooser", "zombieChooser"}, set(chooser_rows))
        expected = {
            "seedChooser": ("Canvas/Battle/SeedChooser", "5330"),
            "zombieChooser": ("Canvas/Battle/ZombieChooser", "4972"),
        }
        for field, (target_path, target_id) in expected.items():
            row = chooser_rows[field]
            self.assertEqual("Battle", row["source_subtree"])
            self.assertEqual("Canvas/Battle", row["source_gameobject_path"])
            self.assertEqual("1153", row["source_gameobject_file_id"])
            self.assertEqual(target_path, row["target_paths"])
            self.assertEqual(target_id, row["target_fileids"])
            self.assertEqual("Battle", row["target_canvas_subtree_candidates"])
            self.assertEqual("same Canvas subtree", row["dependency_class"])

        second, changed_again = TOOL.refresh_text(updated, graph_rows)
        self.assertFalse(changed_again)
        self.assertEqual(updated, second)
        current, current_changed = TOOL.refresh_text(raw, graph_rows)
        self.assertFalse(current_changed)
        self.assertEqual(raw, current)

    def test_removed_uimanager_bindings_are_pruned_and_stable(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()

        original_rows = list(csv.DictReader(io.StringIO(raw.decode("utf-8-sig"))))
        stale_set_panel = {field: "" for field in TOOL.FIELDS}
        stale_set_panel.update({
            "source_subtree": "<CanvasRoot>",
            "scene": "GameplayUI.unity",
            "source_subtree": "<CanvasRoot>",
            "source_gameobject_file_id": "914",
            "source_gameobject_path": "Canvas",
            "source_component": "UIManager",
            "source_property": "SetPanel",
            "reference_name": "SetPanel",
            "reference_type": "SetPanel",
            "reference_path": "Canvas/SetPanel",
            "target_paths": "Canvas/SetPanel",
            "target_fileids": "6204",
            "target_root_candidates": "GameplayUI/Canvas/SetPanel",
            "target_canvas_subtree_candidates": "SetPanel",
            "target_type_match_count": "1",
            "target_name_match_count": "1",
            "target_match_status": "matched",
            "dependency_class": "other Canvas subtree",
        })
        missing_rows = original_rows + [stale_set_panel]
        fixture = io.StringIO(newline="")
        writer = csv.DictWriter(fixture, fieldnames=TOOL.FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(missing_rows)

        updated, changed = TOOL.refresh_text(fixture.getvalue().encode("utf-8"), graph_rows)
        self.assertTrue(changed)
        refreshed_rows = list(csv.DictReader(io.StringIO(updated.decode("utf-8-sig"))))
        expected = {}
        manager_rows = {
            row["source_property"]: row
            for row in refreshed_rows
            if row["source_component"] == "UIManager"
        }
        for field, (target_path, target_id) in expected.items():
            self.assertEqual(target_path, manager_rows[field]["target_paths"])
            self.assertEqual(target_id, manager_rows[field]["target_fileids"])
        self.assertNotIn("SetPanel", manager_rows)
        self.assertNotIn("OpenChatButton", manager_rows)
        self.assertNotIn("chatInput", manager_rows)
        self.assertNotIn("ChatBox", manager_rows)
        self.assertNotIn("OutChatBox", manager_rows)
        self.assertNotIn("QuickChatGroup", manager_rows)
        self.assertNotIn("BattleUI", manager_rows)
        self.assertNotIn("LastStandBtn", manager_rows)
        adapter_rows = {
            row["source_property"]: row
            for row in refreshed_rows
            if row["source_component"] == "BattleEntryPresentationAdapter"
        }
        self.assertEqual("Battle", adapter_rows["lastStandButton"]["source_subtree"])
        self.assertEqual("Canvas/Battle", adapter_rows["lastStandButton"]["source_gameobject_path"])
        self.assertEqual("Canvas/Battle/LastStandBtn", adapter_rows["lastStandButton"]["target_paths"])
        self.assertEqual("1022", adapter_rows["lastStandButton"]["target_fileids"])
        self.assertEqual("same Canvas subtree", adapter_rows["lastStandButton"]["dependency_class"])

        second, changed_again = TOOL.refresh_text(updated, graph_rows)
        self.assertFalse(changed_again)
        self.assertEqual(updated, second)
        current, current_changed = TOOL.refresh_text(raw, graph_rows)
        self.assertFalse(current_changed)
        self.assertEqual(raw, current)

    def test_removed_battle_player_animation_arrays_are_pruned_but_player_slots_remain(self):
        raw = TOOL.INVENTORY.read_bytes()
        graph_rows = self.read_current_graph_rows()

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
        graph_rows = self.read_current_graph_rows()

        graph_rows.append({
            "scene_path": "Assets/Scenes/GameplayUI.unity",
            "source_component_type": "BattlePlayerList",
            "property_path": "HammerAnims.Array.data[0]",
        })
        with self.assertRaisesRegex(ValueError, "removed runtime property still has a serialized scene binding"):
            TOOL.refresh_text(raw, graph_rows)


if __name__ == "__main__":
    unittest.main()
