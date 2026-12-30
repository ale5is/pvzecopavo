#!/usr/bin/env python3
"""Guards guest placement and object collection partial extraction."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
BASE = "Assets/Scripts/03_Multiplayer/local/"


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
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class GuestPlayerManagerGameplayPartialsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ROOT / (BASE + "GuestPlayerManager.cs")).read_text(encoding="utf-8")
        cls.placement = (ROOT / (BASE + "GuestPlayerManager.Placement.cs")).read_text(encoding="utf-8")
        cls.collection = (ROOT / (BASE + "GuestPlayerManager.Collection.cs")).read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GuestPlayerManagerGameplayPartialsMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_placement_methods_move_without_replacing_the_manager(self):
        self.assertIn("public partial class GuestPlayerManager : MonoBehaviour", self.main)
        self.assertIn("public partial class GuestPlayerManager", self.placement)
        for name in ("OnPlayerConfirm", "PlaceGuestPlant"):
            pattern = rf"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b{name}\s*\("
            self.assertIsNone(re.search(pattern, self.main), name)
            self.assertEqual(1, len(re.findall(pattern, self.placement)), name)

    def test_placement_keeps_seedbank_validation_imitater_and_belt_side_effects(self):
        place = method_body(self.placement, "private void PlaceGuestPlant(")
        confirm = method_body(self.placement, "private void OnPlayerConfirm(")
        for marker in (
            "seedBankContext.CheckPlant(", "seedBankContext.PlantConfirm(",
            "seedBankContext.RemoveDropCard(", "? card.NeedSun", ": -1",
            "card.isImitater", "? 2", "beltCardSet.Remove(",
            "player.ClearSelectedCard()", "card.CanPlace = false",
        ):
            self.assertIn(marker, place)
        self.assertIn("ConfirmRequested?.Invoke(", confirm)
        self.assertIn("PlaceGuestPlant(", confirm)

    def test_collection_keeps_nonalloc_query_dispatch_and_buffer_reset(self):
        collect = method_body(self.collection, "private void CollectObjectsForPlayer(")
        for marker in (
            "Physics.OverlapSphereNonAlloc(", "includeTriggerColliders", "collectRadius",
            "sun.CanGet", "sun.CollectSun()", "coin.OnMouseDown()",
        ):
            self.assertIn(marker, collect)
        self.assertRegex(collect, r"collectColliderBuffer\[i\]\s*=\s*null\s*;")
        self.assertIn("CollectObjectsForPlayer(", self.main)

    def test_seedbank_context_test_and_editor_migration_cover_composed_partials(self):
        seedbank_test = (ROOT / "Tools/test_guest_player_manager_seedbank_context.py").read_text(encoding="utf-8")
        self.assertIn("GuestPlayerManager.Placement.cs", seedbank_test)
        self.assertIn("GuestPlayerManagerGameplayPartialsMigration.ValidateCurrentProject()", self.runner)
        for name in ("OnPlayerConfirm", "PlaceGuestPlant", "CollectObjectsForPlayer"):
            self.assertIn(f'"{name}"', self.migration)
        self.assertIn("typeof(GuestPlayerManager).IsSubclassOf(typeof(MonoBehaviour))", self.migration)


if __name__ == "__main__":
    unittest.main()
