import csv
import importlib.util
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location(
    "scene_dependency_reports", ROOT / "Tools/generate_scene_dependency_reports.py"
)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class SceneDependencyReportTests(unittest.TestCase):
    def test_edge_kinds_distinguish_structural_from_functional(self):
        self.assertEqual("component-owner", TOOL.edge_kind("m_GameObject"))
        self.assertEqual("hierarchy", TOOL.edge_kind("m_Father"))
        self.assertEqual("hierarchy", TOOL.edge_kind("m_Children.Array.data[0]"))
        self.assertEqual("functional", TOOL.edge_kind("audioManager"))

    def test_canvas_subtree_uses_direct_child_and_root_sentinel(self):
        self.assertEqual("Battle", TOOL.subtree_of("Canvas/Battle/SeedChooser", "Canvas"))
        self.assertEqual("Canvas", TOOL.subtree_of("Canvas", "Canvas"))
        self.assertEqual("Managers", TOOL.subtree_of("Managers/PlayerManager", "Managers"))

    def test_reports_reconstruct_from_current_exact_graph(self):
        graph = TOOL.csv_read(TOOL.SOURCE)
        edges, roots, canvas = TOOL.build_reports(graph)
        self.assertEqual(sum(row["target_kind"] == "scene-object" for row in graph), len(edges))
        self.assertEqual(39, len(roots))
        cross_root = [row for row in roots if row["source_scene"] == row["target_scene"] and row["source_root"] != row["target_root"]]
        self.assertEqual(3, len(cross_root))
        self.assertEqual(11, sum(int(row["edge_count"]) for row in cross_root))
        self.assertEqual(28, len(canvas))
        scenes = {row["scene_path"] for row in graph}
        self.assertEqual({"Assets/Scenes/Boot.unity", "Assets/Scenes/CoreServices.unity", "Assets/Scenes/WorldRuntime.unity", "Assets/Scenes/GameplayWorld.unity", "Assets/Scenes/GameplayEffects.unity", "Assets/Scenes/CameraPresentation.unity", "Assets/Scenes/GameplayUI.unity", "Assets/Scenes/FrontendCatalog.unity", "Assets/Scenes/FrontendStart.unity", "Assets/Scenes/FrontendAlmanac.unity", "Assets/Scenes/FrontendStore.unity", "Assets/Scenes/FrontendCustom.unity", "Assets/Scenes/FrontendAward.unity", "Assets/Scenes/Multiplayer.unity", "Assets/Scenes/WorldLighting.unity", "Assets/Scenes/PrototypeStaging.unity", "Assets/Scenes/InputDebugTools.unity"}, scenes)

    def test_written_reports_match_rebuilt_rows(self):
        edges, roots, canvas = TOOL.build_reports(TOOL.csv_read(TOOL.SOURCE))
        for name, expected in (
            ("45-scene-object-reference-edges.csv", edges),
            ("46-scene-root-dependency-summary.csv", roots),
            ("47-canvas-subtree-exact-dependency-summary.csv", canvas),
        ):
            with (ROOT / "AuditReports" / name).open(encoding="utf-8-sig", newline="") as stream:
                actual = list(csv.DictReader(stream))
            self.assertEqual(expected, actual, name)


if __name__ == "__main__":
    unittest.main()
