#!/usr/bin/env python3
"""Guards the explicit IL2CPP-safe dispatch of the built-in LV definitions."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class LevelMethodCatalogMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        world = ASSETS / "Scripts/01_Gameplay/World"
        level_sources = [world / "LV.cs"] + sorted(world.glob("LVLevels_*.cs"))
        cls.level = "\n".join(path.read_text(encoding="utf-8") for path in level_sources)
        cls.catalog = (ASSETS / "Scripts/01_Gameplay/World/LV.LevelMethodCatalog.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/LevelMethodCatalogMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_all_125_level_methods_are_reachable_from_explicit_switch(self):
        methods = {int(value) for value in re.findall(r"^\s*private\s+void\s+LV(\d{5})\s*\(", self.level, re.M)}
        cases = [int(value) for value in re.findall(r"^\s*case\s+(\d{5}):\s*$", self.catalog, re.M)]
        expected = (list(range(10001, 10056)) + list(range(11001, 11036)) +
                    list(range(12001, 12011)) + list(range(20001, 20026)))
        self.assertEqual(set(expected), methods)
        self.assertEqual(expected, cases)
        self.assertIn("owner.LV", self.catalog)
        self.assertIn("BuiltInLevelMethodCatalog.TryDispatch(this, LVId)", self.level)

    def test_runtime_dispatch_no_longer_uses_reflection(self):
        self.assertIn("public partial class LV", self.level)
        self.assertNotIn("using System.Reflection", self.level)
        self.assertNotIn("MethodInfo", self.level)
        self.assertNotIn("BindingFlags", self.level)
        self.assertNotIn("GetMethod(", self.level)
        self.assertNotIn("method.Invoke(", self.level)

    def test_special_ids_and_legacy_payload_fallback_are_preserved_explicitly(self):
        self.assertIn("if (LVId == 1)", self.level)
        self.assertIn("if (LVId == 10001)", self.level)
        self.assertIn("if (LVId == 10002)", self.level)
        self.assertIn("not a built-in catalog entry", self.level)
        self.assertIn("legacy default before applying custom data", self.level)

    def test_editor_audit_requires_exact_catalog_and_existing_methods(self):
        self.assertIn("Enumerable.Range(10001, 55)", self.migration)
        self.assertIn("Enumerable.Range(11001, 35)", self.migration)
        self.assertIn("Enumerable.Range(12001, 10)", self.migration)
        self.assertIn("Enumerable.Range(20001, 25)", self.migration)
        self.assertIn("GetBuiltInLevelIds()", self.migration)
        self.assertIn("LevelMethodCatalogMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
