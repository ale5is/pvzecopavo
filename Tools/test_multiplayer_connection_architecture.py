#!/usr/bin/env python3
"""Guard the scene-owned multiplayer forms and session-service boundary."""
from pathlib import Path
import csv
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
UI_PATH = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs"
FORMS_PATH = ROOT / "Assets/Scripts/05_UI/MultiplayerConnectionFormsAdapter.cs"
FORMS_CONTRACT_PATH = ROOT / "Assets/Scripts/00_Core/IMultiplayerConnectionForms.cs"
SESSION_PATH = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs"
SESSION_CONTRACT_PATH = ROOT / "Assets/Scripts/00_Core/IMultiplayerSessionService.cs"
FEEDBACK_PATH = ROOT / "Assets/Scripts/05_UI/MultiplayerConnectionFeedbackAdapter.cs"
FEEDBACK_CONTRACT_PATH = ROOT / "Assets/Scripts/00_Core/IMultiplayerConnectionFeedback.cs"
UI_MANAGER_PATH = ROOT / "Assets/Scripts/00_Core/UIManager.cs"
LOG_PANEL_PATH = ROOT / "Assets/Scripts/05_UI/LogPanel.cs"
LOG_PANEL_CONTRACT_PATH = ROOT / "Assets/Scripts/00_Core/ILogPanelPresentation.cs"
LOG_PANEL_REGISTRY_PATH = ROOT / "Assets/Scripts/00_Core/LogPanelPresentationRegistry.cs"
CLIENT_PATH = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"
SCENE_PATH = ROOT / "Assets/Scenes/GameplayUI.unity"


def method_body(source: str, signature: str) -> str:
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method body: {signature}")


class MultiplayerConnectionArchitectureTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ui = UI_PATH.read_text(encoding="utf-8")
        cls.forms = FORMS_PATH.read_text(encoding="utf-8")
        cls.forms_contract = FORMS_CONTRACT_PATH.read_text(encoding="utf-8")
        cls.session = SESSION_PATH.read_text(encoding="utf-8")
        cls.session_contract = SESSION_CONTRACT_PATH.read_text(encoding="utf-8")
        cls.feedback = FEEDBACK_PATH.read_text(encoding="utf-8")
        cls.feedback_contract = FEEDBACK_CONTRACT_PATH.read_text(encoding="utf-8")
        cls.ui_manager = UI_MANAGER_PATH.read_text(encoding="utf-8")
        cls.log_panel = LOG_PANEL_PATH.read_text(encoding="utf-8")
        cls.log_panel_contract = LOG_PANEL_CONTRACT_PATH.read_text(encoding="utf-8")
        cls.log_panel_registry = LOG_PANEL_REGISTRY_PATH.read_text(encoding="utf-8")
        cls.client = CLIENT_PATH.read_text(encoding="utf-8")
        cls.scene = SCENE_PATH.read_text(encoding="utf-8")

    def test_multiplayer_ui_is_a_unityevent_facade_not_a_scene_or_service_owner(self):
        self.assertIn("IMultiplayerConnectionForms", self.ui)
        self.assertIn("IMultiplayerSessionService", self.ui)
        self.assertIn("IMultiplayerConnectionFeedback", self.ui)
        self.assertIn("IMultiplayerCodePresentation", self.ui)
        for forbidden in ("GameManager", "OnlineNetworkServer", "OnlineNetworkClient", "NetworkManager",
                          "TMP_InputField", "TMP_Text", "UnityWebRequest", "SetActive(", "relayMaxConnections"):
            self.assertNotIn(forbidden, self.ui)
        for public_method in ("OpenHostCanvas", "CloseHostCanvas", "OpenJoinCanvas", "CloseJoinCanvas",
                              "OpenRelayHostCanvas", "CloseRelayHostCanvas", "OpenRelayJoinCanvas",
                              "CloseRelayJoinCanvas", "CreateGame", "JoinGame", "CreateRelayGame",
                              "JoinRelayGame", "ConnectSuccess", "ReJoinGame", "LeaveGame"):
            self.assertRegex(self.ui, rf"public (?:async )?void {public_method}\(")
        initialize = method_body(self.ui, "private void InitializeFields()")
        self.assertIn("MultiplayerConnectionFormsAdapter is not assigned", initialize)
        self.assertIn("MultiplayerSessionService is not assigned", initialize)
        self.assertIn("MultiplayerConnectionFeedbackAdapter is not assigned", initialize)
        self.assertIn("UIManager.Instance?.MultiplayerCodePresentation", self.ui)
        self.assertIn("ResolveMultiplayerCodePresentation", self.ui_manager)
        self.assertIn("MultiplayerCodePresentation", self.ui_manager)
        self.assertNotIn("codePresentationComponent", self.ui)

    def test_forms_adapter_is_the_four_presenter_compatibility_coordinator(self):
        for presenter, field in (
            ("LocalHostConnectionFormPresenter", "localHostPresenter"),
            ("LocalJoinConnectionFormPresenter", "localJoinPresenter"),
            ("RelayHostConnectionFormPresenter", "relayHostPresenter"),
            ("RelayJoinConnectionFormPresenter", "relayJoinPresenter"),
        ):
            self.assertIn(f"[SerializeField] private {presenter} {field};", self.forms)
        self.assertIn("void Initialize()", self.forms)
        self.assertIn("void Show(MultiplayerConnectionForm form)", self.forms)
        self.assertIn("LocalHostConnectionInput ReadLocalHost()", self.forms)
        self.assertIn("LocalJoinConnectionInput ReadLocalJoin()", self.forms)
        self.assertIn("RelayJoinConnectionInput ReadRelayJoin()", self.forms)
        self.assertIn("bool TryGetPort(MultiplayerConnectionForm form, out int port)", self.forms)
        self.assertIn("SetLocalHostAddressIfEmpty", self.forms)
        self.assertNotIn("TMP_InputField", self.forms)
        self.assertNotIn("TMP_Text", self.forms)
        self.assertIn("[SerializeField] private int defaultPort = 7777;", self.forms)
        self.assertIn("public enum MultiplayerConnectionForm", self.forms_contract)

    def test_session_service_is_the_only_runtime_connection_to_network_and_http_services(self):
        self.assertIn("IMultiplayerSessionService", self.session)
        for concrete in ("GameManager.Instance", "OnlineNetworkServer.Instance", "OnlineNetworkClient.Instance",
                         "NetworkManager.Singleton", "UnityWebRequest.Get(\"https://api.ipify.org\")"):
            self.assertIn(concrete, self.session)
        self.assertNotIn("OnlineNetworkServer", self.ui)
        self.assertNotIn("OnlineNetworkClient", self.ui)
        self.assertNotIn("NetworkManager", self.ui)
        self.assertIn("FetchPublicIpAddress", self.session_contract)
        self.assertIn("CancelPublicIpAddress", self.session_contract)
        self.assertIn("CanStartSession", self.session_contract)
        self.assertIn("StartRelayHostAsync(string password)", self.session_contract)
        self.assertIn("Mathf.Clamp(relayMaxConnections, 1, 100)", self.session)
        self.assertIn("IPAddress.TryParse", self.session)
        self.assertNotIn("IPAddress.TryParse", self.ui)
        self.assertIn("forms.TryGetPort", self.ui)
        cancel_client = method_body(self.session, "public void CancelPendingClientJoin()")
        self.assertIn("client.CancelPendingClientJoin()", cancel_client)
        self.assertIn("manager.IsClient && !manager.IsServer", cancel_client)
        self.assertIn("manager.Shutdown()", cancel_client)
        cancel_ip = method_body(self.session, "public void CancelPublicIpAddress()")
        self.assertIn("publicIpRequestGeneration++", cancel_ip)
        self.assertIn("request.Abort()", cancel_ip)
        self.assertIn("generation != publicIpRequestGeneration", method_body(self.session, "public IEnumerator FetchPublicIpAddress("))
        self.assertIn("if (this == null || !isActiveAndEnabled)", method_body(self.session, "public IEnumerator FetchPublicIpAddress("))
        local_host = method_body(self.session, "public async Task<MultiplayerSessionResult> StartLocalHostAsync(")
        relay_host = method_body(self.session, "public async Task<MultiplayerSessionResult> StartRelayHostAsync(")
        relay_join = method_body(self.session, "public async Task<MultiplayerSessionResult> JoinRelayAsync(")
        self.assertIn("!isActiveAndEnabled", local_host)
        self.assertIn("!isActiveAndEnabled", relay_host)
        self.assertIn("!isActiveAndEnabled", relay_join)
        self.assertIn("CloseServer(server)", local_host)
        self.assertIn("CloseServer(server)", relay_host)
        self.assertIn("client.CancelPendingClientJoin()", relay_join)
        self.assertIn("SessionService?.CancelPublicIpAddress()", method_body(self.ui, "private void InvalidatePendingViewOperations(bool preserveConnectedClientDuringSceneTransition = false)"))

    def test_network_client_emits_events_without_direct_ui_dependencies(self):
        self.assertNotIn("UIManager", self.client)
        self.assertNotIn("MultiplayerUI", self.client)
        for event_name in ("ConnectionEstablished", "ConnectionMessageRequested", "ConnectionConfirmRequested"):
            self.assertIn(event_name, self.client)
            self.assertIn(event_name, self.session_contract)
            self.assertIn(event_name, self.session)
        self.assertIn("EnsureClientEventSubscription", self.session)
        self.assertIn("ReferenceEquals(client, subscribedClient)", self.session)
        self.assertIn("if (!isActiveAndEnabled)", self.session)
        self.assertIn("ReferenceEquals(subscribedClient, null)", self.session)
        service_disable = method_body(self.session, "private void OnDisable()")
        self.assertIn("CancelPublicIpAddress()", service_disable)
        self.assertIn("CancelPendingRelayHost()", service_disable)
        self.assertIn("CancelPendingClientJoin()", service_disable)
        self.assertIn("UnsubscribeClientEvents()", service_disable)
        self.assertIn("ConnectionMessageRequested?.Invoke", self.session)
        self.assertIn("IMultiplayerConnectionFeedback", self.feedback_contract)
        self.assertIn("UIManager.Instance.LogPanel", self.feedback)
        self.assertIn("ReconnectRequested?.Invoke()", self.feedback)
        self.assertIn("SubscribeConnectionEvents", self.ui)
        self.assertIn("HandleReconnectRequested", self.ui)
        self.assertIn("SessionService?.CanStartSession == true", self.ui)

    def test_log_panel_feedback_is_interface_composed_even_while_the_view_is_inactive(self):
        self.assertIn("public ILogPanelPresentation LogPanel => LogPanelPresentationRegistry.Current", self.ui_manager)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.ui_manager)
        self.assertIn("OfType<ILogPanelPresentation>()", self.ui_manager)
        self.assertIn("LogPanelPresentationRegistry.Register", self.ui_manager)
        self.assertIn("LogPanelPresentationRegistry.Unregister", self.ui_manager)
        self.assertNotIn("[SerializeField] public LogPanel LogPanel", self.ui_manager)
        self.assertIn("MonoBehaviour, ILogPanelPresentation", self.log_panel)
        self.assertIn("Action confirmAction", self.log_panel)
        self.assertIn("void SetButtonText(string text)", self.log_panel_contract)
        self.assertIn("void SetButtonVisible(bool visible)", self.log_panel_contract)
        self.assertIn("RuntimeInitializeLoadType.SubsystemRegistration", self.log_panel_registry)
        self.assertIn("ILogPanelPresentation panel", self.feedback)
        self.assertNotIn("LogPanel panel", self.feedback)

    def test_multiplayer_adapters_are_scene_owned_not_duplicated_in_prefabs(self):
        script_paths = (
            "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs",
            "Assets/Scripts/05_UI/MultiplayerConnectionFormsAdapter.cs",
            "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerSessionService.cs",
            "Assets/Scripts/05_UI/MultiplayerConnectionFeedbackAdapter.cs",
        )
        prefabs = list((ROOT / "Assets").rglob("*.prefab"))
        for script_path in script_paths:
            meta = (ROOT / (script_path + ".meta")).read_text(encoding="utf-8")
            guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta).group(1)
            owners = [prefab for prefab in prefabs if f"guid: {guid}" in prefab.read_text(encoding="utf-8", errors="ignore")]
            self.assertEqual([], owners, f"{script_path} unexpectedly duplicated into a prefab")

    def test_relay_navigation_cancels_pending_service_operations_and_prevents_duplicate_clicks(self):
        invalidate = method_body(self.ui, "private void InvalidatePendingViewOperations(bool preserveConnectedClientDuringSceneTransition = false)")
        self.assertIn("connectionViewGeneration++", invalidate)
        self.assertIn("StopCoroutine(publicIpCoroutine)", invalidate)
        self.assertIn("SessionService?.CancelPendingRelayHost()", invalidate)
        self.assertIn("SessionService?.CancelPendingClientJoin()", invalidate)
        self.assertIn("if (isJoiningLocalGame)", invalidate)
        host = method_body(self.ui, "public void CreateRelayGame()")
        self.assertIn("if (isCreatingRelayGame)", host)
        join = method_body(self.ui, "public void JoinRelayGame()")
        self.assertIn("if (isJoiningRelayGame)", join)
        self.assertIn("catch (Exception exception)", method_body(self.ui, "private async Task JoinRelayGameAsync("))
        local_join = method_body(self.ui, "public void JoinGame()")
        self.assertIn("if (isJoiningLocalGame)", local_join)
        self.assertIn("forms.Hide(MultiplayerConnectionForm.LocalJoin)", local_join)
        status = method_body(self.ui, "private void ShowFormStatus(")
        self.assertIn("Forms?.SetStatus(form, message) != true", status)
        self.assertIn("ConnectionFeedback?.ShowMessage(message, false)", status)

    def test_relay_join_remains_cancellable_until_connection_terminal_event(self):
        join = method_body(self.ui, "private async Task JoinRelayGameAsync(")
        self.assertIn("bool clientStartAccepted = false", join)
        self.assertIn("clientStartAccepted = true", join)
        self.assertIn("&& !clientStartAccepted", join)
        self.assertIn("isJoiningRelayGame = false", method_body(self.ui, "public void ConnectSuccess()"))
        self.assertIn("isJoiningRelayGame = false", method_body(self.ui, "private void HandleConnectionMessageRequested("))
        self.assertIn("isJoiningRelayGame = false", method_body(self.ui, "private void HandleConnectionConfirmRequested()"))

    def test_lan_join_remains_cancellable_until_connection_terminal_event(self):
        join = method_body(self.ui, "public void JoinGame()")
        self.assertIn("if (isJoiningLocalGame)", join)
        self.assertIn("isJoiningLocalGame = true", join)
        self.assertIn("forms.Hide(MultiplayerConnectionForm.LocalJoin)", join)
        self.assertNotIn("CloseJoinCanvas()", join)
        invalidate = method_body(self.ui, "private void InvalidatePendingViewOperations(bool preserveConnectedClientDuringSceneTransition = false)")
        self.assertIn("if (isJoiningLocalGame)", invalidate)
        self.assertIn("SessionService?.CancelPendingClientJoin()", invalidate)
        self.assertIn("isJoiningLocalGame = false", method_body(self.ui, "public void ConnectSuccess()"))

    def test_failed_code_presentation_closes_session_and_destroyed_ui_cannot_reopen_a_form(self):
        host = method_body(self.ui, "private async Task CreateRelayGameAsync(")
        self.assertIn("if (!presentationReady)", host)
        self.assertIn("sessions.Leave()", host)
        self.assertIn("viewGeneration != connectionViewGeneration", host)
        self.assertIn("this == null", host)
        join = method_body(self.ui, "private async Task JoinRelayGameAsync(")
        self.assertIn("attemptGeneration != relayJoinAttemptGeneration", join)
        self.assertIn("sessions.CancelPendingClientJoin()", join)

    def test_network_client_relay_allocation_is_generation_guarded_after_each_await(self):
        relay = method_body(self.client, "public async System.Threading.Tasks.Task<bool> JoinRelayGame(")
        self.assertIn("int generation = ++relayJoinGeneration", relay)
        self.assertGreaterEqual(relay.count("IsRelayJoinCurrent(generation, gm, manager)"), 2)
        self.assertIn("if (generation == relayJoinGeneration)", relay)
        cancel = method_body(self.client, "public void CancelPendingClientJoin()")
        self.assertIn("relayJoinGeneration++", cancel)
        self.assertIn("manager.Shutdown()", cancel)
        local = method_body(
            self.client,
            "public bool JoinGame(\n        IPAddress ip,\n        int port,\n        string passWord,\n        string securityDirectory)")
        self.assertIn("return false", local)
        self.assertIn("return true", local)

    def test_failed_client_start_and_component_destruction_release_network_listeners(self):
        local = method_body(
            self.client,
            "public bool JoinGame(\n        IPAddress ip,\n        int port,\n        string passWord,\n        string securityDirectory)")
        self.assertGreaterEqual(local.count("CleanupFailedClientStart(manager)"), 2)
        relay = method_body(self.client, "public async System.Threading.Tasks.Task<bool> JoinRelayGame(")
        self.assertIn("CleanupFailedClientStart(manager)", relay)
        cleanup = method_body(self.client, "private void CleanupFailedClientStart(NetworkManager manager)")
        for cleanup_step in ("manager.Shutdown()", "StopWaitConnect()", "UnregisterNetworkCallbacks()",
                             "UnregisterMessageHandler()", "ClearPendingPlayerInfo()"):
            self.assertIn(cleanup_step, cleanup)
        destroy = method_body(self.client, "private void OnDestroy()")
        self.assertIn("CancelPendingClientJoin()", destroy)
        self.assertIn("bool clientOnlySession = manager != null && manager.IsClient && !manager.IsServer", destroy)
        self.assertIn("else if (clientOnlySession)", destroy)
        self.assertIn("CloseClient()", destroy)
        self.assertIn("UnregisterNetworkCallbacks()", destroy)
        cancel = method_body(self.client, "public void CancelPendingClientJoin()")
        self.assertLess(cancel.index("UnregisterNetworkCallbacks()"), cancel.index("manager.Shutdown()"))
        close = method_body(self.client, "public void CloseClient()")
        self.assertLess(close.index("UnregisterNetworkCallbacks()"), close.index("manager.Shutdown()"))

    def test_scene_binding_report_matches_the_four_roots_nine_inputs_and_four_null_statuses(self):
        report = ROOT / "AuditReports/58-multiplayer-connection-forms-bindings.csv"
        self.assertTrue(report.is_file(), "Run Unity migration and the exact connection binding report generator first")
        with report.open(encoding="utf-8-sig", newline="") as stream:
            rows = list(csv.DictReader(stream))
        bound = {row["property_path"]: row["target_file_id"] for row in rows if row["target_file_id"] != "0"}
        self.assertEqual({
            "LocalHostConnectionFormPresenter.root": "160702175",
            "LocalHostConnectionFormPresenter.addressInput": "2118488488",
            "LocalHostConnectionFormPresenter.portInput": "1339219824",
            "LocalHostConnectionFormPresenter.passwordInput": "1570423566",
            "LocalJoinConnectionFormPresenter.root": "1451",
            "LocalJoinConnectionFormPresenter.addressInput": "1994178970",
            "LocalJoinConnectionFormPresenter.portInput": "1855897975",
            "LocalJoinConnectionFormPresenter.passwordInput": "112486459",
            "RelayHostConnectionFormPresenter.root": "1910760105",
            "RelayHostConnectionFormPresenter.passwordInput": "1100387161",
            "RelayJoinConnectionFormPresenter.root": "1450873265",
            "RelayJoinConnectionFormPresenter.codeInput": "1303685558",
            "RelayJoinConnectionFormPresenter.passwordInput": "705957819",
        }, bound)
        null_status = {row["property_path"] for row in rows if row["target_file_id"] == "0"}
        self.assertEqual({
            "LocalHostConnectionFormPresenter.statusText",
            "LocalJoinConnectionFormPresenter.statusText",
            "RelayHostConnectionFormPresenter.statusText",
            "RelayJoinConnectionFormPresenter.statusText",
        }, null_status)

    def test_scene_owned_session_feedback_and_code_adapters_are_bound_to_canvas(self):
        report = ROOT / "AuditReports/59-multiplayer-connection-service-bindings.csv"
        self.assertTrue(report.is_file(), "Run the connection architecture report generator first")
        with report.open(encoding="utf-8-sig", newline="") as stream:
            rows = list(csv.DictReader(stream))
        self.assertEqual({
            "sessionServiceComponent": ("MultiplayerSessionService", "196579833", "", "IMultiplayerSessionService"),
            "connectionFeedbackComponent": ("MultiplayerConnectionFeedbackAdapter", "196579835", "", "IMultiplayerConnectionFeedback"),
            "codePresentationProvider": ("UIManager cached Canvas provider", "196579832", "resolved during UIManager.Awake", "IMultiplayerCodePresentation"),
            "logPanelProvider": ("LogPanelPresentationRegistry", "", "runtime registration from inactive child hierarchy", "ILogPanelPresentation"),
            "relayMaxConnections": ("serialized Relay capacity", "", "3", "int range 1..100 (scene override or component default)"),
        }, {row["property_path"]: (row["target_component"], row["target_file_id"], row["configuration_value"], row["contract"]) for row in rows})
        for component_id in ("196579832", "196579833", "196579834", "196579835"):
            self.assertRegex(self.scene, rf"(?m)^  - component: \{{fileID: {component_id}\}}$")

    def test_editor_migration_preserves_eight_persistent_events_and_reports_playmode_limit(self):
        with (ROOT / "AuditReports/15-unityevent-target-resolution.csv").open(encoding="utf-8-sig", newline="") as stream:
            events = list(csv.DictReader(stream))
        targets = [row["method"] for row in events if row["target_file_id"] == "196579827"]
        self.assertEqual({"JoinGame", "CreateGame", "CloseJoinCanvas", "CloseRelayHostCanvas",
                          "CreateRelayGame", "CloseRelayJoinCanvas", "CloseHostCanvas", "JoinRelayGame"}, set(targets))
        self.assertEqual(8, len(targets))
        summary = (ROOT / "AuditReports/UnityEditor/MultiplayerConnectionArchitecture-migration-summary.md").read_text(encoding="utf-8")
        self.assertIn("persistent UnityEvent before/after migration comparison: PASS", summary)
        self.assertIn("No live Relay service or Play Mode connection was executed", summary)
        self.assertIn("The client no longer references UIManager or MultiplayerUI", summary)
        self.assertIn("New connection feedback adapter identity", summary)
        self.assertIn("Migration rollback restores the exact original scene bytes", summary)
        self.assertIn("Unity YAML whitespace suffixes are restored", summary)
        self.assertIn("OnlineNetworkClient-to-session event forwarding exactly once", summary)
        self.assertIn("Feedback Preview Scene verifies actual LogPanel display/confirmation and reconnect gating", summary)
        self.assertIn("Errors fall back to the existing LogPanel", summary)
        self.assertIn("Existing error display chain is preserved and validated", summary)
        self.assertIn("serialized RectTransform, Button, Image, TMP, sprite references", summary)
        self.assertIn("source Button fileID, owning form root, listener index, target and method", summary)
        self.assertIn("client-instance replacement, disabled/destroyed-client cleanup, and the actual connection-established, server-rejection and timeout event producers", summary)
        self.assertIn("closes a connected client-only session without shutting down a host/server role", summary)
        self.assertIn("Relay max-connections configuration moved from MultiplayerUI to MultiplayerSessionService", summary)
        self.assertIn("Disabling/destroying the session service aborts pending public-IP HTTP, Relay host allocation and client-only join handshakes", summary)
        self.assertIn("post-await guards close a host or cancel a client if the service became inactive before completion", summary)
        with (ROOT / "AuditReports/UnityEditor/MultiplayerConnectionStatus-TMP-inventory.csv").open(encoding="utf-8", newline="") as stream:
            status_texts = list(csv.DictReader(stream))
        self.assertTrue(status_texts)
        self.assertFalse(any(
            re.search(r"status|error|message|feedback", row["text_object"], re.IGNORECASE) and not row["input_field_owner"]
            for row in status_texts
        ))
        migration = (ROOT / "Assets/Editor/MultiplayerConnectionArchitectureMigration.cs").read_text(encoding="utf-8")
        self.assertIn("ValidateConnectionFormPresenterBindings", migration)
        self.assertIn("VerifyConnectionFormsPreviewContract", migration)
        self.assertIn("CapturePersistentEvents", migration)
        self.assertIn("CaptureSerializedObjectState", migration)
        self.assertIn("CaptureCodePresentationState", migration)
        self.assertIn("SerializePropertyValue", migration)
        self.assertIn("ValidateLogPanelFeedbackBinding", migration)
        self.assertIn("WriteConnectionStatusTextInventory", migration)
        self.assertIn('GetPersistentMethodName(0) != "Confirm"', migration)
        self.assertIn('"388361120", "JoinGame"', migration)
        self.assertIn("button.transform.IsChildOf(expectedRoots[expected.Key].transform)", migration)
        self.assertIn("VerifySessionServiceEventForwardingPreview", migration)
        self.assertIn("Replacing OnlineNetworkClient left the session service subscribed to the previous client instance", migration)
        self.assertIn("Session service attached duplicate handlers to OnlineNetworkClient", migration)
        self.assertIn("A disabled session service re-subscribed when an operation attempted to ensure client events", migration)
        self.assertIn("Session service retained a destroyed OnlineNetworkClient reference", migration)
        self.assertIn("Destroyed OnlineNetworkClient retained managed subscribers in its three connection events", migration)
        self.assertIn("Public-IP cancellation did not invalidate the pending request generation", migration)
        self.assertIn("Disabled session service started a public-IP HTTP request instead of failing without network activity", migration)
        self.assertIn("The real server-rejection producer did not forward its message and reconnect flag through the session service", migration)
        self.assertIn("The real connection-timeout producer did not forward ConnectionConfirmRequested exactly once", migration)
        self.assertIn("The real connection-established producer did not forward exactly once and mark the game online", migration)
        self.assertIn('"ConnectSuccess", BindingFlags.Instance | BindingFlags.NonPublic', migration)
        client_destroy = method_body(self.client, "private void OnDestroy()")
        self.assertIn("ConnectionEstablished = null", client_destroy)
        self.assertIn("ConnectionMessageRequested = null", client_destroy)
        self.assertIn("ConnectionConfirmRequested = null", client_destroy)
        self.assertIn("VerifyConnectionFeedbackAdapterPreview", migration)
        self.assertIn("VerifyMultiplayerUiIntegrationPreview", migration)
        self.assertIn("RunMigration(originalSceneBytes, relayMaxConnections)", migration)
        self.assertIn("File.WriteAllBytes(ScenePath, originalSceneBytes)", migration)
        self.assertIn("RestoreOriginalYamlWhitespace(originalSceneBytes, serializedSceneBytes)", migration)
        self.assertIn("MessageCalls != 1", migration)
        self.assertIn("onEnable.Invoke(service, null)", migration)
        self.assertIn("service.enabled = false", migration)
        self.assertIn("service.enabled = true", migration)
        self.assertIn("onDisable.Invoke(service, null)", migration)
        self.assertIn("clientOnDestroy.Invoke(replacementClient, null)", migration)
        self.assertIn("Destroyed OnlineNetworkClient retained managed subscribers in its three connection events", migration)
        self.assertIn("LogPanel confirmation did not invoke the feedback adapter reconnect callback exactly once", migration)
        self.assertIn("Relay service failure was not routed to the existing feedback adapter when no status TMP is assigned", migration)
        self.assertIn("LAN client waiting for connection acceptance", migration)
        self.assertIn("Navigation did not cancel a Relay client still waiting for connection acceptance", migration)
        self.assertIn("Disabled MultiplayerUI retained a stale connection-event listener", migration)


if __name__ == "__main__":
    unittest.main()
