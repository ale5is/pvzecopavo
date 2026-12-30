#!/usr/bin/env python3
"""Guard the lifecycle-aware camera-to-map-focus integration boundary."""
from pathlib import Path
from skymanager_source import read_sky_manager_source
import unittest


ROOT = Path(__file__).resolve().parents[1]


def source(relative):
    if relative == "Assets/Scripts/01_Gameplay/World/SkyManager.cs":
        return read_sky_manager_source(ROOT)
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
        cls.map_base = source("Assets/Scripts/01_Gameplay/World/MapBase.cs")
        cls.lv_manager = (
            source("Assets/Scripts/01_Gameplay/World/LVManager.cs")
            + source("Assets/Scripts/01_Gameplay/World/LVManager.Startup.cs")
        )
        cls.editor_runner = source("Assets/Editor/ProjectAuditRunner.cs")
        cls.editor_migration = source("Assets/Editor/MapFocusRegistryMigration.cs")

    def test_camera_notifies_ports_without_concrete_ui_or_world_dependencies(self):
        body = method_body(self.camera, "public bool GoOtherYard(")
        self.assertIn("MapFocusRegistry.NotifyMapFocused(CurrMap)", body)
        self.assertNotIn("Timetable", self.camera)
        self.assertNotIn("SkyManager", self.camera)

    def test_registry_notifies_presentation_before_world_state(self):
        body = method_body(self.ports, "public static void NotifyMapFocused(")
        self.assertLess(body.index("FocusedMap = map"), body.index("presentation?.UpdateFocusedMap(map)"))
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
        self.assertIn("FocusedMap = null", reset)

    def test_camera_current_map_property_updates_the_registry_without_serialized_ownership(self):
        prop = self.camera[self.camera.index("public MapBase CurrMap"):self.camera.index("private Coroutine ShakeCoroutine")]
        self.assertIn("MapFocusRegistry.SetFocusedMap(value)", prop)
        self.assertNotIn("public MapBase CurrMap;", self.camera)

    def test_temperature_changes_only_refresh_the_focused_map_presentation(self):
        body = method_body(self.ports, "public static void NotifyTemperatureChanged(")
        self.assertIn("ReferenceEquals(FocusedMap, map)", body)
        self.assertIn("presentation?.UpdateFocusedMap(map)", body)
        self.assertIn("MapFocusRegistry.NotifyTemperatureChanged(this)", method_body(self.map_base, "private set"))
        self.assertNotIn("Timetable", self.map_base)

    def test_timetable_and_sky_manager_no_longer_depend_on_camera_control(self):
        self.assertNotIn("CameraControl", self.timetable)
        update_tempt = method_body(self.timetable, "public void UpdateTempt(")
        self.assertIn("tempt != MapFocusRegistry.FocusedMap", update_tempt)
        self.assertNotIn("CameraControl", self.sky)
        temperature = method_body(self.sky, "public bool TryGetCurrentTemperature(")
        self.assertIn("MapFocusRegistry.FocusedMap", temperature)

    def test_level_start_refreshes_presentation_after_its_activation_state_is_applied(self):
        body = method_body(self.lv_manager, "private bool TryFinalizeLevelStart(")
        activate = body.index("Timetable.Instance.gameObject.SetActive(")
        refresh = body.index("MapFocusRegistry.RefreshFocusedMapPresentation()")
        self.assertLess(activate, refresh)

    def test_unity_editor_audit_executes_real_prefab_map_focus_routing_validation(self):
        self.assertIn("MapFocusRegistryMigration.ValidateCurrentProject()", self.editor_runner)
        for expected in (
            'Assets/GameObject/FrontYard.prefab',
            'Assets/GameObject/BackYard.prefab',
            'MapFocusRegistry.NotifyTemperatureChanged(backMap)',
            'MapFocusRegistry.NotifyTemperatureChanged(frontMap)',
            'MapFocusRegistry.NotifyMapFocused(backMap)',
            'MapFocusRegistry.RefreshFocusedMapPresentation()',
            'events[0] != "presentation"',
            'events[1] != "world"',
        ):
            with self.subTest(expected=expected):
                self.assertIn(expected, self.editor_migration)

    def test_map_focus_scene_bindings_no_longer_serialize_concrete_camera_or_timetable_links(self):
        camera_scene = source("Assets/Scenes/CameraPresentation.unity")
        ui_scene = source("Assets/Scenes/GameplayUI.unity")
        camera_component = camera_scene[camera_scene.index("--- !u!114 &5182"):camera_scene.index("--- !u!114 &5183")]
        self.assertNotIn("  CurrMap:", camera_component)
        timetable_component = ui_scene[ui_scene.index("--- !u!114 &6193"):ui_scene.index("--- !u!114 &6194")]
        self.assertNotIn("  cameraControl:", timetable_component)
        weather_adapter = ui_scene[ui_scene.index("--- !u!114 &196579829"):ui_scene.index("--- !u!114 &196579830")]
        self.assertIn("  timetable: {fileID: 6193}", weather_adapter)
        for prefab in ("BackYard", "CustomYard", "FrontSwamp", "FrontYard", "Roof"):
            self.assertNotIn("  timetable: {fileID: 0}", source(f"Assets/GameObject/{prefab}.prefab"))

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
        for guard in ("tempt == null", "tempt != MapFocusRegistry.FocusedMap"):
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
