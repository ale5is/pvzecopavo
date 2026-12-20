#!/usr/bin/env python3
"""Protect the world-owned global-effect state contract and lifecycle."""

from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


class GlobalEffectStateRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        scripts = ROOT / "Assets/Scripts/00_Core"
        cls.contract = (scripts / "IGlobalEffectState.cs").read_text(encoding="utf-8")
        cls.updater = (scripts / "IGlobalEffectStateUpdater.cs").read_text(encoding="utf-8")
        cls.registry = (scripts / "GlobalEffectStateRegistry.cs").read_text(encoding="utf-8")
        cls.service = (scripts / "GlobalEffectStateService.cs").read_text(encoding="utf-8")
        cls.presenter = (scripts / "GobalEffManager.cs").read_text(encoding="utf-8")
        cls.view_contract = (scripts / "IGlobalEffectView.cs").read_text(encoding="utf-8")
        cls.view_adapter = (scripts / "GlobalEffectViewAdapter.cs").read_text(encoding="utf-8")
        cls.gameplay_files = [
            *Path(ROOT / "Assets/Scripts/01_Gameplay/Plants").rglob("*.cs"),
            *Path(ROOT / "Assets/Scripts/01_Gameplay/Zombies").rglob("*.cs"),
        ]
        cls.gameplay = {path: path.read_text(encoding="utf-8-sig", errors="replace") for path in cls.gameplay_files}

    def test_query_contract_is_read_only_and_exposes_an_ordered_snapshot(self):
        self.assertIn("public interface IGlobalEffectState", self.contract)
        self.assertIn("bool IsHaveThisEff(GobalEffect effect)", self.contract)
        self.assertIn("IReadOnlyList<GobalEffect> ActiveEffects", self.contract)
        self.assertIn("public interface IGlobalEffectStateUpdater", self.updater)
        self.assertIn("void RefreshFromWeather(IWeatherStateProvider weatherState)", self.updater)

    def test_registry_is_null_safe_identity_owned_and_notifies_observers(self):
        self.assertIn("public static IGlobalEffectState Current", self.registry)
        self.assertIn("public static event Action StateChanged", self.registry)
        self.assertIn("return state != null && state.IsHaveThisEff(effect)", self.registry)
        self.assertIn("ReferenceEquals(Current, state)", self.registry)
        self.assertIn("IGlobalEffectStateUpdater updater = Current as IGlobalEffectStateUpdater", self.registry)
        self.assertIn("StateChanged?.Invoke()", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)

    def test_world_owned_service_is_the_only_state_and_rule_owner(self):
        self.assertIn("MonoBehaviour, IGlobalEffectState, IGlobalEffectStateUpdater", self.service)
        self.assertIn("own active root in GameplayWorld, separate from the Managers composition root", self.service)
        self.assertIn("private List<GobalEffect> activeEffects", self.service)
        self.assertIn("return activeEffects != null && activeEffects.Contains(effect)", self.service)
        self.assertIn("GlobalEffectStateRegistry.Register(this)", self.service)
        self.assertIn("GlobalEffectStateRegistry.Unregister(this)", self.service)
        self.assertIn("private void OnDisable()", self.service)
        self.assertIn("private void OnDestroy()", self.service)
        self.assertIn("[SerializeField] private PlantManager plantManager", self.service)
        self.assertIn("[SerializeField] private ZombieManager zombieManager", self.service)
        self.assertIn("plantManager.ResetAllSpeedRate()", self.service)
        self.assertIn("zombieManager.ResetAllSpeedRate()", self.service)
        self.assertIn("temperature > 10f && temperature < 20f", self.service)
        self.assertIn("time > 660 && time < 840", self.service)
        self.assertIn("time > 1380 || time < 120", self.service)
        self.assertIn("temperature > 30f", self.service)
        self.assertNotIn("UnityEngine.UI", self.service)
        self.assertNotIn("UnityEngine.EventSystems", self.service)
        self.assertNotIn("Canvas.", self.service)
        self.assertNotIn("CameraControl.Instance", self.service)
        self.assertNotIn("MapManager.Instance", self.service)

    def test_effpanel_component_is_an_event_driven_presenter_not_a_state_owner(self):
        self.assertIn("MonoBehaviour, IGlobalEffectPresentation", self.presenter)
        self.assertIn("GlobalEffectStateRegistry.StateChanged += RefreshPresentation", self.presenter)
        self.assertIn("GlobalEffectStateRegistry.StateChanged -= RefreshPresentation", self.presenter)
        self.assertIn("IGlobalEffectState state = GlobalEffectStateRegistry.Current", self.presenter)
        self.assertIn("state.ActiveEffects", self.presenter)
        self.assertIn("GlobalEffectStateRegistry.RefreshFromWeather(weatherState)", self.presenter)
        self.assertNotIn("CurrEffects", self.presenter)
        self.assertNotIn("ResetSpeedRate", self.presenter)
        self.assertNotIn("CameraControl", self.presenter)

    def test_effpanel_icon_serialization_is_owned_by_the_same_object_view_adapter(self):
        self.assertIn("public interface IGlobalEffectView", self.view_contract)
        self.assertIn("IReadOnlyList<Image> EffImages { get; }", self.view_contract)
        self.assertIn("[SerializeField] private List<Image> effImages", self.view_adapter)
        self.assertIn("IReadOnlyList<Image> IGlobalEffectView.EffImages => effImages", self.view_adapter)
        self.assertIn("OfType<IGlobalEffectView>()", self.presenter)
        self.assertNotIn("[SerializeField]", self.presenter)

    def test_all_plant_and_zombie_queries_use_the_registry(self):
        registry_calls = sum(source.count("GlobalEffectStateRegistry.IsActive(") for source in self.gameplay.values())
        self.assertEqual(6, registry_calls)
        for path, source in self.gameplay.items():
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("GobalEffManager.Instance", source)

    def test_legacy_singleton_is_retained_only_as_a_presentation_compatibility_facade(self):
        self.assertIn("public static GobalEffManager Instance", self.presenter)
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path == ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs":
                continue
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("GobalEffManager.Instance", source)


if __name__ == "__main__":
    unittest.main()
