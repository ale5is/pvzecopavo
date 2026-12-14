#!/usr/bin/env python3
"""Guard the lifecycle-aware camera-to-map-focus integration boundary."""
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
    start = text.index(signature)
    opening = text.index("{", start)
    depth = 0
    for index in range(opening, len(text)):
        if text[index] == "{":
            depth += 1
        elif text[index] == "}":
            depth -= 1
            if depth == 0:
                return text[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class CameraMapFocusPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ports = source("Assets/Scripts/00_Core/IMapFocusPorts.cs")
        cls.camera = source("Assets/Scripts/00_Core/CameraControl.cs")
        cls.timetable = source("Assets/Scripts/01_Gameplay/World/Timetable.cs")
        cls.sky = source("Assets/Scripts/01_Gameplay/World/SkyManager.cs")

    def test_camera_notifies_ports_without_concrete_ui_or_world_dependencies(self):
        body = method_body(self.camera, "public bool GoOtherYard(")
        self.assertIn("MapFocusRegistry.NotifyMapFocused(CurrMap)", body)
        self.assertNotIn("Timetable", self.camera)
        self.assertNotIn("SkyManager", self.camera)

    def test_registry_notifies_presentation_before_world_state(self):
        body = method_body(self.ports, "public static void NotifyMapFocused(")
        self.assertLess(
            body.index("presentation?.UpdateFocusedMap(map)"),
            body.index("worldState?.OnFocusedMapChanged()"),
        )

    def test_registry_unregistration_is_identity_safe(self):
        for signature, field in (
            ("public static void UnregisterPresentation(", "presentation"),
            ("public static void UnregisterWorldState(", "worldState"),
        ):
            body = method_body(self.ports, signature)
            self.assertIn(f"ReferenceEquals({field}, candidate)", body)
            self.assertIn(f"{field} = null", body)

    def test_registry_clears_static_references_when_a_new_play_session_starts(self):
        self.assertIn(
            "RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)",
            self.ports,
        )
        reset = method_body(self.ports, "private static void ResetForSubsystemRegistration(")
        self.assertIn("presentation = null", reset)
        self.assertIn("worldState = null", reset)

    def test_timetable_registers_only_while_enabled_and_preserves_temperature_guards(self):
        self.assertIn("MonoBehaviour, IMapFocusPresentation", self.timetable)
        enable = method_body(self.timetable, "private void OnEnable(")
        disable = method_body(self.timetable, "private void OnDisable(")
        self.assertIn("MapFocusRegistry.RegisterPresentation(this)", enable)
        self.assertIn("MapFocusRegistry.UnregisterPresentation(this)", disable)
        self.assertNotIn("Instance = null", disable)
        self.assertIn("Instance = this", method_body(self.timetable, "private void Awake("))
        forwarder = method_body(self.timetable, "public void UpdateFocusedMap(")
        self.assertIn("UpdateTempt(map)", forwarder)
        update_tempt = method_body(self.timetable, "public void UpdateTempt(")
        for guard in ("tempt == null", "cameraControl == null", "tempt != cameraControl.CurrMap"):
            self.assertIn(guard, update_tempt)

    def test_sky_manager_registers_world_state_and_preserves_focus_side_effect_order(self):
        self.assertIn("IWeatherStateProvider, IMapFocusWorldState", self.sky)
        enable = method_body(self.sky, "private void OnEnable(")
        disable = method_body(self.sky, "private void OnDisable(")
        self.assertIn("MapFocusRegistry.RegisterWorldState(this)", enable)
        self.assertIn("MapFocusRegistry.UnregisterWorldState(this)", disable)
        focused = method_body(self.sky, "public void OnFocusedMapChanged(")
        self.assertLess(
            focused.index("RefreshGlobalEffects()"),
            focused.index("clickedSunNum = 0"),
        )


if __name__ == "__main__":
    unittest.main()
