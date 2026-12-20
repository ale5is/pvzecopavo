#!/usr/bin/env python3
"""Keep the scene-rebuild matrix synchronized with exact audit CSV evidence."""
import csv
from collections import Counter
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
REPORTS = ROOT / "AuditReports"
MATRIX = ROOT / "SCENE_REBUILD_DEPENDENCY_MATRIX.md"


def read_csv(name):
    with (REPORTS / name).open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


class SceneRebuildDependencyMatrixTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.matrix = MATRIX.read_text(encoding="utf-8")

    def test_root_cross_pairs_and_edge_counts_match_audit(self):
        rows = read_csv("46-scene-root-dependency-summary.csv")
        cross = [row for row in rows if row["source_scene"] == row["target_scene"] and row["source_root"] != row["target_root"]]
        expected = {
            (row["source_root"], row["target_root"]): int(row["edge_count"])
            for row in cross
        }
        self.assertEqual(3, len(expected))
        self.assertEqual(11, sum(expected.values()))
        self.assertNotIn("| Canvas | StartScenes | 1 |", self.matrix)
        self.assertNotIn("| StartScenes | Canvas | 1 |", self.matrix)
        self.assertNotIn("| CustomScence | Canvas | 2 |", self.matrix)
        self.assertNotIn("| Canvas | MultiplayerScene | 17 |", self.matrix)
        self.assertNotIn("| Managers | MultiplayerScene | 1 |", self.matrix)
        self.assertNotIn("| Managers | Lightning | 1 |", self.matrix)
        self.assertIn("| GobalLight | Lightning | 1 |", self.matrix)
        for (source, target), count in expected.items():
            line = f"| {source} | {target} | {count} |"
            with self.subTest(pair=(source, target)):
                self.assertIn(line, self.matrix)

    def test_canvas_cross_subtree_pairs_and_counts_match_property_audit(self):
        rows = read_csv("40-canvas-script-field-dependency-audit.csv")
        counts = Counter()
        for row in rows:
            if row["dependency_class"] != "other Canvas subtree":
                continue
            for target in row["target_canvas_subtree_candidates"].split(" | "):
                if target:
                    counts[(row["source_subtree"], target)] += 1

        self.assertEqual(22, len(counts))
        self.assertEqual(22, sum(counts.values()))
        self.assertEqual(1, counts[("<CanvasRoot>", "Battle")])
        self.assertNotIn(("<CanvasRoot>", "Battle/SeedChooser"), counts)
        self.assertNotIn(("<CanvasRoot>", "Battle/ZombieChooser"), counts)
        self.assertNotIn(("<CanvasRoot>", "BackPanel"), counts)
        self.assertNotIn(("<CanvasRoot>", "Battle/Shovel"), counts)
        self.assertNotIn(("<CanvasRoot>", "CreatePanel"), counts)
        self.assertNotIn(("<CanvasRoot>", "Inicio/Glove"), counts)
        self.assertNotIn(("<CanvasRoot>", "MoreOption"), counts)
        self.assertEqual(1, counts[("Battle", "CreatePanel")])
        self.assertEqual(1, counts[("Battle", "Inicio/Glove")])
        for (source, target), count in counts.items():
            source_label = f"`{source}`" if source.startswith("<") else source
            line = f"| {source_label} | {target} | {count} |"
            with self.subTest(pair=(source, target)):
                self.assertIn(line, self.matrix)

    def test_matrix_calls_out_ambiguous_bindings_and_refuses_automatic_moves(self):
        for required in (
            "localHostPasswordInput", "relayHostPasswordInput", "localJoinPasswordInput",
            "relayJoinPasswordInput", "StartButton.StartText",
            "PlayerShow", "TMP_InputField", "No scene or prefab is moved by this matrix",
        ):
            with self.subTest(required=required):
                self.assertIn(required, self.matrix)


if __name__ == "__main__":
    unittest.main()
