#!/usr/bin/env python3
"""Validate the generated script map covers the current Unity script tree."""
import csv
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
MAP = ASSETS / "SCRIPT_MAP.csv"


class ScriptMapTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with MAP.open("r", encoding="utf-8-sig", newline="") as stream:
            cls.rows = list(csv.DictReader(stream))
        cls.by_path = {row["script_path"]: row for row in cls.rows}

    def test_every_current_csharp_file_has_exactly_one_map_row(self):
        current = {path.relative_to(ROOT).as_posix() for path in ASSETS.rglob("*.cs")}
        self.assertEqual(current, set(self.by_path))
        self.assertEqual(len(self.rows), len(current))

    def test_every_script_has_a_stable_meta_guid(self):
        self.assertTrue(all(row["meta_status"] == "present" for row in self.rows))
        self.assertTrue(all(len(row["guid"]) == 32 for row in self.rows))
        self.assertEqual(len({row["guid"] for row in self.rows}), len(self.rows))

    def test_map_contains_ownership_dependencies_and_serialized_reference_evidence(self):
        required = (
            "destination_candidate", "migration_risk", "exact_scene_component_instances_fileids",
            "exact_prefab_component_instances_fileids", "serialized_fields_candidates",
            "method_signatures_and_lines", "public_api_callers_textual_candidates",
            "outgoing_dependency_edges", "incoming_dependency_edges",
            "scene_serialized_reference_edges_gameobject_scoped_candidates",
        )
        for field in required:
            with self.subTest(field=field):
                self.assertIn(field, self.rows[0])

    def test_uimanager_resolution_partial_is_mapped_to_the_original_component_contract(self):
        row = self.by_path["Assets/Scripts/00_Core/UIManager.PresentationResolution.cs"]
        self.assertEqual("Core/UIManager presentation provider resolution partial", row["area"])
        self.assertIn("presentation-provider-resolution", row["risk_tags"])
        for method in ("ResolveSetPanel", "ResolveFrameDisplayVisibility", "ResolveFocusOverlay",
                       "ResolveBattleEntryPresentation", "ResolveChatTextHistoryPresentation"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_uimanager_serialized_field_candidates_match_current_source_after_panel_ports(self):
        row = self.by_path["Assets/Scripts/00_Core/UIManager.cs"]
        candidates = set(filter(None, row["serialized_fields_candidates"].split(";")))
        self.assertNotIn("ConfirmPanel:ConfirmPanel:SerializeField:29", candidates)
        self.assertNotIn("OverPanel:OverPanel:SerializeField:34", candidates)
        self.assertNotIn("BattlePlayerList:BattlePlayerList:public-field-candidate:19", candidates)
        self.assertNotIn("LVStartEF:LVStartEF:SerializeField:37", candidates)
        self.assertNotIn("BattleUI:GameObject:public-field-candidate:24", candidates)
        self.assertNotIn("LastStandBtn:GameObject:public-field-candidate:25", candidates)
        self.assertNotIn("chatInput:ChatInput:SerializeField:39", candidates)
        self.assertNotIn("OpenChatButton:GameObject:SerializeField:40", candidates)
        self.assertNotIn("OutChatBox:GameObject:SerializeField:41", candidates)
        self.assertIn("SetPanel:SetPanel:public-field-candidate:26", candidates)
        self.assertIn("BattlePlayerRosterPresentation:IBattlePlayerRosterPresentation:public-field-candidate:20", candidates)
        self.assertIn("MultiplayerCodePresentation:IMultiplayerCodePresentation:public-field-candidate:22", candidates)
        self.assertNotIn("SetPanel:SetPanel:SerializeField:38", candidates)

    def test_sky_manager_singleton_properties_are_not_stale_serialized_field_candidates(self):
        row = self.by_path["Assets/Scripts/01_Gameplay/World/SkyManager.cs"]
        candidates = set(filter(None, row["serialized_fields_candidates"].split(";")))
        self.assertNotIn("lv:LV:SerializeField:24", candidates)
        self.assertNotIn("lvManager:LVManager:SerializeField:22", candidates)

    def test_mapbase_removed_manager_fields_are_not_stale_serialized_candidates(self):
        row = self.by_path["Assets/Scripts/01_Gameplay/World/MapBase.cs"]
        candidates = set(filter(None, row["serialized_fields_candidates"].split(";")))
        for field in ("skyManager", "lv", "seedBank", "playerManager"):
            with self.subTest(field=field):
                self.assertFalse(any(candidate.startswith(field + ":") for candidate in candidates))

    def test_setpanel_more_option_bindings_are_owned_by_the_new_adapter(self):
        row = self.by_path["Assets/Scripts/05_UI/SetPanel.cs"]
        candidates = set(filter(None, row["serialized_fields_candidates"].split(";")))
        removed = {
            "AllMoreOptionPage", "GrapNoAndroid", "MOMainPage", "MOHardPage",
            "MOGraphicsPage", "MOQuickChatPage", "MOStatisticsPage", "CardSlectorBt",
            "CdDownBt", "LightningBt", "NormalSunBt", "OpenQChatBt", "RainFogBt",
            "SlowSunBt", "SunUpBt", "VsyncBt", "FrameDisplayBt", "FrameText",
            "ResolutionText", "QuickChat1", "QuickChat2", "QuickChat3",
        }
        for field in removed:
            with self.subTest(field=field):
                self.assertFalse(any(candidate.startswith(field + ":") for candidate in candidates))
        self.assertFalse(any(candidate.startswith("FrameDisObj:") for candidate in candidates))
        set_panel_adapter = self.by_path["Assets/Scripts/05_UI/SetPanelViewAdapter.cs"]
        set_panel_fields = set(filter(None, set_panel_adapter["serialized_fields_candidates"].split(";")))
        self.assertEqual(10, len(set_panel_fields))
        adapter = self.by_path["Assets/Scripts/05_UI/MoreOptionPresentationAdapter.cs"]
        adapter_fields = set(filter(None, adapter["serialized_fields_candidates"].split(";")))
        self.assertEqual(22, len(adapter_fields))

    def test_setpanel_battle_flow_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/05_UI/SetPanel.BattleFlow.cs"]
        self.assertEqual("UI/presentation", row["area"])
        self.assertEqual("UI/SetPanel.BattleFlow partial", row["destination_candidate"])
        self.assertIn("SetPanel", row["types_and_bases"])
        self.assertIn("battle-flow", row["risk_tags"])
        for method in ("ShowPanel", "RestartScene", "BackMainScene", "DoClientQuit"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_setpanel_quick_chat_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/05_UI/SetPanel.QuickChat.cs"]
        self.assertEqual("UI/presentation", row["area"])
        self.assertEqual("UI/SetPanel.QuickChat partial", row["destination_candidate"])
        self.assertIn("SetPanel", row["types_and_bases"])
        self.assertIn("chat-dispatch", row["risk_tags"])
        for method in ("QuickChat1Btn", "QuickChat2Btn", "QuickChat3Btn", "SendQuickChat", "WaitLimit"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_setpanel_settings_actions_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/05_UI/SetPanel.SettingsActions.cs"]
        self.assertEqual("UI/presentation", row["area"])
        self.assertEqual("UI/SetPanel.SettingsActions partial", row["destination_candidate"])
        self.assertIn("SetPanel", row["types_and_bases"])
        self.assertIn("settings-actions", row["risk_tags"])
        for method in ("PlayButtonSound", "SetActive", "SetCheck", "VolumeChange"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_guest_player_manager_auto_assignment_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.AutoAssignment.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/GuestPlayerManager.AutoAssignment partial", row["destination_candidate"])
        self.assertIn("GuestPlayerManager", row["types_and_bases"])
        self.assertIn("auto-assignment", row["risk_tags"])
        for method in ("UpdateAutoAssignment", "CleanupAssignments", "ActivateKeyboardAssignment", "DeactivateSlot"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_guest_player_manager_placement_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.Placement.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/GuestPlayerManager.Placement partial", row["destination_candidate"])
        self.assertIn("GuestPlayerManager", row["types_and_bases"])
        self.assertIn("guest-placement", row["risk_tags"])
        for method in ("OnPlayerConfirm", "PlaceGuestPlant"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_guest_player_manager_collection_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.Collection.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/GuestPlayerManager.Collection partial", row["destination_candidate"])
        self.assertIn("GuestPlayerManager", row["types_and_bases"])
        self.assertIn("guest-collection", row["risk_tags"])
        self.assertIn("CollectObjectsForPlayer", row["method_signatures_and_lines"])

    def test_guest_player_manager_slot_configuration_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.SlotConfiguration.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/GuestPlayerManager.SlotConfiguration partial", row["destination_candidate"])
        self.assertIn("GuestPlayerManager", row["types_and_bases"])
        self.assertIn("slot-configuration", row["risk_tags"])
        for method in ("CreatePlayer1", "EnsureFourSlots", "SetPlayerKeyboard", "ResolveControls"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_guest_player_manager_player_roster_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/local/GuestPlayerManager.PlayerRoster.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/GuestPlayerManager.PlayerRoster partial", row["destination_candidate"])
        self.assertIn("GuestPlayerManager", row["types_and_bases"])
        self.assertIn("player-roster", row["risk_tags"])
        for method in ("BuildPlayers", "RemovePlayerFromSlot", "ProfilesMatch"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_chat_input_gameplay_commands_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/ChatInput.GameplayCommands.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/ChatInput.GameplayCommands partial", row["destination_candidate"])
        self.assertIn("ChatInput", row["types_and_bases"])
        self.assertIn("chat-gameplay-commands", row["risk_tags"])
        for method in ("TestCommand", "CDCommand", "FillCommand", "WinCommand", "GameruleCommand"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_chat_input_multiplayer_commands_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/ChatInput.MultiplayerCommands.cs"]
        self.assertEqual("Multiplayer", row["area"])
        self.assertEqual("Multiplayer/ChatInput.MultiplayerCommands partial", row["destination_candidate"])
        self.assertIn("ChatInput", row["types_and_bases"])
        self.assertIn("chat-multiplayer-commands", row["risk_tags"])
        for method in ("MsgCommand", "KickCommand"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_audio_manager_weather_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/AudioManager.Weather.cs"]
        self.assertEqual("Core/global services / AudioManager weather partial", row["area"])
        self.assertEqual("CoreServices / original AudioManager weather and wind command partial", row["destination_candidate"])
        self.assertIn("AudioManager", row["types_and_bases"])
        self.assertIn("weather-audio", row["risk_tags"])
        for method in ("SetRainVolume", "SetHailVolume", "SetWindVolume", "SetWeatherVolume", "CrossFadeRoutine", "AudioFade"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_audio_manager_effects_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/AudioManager.Effects.cs"]
        self.assertEqual("Core/global services / AudioManager effects partial", row["area"])
        self.assertEqual("CoreServices / original AudioManager pooled effect-audio and map-reset partial", row["destination_candidate"])
        self.assertIn("AudioManager", row["types_and_bases"])
        self.assertIn("effect-audio", row["risk_tags"])
        for method in ("RandomPlayEFAudio", "PlayEFAudio", "RemoveEFAudio", "ChangeMapReset"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_audio_manager_music_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/AudioManager.Music.cs"]
        self.assertEqual("Core/global services / AudioManager music partial", row["area"])
        self.assertEqual("CoreServices / original AudioManager BGM facade and volume-routing partial", row["destination_candidate"])
        self.assertIn("AudioManager", row["types_and_bases"])
        self.assertIn("bgm-facade", row["risk_tags"])
        for method in ("GetMusic", "SetVolume", "SetBgmSpeed", "PlayBgAudio", "ResumeBgAudio", "FadeBgAndPlayNew", "StopBgAudio"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_map_manager_spatial_queries_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/01_Gameplay/World/MapManager.SpatialQueries.cs"]
        self.assertEqual("Gameplay world / MapManager spatial-query facade partial", row["area"])
        self.assertEqual("GameplayWorld / original MapManager spatial-query compatibility partial", row["destination_candidate"])
        self.assertIn("MapManager", row["types_and_bases"])
        self.assertIn("map-spatial-query", row["risk_tags"])
        for method in ("GetCurrMap", "GetGridByWorldPos", "GetFarestGrid", "GetMinDisPlant", "GetWaterGrid", "GetAllPlant", "GetMapYHighest", "GetMapPos"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_map_manager_zombie_spawning_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/01_Gameplay/World/MapManager.ZombieSpawning.cs"]
        self.assertEqual("Gameplay world / MapManager zombie-spawning partial", row["area"])
        self.assertEqual("GameplayWorld / original MapManager grave-and-water spawn orchestration partial", row["destination_candidate"])
        self.assertIn("MapManager", row["types_and_bases"])
        self.assertIn("zombie-spawn-orchestration", row["risk_tags"])
        for method in ("AllGraveOutZombie", "AllMapWaterOutZombie"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_server_discovery_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Discovery.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkServer UDP discovery partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkServer UDP discovery compatibility partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkServer", row["types_and_bases"])
        self.assertIn("lan-udp-discovery", row["risk_tags"])
        for method in ("StartDiscovery", "DiscoveryLoop", "EscapeJson", "StopDiscovery"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_server_gameplay_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.GameplayMessages.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkServer gameplay message partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkServer authoritative gameplay message partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkServer", row["types_and_bases"])
        self.assertIn("server-gameplay-message-handlers", row["risk_tags"])
        for method in ("ProcessGameMessage", "ApplyTool", "HandleChatMessage"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_pvp_team_rules_service_has_explicit_pure_service_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/PvPTeamRules.cs"]
        self.assertEqual("Core / PvP team rules", row["area"])
        self.assertEqual("Core/PvPTeamRules", row["destination_candidate"])
        self.assertIn("PvPTeamRules", row["types_and_bases"])
        self.assertIn("pvp-team-rules", row["risk_tags"])
        for method in ("GetSeedBankType", "AreSameTeam", "TryJoinTeam"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_battle_player_list_card_authority_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/BattlePlayerList.CardAuthority.cs"]
        self.assertEqual("Multiplayer / BattlePlayerList card authority partial", row["area"])
        self.assertEqual("Multiplayer/BattlePlayerList card selection and authority partial", row["destination_candidate"])
        self.assertIn("BattlePlayerList", row["types_and_bases"])
        self.assertIn("battle-card-authority", row["risk_tags"])
        for method in ("CanUsePlayerPreview", "ResolveSelectedCardInfo", "SelectCard", "CanUsePlantCard", "CanUseZombieCard", "CancelCard", "IsLocalHostPlayer", "UpdateCardCD"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_seed_bank_card_selection_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineSeedBank.CardSelection.cs"]
        self.assertEqual("Multiplayer / OnlineSeedBank card selection partial", row["area"])
        self.assertEqual("Multiplayer/OnlineSeedBank card selection partial", row["destination_candidate"])
        self.assertIn("OnlineSeedBank", row["types_and_bases"])
        self.assertIn("online-card-selection", row["risk_tags"])
        for method in ("SpawnCardSlot", "UpdateSeedBankSize", "ClearCardSlot", "ChooseCard", "ClearChoose"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_seed_bank_authoritative_cards_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineSeedBank.AuthoritativeCards.cs"]
        self.assertEqual("Multiplayer / OnlineSeedBank authoritative card partial", row["area"])
        self.assertEqual("Multiplayer/OnlineSeedBank authoritative card partial", row["destination_candidate"])
        self.assertIn("OnlineSeedBank", row["types_and_bases"])
        self.assertIn("online-card-authority", row["risk_tags"])
        for method in ("UpdateCD", "CanUsePlantCard", "CanUseZombieCard", "ClearCD"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_player_manager_resources_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/PlayerManager.Resources.cs"]
        self.assertEqual("Multiplayer / PlayerManager resource facade partial", row["area"])
        self.assertEqual("Multiplayer/PlayerManager resource facade partial", row["destination_candidate"])
        self.assertIn("PlayerManager", row["types_and_bases"])
        self.assertIn("player-resource-facade", row["risk_tags"])
        for method in ("SetMoney", "GetSunNum", "AddSunNum", "SetSunNum", "ClientUpdateSunNum", "ClearMoney", "LvReset"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_client_transport_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.Transport.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkClient transport partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkClient transport partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkClient", row["types_and_bases"])
        self.assertIn("client-transport", row["risk_tags"])
        for method in ("RegisterMessageHandler", "RegisterNetworkCallbacks", "ConfigureTransport", "SendMsg"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_client_message_dispatch_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.MessageDispatch.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkClient message dispatch partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkClient message dispatch partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkClient", row["types_and_bases"])
        self.assertIn("client-message-dispatch", row["risk_tags"])
        self.assertIn("ProcessMessage", row["method_signatures_and_lines"])

    def test_online_network_client_connection_messages_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.ConnectionMessages.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkClient connection response partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkClient connection response partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkClient", row["types_and_bases"])
        self.assertIn("client-connection-responses", row["risk_tags"])
        for method in ("ProcessConnection", "ProcessPendingOnlinePlayerInfo", "ClearPendingPlayerInfo"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_client_connection_lifecycle_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.ConnectionLifecycle.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkClient connection lifecycle partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkClient connection lifecycle partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkClient", row["types_and_bases"])
        self.assertIn("client-connection-lifecycle", row["risk_tags"])
        for method in ("JoinGame", "JoinRelayGame", "OnClientConnected", "SendConnectionInfo", "CloseClient", "CancelPendingClientJoin"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_client_outbound_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.OutboundMessages.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkClient outbound message partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkClient outbound message partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkClient", row["types_and_bases"])
        self.assertIn("client-outbound-messages", row["risk_tags"])
        for method in ("SendChatMsg", "SendPrivateChatMsg", "ChangeMap", "SelectCard", "ApplyPlacePlant", "SendSynBag"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_client_gameplay_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.GameplayMessages.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkClient gameplay message partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkClient gameplay message partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkClient", row["types_and_bases"])
        self.assertIn("client-gameplay-message-handlers", row["risk_tags"])
        for method in ("ProcessGame", "ProcessSpawn", "ProcessWorld", "CreatePuddle", "SynGrid", "ProcessCommand", "ReversePvP", "SynItem"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_server_authoritative_placement_partial_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.AuthoritativePlacement.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkServer authoritative placement partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkServer authoritative plant-zombie placement partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkServer", row["types_and_bases"])
        self.assertIn("authoritative-placement-handlers", row["risk_tags"])
        for method in ("TryResolveServerPlacementGrid", "PlacePlant", "PlaceZombie"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_placement_context_has_explicit_narrow_contract_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/IOnlinePlacementContext.cs"]
        self.assertEqual("Core / online placement context", row["area"])
        self.assertEqual("Core/IOnlinePlacementContext", row["destination_candidate"])
        self.assertIn("IOnlinePlacementContext", row["types_and_bases"])
        self.assertIn("online-placement-context", row["risk_tags"])

    def test_reconnect_service_has_explicit_orchestration_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectService.cs"]
        self.assertEqual("Multiplayer / reconnect service", row["area"])
        self.assertEqual("Multiplayer/ReconnectService", row["destination_candidate"])
        self.assertIn("ReconnectService", row["types_and_bases"])
        self.assertIn("reconnect-service", row["risk_tags"])
        for method in ("IssueConnected", "StartExpiry", "HasValidToken", "TryConsumeToken", "Remove", "Clear"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_empty_animator_default_state_validator_is_editor_only(self):
        row = self.by_path["Assets/Editor/EmptyAnimatorDefaultStateMigration.cs"]
        self.assertEqual("Editor tooling", row["area"])
        self.assertIn("EmptyAnimatorDefaultStateMigration", row["types_and_bases"])
        self.assertIn("animator-default-state-review", row["risk_tags"])
        self.assertIn("ValidateCurrentProject", row["method_signatures_and_lines"])

    def test_fade_effect_presentation_contract_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/IFadeEffectPresentation.cs"]
        self.assertEqual("Core / fade presentation contract", row["area"])
        self.assertEqual("Core/IFadeEffectPresentation", row["destination_candidate"])
        self.assertIn("IFadeEffectPresentation", row["types_and_bases"])
        self.assertIn("fade-presentation-contract", row["risk_tags"])

    def test_camera_scroll_policy_has_explicit_pure_service_ownership(self):
        row = self.by_path["Assets/Scripts/00_Core/CameraScrollPolicy.cs"]
        self.assertEqual("Core / camera scroll input policy", row["area"])
        self.assertEqual("Core/CameraScrollPolicy", row["destination_candidate"])
        self.assertIn("CameraScrollPolicy", row["types_and_bases"])
        self.assertIn("camera-scroll-policy", row["risk_tags"])
        self.assertIn("ResolveScrollDelta", row["method_signatures_and_lines"])
        self.assertIn("ApplyScroll", row["method_signatures_and_lines"])

    def test_client_message_router_has_explicit_service_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/ClientMessageRouter.cs"]
        self.assertEqual("Multiplayer / client message router", row["area"])
        self.assertEqual("Multiplayer/ClientMessageRouter", row["destination_candidate"])
        self.assertIn("ClientMessageRouter", row["types_and_bases"])
        self.assertIn("client-message-router", row["risk_tags"])
        self.assertIn("TryResolve", row["method_signatures_and_lines"])

    def test_server_message_router_has_explicit_service_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/ServerMessageRouter.cs"]
        self.assertEqual("Multiplayer / server message router", row["area"])
        self.assertEqual("Multiplayer/ServerMessageRouter", row["destination_candidate"])
        self.assertIn("ServerMessageRouter", row["types_and_bases"])
        self.assertIn("server-message-router", row["risk_tags"])
        self.assertIn("TryRoute", row["method_signatures_and_lines"])

    def test_player_authenticator_has_explicit_service_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs"]
        self.assertEqual("Multiplayer / player authentication service", row["area"])
        self.assertEqual("Multiplayer/PlayerAuthenticator", row["destination_candidate"])
        self.assertIn("PlayerAuthenticator", row["types_and_bases"])
        self.assertIn("player-authentication", row["risk_tags"])
        self.assertIn("TryValidate", row["method_signatures_and_lines"])

    def test_network_message_rate_service_has_explicit_service_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkMessageRateService.cs"]
        self.assertEqual("Multiplayer / network message rate-limit service", row["area"])
        self.assertEqual("Multiplayer/NetworkMessageRateService", row["destination_candidate"])
        self.assertIn("NetworkMessageRateService", row["types_and_bases"])
        self.assertIn("network-rate-limit-service", row["risk_tags"])
        for method in ("TryConsume", "RemoveClient", "Clear"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_server_ingress_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Ingress.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkServer ingress partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkServer ingress compatibility partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkServer", row["types_and_bases"])
        self.assertIn("server-ingress", row["risk_tags"])
        for method in ("HandleClientMessage", "ConsumeMessageRate", "HandleConnectionMessage", "ValidatePlayer"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_online_network_server_outbound_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.OutboundMessages.cs"]
        self.assertEqual("Multiplayer / OnlineNetworkServer outbound message partial", row["area"])
        self.assertEqual("Multiplayer/OnlineNetworkServer outbound message compatibility partial", row["destination_candidate"])
        self.assertIn("OnlineNetworkServer", row["types_and_bases"])
        self.assertIn("server-outbound-messages", row["risk_tags"])
        for method in ("SendFailConnectMsg", "LoadLv", "SendSynBooty", "SendCommandBag"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_battle_player_list_presentation_partial_has_explicit_component_ownership(self):
        row = self.by_path["Assets/Scripts/03_Multiplayer/BattlePlayerList.Presentation.cs"]
        self.assertEqual("Multiplayer / BattlePlayerList presentation partial", row["area"])
        self.assertEqual("Multiplayer/BattlePlayerList preview and shovel presentation partial", row["destination_candidate"])
        self.assertIn("BattlePlayerList", row["types_and_bases"])
        self.assertIn("battle-player-presentation", row["risk_tags"])
        for method in ("UpdateAllMapSprites", "PreviewPlant", "PreviewZombie", "PreviewShovel", "PlayHammerAnimation"):
            self.assertIn(method, row["method_signatures_and_lines"])

    def test_flag_meter_view_fields_are_owned_by_adapter_not_controller(self):
        row = self.by_path["Assets/Scripts/01_Gameplay/World/FlagMeter.cs"]
        candidates = set(filter(None, row["serialized_fields_candidates"].split(";")))
        for field in ("Head", "MaskImg", "SizeMark1", "SizeMark2", "SizeMark3", "name1", "name2", "name3", "LvSpText1", "LvSpText2", "LvSpText3", "NextSubLvText"):
            self.assertFalse(any(candidate.startswith(field + ":") for candidate in candidates))
        self.assertTrue(any(candidate.startswith("lvFlagPrefab:LVFlag:SerializeField:") for candidate in candidates))
        adapter = self.by_path["Assets/Scripts/01_Gameplay/World/FlagMeterViewAdapter.cs"]
        adapter_fields = set(filter(None, adapter["serialized_fields_candidates"].split(";")))
        self.assertEqual(12, len(adapter_fields))

    def test_uimanager_chooser_and_battle_entry_fields_are_not_stale_candidates(self):
        row = self.by_path["Assets/Scripts/00_Core/UIManager.cs"]
        candidates = set(filter(None, row["serialized_fields_candidates"].split(";")))
        for field in ("shovel", "glove", "createPanel", "seedChooser", "zombieChooser"):
            with self.subTest(field=field):
                self.assertFalse(any(candidate.startswith(field + ":") for candidate in candidates))

    def test_swamp_stone_basename_collision_is_preserved_as_two_distinct_paths(self):
        matches = [path for path in self.by_path if Path(path).name == "SwampStone.cs"]
        self.assertEqual(2, len(matches))
        self.assertEqual(2, len({self.by_path[path]["guid"] for path in matches}))

    def test_script_map_tracks_the_exact_current_tree_including_plant_placement_rules(self):
        # Exact tree coverage is asserted above; avoid a stale hard-coded script count.
        self.assertIn("Assets/Scripts/00_Core/CustomContentStore.cs", self.by_path)
        self.assertIn("Assets/Editor/CustomContentStoreMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IFrameDisplayVisibility.cs", self.by_path)
        self.assertIn("Assets/Editor/GameplayPlacementCombatSmokeTest.cs", self.by_path)
        self.assertIn("Assets/Editor/OnlineNetworkReconnectCredentialStoreTests.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SceneInputCompat.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/Validation/LoadLVBagValidator.cs", self.by_path)

        self.assertIn("Assets/Scripts/00_Core/LegacyWindowsStorageMigrator.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectCredentialStore.cs", self.by_path)
        self.assertIn("Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs", self.by_path)
        self.assertIn("Assets/Editor/FrontendCatalogSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/LanNetworkSmokeArchitectureMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/LanNetworkSmokeArchitectureMigrationTests.cs", self.by_path)
        self.assertIn("Assets/Editor/LanNetworkSmokeOptionsTests.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeOptions.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/LanNetworkSmokeRunner.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkManagerSingletonGuard.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServerSingletonGuard.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ICameraVolumePresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/CameraVolumePresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/CameraVolumePresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IStartSceneManagerView.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/StartSceneManagerPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ICustomContentPanels.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/CustomContentPanelRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/CustomContentPanelsAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IMoreOptionPresentation.cs", self.by_path)
        self.assertIn("Assets/Editor/MoreOptionPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/MoreOptionPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/AddUserPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IAddUserPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/AddUserPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/EditUserPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IEditUserPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/EditUserPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/ChooseSavePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IChooseSavePresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ChooseSavePresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/ChatInputPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/IChatInputPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/ChatInputPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/ConfirmPanelPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IConfirmPanelView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/ConfirmPanelViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/SetPanelPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/ISetPanelView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/SetPanelViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/FlagMeterPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/IFlagMeterView.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/FlagMeterViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/BigTitlePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IBigTitleView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/BigTitleViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/GoOtherMapPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/IGoOtherMapView.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/GoOtherMapViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/UIManagerFocusOverlayMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/GlobalEffectViewMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGlobalEffectView.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GlobalEffectViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/TimetablePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/ITimetableView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/TimetableViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/ChooserPanelPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IChooserPanelView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/ChooserPanelViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/PlayerShowPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IPlayerShowView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/PlayerShowViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/OnlineSeedBankPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IOnlineSeedBankView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/OnlineSeedBankViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/GlovePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IGloveView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/GloveViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/StartButtonPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IStartButtonView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/StartButtonViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/UIPlantCardPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IUIPlantCardView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/UIPlantCardViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/SeedCChangePagePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/ISeedCChangePageView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/SeedCChangePageViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/UIPlantCardNCViewMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IUIPlantCardNCView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/UIPlantCardNCViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/FpsDisplayViewMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IFpsDisplayView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/FpsDisplayViewAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/CustomContentPanelsMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/ConfirmPanelPresentationRegistryMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/LVStartEffectPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ILVStartEffectPresentation.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/LVStartEffectPresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IConfirmPanelPresentation.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/ConfirmPanelPresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/OverPanelPresentationRegistryMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IOverPanelPresentation.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/OverPanelPresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/OutChatMessagePresentationRegistryMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/OutChatMessagePresentationPlayModeSmokeTest.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IOutChatMessagePresentation.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/OutChatMessagePresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IChatTextHistoryPresentation.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/ChatTextHistoryPresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/ChatTextHistoryPresentationRegistryMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/ChatTextHistoryPresentationPlayModeSmokeTest.cs", self.by_path)
        self.assertIn("Assets/Editor/BattlePlayerRosterShovelPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMultiplayerScenePresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/MultiplayerScenePresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/MultiplayerScenePresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/MultiplayerSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/WorldLightingSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/SwfManagerBootSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/CoreServicesSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/WorldRuntimeSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/GameManagerBootSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/CobCannonTargetWorldRuntimeMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/GameplayWorldSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/CameraPresentationSceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/GameplayUISceneMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/ResidualSceneRootsMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/ManagersServiceOwnershipSplitMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IWorldLightingPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/WorldLightingPresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/World/WorldLightingPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IPlantCardSeedBankContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ILevelSeedBankContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/NormalSpriteCatalog.cs", self.by_path)
        self.assertIn("Assets/Editor/NormalSpriteCatalogMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IProfileSelectionPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ProfileSelectionPresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/GameManagerChooseSavePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMapSeriesSelectionContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/MapSeriesSelectionRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/GameManagerMapSeriesSelectionMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGlobalLightContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GlobalLightContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/GlobalLightContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/Messages/OnlineAuthProtocol.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankCardPlacementCancellationRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/SeedBankCardPlacementCancellationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankResourceAnchorRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GloveSeedBankContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IPlantManagerSeedBankContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/PlantManagerSeedBankContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankCommandContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankCardChooserContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankPersistenceContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankSettingsContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IPlayerManagerSeedBankContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/PlayerManagerSeedBankContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/LevelSeedBankContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankVaseContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GuestPlayerSeedBankContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/SeedBankNetworkContextRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/LVManagerSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/PlayerManagerSeedBankPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/SetPanelSeedBankSettingsContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankSettingsContext.cs", self.by_path)
        self.assertIn("Assets/Editor/OnlineNetworkServerSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/OnlineNetworkClientSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/ChatInputSeedBankCommandContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankCommandContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankPersistenceContext.cs", self.by_path)
        self.assertIn("Assets/Editor/GameManagerSeedBankPersistenceContextMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/CreatePanelSeedBankCommandContextMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/PlantManagerSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGloveSeedBankContext.cs", self.by_path)
        self.assertIn("Assets/Editor/GloveSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGuestPlayerSeedBankContext.cs", self.by_path)
        self.assertIn("Assets/Editor/GuestPlayerManagerSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankCardChooserContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankCardPlacementCancellationContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankResourceAnchorContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankPlantTransformationContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankCardAnimationRegistry.cs", self.by_path)
        self.assertIn("Assets/Editor/UIPlantCardAnimationRegistryMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankVaseContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankCooldownContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankCardInventoryContext.cs", self.by_path)
        self.assertIn("Assets/Editor/VaseSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/UIPlantCardNCSeedBankContextMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IBattlePlayerRosterPresentation.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/BattlePlayerRosterPresentationRegistry.cs", self.by_path)
        self.assertNotIn("Assets/Scripts/00_Core/MultiplayerCodePresentationRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/BattlePlayerListPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/LevelPresentationAdapterMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/StatsRecorder.cs", self.by_path)
        self.assertIn("Assets/Editor/StatsRecorderMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IWeatherStateProvider.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IWeatherPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/WeatherStateRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/WeatherPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/WeatherPresentationPortMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGlobalEffectPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IPvpTeamResolver.cs", self.by_path)
        self.assertIn("Assets/Editor/SkyManagerGameplayPortsMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/SkyManagerGameplayPortsAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IUIFocusOverlay.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/UIFocusOverlayAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/UIManagerFocusOverlayMigration.cs", self.by_path)
        self.assertNotIn("Assets/Editor/UIFocusOverlayMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMultiplayerCodePresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/MultiplayerCodePresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/MultiplayerCodePresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMultiplayerConnectionForms.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMultiplayerSessionService.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMultiplayerConnectionFeedback.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/MultiplayerConnectionFormsAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/MultiplayerConnectionFeedbackAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs", self.by_path)
        self.assertIn("Assets/Editor/MultiplayerConnectionArchitectureMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/MultiplayerSessionServiceTestDouble.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGlobalEffectState.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GlobalEffectStateRegistry.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GlobalEffectStateService.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IGlobalEffectStateUpdater.cs", self.by_path)
        self.assertIn("Assets/Editor/GlobalEffectStateServiceMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ProfileStorageService.cs", self.by_path)
        self.assertIn("Assets/Editor/ProfileStorageServiceMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/GameSettingsStore.cs", self.by_path)
        self.assertIn("Assets/Editor/GameSettingsStoreMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/LevelProgressStore.cs", self.by_path)
        self.assertIn("Assets/Editor/LevelProgressStoreMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankAuxiliaryPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/ISeedBankResourcePresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/SeedBankAuxiliaryPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/Plants/PlantPlacementRules.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IMapFocusPorts.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/Plants/PlantPlacementService.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IPlantPlacementContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IZombiePlacementContext.cs", self.by_path)
        self.assertIn("Assets/Scripts/01_Gameplay/Zombies/ZombiePlacementService.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/StatsAndAchievementStore.cs", self.by_path)
        self.assertIn("Assets/Editor/StatsAndAchievementStoreMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/SeedBankAuxiliaryPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Editor/BattleEntryPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/00_Core/IBattleEntryPresentation.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/BattleEntryPresentationAdapter.cs", self.by_path)
        self.assertIn("Assets/Editor/ShovelViewPresentationMigration.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/IShovelView.cs", self.by_path)
        self.assertIn("Assets/Scripts/05_UI/ShovelViewAdapter.cs", self.by_path)
        shovel_view = self.by_path["Assets/Scripts/05_UI/ShovelViewAdapter.cs"]
        self.assertIn("same-object Shovel cursor and visibility adapter", shovel_view["destination_candidate"])
        self.assertIn("inactive-in-hierarchy", shovel_view["migration_risk"])


    def test_achievement_presentation_refactor_has_explicit_script_ownership(self):
        expected = {
            "Assets/Editor/AcvmentManagerPresentationMigration.cs": "Editor tooling",
            "Assets/Scripts/00_Core/AchievementCatalog.cs": "Core services",
            "Assets/Scripts/00_Core/AchievementProgressService.cs": "Core services",
            "Assets/Scripts/00_Core/IAcvmentManagerView.cs": "Core contracts",
            "Assets/Scripts/00_Core/AcvmentManagerPresentationAdapter.cs": "UI presentation",
            "Assets/Scripts/01_Gameplay/World/LV.LevelMethodCatalog.cs": "World/level content",
            "Assets/Scripts/02_StartScene/StoreCatalog.cs": "Store/catalog domain",
            "Assets/Scripts/02_StartScene/StorePurchaseService.cs": "Store/purchase domain",
            "Assets/Scripts/01_Gameplay/World/TimetableWeatherCatalog.cs": "World/weather presentation",
            "Assets/Scripts/00_Core/DisplayResolutionOptionsCatalog.cs": "Core/display settings",
            "Assets/Scripts/00_Core/FrameRateCatalog.cs": "Core/display settings",
            "Assets/Scripts/03_Multiplayer/ChatCommandParser.cs": "Multiplayer/command parsing",
            "Assets/Scripts/00_Core/AudioClipCatalog.cs": "Core/audio catalog",
            "Assets/Scripts/00_Core/PlantUnlockService.cs": "Core/profile inventory",
            "Assets/Scripts/00_Core/PlantCatalog.cs": "Core/plant catalog",
            "Assets/Scripts/00_Core/ZombieCatalog.cs": "Core/zombie catalog",
            "Assets/Scripts/00_Core/CardDistributionService.cs": "Core/card distribution",
            "Assets/Scripts/01_Gameplay/World/MapCatalog.cs": "World/map catalog",
            "Assets/Scripts/01_Gameplay/World/MapSpatialQueryService.cs": "World/map spatial queries",
            "Assets/Scripts/01_Gameplay/World/GridSpatialQueryService.cs": "World/grid spatial queries",
            "Assets/Scripts/01_Gameplay/World/PlantSpatialQueryService.cs": "World/plant spatial queries",
            "Assets/Scripts/01_Gameplay/World/GridSelectionService.cs": "World/grid selection",
            "Assets/Scripts/01_Gameplay/World/ObstacleQueryService.cs": "World/obstacle queries",
            "Assets/Scripts/01_Gameplay/World/WaveTimingPolicy.cs": "World/wave timing",
            "Assets/Scripts/01_Gameplay/World/WaveWeightCalculator.cs": "World/wave weights",
            "Assets/Scripts/01_Gameplay/World/WaveDurationCalculator.cs": "World/wave timing",
            "Assets/Scripts/01_Gameplay/World/MapLightPresenter.cs": "World/map light presentation",
            "Assets/Editor/MapLightPresenterMigration.cs": "Editor/map light presentation validation",
            "Assets/Scripts/01_Gameplay/World/SkyWeatherPolicy.cs": "World/weather gameplay policy",
            "Assets/Editor/SkyWeatherPolicyMigration.cs": "Editor/weather policy validation",
            "Assets/Scripts/00_Core/ZombieSpatialQueryService.cs": "Core/zombie spatial queries",
            "Assets/Editor/ZombieSpatialQueryServiceMigration.cs": "Editor/zombie spatial query validation",
            "Assets/Scripts/00_Core/ZombieManager.SpatialQueries.cs": "Core/zombie spatial-query facade",
            "Assets/Scripts/00_Core/ZombieManager.Spawning.cs": "Core/zombie spawning orchestration",
            "Assets/Scripts/00_Core/ZombieManager.Lifecycle.cs": "Core/zombie lifecycle and death events",
            "Assets/Editor/ZombieManagerLifecyclePartialMigration.cs": "Editor/zombie manager lifecycle partial validation",
            "Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs": "UI/display settings partial",
            "Assets/Editor/SetPanelDisplaySettingsPartialMigration.cs": "Editor/SetPanel display settings partial validation",
            "Assets/Scripts/05_UI/SetPanel.MoreOptions.cs": "UI/more-options partial",
            "Assets/Editor/SetPanelMoreOptionsPartialMigration.cs": "Editor/SetPanel more-options partial validation",
            "Assets/Scripts/05_UI/SeedBank.Selection.cs": "UI/SeedBank selection partial",
            "Assets/Editor/SeedBankSelectionPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/SeedBank.Placement.cs": "UI/SeedBank placement facade partial",
            "Assets/Editor/SeedBankPlacementPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/SeedBank.DropCards.cs": "UI/SeedBank drop-card lifecycle and spawn partial",
            "Assets/Editor/SeedBankDropCardsPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/SeedBank.Presentation.cs": "UI/SeedBank presentation and movement partial",
            "Assets/Editor/SeedBankPresentationPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/PlantCard.Selection.cs": "UI/PlantCard selection partial",
            "Assets/Editor/PlantCardSelectionPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/PlantCard.Cooldown.cs": "UI/PlantCard cooldown partial",
            "Assets/Editor/PlantCardCooldownPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/PlantCard.Placement.cs": "UI/PlantCard placement partial",
            "Assets/Editor/PlantCardPlacementPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/PlantCard.Initialization.cs": "UI/PlantCard initialization partial",
            "Assets/Editor/PlantCardInitializationPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/PlantCard.Presentation.cs": "UI/PlantCard spawn presentation partial",
            "Assets/Editor/PlantCardPresentationPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/PlantCard.Network.cs": "UI/PlantCard network and drop lifecycle partial",
            "Assets/Editor/PlantCardNetworkPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/00_Core/AudioService.cs": "Core audio playback service",
            "Assets/Scripts/00_Core/AudioSettingsAdapter.cs": "Core audio settings adapter",
            "Assets/Editor/AudioServiceMigration.cs": "Editor tooling",
            "Assets/Scripts/01_Gameplay/World/SkyManager.Weather.cs": "World/SkyManager weather partial",
            "Assets/Editor/SkyManagerWeatherPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/01_Gameplay/World/SkyManager.Time.cs": "World/SkyManager time partial",
            "Assets/Scripts/01_Gameplay/World/SkyManager.Wind.cs": "World/SkyManager wind and lightning partial",
            "Assets/Editor/SkyManagerWorldSystemsPartialMigration.cs": "Editor tooling",
            "Assets/Scripts/05_UI/CreatePanel.Navigation.cs": "UI/CreatePanel navigation partial",
            "Assets/Scripts/05_UI/CreatePanel.WorldSettings.cs": "UI/CreatePanel world settings partial",
            "Assets/Scripts/05_UI/CreatePanel.GridEditing.cs": "UI/CreatePanel grid editing partial",
            "Assets/Scripts/05_UI/CreatePanel.EntityEditing.cs": "UI/CreatePanel entity editing partial",
            "Assets/Scripts/05_UI/CreatePanel.Persistence.cs": "UI/CreatePanel persistence partial",
            "Assets/Editor/CreatePanelPartialMigration.cs": "Editor tooling",
            "Assets/Editor/CreatePanelSeedBankContextTestView.cs": "Editor-only test view",
            "Assets/Scripts/01_Gameplay/Plants/PlantBehaviorPolicy.cs": "Plants/behavior policy",
            "Assets/Editor/PlantBehaviorPolicyMigration.cs": "Editor/plant behavior policy validation",
            "Assets/Scripts/00_Core/ZombieRegistryService.cs": "Core/zombie registry",
            "Assets/Editor/ZombieRegistryServiceMigration.cs": "Editor/zombie registry validation",
            "Assets/Scripts/00_Core/ZombieFactory.cs": "Core/zombie factory",
            "Assets/Editor/ZombieFactoryMigration.cs": "Editor/zombie factory validation",
            "Assets/Scripts/00_Core/ZombieNetworkAdapter.cs": "Core/zombie network adapter",
            "Assets/Editor/ZombieNetworkAdapterMigration.cs": "Editor/zombie network adapter validation",
            "Assets/Scripts/00_Core/PlantFactory.cs": "Core/plant factory",
            "Assets/Editor/PlantFactoryMigration.cs": "Editor/plant factory validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieMovementPolicy.cs": "Zombies/movement policy",
            "Assets/Editor/ZombieMovementPolicyMigration.cs": "Editor/zombie movement policy validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieDamagePolicy.cs": "Zombies/damage policy",
            "Assets/Editor/ZombieDamagePolicyMigration.cs": "Editor/zombie damage policy validation",
            "Assets/Scripts/01_Gameplay/World/LVManager.Waves.cs": "GameplayWorld/LVManager wave lifecycle partial",
            "Assets/Editor/LVManagerWavesPartialMigration.cs": "Editor/LVManager wave partial validation",
            "Assets/Scripts/01_Gameplay/World/PoolRegistry.cs": "GameplayWorld/prefab pool registry",
            "Assets/Scripts/01_Gameplay/World/PoolSceneParenting.cs": "GameplayWorld/runtime scene parenting",
            "Assets/Editor/PoolRegistryMigration.cs": "Editor/pool registry validation",
            "Assets/Scripts/00_Core/PlayerResourceLedger.cs": "Core/player resource ledger",
            "Assets/Scripts/03_Multiplayer/PlayerManager.Resources.cs": "Multiplayer / PlayerManager resource facade partial",
            "Assets/Editor/PlayerManagerResourcesPartialMigration.cs": "Editor tooling",
            "Assets/Editor/PlayerResourceLedgerMigration.cs": "Editor/player resource ledger validation",
            "Assets/Scripts/01_Gameplay/Plants/PlantDamagePolicy.cs": "Gameplay/plants/environmental damage policy",
            "Assets/Editor/PlantDamagePolicyMigration.cs": "Editor/plant damage policy validation",
            "Assets/Scripts/00_Core/GameManager.Startup.cs": "Core/GameManager startup lifecycle partial",
            "Assets/Editor/GameManagerStartupPartialMigration.cs": "Editor/GameManager startup partial validation",
            "Assets/Scripts/00_Core/GameManager.CustomContent.cs": "Core/GameManager custom content partial",
            "Assets/Scripts/00_Core/GameManager.Progress.cs": "Core/GameManager progression partial",
            "Assets/Scripts/00_Core/GameManager.Profile.cs": "Core/GameManager profile partial",
            "Assets/Editor/GameManagerProfilePartialMigration.cs": "Editor/GameManager profile partial validation",
            "Assets/Scripts/01_Gameplay/World/LVManager.GameOver.cs": "Gameplay/world/LVManager game over partial",
            "Assets/Editor/LVManagerGameOverPartialMigration.cs": "Editor/LVManager game over partial validation",
            "Assets/Scripts/01_Gameplay/World/LVManager.Lifecycle.cs": "Gameplay/world/LVManager lifecycle partial",
            "Assets/Editor/LVManagerLifecyclePartialMigration.cs": "Editor/LVManager lifecycle partial validation",
            "Assets/Editor/GameManagerProgressPartialMigration.cs": "Editor/GameManager progression partial validation",
            "Assets/Editor/GameManagerCustomContentPartialMigration.cs": "Editor/GameManager custom content partial validation",
            "Assets/Scripts/01_Gameplay/Plants/PlantBase.StatusEffects.cs": "Gameplay/plants/status effects partial",
            "Assets/Editor/PlantBaseStatusEffectsPartialMigration.cs": "Editor/PlantBase status effects partial validation",
            "Assets/Scripts/01_Gameplay/Plants/PlantBase.Presentation.cs": "Gameplay/plants/presentation partial",
            "Assets/Editor/PlantBasePresentationPartialMigration.cs": "Editor/PlantBase presentation partial validation",
            "Assets/Scripts/01_Gameplay/Plants/PlantBase.Placement.cs": "Gameplay/plants/placement partial",
            "Assets/Editor/PlantBasePlacementPartialMigration.cs": "Editor/PlantBase placement partial validation",
            "Assets/Scripts/01_Gameplay/Plants/PlantBase.Combat.cs": "Gameplay/plants/combat partial",
            "Assets/Editor/PlantBaseCombatPartialMigration.cs": "Editor/PlantBase combat partial validation",
            "Assets/Scripts/01_Gameplay/Plants/PlantBase.Network.cs": "Gameplay/plants/network partial",
            "Assets/Editor/PlantBaseNetworkPartialMigration.cs": "Editor/PlantBase network partial validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieBase.StatusEffects.cs": "Gameplay/zombies/status effects partial",
            "Assets/Editor/ZombieBaseStatusEffectsPartialMigration.cs": "Editor/ZombieBase status effects partial validation",
            "Assets/Scripts/01_Gameplay/World/LVManager.Startup.cs": "GameplayWorld/LVManager startup partial",
            "Assets/Editor/LVManagerStartupPartialMigration.cs": "Editor/LVManager startup partial validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieBase.Movement.cs": "Gameplay/zombies/movement partial",
            "Assets/Editor/ZombieBaseMovementPartialMigration.cs": "Editor/ZombieBase movement partial validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieBase.Combat.cs": "Gameplay/zombies/combat partial",
            "Assets/Editor/ZombieBaseCombatPartialMigration.cs": "Editor/ZombieBase combat partial validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieBase.Presentation.cs": "Gameplay/zombies/presentation partial",
            "Assets/Editor/ZombieBasePresentationPartialMigration.cs": "Editor/ZombieBase presentation partial validation",
            "Assets/Scripts/01_Gameplay/Zombies/ZombieBase.Network.cs": "Gameplay/zombies/network partial",
            "Assets/Editor/ZombieBaseNetworkPartialMigration.cs": "Editor/ZombieBase network partial validation",
            "Assets/Editor/FrontendOptionalScenesMigration.cs": "Editor tooling",
            "Assets/Scripts/00_Core/PvzRunTelemetry.cs": "Core/global services",
        }
        for script, area in expected.items():
            with self.subTest(script=script):
                self.assertEqual(area, self.by_path[script]["area"])
                self.assertNotEqual("Needs semantic ownership review", self.by_path[script]["destination_candidate"])

    def test_level_method_catalog_has_explicit_ownership(self):
        row = self.by_path["Assets/Scripts/01_Gameplay/World/LV.LevelMethodCatalog.cs"]
        self.assertIn("125-ID dispatch table", row["refactor_direction"])
        self.assertIn("il2cpp-preservation", row["risk_tags"])

    def test_every_current_script_has_a_classified_area_and_ownership_decision(self):
        for row in self.rows:
            with self.subTest(script=row["script_path"]):
                self.assertTrue(row["area"])
                self.assertNotEqual("unclassified", row["area"])
                self.assertTrue(row["destination_candidate"])
                self.assertTrue(row["migration_risk"])


if __name__ == "__main__":
    unittest.main()
