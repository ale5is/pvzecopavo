#!/usr/bin/env python3
"""Unit tests for the opt-in Unity YAML remap tool."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("apply_unity_script_remaps.py")
SPEC = importlib.util.spec_from_file_location("apply_unity_script_remaps", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class RemapTests(unittest.TestCase):
    def test_every_debugui_mapping_changes_only_script_reference(self):
        mapping = TOOL.load_mapping()
        for (old_guid, old_file_id), new_guid in mapping.items():
            with self.subTest(old_guid=old_guid, old_file_id=old_file_id):
                source = (
                    f"--- !u!114 &{old_file_id}\nMonoBehaviour:\n"
                    f"  m_GameObject: {{fileID: 123}}\n"
                    f"  m_Script: {{fileID: {old_file_id}, guid: {old_guid}, type: 3}}\n"
                    "  m_Name: keep-me\n  value: 42\n"
                )
                updated, changed, errors = TOOL.transform_yaml(
                    source, "Assets/GameObject/DebugUIFixture.prefab", mapping
                )
                self.assertFalse(errors)
                self.assertEqual(changed, [old_file_id])
                self.assertIn(
                    f"m_Script: {{fileID: 11500000, guid: {new_guid}, type: 3}}",
                    updated,
                )
                self.assertIn("m_GameObject: {fileID: 123}", updated)
                self.assertIn("m_Name: keep-me", updated)
                self.assertIn("value: 42", updated)

    def test_exact_inventory_targets_are_idempotent(self):
        inventory = TOOL.load_expected_targets()
        (asset, component_id), _ = next(iter(inventory.items()))
        expected_for_asset = [
            (key[1], item) for key, item in inventory.items() if key[0] == asset
        ]
        blocks = []
        for target_id, expected in expected_for_asset:
            blocks.append(
                f"--- !u!114 &{target_id}\nMonoBehaviour:\n"
                f"  m_GameObject: {{fileID: 123}}\n"
                f"  m_Script: {{fileID: {expected['synthetic_script_file_id']}, "
                f"guid: {expected['synthetic_guid']}, type: 3}}\n"
                "  m_Name: keep-me\n  value: 42\n"
            )
        source = "\n".join(blocks)
        updated, changed, errors = TOOL.transform_yaml(source, asset, TOOL.load_mapping())
        self.assertFalse(errors)
        self.assertEqual(changed, [target_id for target_id, _ in expected_for_asset])
        for _, expected in expected_for_asset:
            self.assertIn(f"guid: {expected['replacement_guid']}", updated)
        second_pass, already_mapped, second_errors = TOOL.transform_yaml(
            updated, asset, TOOL.load_mapping()
        )
        self.assertEqual(second_pass, updated)
        self.assertEqual(already_mapped, [target_id for target_id, _ in expected_for_asset])
        self.assertFalse(second_errors)

    def test_light2d_remap_requires_exact_target_and_old_reference(self):
        source = (
            "--- !u!114 &114044625135789424\nMonoBehaviour:\n"
            "  m_Script: {fileID: 796348501, guid: c88ab7b37c4f350242674d2efd621c19, type: 3}\n"
            "  m_Intensity: 0.6\n"
        )
        updated, changed, errors = TOOL.transform_yaml(
            source, "Assets/GameObject/Star.prefab", {}
        )
        self.assertFalse(errors)
        self.assertEqual(changed, ["114044625135789424"])
        self.assertIn(
            "m_Script: {fileID: 11500000, guid: 073797afb82c5a1438f328866b10b3f0, type: 3}",
            updated,
        )
        self.assertIn("m_Intensity: 0.6", updated)
        second_pass, already_mapped, second_errors = TOOL.transform_yaml(
            updated, "Assets/GameObject/Star.prefab", {}
        )
        self.assertEqual(second_pass, updated)
        self.assertEqual(already_mapped, ["114044625135789424"])
        self.assertFalse(second_errors)

    def test_light2d_rejects_unexpected_source_reference(self):
        source = (
            "--- !u!114 &114044625135789424\nMonoBehaviour:\n"
            "  m_Script: {fileID: 11500000, guid: deadbeefdeadbeefdeadbeefdeadbeef, type: 3}\n"
        )
        _, changed, errors = TOOL.transform_yaml(
            source, "Assets/GameObject/Star.prefab", {}
        )
        self.assertFalse(changed)
        self.assertEqual(len(errors), 1)

    def test_unrelated_component_is_unchanged(self):
        source = (
            "--- !u!114 &12345\nMonoBehaviour:\n"
            "  m_Script: {fileID: 11500000, guid: 0123456789abcdef0123456789abcdef, type: 3}\n"
            "  value: untouched\n"
        )
        updated, changed, errors = TOOL.transform_yaml(
            source, "Assets/GameObject/Unrelated.prefab", TOOL.load_mapping()
        )
        self.assertEqual(updated, source)
        self.assertFalse(changed)
        self.assertFalse(errors)


if __name__ == "__main__":
    unittest.main()
