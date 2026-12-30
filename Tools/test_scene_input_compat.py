#!/usr/bin/env python3
"""Prevent duplicate native + compatibility OnMouse dispatch."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets/Scripts/00_Core/SceneInputCompat.cs"
PROJECT_SETTINGS = ROOT / "ProjectSettings/ProjectSettings.asset"


class SceneInputCompatTests(unittest.TestCase):
    def test_manual_sendmessage_shim_is_dormant_when_both_input_handlers_are_enabled(self):
        source = SOURCE.read_text(encoding="utf-8")
        settings = PROJECT_SETTINGS.read_text(encoding="utf-8")
        self.assertIn("activeInputHandler: 2", settings)
        self.assertIn("private static readonly bool UseManualDispatch = false", source)
        create = source[source.index("private static void Create()"):source.index("private void Update()")]
        self.assertIn("if (!UseManualDispatch)", create)
        awake = source[source.index("private void Awake()"):source.index("private void OnDestroy()")]
        self.assertIn("if (!UseManualDispatch)", awake)
        self.assertIn("enabled = false", awake)


if __name__ == "__main__":
    unittest.main()
