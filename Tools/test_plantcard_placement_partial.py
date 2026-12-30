"""Guards PlantCard's placement facade and host/client placement paths."""
import hashlib
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
UI = ROOT / "Assets/Scripts/05_UI"
SIGNATURES = (
    "private bool CanPlacePlant(PlantBase target, Grid grid, int needSun, string playerName)",
    "private bool ConfirmPlant(PlantBase target, Grid grid, int needSun, int spCode, string playerName)",
    "private bool CanPlaceZombie(ZombieType type, Grid grid, int needMoon, string playerName)",
    "private bool ConfirmZombie(ZombieType type, ZombieBase target, Grid grid,",
    "private void GoCancelPlant()",
    "private void ClearInGrid()",
    "private void planting(Grid grid)",
    "private void Zombieing(Grid grid)",
    "private void PlantOver()",
    "public void CancelPlace()",
)
BODY_HASHES = (
    "7b4f4fa9a398ae0c2ca96cf793332b8a45769b1a39b31bec5088287c90b04a80",
    "2f1cede83ebad9c0cfd2116e31afaeb819416ca65619055bbf4dcc42cee6653a",
    "3f4aa3bc5ba75126654df40282c1f875bf0af6d64abbd64c816fcc9138a50f9c",
    "986c86bebef48419cbcc730be99d6129d5ab6e8dde2f13fdfd27b2706416d08a",
    "ef09133ed66072a760b5d8b83c4a8909354d83dbfd200c3ba56a07148d8eae46",
    "13c3ca978c44f3818a7fcc36de7c0fe67932234925f530528787fb90791318f6",
    "e182f8aec0030aa01c989c60b40605e9b4d77fb69800ac5f298272b7fbde6959",
    "e3665c91e3e415ae25888d9fe4c68aa60b538cfccc7717dd0a1aad59484f202b",
    "37a77206865304299225144595c98e53e71b373269fbf702a514da933767e442",
    "94dbf63f681d626996c4edeab42aad87bd4c49420ee3e8f153f94f85443f5993",
)


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    state = "code"
    escaped = False
    index = opening
    while index < len(source):
        char = source[index]
        next_char = source[index + 1] if index + 1 < len(source) else ""
        if state == "code":
            if char == '"':
                state = "string"
            elif char == "'":
                state = "char"
            elif char == "/" and next_char == "/":
                state = "line_comment"
                index += 1
            elif char == "/" and next_char == "*":
                state = "block_comment"
                index += 1
            elif char == "{":
                depth += 1
            elif char == "}":
                depth -= 1
                if depth == 0:
                    return "".join(source[opening:index + 1].split())
        elif state == "string":
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == '"':
                state = "code"
        elif state == "char":
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == "'":
                state = "code"
        elif state == "line_comment":
            if char == "\n":
                state = "code"
        elif state == "block_comment" and char == "*" and next_char == "/":
            state = "code"
            index += 1
        index += 1
    raise AssertionError(f"Unclosed method: {signature}")


class PlantCardPlacementPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (UI / "PlantCard.cs").read_text(encoding="utf-8")
        cls.partial = (UI / "PlantCard.Placement.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/PlantCardPlacementPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_placement_methods_moved_without_changing_their_bodies(self):
        self.assertIn("public partial class PlantCard : MonoBehaviour", self.main)
        self.assertIn("public partial class PlantCard", self.partial)
        for signature, expected_hash in zip(SIGNATURES, BODY_HASHES):
            self.assertNotIn(signature, self.main)
            self.assertIn(signature, self.partial)
            self.assertEqual(expected_hash, hashlib.sha256(method_body(self.partial, signature).encode()).hexdigest())

    def test_editor_migration_preserves_placement_services_and_network_calls(self):
        self.assertIn("PlantCardPlacementPartialMigration.ValidateCurrentProject()", self.runner)
        for marker in (
            "PlantPlacementService.CanPlacePlant(", "PlantPlacementService.TryPlacePlant(",
            "ZombiePlacementService.CanPlaceZombie(", "ZombiePlacementService.TryPlaceZombie(",
            "OnlineNetworkClient.Instance.ApplyPlacePlant(", "OnlineNetworkClient.Instance.ApplyPlaceZombie(",
            "OnlineNetworkServer.Instance.SendHostCD(", "IDropCardLifecycleItem.CancelDropPlacement() => CancelPlace()",
        ):
            self.assertIn(marker, self.migration if marker.startswith("IDrop") else self.partial if "Instance." in marker or "PlacementService." in marker else self.main)


if __name__ == "__main__":
    unittest.main()
