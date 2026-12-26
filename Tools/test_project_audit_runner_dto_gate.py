#!/usr/bin/env python3
"""Keep protocol DTO round-trip coverage strict and complete."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
RUNNER = ROOT / "Assets/Editor/ProjectAuditRunner.cs"


class ProjectAuditRunnerDtoGateTests(unittest.TestCase):
    def test_authentication_and_reconnect_dtos_are_in_the_round_trip_inventory(self):
        source = RUNNER.read_text(encoding="utf-8")
        for dto in ("PlayerInfo", "LoadLVBag", "OnlinePlayerInfo", "SlotMchBag"):
            with self.subTest(dto=dto):
                self.assertIn('"' + dto + '"', source)
        self.assertIn("28 network DTOs", source)

    def test_missing_or_nonserializable_dtos_fail_the_strict_gate(self):
        source = RUNNER.read_text(encoding="utf-8")
        self.assertIn("if (dtoRoundTripFailures > 0 ||", source)
        self.assertIn('if (dtoType == null)', source)
        self.assertIn("dtoRoundTripFailures++", source)

    def test_editor_report_is_separate_from_static_python_reports(self):
        source = RUNNER.read_text(encoding="utf-8")
        self.assertIn('"AuditReports", "UnityEditor"', source)
        self.assertIn("AuditReports/UnityEditor/00-summary.md", source)


if __name__ == "__main__":
    unittest.main()
