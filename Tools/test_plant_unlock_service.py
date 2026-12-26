#!/usr/bin/env python3
"""Guards extraction of plant-unlock eligibility and list mutation from GameManager."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class PlantUnlockServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = (ASSETS / "Scripts/00_Core/PlantUnlockService.cs").read_text(encoding="utf-8")
        cls.manager = (
            (ASSETS / "Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Progress.cs").read_text(encoding="utf-8")
        )
        cls.editor = (ASSETS / "Editor/PlantUnlockServiceMigration.cs").read_text(encoding="utf-8")

    def test_game_manager_keeps_presentation_persistence_and_achievement_facade(self):
        body = self.manager.split("public void AddNewPlant(", 1)[1].split("public LvSave GetLvSave(", 1)[0]
        self.assertIn("PlantUnlockService.TryUnlock(LocalPlayerSave, plantType)", body)
        self.assertIn("ChooserPresentation.UnlockPlantCard(plantType)", body)
        self.assertIn("SaveUserInfo()", body)
        self.assertIn("result.UnlockedCount >= 49", body)
        self.assertIn("Acvname.Plant49", body)
        self.assertNotIn("UnlockedPlants.Add(", body)

    def test_service_preserves_forbidden_types_duplicate_suppression_and_count(self):
        for plant in ("Nope", "MoonTombStone", "RepeaterReverse", "ExplodeNut", "HugeNut"):
            self.assertIn(f"PlantType.{plant}", self.service)
        self.assertIn("save.UnlockedPlants.Contains(plantType)", self.service)
        self.assertIn("save.UnlockedPlants.Add(plantType)", self.service)
        self.assertIn("save.UnlockedPlants.Count", self.service)

    def test_editor_validator_checks_49_threshold_and_missing_profile(self):
        self.assertIn("thresholdSave.UnlockedPlants.Count != 49", self.editor)
        self.assertIn("PlantUnlockService.TryUnlock(null, PlantType.PeaShooter)", self.editor)
        self.assertIn("PlantUnlockServiceMigration.ValidateCurrentProject()", (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
