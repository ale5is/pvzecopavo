#!/usr/bin/env python3
"""Guards settings helper extraction from the original SetPanel component."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    r"private\s+void\s+PlayButtonSound\s*\(\s*\)",
    r"private\s+void\s+SetActive\s*\(\s*GameObject\s+obj\s*,\s*bool\s+value\s*\)",
    r"private\s+void\s+SetActive\s*\(\s*Image\s+image\s*,\s*bool\s+value\s*\)",
    r"private\s+void\s+SetCheck\s*\(\s*Image\s+image\s*,\s*bool\s+value\s*\)",
    r"public\s+void\s+VolumeChange\s*\(\s*\)",
)


class SetPanelSettingsActionsPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "SetPanel.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "SetPanel.SettingsActions.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SetPanelSettingsActionsPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_five_helpers_move_without_replacing_component_or_losing_overload(self):
        self.assertIn("public partial class SetPanel : MonoBehaviour", self.main)
        self.assertIn("public partial class SetPanel", self.partial)
        for signature in SIGNATURES:
            self.assertIsNone(re.search(rf"(?m)^\s*{signature}", self.main), signature)
            self.assertEqual(1, len(re.findall(rf"(?m)^\s*{signature}", self.partial)), signature)
        self.assertEqual(2, len(re.findall(r"(?m)^\s*private\s+void\s+SetActive\s*\(", self.partial)))

    def test_audio_checkbox_volume_and_persistence_contracts_remain(self):
        for marker in (
            "AudioManager.Instance.PlayEFAudio(", "obj.SetActive(value)",
            "image.gameObject.SetActive(value)", "NormalSprite.Instance.CheckBoxYes",
            "AudioManager.Instance.SetVolume(", "SoundSlider.value", "MusicSlider.value",
        ):
            self.assertIn(marker, self.partial)
        self.assertIn("public void SaveInit(SettingSave save)", self.main)
        self.assertIn("private void Awake()", self.main)
        self.assertIn("private void Start()", self.main)

    def test_editor_compiled_contract_is_registered(self):
        self.assertIn("SetPanelSettingsActionsPartialMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("Count(compiled, \"SetActive\") == 2", self.migration)
        self.assertIn("Count(compiled, \"VolumeChange\") == 1", self.migration)


if __name__ == "__main__":
    unittest.main()
