#!/usr/bin/env python3
"""Protect the SkyManager global-effect and PvP resolver ports."""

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

    def test_sky_manager_uses_ports_not_concrete_component_types(self):
        self.assertIn("MonoBehaviour globalEffectPresentationComponent", self.sky)
        self.assertIn("MonoBehaviour pvpTeamResolverComponent", self.sky)
        self.assertIn("IGlobalEffectPresentation GlobalEffects", self.sky)
        self.assertIn("IPvpTeamResolver PvpTeams", self.sky)
        self.assertNotIn("GobalEffManager", self.sky.replace("FormerlySerializedAs(\"gobalEffManager\")", ""))
        self.assertNotIn("PvPSelector", self.sky.replace("FormerlySerializedAs(\"pvpSelector\")", ""))

    def test_formerly_serialized_names_preserve_existing_inspector_bindings(self):
        self.assertIn("FormerlySerializedAs(\"gobalEffManager\")", self.sky)
        self.assertIn("FormerlySerializedAs(\"pvpSelector\")", self.sky)
        component = component_block(self.scene, 5456)
        self.assertIn("globalEffectPresentationComponent: {fileID: 5086}", component)
        self.assertIn("pvpTeamResolverComponent: {fileID: 6292}", component)
        self.assertNotRegex(component, r"(?m)^  (?:gobalEffManager|pvpSelector):")

    def test_global_effect_component_consumes_weather_contract_without_sky_singleton(self):
        self.assertIn("MonoBehaviour, IGlobalEffectPresentation", self.effects)
        self.assertIn("RefreshEffect(IWeatherStateProvider weatherState)", self.effects)
        self.assertIn("weatherState.RainScale", self.effects)
        self.assertIn("weatherState.SnowScale", self.effects)
        self.assertIn("weatherState.Time", self.effects)
        self.assertNotIn("SkyManager.Instance", self.effects)
        self.assertIn("void RefreshEffect(IWeatherStateProvider weatherState)", self.effects_port)

    def test_pvp_selector_implements_team_resolver_contract(self):
        self.assertIn("MonoBehaviour, IPvpTeamResolver", self.pvp)
        self.assertIn("bool IsSameTeam(string PlayerName)", self.pvp)
        self.assertIn("bool IsSameTeam(string PlayerName, string Name2)", self.pvp)
        self.assertIn("bool IsSameTeam(string playerName)", self.pvp_port)
        self.assertIn("bool IsSameTeam(string playerName, string otherPlayerName)", self.pvp_port)

    def test_sky_manager_delegates_effect_refresh_and_authoritative_team_checks(self):
        self.assertIn("GlobalEffects?.RefreshEffect(this)", self.sky)
        self.assertIn("PvpTeams.IsSameTeam(", self.sky)
        self.assertIn("PvpTeams == null", self.sky)
        self.assertIn("SkyManager.Instance.RefreshGlobalEffects()", self.camera)
        self.assertNotIn("GobalEffManager.Instance.RefreshEffect", self.camera)

    def test_migration_map_preserves_exact_component_global_ids(self):
        self.assertEqual(2, len(self.mapping))
        rows = {row["former_field"]: row for row in self.mapping}
        self.assertTrue(rows["gobalEffManager"]["source_global_object_id"].endswith("-5456-0"))
        self.assertTrue(rows["gobalEffManager"]["previous_target_global_object_id"].endswith("-5086-0"))
        self.assertTrue(rows["pvpSelector"]["source_global_object_id"].endswith("-5456-0"))
        self.assertTrue(rows["pvpSelector"]["previous_target_global_object_id"].endswith("-6292-0"))
        self.assertIn("GlobalObjectId", self.summary)

    def test_all_sky_manager_gameplay_port_scene_bindings_are_in_report(self):
        with (ROOT / "AuditReports/55-sky-manager-gameplay-port-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            report = list(csv.DictReader(stream))
        self.assertEqual(2, len(report))
        self.assertEqual({"globalEffectPresentationComponent", "pvpTeamResolverComponent"}, {row["property_path"] for row in report})
        self.assertEqual({"IGlobalEffectPresentation", "IPvpTeamResolver"}, {row["port_contract"] for row in report})


if __name__ == "__main__":
    unittest.main()
