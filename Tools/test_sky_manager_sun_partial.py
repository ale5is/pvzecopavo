#!/usr/bin/env python3
"""Guards the physical split of SkyManager's sun lifecycle methods."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class SkyManagerSunPartialTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.suns = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.Suns.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/SkyManagerSunPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_single_mono_behaviour_retains_serialized_and_runtime_state(self):
        self.assertIn("public partial class SkyManager : MonoBehaviour, IWeatherStateProvider, IMapFocusWorldState", self.main)
        self.assertIn("private readonly List<Sun> sunList = new List<Sun>();", self.main)
        self.assertIn("private int onlineSunId;", self.main)
        self.assertNotIn(": MonoBehaviour", self.suns)

    def test_all_seven_sun_lifecycle_methods_are_in_partial(self):
        for signature in (
            "public void RemoveSun(Sun sun)", "public Sun GetARandomSun(",
            "public void CollectAllSun()", "public void OnlineCollectSun(",
            "public void ClientSpawnSun(", "public void CreateSkySun(",
            "public void CreatePlantSun(",
        ):
            self.assertIn(signature, self.suns)
            self.assertNotIn(signature, self.main)

    def test_editor_migration_checks_reflection_and_component_identity(self):
        self.assertIn("typeof(SkyManager).GetMethod", self.migration)
        self.assertIn("SkyManagerSunPartialMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
