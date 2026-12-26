#!/usr/bin/env python3
"""Protect the remaining SkyManager-to-PvP port after effect-state extraction."""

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
        cls.sky += "\n" + (ROOT / "Assets/Scripts/01_Gameplay/World/SkyManager.Suns.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs").read_text(encoding="utf-8")
        cls.effects = (ROOT / "Assets/Scripts/00_Core/GobalEffManager.cs").read_text(encoding="utf-8")
        cls.state_service = (ROOT / "Assets/Scripts/00_Core/GlobalEffectStateService.cs").read_text(encoding="utf-8")
        cls.pvp = (ROOT / "Assets/Scripts/03_Multiplayer/PvPSelector.cs").read_text(encoding="utf-8")
        cls.weather_provider = (ROOT / "Assets/Scripts/00_Core/IWeatherStateProvider.cs").read_text(encoding="utf-8")
        cls.effects_port = (ROOT / "Assets/Scripts/00_Core/IGlobalEffectPresentation.cs").read_text(encoding="utf-8")
        cls.pvp_port = (ROOT / "Assets/Scripts/00_Core/IPvpTeamResolver.cs").read_text(encoding="utf-8")
        cls.network_port = (ROOT / "Assets/Scripts/00_Core/ISkyManagerNetworkCommands.cs").read_text(encoding="utf-8")
        cls.spectator_port = (ROOT / "Assets/Scripts/00_Core/ISkySpectatorState.cs").read_text(encoding="utf-8")
        cls.network_server = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs").read_text(encoding="utf-8")
        cls.spectator_list = (ROOT / "Assets/Scripts/03_Multiplayer/SpectatorList.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/SkyManagerGameplayPortsMigration.cs").read_text(encoding="utf-8")
        cls.camera = (ROOT / "Assets/Scripts/00_Core/CameraControl.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.managers_scene = (ROOT / "Assets/Scenes/GameplayWorld.unity").read_text(encoding="utf-8")
        cls.multiplayer_scene = (ROOT / "Assets/Scenes/Multiplayer.unity").read_text(encoding="utf-8")
        cls.summary = (ROOT / "AuditReports/UnityEditor/GlobalEffectStateService-migration-summary.md").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/55-sky-manager-gameplay-port-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.report = list(csv.DictReader(stream))

    def test_sky_manager_uses_canvas_only_for_the_pvp_resolver(self):
        self.assertIn("IPvpTeamResolver PvpTeams => SkyManagerGameplayPortsRegistry.Current", self.sky)
        self.assertNotIn("gameplayPortsComponent", self.sky)
        self.assertNotIn("IGlobalEffectPresentation", self.sky)
        self.assertNotIn("GobalEffManager", self.sky)
        self.assertNotIn("PvPSelector", self.sky)
        self.assertIn("PvpTeams == null || !PvpTeams.IsReady", self.sky)
        self.assertIn("GlobalEffectStateRegistry.RefreshFromWeather(this)", self.sky)
        self.assertIn("ISkyManagerNetworkCommands NetworkCommands => OnlineNetworkServer.Instance", self.sky)
        self.assertNotIn("networkCommandsComponent", self.sky)
        self.assertNotRegex(self.sky, r"\bsocketServer\s*(?:\.|!=|==)")
        self.assertIn("private ISkySpectatorState SpectatorState => SpectatorList.Instance", self.sky)
        self.assertIn("SpectatorList", self.sky)
        self.assertNotIn("spectatorStateComponent", self.sky)
        self.assertIn("IPlantWeatherEffects PlantWeatherEffects => PlantWeatherEffectsRegistry.Current", self.sky)
        self.assertNotIn("[SerializeField] private PlantManager plantManager", self.sky)

    def test_network_commands_port_preserves_the_server_command_contract(self):
        self.assertIn("public interface ISkyManagerNetworkCommands", self.network_port)
        self.assertIn("NetworkBehaviour, ISkyManagerNetworkCommands", self.network_server)
        for signature in (
            "SpawnLightning(LightingSpawn spawn)",
            "SpawnSun(SunSpawn spawn)",
            "SendWeatherCmd(WeatherChange command)",
            "SendTimeCmd(TimeCmd command)",
        ):
            self.assertIn(signature, self.network_port)
        self.assertIn("NetworkCommands?.SpawnLightning(", self.sky)
        self.assertIn("NetworkCommands.SpawnSun(", self.sky)
        self.assertIn("NetworkCommands.SendWeatherCmd(", self.sky)
        self.assertIn("NetworkCommands.SendTimeCmd(", self.sky)
        self.assertIn('GetProperty("NetworkCommands", flags)', self.migration)
        for method in ("SpawnLightning", "SpawnSun", "SendWeatherCmd", "SendTimeCmd"):
            self.assertRegex(self.network_server, r"public void\s+" + method + r"\s*\(")
        self.assertIn("public interface ISkySpectatorState", self.spectator_port)
        self.assertIn("MonoBehaviour, ISkySpectatorState", self.spectator_list)
        self.assertIn("SpectatorState.LocalIsSpectator", self.sky)

    def test_canvas_adapter_owns_only_the_existing_pvp_selector(self):
        self.assertNotIn("IGlobalEffectPresentation", self.adapter)
        self.assertIn("IPvpTeamResolver", self.adapter)
        self.assertNotIn("GobalEffManager", self.adapter)
        self.assertNotIn("globalEffectManager", self.adapter)
        self.assertIn("[SerializeField] private PvPSelector pvpSelector", self.adapter)
        self.assertIn("public bool IsReady => pvpSelector != null", self.adapter)

    def test_global_effect_state_and_presentation_are_separate(self):
        self.assertIn("MonoBehaviour, IGlobalEffectState, IGlobalEffectStateUpdater", self.state_service)
        self.assertIn("RefreshFromWeather(IWeatherStateProvider weatherState)", self.state_service)
        self.assertIn("weatherState.TryGetCurrentTemperature(out float temperature)", self.state_service)
        self.assertNotIn("CameraControl.Instance", self.state_service)
        self.assertNotIn("MapManager.Instance", self.state_service)
        self.assertIn("MonoBehaviour, IGlobalEffectPresentation", self.effects)
        self.assertIn("GlobalEffectStateRegistry.StateChanged", self.effects)
        self.assertIn("GlobalEffectStateRegistry.RefreshFromWeather(weatherState)", self.effects)
        self.assertNotIn("CameraControl", self.effects)
        self.assertNotIn("CurrEffects", self.effects)
        self.assertIn("void RefreshEffect(IWeatherStateProvider weatherState)", self.effects_port)
        self.assertIn("int Time { get; }", self.weather_provider)
        self.assertIn("bool TryGetCurrentTemperature(out float temperature)", self.weather_provider)
        self.assertIn("public bool TryGetCurrentTemperature(out float temperature)", self.sky)

    def test_pvp_selector_methods_are_delegated_by_the_adapter(self):
        self.assertIn("bool IsReady { get; }", self.pvp_port)
        self.assertIn("bool IsSameTeam(string playerName)", self.pvp_port)
        self.assertIn("bool IsSameTeam(string playerName, string otherPlayerName)", self.pvp_port)
        self.assertIn("bool IsSameTeam(string PlayerName)", self.pvp)
        self.assertIn("bool IsSameTeam(string PlayerName, string Name2)", self.pvp)
        self.assertIn("return pvpSelector != null && pvpSelector.IsSameTeam(playerName)", self.adapter)

    def test_camera_and_sky_manager_refresh_world_state_without_ui_dependency(self):
        self.assertIn("GlobalEffectStateRegistry.RefreshFromWeather(this)", self.sky)
        self.assertIn("MapFocusRegistry.NotifyMapFocused(CurrMap)", self.camera)
        self.assertNotIn("Timetable.Instance", self.camera)
        self.assertNotIn("SkyManager.Instance", self.camera)
        self.assertNotIn("GobalEffManager.Instance.RefreshEffect", self.camera)

    def test_scene_preserves_existing_ports_and_gives_world_state_its_own_root(self):
        sky = component_block(self.managers_scene, 5456)
        canvas = component_block(self.scene, 914)
        adapter = component_block(self.scene, 196579830)
        presenter = component_block(self.scene, 5086)
        presenter_view = component_block(self.scene, 196579864)
        presenter_root = component_block(self.scene, 231)
        self.assertNotIn("gameplayPortsComponent:", sky)
        self.assertNotRegex(sky, r"(?m)^  spectatorStateComponent:")
        spectator = component_block(self.multiplayer_scene, 5671)
        self.assertIn("m_GameObject:", spectator)
        server = component_block(self.multiplayer_scene, 1604552144)
        self.assertIn("m_GameObject: {fileID: 1604552142}", server)
        self.assertNotIn("networkCommandsComponent:", sky)
        self.assertNotRegex(sky, r"(?m)^  socketServer:")
        self.assertNotRegex(sky, r"(?m)^  spectatorList:")
        self.assertNotRegex(sky, r"(?m)^  plantManager:")
        self.assertIn("m_GameObject: {fileID: 914}", adapter)
        self.assertIn("pvpSelector: {fileID: 6292}", adapter)
        self.assertNotIn("globalEffectManager", adapter)
        self.assertIn("- component: {fileID: 196579830}", canvas)
        self.assertNotIn("EffImages:", presenter)
        self.assertIn("- component: {fileID: 196579864}", presenter_root)
        self.assertIn("m_GameObject: {fileID: 231}", presenter_view)
        self.assertIn("effImages:", presenter_view)
        self.assertEqual(6, len(re.findall(r"(?m)^  - \{fileID: \d+\}$", presenter_view.split("effImages:", 1)[1].split("--- !u!", 1)[0])))
        component_blocks = re.findall(r"(?ms)^--- !u!114 &(\d+)\n(?P<body>.*?)(?=^--- !u!|\Z)", self.managers_scene)
        manager_services = [
            (file_id, body) for file_id, body in component_blocks
            if "guid: 08b56b4999cf41fab7d9a445cb7c8209" in body
        ]
        self.assertEqual(1, len(manager_services))
        service_root_id = re.search(r"(?m)^  m_GameObject: \{fileID: (\d+)\}$", manager_services[0][1]).group(1)
        service_root = re.search(
            r"(?ms)^--- !u!1 &" + service_root_id + r"\nGameObject:\n(?P<body>.*?)(?=^--- !u!|\Z)",
            self.managers_scene,
        )
        self.assertIsNotNone(service_root)
        self.assertIn("m_Name: GlobalEffectStateService", service_root.group("body"))
        self.assertIn("plantManager: {fileID: 5452}", manager_services[0][1])
        self.assertIn("zombieManager: {fileID: 5453}", manager_services[0][1])
        self.assertNotIn("CurrEffects:", presenter)
        self.assertNotIn("globalEffectManager:", self.scene)

    def test_current_port_report_and_migration_summary_record_the_new_boundary(self):
        self.assertEqual(1, len(self.report))
        self.assertEqual(
            {"pvpSelector"},
            {row["property_path"] for row in self.report},
        )
        self.assertIn("GlobalEffectStateService", self.summary)
        self.assertIn("GlobalEffectViewAdapter", self.summary)
        self.assertIn("no Canvas dependency", self.summary)
        self.assertIn("Multiplayer.unity", self.summary)


if __name__ == "__main__":
    unittest.main()
