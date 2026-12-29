from pathlib import Path
import unittest
from online_network_server_source import read_online_network_server_source


ROOT = Path(__file__).resolve().parents[1]


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening + 1:index]
    raise AssertionError(f"Unclosed method body: {signature}")


class NetworkMessageBoundaryValidationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = read_online_network_server_source(ROOT)

    def test_all_preview_dispatchers_reject_non_finite_grid_positions(self):
        body = method_body(self.server, "private void ProcessGameMessage(")
        for dto in ("PlantPreview", "ShovelPreview", "ZombiePreview"):
            marker = f"JsonUtility.FromJson<{dto}>(msg)"
            self.assertIn(marker, body)
        self.assertGreaterEqual(body.count("preview != null && IsFinitePosition(preview.GridPos)"), 3)

    def test_player_map_rejects_non_finite_position_before_roster_mutation(self):
        body = method_body(self.server, "private void ChangeMap(\n        PlayerMap map,")
        guard = body.index("!IsFinitePosition(map.Pos)")
        mutation = body.index("map.PlayerName = player.Name")
        self.assertLess(guard, mutation)

    def test_shared_finite_position_guard_rejects_nan_and_infinity(self):
        body = method_body(self.server, "private static bool IsFinitePosition(")
        self.assertIn("float.IsNaN", body)
        self.assertIn("float.IsInfinity", body)


if __name__ == "__main__":
    unittest.main()
