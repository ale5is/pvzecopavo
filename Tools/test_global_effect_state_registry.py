#!/usr/bin/env python3
"""Protect the read-only global-effect state port used by plants and zombies."""

from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


class GlobalEffectStateRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IGlobalEffectState.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/GlobalEffectStateRegistry.cs").read_text(encoding="utf-8")
        cls.manager = (ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs").read_text(encoding="utf-8")
        cls.gameplay_files = [
            *Path(ROOT / "Assets/Scripts/01_Gameplay/Plants").rglob("*.cs"),
            *Path(ROOT / "Assets/Scripts/01_Gameplay/Zombies").rglob("*.cs"),
        ]
        cls.gameplay = {path: path.read_text(encoding="utf-8-sig", errors="replace") for path in cls.gameplay_files}

    def test_query_contract_is_read_only(self):
        self.assertIn("public interface IGlobalEffectState", self.contract)
        self.assertIn("bool IsHaveThisEff(GobalEffect effect)", self.contract)

    def test_registry_provides_null_safe_query_and_identity_based_lifecycle(self):
        self.assertIn("public static IGlobalEffectState Current", self.registry)
        self.assertIn("return state != null && state.IsHaveThisEff(effect)", self.registry)
        self.assertIn("ReferenceEquals(Current, state)", self.registry)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.registry)

    def test_existing_component_owns_state_and_implements_the_port(self):
        self.assertIn("MonoBehaviour, IGlobalEffectPresentation, IGlobalEffectState", self.manager)
        self.assertIn("private List<GobalEffect> CurrEffects", self.manager)
        self.assertIn("return CurrEffects.Contains(effect)", self.manager)
        self.assertIn("GlobalEffectStateRegistry.Register(this)", self.manager)
        self.assertIn("GlobalEffectStateRegistry.Unregister(this)", self.manager)
        self.assertIn("private void OnDisable()", self.manager)
        self.assertIn("private void OnDestroy()", self.manager)

    def test_all_remaining_plant_and_zombie_queries_use_the_registry(self):
        registry_calls = sum(source.count("GlobalEffectStateRegistry.IsActive(") for source in self.gameplay.values())
        self.assertEqual(6, registry_calls)
        for path, source in self.gameplay.items():
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("GobalEffManager.Instance", source)

    def test_expected_effects_are_still_queried(self):
        combined = "\n".join(self.gameplay.values())
        for effect in ("RainCool", "SunTypeIncrease", "MoonTypeIncrease"):
            self.assertIn("GlobalEffectStateRegistry.IsActive(GobalEffect." + effect + ")", combined)

    def test_legacy_singleton_remains_only_as_component_compatibility_facade(self):
        self.assertIn("public static GobalEffManager Instance", self.manager)
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path == ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs":
                continue
            source = path.read_text(encoding="utf-8-sig", errors="replace")
            with self.subTest(path=path.relative_to(ROOT)):
                self.assertNotIn("GobalEffManager.Instance", source)

    def test_state_provider_is_not_misrepresented_as_fully_extracted(self):
        self.assertIn("CurrEffects", self.manager)
        self.assertNotIn("GlobalEffectStateService", self.manager)


if __name__ == "__main__":
    unittest.main()
