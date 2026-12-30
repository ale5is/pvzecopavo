#!/usr/bin/env python3
"""Guard the one-use SkyManager-to-PlantManager weather dependency port."""
from pathlib import Path
from skymanager_source import read_sky_manager_source
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class SkyManagerPlantWeatherEffectsPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.sky = read_sky_manager_source(ROOT)
        cls.plants = (ASSETS / "Scripts/00_Core/PlantManager.cs").read_text(encoding="utf-8")
        cls.interface = (ASSETS / "Scripts/00_Core/IPlantWeatherEffects.cs").read_text(encoding="utf-8")
        cls.registry = (ASSETS / "Scripts/00_Core/PlantWeatherEffectsRegistry.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/SkyManagerPlantWeatherEffectsPortMigration.cs").read_text(encoding="utf-8")
        cls.managers_migration = (ASSETS / "Editor/ManagersGameplayWorldMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_weather_update_is_consumed_through_a_narrow_runtime_capability(self):
        self.assertIn("public interface IPlantWeatherEffects", self.interface)
        self.assertIn("void AllCheckWeather();", self.interface)
        self.assertIn("MonoBehaviour, IPlantWeatherEffects", self.plants)
        self.assertIn("PlantWeatherEffectsRegistry.Register(this)", self.plants)
        self.assertIn("PlantWeatherEffectsRegistry.Unregister(this)", self.plants)
        self.assertIn("private void OnEnable()", self.plants)
        self.assertIn("private void OnDisable()", self.plants)
        self.assertIn("IPlantWeatherEffects PlantWeatherEffects => PlantWeatherEffectsRegistry.Current", self.sky)
        self.assertIn("PlantWeatherEffects?.AllCheckWeather();", self.sky)
        self.assertNotIn("PlantManager plantManager", self.sky)

    def test_registry_enforces_single_owner_and_resets_between_play_sessions(self):
        self.assertIn("ReferenceEquals(Current, provider)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)
        self.assertIn("Current = null", self.registry)
        self.assertIn("ValidateRegistryLifecycle()", self.migration)

    def test_only_sky_manager_binding_is_removed_from_scene(self):
        sky = re.search(r"(?ms)^--- !u!114 &5456\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(sky)
        self.assertIn("guid: 9cc84f2eaa7700f6eabf17343878d242", sky.group(0))
        self.assertIn("m_GameObject: {fileID: 6000000005}", sky.group(0))
        self.assertNotRegex(sky.group(0), r"(?m)^  plantManager:")
        service = re.search(r"(?ms)^--- !u!114 &\d+\n(?:(?!^--- !u!).)*guid: 08b56b4999cf41fab7d9a445cb7c8209.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(service)
        self.assertIn("plantManager: {fileID: 5452}", service.group(0))
        self.assertIn("zombieManager: {fileID: 5453}", service.group(0))
        self.assertIn("SkyManagerPlantWeatherEffectsPortMigration.ValidateCurrentProject()", self.runner)
        self.assertNotIn('RequireSameRootReference(sky, "plantManager", plants)', self.managers_migration)


if __name__ == "__main__":
    unittest.main()
