#!/usr/bin/env python3
"""Guard the additive Multiplayer scene extraction and its runtime contracts."""
import csv
from pathlib import Path
from battle_player_list_source import read_battle_player_list_source
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source
import unittest


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class MultiplayerSceneMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.multiplayer_scene = (ASSETS / "Scenes/Multiplayer.unity").read_text(encoding="utf-8")
        cls.level0 = (ASSETS / "Scenes/level0.unity").read_text(encoding="utf-8")
        cls.bootstrap = (ASSETS / "Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.project_audit = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/MultiplayerSceneMigration.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/03_Multiplayer/MultiplayerScenePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.registry = (ASSETS / "Scripts/00_Core/MultiplayerScenePresentationRegistry.cs").read_text(encoding="utf-8")
        cls.battle_player_list = read_battle_player_list_source(ROOT)
        cls.player_show = (ASSETS / "Scripts/03_Multiplayer/PlayerShow.cs").read_text(encoding="utf-8")
        cls.seed_chooser = (ASSETS / "Scripts/05_UI/SeedChooser.cs").read_text(encoding="utf-8")
        cls.sky_manager = (ASSETS / "Scripts/01_Gameplay/World/SkyManager.cs").read_text(encoding="utf-8")

    def test_multiplayer_roots_and_guest_manager_are_in_the_additive_scene(self):
        self.assertIn("m_Name: MultiplayerScene", self.multiplayer_scene)
        self.assertNotIn("m_Name: MultiplayerScene", self.level0)
        self.assertIn("m_Name: ServerOnlineManager", self.multiplayer_scene)
        self.assertNotIn("m_Name: ServerOnlineManager", self.level0)
        self.assertIn("m_Name: ServerOnlineHost", self.multiplayer_scene)
        self.assertNotIn("m_Name: ServerOnlineHost", self.level0)
        self.assertIn("m_Name: ServerOnlineClient", self.multiplayer_scene)
        self.assertNotIn("m_Name: ServerOnlineClient", self.level0)
        self.assertIn("--- !u!1 &2117112843", self.multiplayer_scene)
        self.assertIn("m_GameObject: {fileID: 2117112843}", self.multiplayer_scene)
        self.assertIn("guid: 593a2fe42fa9d37498c96f9a383b6521", self.multiplayer_scene)
        self.assertIn("guid: 6960e84d07fb87f47956e7a81d71c4e6", self.multiplayer_scene)
        services_guid = (ASSETS / "Scripts/03_Multiplayer/OnlineNetcode/UnityServicesInitializer.cs.meta").read_text(encoding="utf-8")
        self.assertIn(services_guid.split("guid: ", 1)[1].splitlines()[0], self.multiplayer_scene)
        for script in ("OnlineNetworkServer", "OnlineNetworkClient"):
            metadata = (ASSETS / f"Scripts/03_Multiplayer/OnlineNetcode/{script}.cs.meta").read_text(encoding="utf-8")
            self.assertIn(metadata.split("guid: ", 1)[1].splitlines()[0], self.multiplayer_scene)
        server_code = read_online_network_server_source(ROOT)
        client_code = read_online_network_client_source(ROOT)
        for source in (server_code, client_code):
            self.assertIn("if (Instance == this)", source)
            self.assertIn("Instance = null", source)
        guest_guid = (ASSETS / "Scripts/03_Multiplayer/local/GuestPlayerManager.cs.meta").read_text(encoding="utf-8")
        adapter_guid = (ASSETS / "Scripts/03_Multiplayer/MultiplayerScenePresentationAdapter.cs.meta").read_text(encoding="utf-8")
        self.assertIn(guest_guid.split("guid: ", 1)[1].splitlines()[0], self.multiplayer_scene)
        self.assertNotIn(guest_guid.split("guid: ", 1)[1].splitlines()[0], self.level0)
        self.assertIn(adapter_guid.split("guid: ", 1)[1].splitlines()[0], self.multiplayer_scene)
        build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
        self.assertIn("Assets/Scenes/Multiplayer.unity", build_settings)

    def test_bootstrap_waits_for_both_additive_scenes(self):
        self.assertIn("EnsureRequiredSceneLoaded(CatalogSceneName)", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(MultiplayerSceneName)", self.bootstrap)
        self.assertIn("EnsureRequiredSceneLoaded(WorldLightingSceneName)", self.bootstrap)
        self.assertIn("catalog.IsValid() && catalog.isLoaded", self.bootstrap)
        self.assertIn("multiplayer.IsValid() && multiplayer.isLoaded", self.bootstrap)
        self.assertIn("worldLighting.IsValid() && worldLighting.isLoaded", self.bootstrap)
        game_manager = (
            (ASSETS / "Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        self.assertIn("FrontendCatalogSceneBootstrap.IsReady", game_manager)

    def test_presentation_registry_preserves_the_runtime_consumers(self):
        for path in ("SomeItem/ShovelAnim", "SomeItem/Hammer", "SomeItem/Gridselector1"):
            self.assertIn(path, self.adapter)
        self.assertIn("SomeItem/Gridselector1/board_selector_arrows_3/PlayerName", self.adapter)
        self.assertIn("MultiplayerScenePresentationRegistry.Register(this)", self.adapter)
        self.assertIn("MultiplayerScenePresentationRegistry.Unregister(this)", self.adapter)
        self.assertIn("ReferenceEquals(Current, presentation)", self.registry)
        self.assertIn("SubsystemRegistration", self.registry)
        self.assertIn("MultiplayerScenePresentationRegistry.Current", self.battle_player_list)
        self.assertIn("MultiplayerScenePresentationRegistry.Current", self.player_show)
        self.assertIn("public List<Animator> ShovelAnims =>", self.battle_player_list)
        self.assertIn("public List<Animator> HammerAnims =>", self.battle_player_list)

    def test_spectator_state_uses_the_scene_singleton_without_serialized_edges(self):
        self.assertNotIn("[SerializeField] private SpectatorList spectatorList", self.seed_chooser)
        self.assertIn("private SpectatorList spectatorList => SpectatorList.Instance", self.seed_chooser)
        self.assertIn("private OnlineNetworkClient socketClient => OnlineNetworkClient.Instance", self.seed_chooser)
        self.assertNotIn("[SerializeField] private OnlineNetworkClient socketClient", self.seed_chooser)
        self.assertIn("private ISkySpectatorState SpectatorState => SpectatorList.Instance", self.sky_manager)
        self.assertIn("private ISkyManagerNetworkCommands NetworkCommands => OnlineNetworkServer.Instance", self.sky_manager)
        self.assertNotIn("networkCommandsComponent", self.sky_manager)
        self.assertNotIn("spectatorStateComponent", self.sky_manager)
        timetable = (ASSETS / "Scripts/01_Gameplay/World/Timetable.cs").read_text(encoding="utf-8")
        self.assertIn("private OnlineNetworkServer socketServer => OnlineNetworkServer.Instance", timetable)
        self.assertNotIn("[SerializeField] private OnlineNetworkServer socketServer", timetable)
        self.assertIn("if (Instance == this)", (ASSETS / "Scripts/03_Multiplayer/SpectatorList.cs").read_text(encoding="utf-8"))

    def test_editor_gate_and_scene_graph_confirm_no_cross_scene_references(self):
        self.assertIn("MultiplayerSceneMigration.ValidateCurrentProject()", self.project_audit)
        self.assertIn("MultiplayerScenePresentationAdapter", self.migration)
        self.assertIn('MoveRoot(gameplayScene, multiplayerScene, "ServerOnlineManager")', self.migration)
        self.assertIn('MoveRoot(gameplayScene, multiplayerScene, "ServerOnlineHost")', self.migration)
        self.assertIn('MoveRoot(gameplayScene, multiplayerScene, "ServerOnlineClient")', self.migration)
        self.assertIn('FindProperty("NetworkConfig.NetworkTransport")', self.migration)
        with (ROOT / "AuditReports/42-scene-reference-graph.csv").open(encoding="utf-8-sig", newline="") as stream:
            graph = list(csv.DictReader(stream))
        cross_scene = [row for row in graph if row["target_kind"] == "scene-object" and row["target_scene_path"] and row["target_scene_path"] != row["scene_path"]]
        self.assertEqual([], cross_scene)
        for root in ("ServerOnlineManager", "ServerOnlineHost", "ServerOnlineClient"):
            inbound = [row for row in graph if row["target_gameobject_path"] == root and row["source_root"] != root]
            self.assertEqual([], inbound, root)
        with (ROOT / "AuditReports/46-scene-root-dependency-summary.csv").open(encoding="utf-8-sig", newline="") as stream:
            roots = list(csv.DictReader(stream))
        self.assertFalse(any(row["source_scene"] == row["target_scene"] and row["source_root"] == "Canvas" and row["target_root"] == "MultiplayerScene" for row in roots))
        self.assertFalse(any(row["source_scene"] == row["target_scene"] and row["source_root"] == "Managers" and row["target_root"] == "MultiplayerScene" for row in roots))


if __name__ == "__main__":
    unittest.main()
