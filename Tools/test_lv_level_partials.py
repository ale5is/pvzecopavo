#!/usr/bin/env python3
"""Guards the source-only split of LV's numbered level definitions."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "Assets/Scripts/01_Gameplay/World"


class LVLevelPartialTests(unittest.TestCase):
    expected = {"10": 55, "11": 35, "12": 10, "20": 25}

    def test_all_numbered_level_methods_are_moved_once(self):
        main = (WORLD / "LV.cs").read_text(encoding="utf-8")
        self.assertNotRegex(main, r"(?m)^\s*private\s+void\s+LV\d+\s*\(")
        names = []
        for prefix, count in self.expected.items():
            source = (WORLD / f"LVLevels_{prefix}.cs").read_text(encoding="utf-8")
            found = re.findall(r"(?m)^\s*private\s+void\s+(LV\d+)\s*\(", source)
            self.assertEqual(len(found), count)
            self.assertIn("public partial class LV", source)
            names.extend(found)
        self.assertEqual(len(names), 125)
        self.assertEqual(len(set(names)), 125)

    def test_partial_migration_checks_compiled_methods(self):
        migration = (ROOT / "Assets/Editor/LVLevelPartialMigration.cs").read_text(encoding="utf-8")
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("reflectedCount == 125", migration)
        self.assertIn("LVLevelPartialMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
