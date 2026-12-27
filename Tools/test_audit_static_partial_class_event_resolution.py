#!/usr/bin/env python3
"""Checks Unity event resolution against compiled partial MonoBehaviour types."""
import csv
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
REPORT = ROOT / "AuditReports/15-unityevent-target-resolution.csv"
EXPECTED_SET_PANEL_METHODS = {
    "FrameDisplayBtn", "FrameDownBtn", "ResolutionDownBtn", "VsyncBtn",
    "FrameUpBtn", "ResolutionUpBtn", "FullScreenButton", "OpenMoreOption",
    "MoreOptionBack", "OpenQuickChatPage", "OpenStatisticsPage", "OpenHardPage",
    "OpenGraphicsPage", "CDDownBtn", "LightningBtn", "NormalSunBtn", "SunUpBtn",
    "SlowSunBtn", "RainFogBtn", "CardSlectorBtn",
}


class PartialUnityEventResolutionTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with REPORT.open(encoding="utf-8-sig", newline="") as stream:
            cls.rows = list(csv.DictReader(stream))

    def test_no_persistent_unityevent_is_lost_at_partial_file_boundaries(self):
        missing = [row for row in self.rows if row["status"] == "method-not-found-in-target-script"]
        self.assertEqual([], missing)

    def test_setpanel_display_callbacks_resolve_to_original_component_script(self):
        rows = [row for row in self.rows if row["method"] in EXPECTED_SET_PANEL_METHODS]
        found = {row["method"] for row in rows if row["status"] == "method-found-in-target-script"
                 and row["target_script"] == "Assets/Scripts/05_UI/SetPanel.cs"}
        self.assertEqual(EXPECTED_SET_PANEL_METHODS, found)


if __name__ == "__main__":
    unittest.main()
