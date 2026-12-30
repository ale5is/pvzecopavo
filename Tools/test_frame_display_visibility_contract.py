#!/usr/bin/env python3
"""Static contract checks for FPS visibility ownership and startup ordering."""
from pathlib import Path
import re
import unittest
import csv
import importlib.util


ROOT = Path(__file__).resolve().parents[1]
REFRESH_SPEC = importlib.util.spec_from_file_location(
    "refresh_canvas_field_inventory", ROOT / "Tools/refresh_canvas_field_inventory.py"
)
REFRESH_TOOL = importlib.util.module_from_spec(REFRESH_SPEC)
REFRESH_SPEC.loader.exec_module(REFRESH_TOOL)


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def yaml_block(text, class_id, file_id):
    match = re.search(
        rf"(?ms)^--- !u!{class_id} &{file_id}\s*\n.*?(?=^--- !u!|\Z)",
        text,
    )
    if not match:
        raise AssertionError(f"Missing Unity YAML block {class_id}/{file_id}")
    return match.group(0)


class FrameDisplayVisibilityContractTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.adapter = source("Assets/Scripts/05_UI/FpsDisplayViewAdapter.cs")
        cls.ui_manager = source("Assets/Scripts/00_Core/UIManager.cs") + source("Assets/Scripts/00_Core/UIManager.PresentationResolution.cs")
        cls.set_panel = source("Assets/Scripts/05_UI/SetPanel.cs") + source("Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs")
        cls.set_panel_view = source("Assets/Scripts/05_UI/ISetPanelView.cs")
        cls.set_panel_adapter = source("Assets/Scripts/05_UI/SetPanelViewAdapter.cs")
        cls.game_manager = (
            source("Assets/Scripts/00_Core/GameManager.cs")
            + source("Assets/Scripts/00_Core/GameManager.Startup.cs")
        )
        cls.scene = source("Assets/Scenes/GameplayUI.unity")
        cls.editor_test = source("Assets/Editor/FpsDisplayViewMigration.cs")

    def test_fps_adapter_owns_visibility_without_adding_lifecycle_callbacks(self):
        self.assertIn("IFrameDisplayVisibility", self.adapter)
        self.assertIn("gameObject.SetActive(visible);", self.adapter)
        for callback in ("Awake(", "OnEnable(", "OnDisable("):
            self.assertNotIn(callback, self.adapter)

    def test_uimanager_resolves_inactive_provider_during_awake(self):
        self.assertLess(
            self.ui_manager.index("ResolveFrameDisplayVisibility();"),
            self.ui_manager.index("private void ResolveFrameDisplayVisibility()"),
        )
        resolver = self.ui_manager.split("private void ResolveFrameDisplayVisibility()", 1)[1]
        resolver = resolver.split("public void SetFrameDisplayVisible", 1)[0]
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", resolver)
        self.assertIn("OfType<IFrameDisplayVisibility>()", resolver)
        self.assertIn("frameDisplayVisibilityOwner = providers[0];", resolver)
        self.assertIn("frameDisplayVisibilityOwner?.SetVisible(visible);", self.ui_manager)

    def test_setpanel_no_longer_owns_a_serialized_fps_gameobject(self):
        self.assertNotIn("FrameDisObj", self.set_panel)
        self.assertNotIn("FrameDisObj", self.set_panel_view)
        self.assertNotIn("frameDisObj", self.set_panel_adapter)
        self.assertEqual(3, self.set_panel.count("UIManager.Instance.SetFrameDisplayVisible(isDisFrame)"))
        self.assertIn("public bool isDisFrame = true;", self.set_panel)
        self.assertIn("SetFrameDisplayVisible(SetPanel == null || SetPanel.isDisFrame)", self.ui_manager)

    def test_startup_loads_settings_through_the_resolved_uimanager_provider(self):
        self.assertIn("ResolveFrameDisplayVisibility();", self.ui_manager)
        self.assertIn("LoadSetting();", self.game_manager)
        self.assertIn("UIManager.Instance.SetPanel.SaveInit(setting)", self.game_manager)
        self.assertIn("UIManager.Instance.SetFrameDisplayVisible(isDisFrame)", self.set_panel)

    def test_scene_keeps_original_frame_display_identity_but_removes_setpanel_edge(self):
        set_panel_adapter = yaml_block(self.scene, 114, 196579859)
        frame_display = yaml_block(self.scene, 1, 954)
        fps_adapter = yaml_block(self.scene, 114, 196580120)
        self.assertNotRegex(set_panel_adapter, r"(?m)^  frameDisObj:")
        for component in ("4487", "3494", "5801", "196580120", "5802"):
            self.assertIn(f"- component: {{fileID: {component}}}", frame_display)
        self.assertIn("guid: d382d91c2a9d4b89906f80dea027d56f", fps_adapter)
        self.assertIn("m_GameObject: {fileID: 954}", fps_adapter)

    def test_unity_editor_migration_exercises_inactive_provider_resolution(self):
        self.assertIn("ValidateVisibilityResolutionFixture();", self.editor_test)
        self.assertIn("manager.SetFrameDisplayVisible(true);", self.editor_test)
        self.assertIn("manager.SetFrameDisplayVisible(false);", self.editor_test)
        self.assertIn("ResolveFrameDisplayVisibility", self.editor_test)

    def test_removed_setpanel_fps_edge_is_absent_from_all_canvas_audit_inputs(self):
        removed_binding = ("SetPanelViewAdapter", "frameDisObj")
        self.assertIn(removed_binding, REFRESH_TOOL.REMOVED_FIELDS)
        self.assertFalse(any(
            migration["new_source"] == removed_binding
            for migration in REFRESH_TOOL.MIGRATIONS
        ))

        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(
            encoding="utf-8-sig", newline=""
        ) as stream:
            graph = list(csv.DictReader(stream))
        self.assertFalse(any(
            row["source_component_type"] == removed_binding[0]
            and row["property_path"] == removed_binding[1]
            for row in graph
        ))

        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(
            encoding="utf-8-sig", newline=""
        ) as stream:
            inventory = list(csv.DictReader(stream))
        self.assertFalse(any(
            row["source_component"] == removed_binding[0]
            and row["source_property"] == removed_binding[1]
            for row in inventory
        ))

        with (ROOT / "AuditReports/41-canvas-cross-subtree-dependency-summary.csv").open(
            encoding="utf-8-sig", newline=""
        ) as stream:
            summary = {row["source_subtree"]: row for row in csv.DictReader(stream)}
        self.assertEqual("10", summary["SetPanel"]["field_references"])
        self.assertEqual("0", summary["SetPanel"]["internal_other_subtree"])


if __name__ == "__main__":
    unittest.main()
