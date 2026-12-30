#!/usr/bin/env python3
"""Protect the BackPanel overlay contract, serialized ownership and UI lifecycle semantics."""

import csv
from pathlib import Path
import re
import unittest

from generate_ui_focus_overlay_port_report import build_report


ROOT = Path(__file__).resolve().parents[1]


def component_block(scene, file_id):
    match = re.search(r"(?m)^--- !u!\d+ &" + str(file_id) + r"\n.*?(?=^--- !u!|\Z)", scene, re.S)
    if match is None:
        raise AssertionError("scene component fileID not found: " + str(file_id))
    return match.group(0)


class UIFocusOverlayPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IUIFocusOverlay.cs").read_text(encoding="utf-8")
        cls.manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/UIFocusOverlayAdapter.cs").read_text(encoding="utf-8")
        cls.adventure = (ROOT / "Assets/Scripts/02_StartScene/Adventure.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.summary = (ROOT / "AuditReports/UnityEditor/UIFocusOverlay-migration-summary.md").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/UnityEditor/UIFocusOverlay-migration-map.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.mapping = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.events = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.canvas_fields = list(csv.DictReader(stream))
        adapter_match = re.search(r"BackPanel adapter identity: `[^`]+-(\d+)-0`", cls.summary)
        if adapter_match is None:
            raise AssertionError("migration summary has no adapter GlobalObjectId")
        cls.adapter_id = int(adapter_match.group(1))

    def test_ui_manager_uses_contract_and_keeps_compatibility_methods(self):
        self.assertIn("public interface IUIFocusOverlay", self.contract)
        self.assertIn("void Open(bool isBlack)", self.contract)
        self.assertIn("void Close()", self.contract)
        self.assertIn("private IUIFocusOverlay focusOverlayOwner;", self.manager)
        self.assertIn("private IUIFocusOverlay FocusOverlay => focusOverlayOwner;", self.manager)
        self.assertIn("ResolveFocusOverlay();", self.manager)
        self.assertIn("focusOverlays.Length != 1", self.manager)
        self.assertIn("focusOverlayOwner = null;", self.manager)
        self.assertIn("public void OpenAndFocusUI(bool isBlack = true)", self.manager)
        self.assertIn("FocusOverlay?.Open(isBlack)", self.manager)
        self.assertIn("public void CloseUI()", self.manager)
        self.assertIn("FocusOverlay?.Close()", self.manager)
        self.assertNotIn("UIBackground", self.manager)
        self.assertNotIn("UIBackgroundImage", self.manager)

    def test_backpanel_adapter_preserves_open_close_color_and_sibling_semantics(self):
        self.assertIn("MonoBehaviour, IUIFocusOverlay", self.adapter)
        self.assertIn("[SerializeField] private GameObject overlayRoot", self.adapter)
        self.assertIn("[SerializeField] private Image overlayImage", self.adapter)
        self.assertIn("isBlack ? 0.4f : 0f", self.adapter)
        self.assertIn("overlayRoot.SetActive(true)", self.adapter)
        self.assertIn("overlayRoot.SetActive(false)", self.adapter)
        self.assertIn("overlayRoot.transform.SetSiblingIndex(0)", self.adapter)

    def test_adventure_remains_the_only_open_and_close_caller(self):
        self.assertIn("UIManager.Instance.OpenAndFocusUI(isBlack: false)", self.adventure)
        self.assertIn("UIManager.Instance.CloseUI()", self.adventure)
        callers = []
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            if "OpenAndFocusUI(" in source or re.search(r"\bCloseUI\s*\(", source):
                callers.append(path.relative_to(ROOT).as_posix())
        self.assertEqual(["Assets/Scripts/00_Core/UIManager.cs", "Assets/Scripts/02_StartScene/Adventure.cs"], sorted(callers))

    def test_scene_adapter_preserves_ui_manager_and_backpanel_ids_without_serialized_pointer(self):
        manager = component_block(self.scene, 5764)
        canvas = component_block(self.scene, 914)
        adapter = component_block(self.scene, self.adapter_id)
        back_panel = component_block(self.scene, 1243)
        rect = component_block(self.scene, 4676)
        renderer = component_block(self.scene, 3666)
        image = component_block(self.scene, 4677)
        self.assertNotRegex(manager, r"(?m)^  focusOverlayComponent:")
        self.assertNotRegex(manager, r"(?m)^  UIBackground(?:Image)?:")
        self.assertIn("m_GameObject: {fileID: 1243}", adapter)
        self.assertIn("overlayRoot: {fileID: 1243}", adapter)
        self.assertIn("overlayImage: {fileID: 0}", adapter)
        self.assertIn("- {fileID: 4676}", component_block(self.scene, 4458))
        self.assertIn("m_Name: BackPanel", back_panel)
        self.assertIn("m_IsActive: 0", back_panel)
        self.assertIn("- component: {fileID: " + str(self.adapter_id) + "}", back_panel)
        self.assertNotIn("- component: {fileID: " + str(self.adapter_id) + "}", canvas)
        self.assertIn("m_GameObject: {fileID: 1243}", rect)
        self.assertIn("m_LocalScale: {x: 0, y: 1, z: 1}", rect)
        self.assertIn("m_Father: {fileID: 4458}", rect)
        self.assertIn("m_GameObject: {fileID: 1243}", renderer)
        self.assertIn("m_GameObject: {fileID: 1243}", image)
        self.assertIn("guid: 46eff2bfa5ff457479bd977946ae1287", image)
        self.assertIn("m_RaycastTarget: 1", image)
        self.assertIn("a: 0.4509804", image)

    def test_backpanel_has_no_animator_or_persistent_listener(self):
        back_panel = component_block(self.scene, 1243)
        self.assertEqual(4, len(re.findall(r"(?m)^  - component: \{fileID:", back_panel)))
        image = component_block(self.scene, 4677)
        self.assertIn("m_Calls: []", image)
        self.assertFalse(any(row["source_gameobject_path"] == "Canvas/BackPanel" for row in self.events))
        self.assertFalse(any(row["method_name"] in {"OpenAndFocusUI", "CloseUI"} for row in self.events))

    def test_migration_map_preserves_original_target_and_null_image(self):
        self.assertEqual(2, len(self.mapping))
        rows = {row["former_field"]: row for row in self.mapping}
        self.assertTrue(rows["UIBackground"]["source_global_object_id"].endswith("-5764-0"))
        self.assertTrue(rows["UIBackground"]["previous_target_global_object_id"].endswith("-1243-0"))
        self.assertTrue(rows["UIBackground"]["new_owner_global_object_id"].endswith("-" + str(self.adapter_id) + "-0"))
        self.assertEqual("null", rows["UIBackgroundImage"]["previous_target_global_object_id"])
        self.assertIn("all GlobalObjectId checks: PASS", self.summary)

    def test_exact_report_contains_only_adapter_edges(self):
        with (ROOT / "AuditReports/56-ui-focus-overlay-port-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual(1, len(rows))
        self.assertEqual({"overlayRoot"}, {row["property_path"] for row in rows})
        self.assertEqual({"IUIFocusOverlay"}, {row["port_contract"] for row in rows})
        self.assertEqual({str(self.adapter_id)}, {row["source_component_local_file_id"] for row in rows})

    def test_report_generator_tracks_runtime_interface_owner_after_manager_field_removal(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph_rows = list(csv.DictReader(stream))
        rows = build_report(graph_rows)
        self.assertEqual(1, len(rows))
        self.assertEqual("UIFocusOverlayAdapter", rows[0]["source_component_type"])
        self.assertEqual("196579831", rows[0]["source_component_local_file_id"])
        self.assertEqual("Canvas/BackPanel", rows[0]["source_gameobject_path"])
        self.assertEqual("overlayRoot", rows[0]["property_path"])
        self.assertEqual("1243", rows[0]["target_local_file_id"])

    def test_curated_canvas_field_inventory_uses_the_new_backpanel_owner(self):
        old = [row for row in self.canvas_fields
               if row["source_component"] == "UIManager" and row["source_property"] == "UIBackground"]
        new = [row for row in self.canvas_fields
               if row["source_component"] == "UIFocusOverlayAdapter" and row["source_property"] == "overlayRoot"]
        self.assertEqual([], old)
        self.assertEqual(1, len(new))
        self.assertEqual("1243", new[0]["source_gameobject_file_id"])
        self.assertEqual("1243", new[0]["target_fileids"])


if __name__ == "__main__":
    unittest.main()
