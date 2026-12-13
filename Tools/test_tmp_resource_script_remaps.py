#!/usr/bin/env python3
"""Guard TMP Resources ScriptableObject GUID migrations."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
EXPECTED = {
    "Assets/Resources/TMP Settings.asset": "2705215ac5b84b70bacc50632be6e391",
    "Assets/Resources/style sheets/Default Style Sheet.asset": "ab2114bdc8544297b417dfefe9f1e410",
    "Assets/Resources/sprite assets/EmojiOne.asset": "84a92b25f83d49b9bc132d206b370281",
    "Assets/Resources/fonts & materials/LiberationSans SDF.asset": "71c1514a6bd24e1e882cebbe1904ce04",
    "Assets/Resources/fonts & materials/LiberationSans SDF - Fallback.asset": "71c1514a6bd24e1e882cebbe1904ce04",
}


class TMPResourceScriptRemapTests(unittest.TestCase):
    def test_resource_assets_use_current_textmeshpro_scripts(self):
        for relative_path, expected_guid in EXPECTED.items():
            with self.subTest(asset=relative_path):
                source = (ROOT / relative_path).read_text(encoding="utf-8")
                match = re.search(r"m_Script:\s*\{fileID:\s*(\d+),\s*guid:\s*([0-9a-f]+)", source)
                self.assertIsNotNone(match)
                self.assertEqual(match.group(1), "11500000")
                self.assertEqual(match.group(2), expected_guid)

    def test_editor_audit_loads_resource_scriptable_objects(self):
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("AuditTmpResourceAssets();", runner)
        self.assertIn("TMP_SpriteAsset", runner)
        self.assertIn("TMP_FontAsset", runner)


if __name__ == "__main__":
    unittest.main()
