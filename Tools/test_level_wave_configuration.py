import re
import unittest
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[1]
LV_SOURCE = REPO_ROOT / "Assets" / "Scripts" / "01_Gameplay" / "World" / "LV.cs"
LV_PARTIAL_SOURCES = sorted(
    (REPO_ROOT / "Assets" / "Scripts" / "01_Gameplay" / "World").glob("LVLevels_*.cs")
)
LV_METHOD = re.compile(
    r"(?m)^\s*private\s+void\s+(LV\w+)\s*\([^)]*\)\s*\{"
)
WEIGHTS_ASSIGNMENT = re.compile(
    r"\bWeights\s*=\s*new\s+List\s*<\s*List\s*<\s*int\s*>\s*>\s*\{"
)
WEIGHT_ROW = re.compile(
    r"new\s+List\s*<\s*int\s*>\s*\{([^}]*)\}"
)
BIG_WAVE_ASSIGNMENT = re.compile(
    r"\bBigWaveNum\s*=\s*new\s+List\s*<\s*int\s*>\s*\{([^}]*)\}"
)
SPECIAL_MODE = re.compile(
    r"\bCurrLVType\s*=\s*LVType\.(?:PvP|IZombie|VaseBreaker)\b"
)


def extract_initializer(source: str, opening_brace: int) -> str:
    depth = 0
    for index in range(opening_brace, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening_brace : index + 1]
    raise AssertionError("Unterminated C# collection initializer")


def load_level_methods():
    methods = []
    for source_path in [LV_SOURCE, *LV_PARTIAL_SOURCES]:
        source = source_path.read_text(encoding="utf-8-sig")
        for match in LV_METHOD.finditer(source):
            opening_brace = match.end() - 1
            body = extract_initializer(source, opening_brace)
            methods.append((match.group(1), body))
    return methods


class LevelWaveConfigurationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.methods = load_level_methods()

    def test_normal_levels_have_wave_weights_and_big_wave_markers(self):
        normal = []
        special = []
        for name, body in self.methods:
            has_weights = WEIGHTS_ASSIGNMENT.search(body) is not None
            has_big_waves = BIG_WAVE_ASSIGNMENT.search(body) is not None
            is_special = SPECIAL_MODE.search(body) is not None

            if has_weights:
                normal.append(name)
                self.assertTrue(
                    has_big_waves,
                    f"{name} defines normal wave weights without BigWaveNum",
                )
                self.assertFalse(
                    is_special,
                    f"{name} mixes the normal wave scheduler with a special LVType",
                )
            else:
                special.append(name)
                self.assertTrue(
                    is_special,
                    f"{name} omits normal wave weights but is not a PvP/IZombie/VaseBreaker mode",
                )
                self.assertFalse(
                    has_big_waves,
                    f"{name} defines BigWaveNum without normal wave weights",
                )

        self.assertEqual(len(self.methods), 130)
        self.assertEqual(len(normal), 119)
        self.assertEqual(
            set(special),
            {
                "LVPvP",
                "LV12001",
                "LV12002",
                "LV12003",
                "LV12004",
                "LV12005",
                "LV12006",
                "LV12007",
                "LV12008",
                "LV12009",
                "LV12010",
            },
        )

    def test_big_wave_markers_are_ordered_unique_and_reachable(self):
        for name, body in self.methods:
            weights_assignments = list(WEIGHTS_ASSIGNMENT.finditer(body))
            if not weights_assignments:
                continue

            first_map_wave_counts = []
            for assignment in weights_assignments:
                opening_brace = body.find("{", assignment.start())
                initializer = extract_initializer(body, opening_brace)
                rows = [
                    [int(value) for value in re.findall(r"\b\d+\b", row)]
                    for row in WEIGHT_ROW.findall(initializer)
                ]
                self.assertGreater(len(rows), 0, f"{name} has an empty Weights initializer")
                self.assertGreater(len(rows[0]), 0, f"{name} has an empty first-map wave row")
                first_map_wave_counts.append(len(rows[0]))

            final_big_wave_indices = []
            for match in BIG_WAVE_ASSIGNMENT.finditer(body):
                markers = [int(value) for value in re.findall(r"\b\d+\b", match.group(1))]
                self.assertGreater(len(markers), 0, f"{name} has an empty BigWaveNum list")
                self.assertEqual(
                    markers,
                    sorted(set(markers)),
                    f"{name} BigWaveNum markers must be sorted and unique",
                )
                self.assertLess(
                    max(markers),
                    max(first_map_wave_counts),
                    f"{name} has a BigWaveNum marker beyond every configured difficulty wave count",
                )
                final_big_wave_indices.append(markers[-1])

            # LVManager.NextWave indexes BigWaveNum without a bounds guard.
            # Every difficulty's last configured wave must therefore be a big
            # wave; otherwise the following NextWave call indexes past the list.
            for wave_count in set(first_map_wave_counts):
                self.assertIn(
                    wave_count - 1,
                    final_big_wave_indices,
                    f"{name} wave-count {wave_count} does not end on a configured big wave; the next wave would exhaust BigWaveNum",
                )

    def test_later_map_rows_never_end_before_the_primary_wave_row(self):
        trailing_rows = {}
        for name, body in self.methods:
            for assignment in WEIGHTS_ASSIGNMENT.finditer(body):
                opening_brace = body.find("{", assignment.start())
                initializer = extract_initializer(body, opening_brace)
                rows = [
                    [int(value) for value in re.findall(r"\b\d+\b", row)]
                    for row in WEIGHT_ROW.findall(initializer)
                ]
                self.assertGreater(len(rows), 0, f"{name} has no map weight rows")
                primary_wave_count = len(rows[0])
                row_lengths = tuple(len(row) for row in rows)
                for map_index, row in enumerate(rows[1:], start=1):
                    self.assertGreaterEqual(
                        len(row),
                        primary_wave_count,
                        f"{name} map {map_index} has {len(row)} waves, but LVManager indexes it through the first map's {primary_wave_count}-wave schedule",
                    )
                if any(length > primary_wave_count for length in row_lengths[1:]):
                    trailing_rows.setdefault(name, []).append(row_lengths)

        # LVManager.CurrLVWave uses Weights[0].Count as the global wave count.
        # These two authored levels therefore carry trailing map weights that
        # are currently unreachable; keep them explicit until their design is
        # reconciled rather than silently truncating balance data.
        self.assertEqual(
            trailing_rows,
            {
                "LV10046": [(11, 12), (11, 12)],
                "LV10049": [(13, 14, 14)],
            },
        )


if __name__ == "__main__":
    unittest.main()
