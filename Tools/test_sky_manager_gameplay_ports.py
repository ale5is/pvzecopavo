#!/usr/bin/env python3
"""Protect the Canvas-owned adapter between SkyManager and gameplay presenters."""

import csv
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]


def component_block(scene, file_id):
    match = re.search(r"(?m)^--- !u!\d+ &" + str(file_id) + r"\n.*?(?=^--- !u!|\Z)", scene, re.S)
    if match is None:
        raise AssertionError("scene component fileID not found: " + str(file_id))
    return match.group(0)


class SkyManagerGameplayPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.sky = (ROOT / "Assets/Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs").read_text(encoding="utf-8")
        cls.effects = (ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs").read_text(encoding="utf-8")
        cls.pvp = (ROOT / "Assets/Scripts/03_Multiplayer/PvPSelector.cs").read_text(encoding="utf-8")
        cls.weather_provider = (ROOT / "Assets/Scripts/00_Core/IWeatherStateProvider.cs").read_text(encoding="utf-8")
        cls.effects_port = (ROOT / "Assets/Scripts/00_Core/IGlobalEffectPresentation.cs").read_text(encoding="utf-8")
        cls.pvp_port = (ROOT / "Assets/Scripts/00_Core/IPvpTeamResolver.cs").read_text(encoding="utf-8")
        cls.camera = (ROOT / "Assets/Scripts/00_Core/CameraControl.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")
        cls.summary = (ROOT / "AuditReports/UnityEditor/SkyManagerGameplayPorts-migration-summary.md").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/UnityEditor/SkyManagerGameplayPorts-migration-map.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.mapping = list(csv.DictReader(stream))

    def test_sky_manager_consumes_one_canvas_adapter_through_two_ports(self):
        self.assertIn("MonoBehaviour gameplayPortsComponent", self.sky)
        self.assertIn("IGlobalEffectPresentation GlobalEffects => gameplayPortsComponent as IGlobalEffectPresentation", self.sky)
        self.assertIn("IPvpTeamResolver PvpTeams => gameplayPortsComponent as IPvpTeamResolver", self.sky)
        self.assertNotIn("GobalEffManager", self.sky)
        self.assertNotIn("PvPSelector", self.sky)
        self.assertIn("PvpTeams == null || !PvpTeams.IsReady", self.sky)

    def test_canvas_adapter_owns_the_two_existing_concrete_targets(self):
        self.assertIn("IGlobalEffectPresentation", self.adapter)
        self.assertIn("IPvpTeamResolver", self.adapter)
        self.assertIn("[SerializeField] private GobalEffManager globalEffectManager", self.adapter)
        self.assertIn("[SerializeField] private PvPSelector pvpSelector", self.adapter)
        self.assertIn("public bool IsReady => pvpSelector != null", self.adapter)
        self.assertIn("globalEffectManager?.RefreshEffect(weatherState)", self.adapter)

    def test_global_effect_component_consumes_weather_contract_without_sky_singleton(self):
        self.assertIn("MonoBehaviour, IGlobalEffectPresentation, IGlobalEffectState", self.effects)
        self.assertIn("RefreshEffect(IWeatherStateProvider weatherState)", self.effects)
        self.assertIn("weatherState.RainScale", self.effects)
        self.assertIn("weatherState.SnowScale", self.effects)
        self.assertIn("weatherState.Time", self.effects)
        self.assertNotIn("SkyManager.Instance", self.effects)
        self.assertIn("void RefreshEffect(IWeatherStateProvider weatherState)", self.effects_port)
        self.assertIn("int Time { get; }", self.weather_provider)

    def test_pvp_selector_methods_are_delegated_by_the_adapter(self):
        self.assertIn("bool IsReady { get; }", self.pvp_port)
        self.assertIn("bool IsSameTeam(string playerName)", self.pvp_port)
        self.assertIn("bool IsSameTeam(string playerName, string otherPlayerName)", self.pvp_port)
        self.assertIn("bool IsSameTeam(string PlayerName)", self.pvp)
        self.assertIn("bool IsSameTeam(string PlayerName, string Name2)", self.pvp)
        self.assertIn("return pvpSelector != null && pvpSelector.IsSameTeam(playerName)", self.adapter)

    def test_camera_and_sky_manager_route_effect_refresh_through_port(self):
        self.assertIn("GlobalEffects?.RefreshEffect(this)", self.sky)
        self.assertIn("SkyManager.Instance.RefreshGlobalEffects()", self.camera)
        self.assertNotIn("GobalEffManager.Instance.RefreshEffect", self.camera)

    def test_scene_uses_adapter_and_preserves_all_component_ids(self):
        sky = component_block(self.scene, 5456)
        canvas = component_block(self.scene, 914)
        adapter = component_block(self.scene, 196579830)
        self.assertIn("gameplayPortsComponent: {fileID: 196579830}", sky)
        self.assertIn("m_GameObject: {fileID: 914}", adapter)
        self.assertIn("globalEffectManager: {fileID: 5086}", adapter)
        self.assertIn("pvpSelector: {fileID: 6292}", adapter)
        self.assertIn("- component: {fileID: 196579830}", canvas)

    def test_migration_map_and_exact_binding_report_record_adapter_ownership(self):
        self.assertEqual(2, len(self.mapping))
        rows = {row["former_field"]: row for row in self.mapping}
        for field, target_id, new_field in (
            ("gobalEffManager", "5086", "globalEffectManager"),
            ("pvpSelector", "6292", "pvpSelector"),
        ):
            self.assertTrue(rows[field]["source_global_object_id"].endswith("-5456-0"))
            self.assertTrue(rows[field]["previous_target_global_object_id"].endswith("-" + target_id + "-0"))
            self.assertTrue(rows[field]["new_owner_global_object_id"].endswith("-196579830-0"))
            self.assertEqual("Canvas", rows[field]["new_owner"])
            self.assertEqual(new_field, rows[field]["new_field"])
        self.assertIn("adapter identity", self.summary)

        with (ROOT / "AuditReports/55-sky-manager-gameplay-port-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            report = list(csv.DictReader(stream))
        self.assertEqual(3, len(report))
        self.assertEqual(
            {"gameplayPortsComponent", "globalEffectManager", "pvpSelector"},
            {row["property_path"] for row in report},
        )


if __name__ == "__main__":
    unittest.main()
