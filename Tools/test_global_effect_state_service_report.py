#!/usr/bin/env python3
"""Verify the generated scene ownership evidence for global effect state and HUD icons."""

import csv
from pathlib import Path
import unittest

import generate_global_effect_state_service_report as report_generator


ROOT = Path(__file__).resolve().parents[1]


class GlobalEffectStateServiceReportTests(unittest.TestCase):
    def test_report_has_one_world_owner_one_presenter_six_images_and_six_consumers(self):
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        rows = report_generator.build_report(graph)

        service = [row for row in rows if row["owner_component_type"] == "GlobalEffectStateService"]
        service_owner = [row for row in service if row["relationship"] == "owns-active-world-effect-state-and-rules"]
        presenter = [row for row in rows if row["owner_component_type"] == "GobalEffManager"]
        presenter_owner = [row for row in presenter if row["relationship"] == "subscribes-to-state-change-event"]
        images = [row for row in presenter if row["relationship"] == "serializes-icon-image"]
        manager_dependencies = [row for row in rows if row["relationship"] == "serializes-manager-dependency"]
        consumers = [row for row in rows if row["owner_component_type"] == "Gameplay consumer"]

        self.assertEqual(1, len(service_owner))
        self.assertEqual("GlobalEffectStateService", service_owner[0]["owner_gameobject_path"])
        self.assertEqual(1, len(presenter_owner))
        self.assertEqual("Canvas/Battle/EffPanel", presenter_owner[0]["owner_gameobject_path"])
        self.assertEqual(6, len(images))
        self.assertEqual({"PlantManager", "ZombieManager"}, {row["target_component_type"] for row in manager_dependencies})
        self.assertTrue(all(row["target_gameobject_path"] == "Managers" for row in manager_dependencies))
        self.assertEqual(6, len(consumers))
        self.assertTrue(all(row["target_component_type"] == "UnityEngine.UI.Image" for row in images))


if __name__ == "__main__":
    unittest.main()
