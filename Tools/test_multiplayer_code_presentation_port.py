#!/usr/bin/env python3
"""Protect Relay join-code presentation ownership and runtime Button listener behavior."""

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


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening + 1:index]
    raise AssertionError("unterminated method body: " + signature)


class MultiplayerCodePresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IMultiplayerCodePresentation.cs").read_text(encoding="utf-8")
        cls.manager = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/MultiplayerCodePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.ui_manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/MultiplayerCodePresentationMigration.cs").read_text(encoding="utf-8")
        cls.project_audit = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.code_ui = (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/CodeUI.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.summary = (ROOT / "AuditReports/UnityEditor/MultiplayerCodePresentation-migration-summary.md").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/UnityEditor/MultiplayerCodePresentation-migration-map.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.mapping = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.events = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.canvas_fields = list(csv.DictReader(stream))
        adapter_match = re.search(r"New Canvas adapter identity: `[^`]+-(\d+)-0`", cls.summary)
        if adapter_match is None:
            raise AssertionError("migration summary has no adapter GlobalObjectId")
        cls.adapter_id = int(adapter_match.group(1))

    def test_multiplayer_ui_uses_port_without_concrete_codeui_reference(self):
        self.assertIn("public interface IMultiplayerCodePresentation", self.contract)
        self.assertIn("bool Show(string joinCode)", self.contract)
        self.assertIn("void Hide()", self.contract)
        self.assertNotIn("codePresentationComponent", self.manager)
        self.assertIn("IMultiplayerCodePresentation CodePresentation", self.manager)
        self.assertIn("UIManager.Instance?.MultiplayerCodePresentation", self.manager)
        self.assertNotIn("CodeUI", self.manager)
        self.assertNotIn("codeUI", self.manager)
        self.assertNotIn("relayJoinCodeText", self.manager)
        self.assertEqual(5, self.manager.count("CodePresentation?.Hide()") + self.manager.count("CodePresentation.Hide()"))
        self.assertEqual(1, self.manager.count("presentation.Show(result.JoinCode)"))

    def test_adapter_preserves_code_text_and_activation_order(self):
        compact = re.sub(r"\s+", "", self.adapter)
        self.assertIn("MonoBehaviour,IMultiplayerCodePresentation", compact)
        self.assertIn("[SerializeField]privateCodeUIcodeUI", compact)
        show = compact.index("codeUI.Show(joinCode)")
        activate = compact.index("codeUI.gameObject.SetActive(true)")
        self.assertLess(show, activate)
        self.assertIn("if(codeUI==null||!codeUI.Show(joinCode))returnfalse;", compact)
        self.assertIn("returntrue;", compact)
        self.assertIn("codeUI.gameObject.SetActive(false)", compact)
        self.assertIn("private void OnEnable()", self.adapter)
        self.assertIn("Hide();", self.adapter)
        self.assertNotIn("MultiplayerCodePresentationRegistry", self.adapter)
        self.assertNotIn("private void OnDisable()", self.adapter)

    def test_uimanager_caches_one_active_provider_and_adapter_retains_initial_hide(self):
        self.assertFalse((ROOT / "Assets/Scripts/00_Core/MultiplayerCodePresentationRegistry.cs").exists())
        self.assertIn("ResolveMultiplayerCodePresentation();", self.ui_manager)
        self.assertIn("OfType<IMultiplayerCodePresentation>()", self.ui_manager)
        self.assertIn("behaviour.enabled && behaviour.gameObject.activeInHierarchy", self.ui_manager)
        self.assertNotIn("behaviour.isActiveAndEnabled", self.ui_manager)
        self.assertIn("public IMultiplayerCodePresentation MultiplayerCodePresentation", self.ui_manager)
        self.assertIn("UIManager.Instance?.MultiplayerCodePresentation", self.manager)
        self.assertIn("private void OnEnable()", self.adapter)
        self.assertIn("Hide();", self.adapter)
        self.assertNotIn("private void OnDisable()", self.adapter)

    def test_migration_can_recover_the_legacy_view_from_the_scene_hierarchy(self):
        compact = re.sub(r"\s+", "", self.migration)
        self.assertIn('canvas.transform.Find("CodeButton")', compact)
        self.assertIn("hierarchyCodeButton.GetComponent<CodeUI>()", compact)
        self.assertIn("hierarchyCodeButton.parent==canvas.transform", compact)

    def test_editor_migration_executes_the_real_presentation_contract(self):
        compact = re.sub(r"\s+", "", self.migration)
        self.assertIn("VerifyPresentationContract();", compact)
        self.assertIn("EditorSceneManager.NewPreviewScene()", compact)
        self.assertIn("EditorSceneManager.ClosePreviewScene(previewScene)", compact)
        self.assertIn("IMultiplayerCodePresentationpresentation=adapter;", compact)
        self.assertIn('presentation.Show("TEST-RELAY-CODE")', compact)
        self.assertIn("if(!presentation.Show(", compact)
        self.assertIn("presentation.Hide();", compact)
        self.assertIn("VerifyCachedProviderContract(uiManager,adapters[0]);", compact)
        self.assertIn('GetMethod("ResolveMultiplayerCodePresentation"', compact)
        self.assertIn("manager.MultiplayerCodePresentation", compact)
        self.assertIn('codeViewSerialized.FindProperty("codeText").objectReferenceValue=textObject.GetComponent<TMP_Text>();', compact)
        self.assertIn('codeSerialized.FindProperty("codeText")!=null', compact)
        self.assertIn('adapterSerialized.FindProperty("codeUI").objectReferenceValue=codeUI;', compact)

    def test_project_audit_runs_read_only_scene_and_presentation_validation(self):
        compact = re.sub(r"\s+", "", self.project_audit)
        self.assertIn("MultiplayerCodePresentationMigration.ValidateCurrentProject();", compact)
        validator = method_body(self.migration, "public static void ValidateCurrentProject(")
        self.assertIn("OpenScene(ScenePath,OpenSceneMode.Single)", re.sub(r"\s+", "", validator))
        self.assertNotIn("SaveScene(", validator)
        self.assertIn("VerifyPresentationContract();", re.sub(r"\s+", "", validator))

    def test_codeui_show_and_disable_cancel_stale_copy_restore(self):
        show = re.sub(r"\s+", "", method_body(self.code_ui, "public bool Show("))
        on_disable = re.sub(r"\s+", "", method_body(self.code_ui, "private void OnDisable("))
        on_destroy = re.sub(r"\s+", "", method_body(self.code_ui, "private void OnDestroy("))
        self.assertLess(show.index("CancelRestoreCoroutine();"), show.index("currentCode="))
        self.assertIn("CancelRestoreCoroutine();", on_disable)
        self.assertIn("CancelRestoreCoroutine();", on_destroy)
        self.assertIn("StopCoroutine(restoreCoroutine);", self.code_ui)
        self.assertIn("restoreCoroutine=null;", re.sub(r"\s+", "", self.code_ui))
        self.assertIn("if(presentation==null||!presentation.IsAvailable||string.IsNullOrEmpty(currentCode))returnfalse;", show)
        self.assertIn("returntrue;", show)

    def test_relay_completion_cannot_reopen_code_after_navigation(self):
        compact = re.sub(r"\s+", "", self.manager)
        self.assertIn("privateintconnectionViewGeneration;", compact)
        self.assertIn("CreateRelayGameAsync(connectionViewGeneration,attemptGeneration,password,sessions)", compact)
        self.assertIn("viewGeneration!=connectionViewGeneration", compact)
        self.assertIn("if(result.Success)sessions.Leave();", compact)
        self.assertIn("if(!presentationReady)", compact)
        self.assertIn("sessions.Leave();", compact)
        self.assertIn("relayHostAttemptGeneration++", compact)
        self.assertIn("SessionService?.CancelPendingRelayHost()", compact)

    def test_codeui_keeps_runtime_copy_button_listener_lifecycle(self):
        compact = re.sub(r"\s+", "", self.code_ui)
        self.assertIn("copyButton=GetComponent<Button>();", compact)
        self.assertIn("copyButton.onClick.AddListener(CopyCode);", compact)
        self.assertIn("copyButton.onClick.RemoveListener(CopyCode);", compact)
        self.assertIn('currentCode=(code??"").Trim();', compact)
        self.assertIn("presentation.Text=currentCode;", compact)

    def test_scene_preserves_multiplayer_code_button_component_ids(self):
        manager = component_block(self.scene, 196579827)
        canvas = component_block(self.scene, 914)
        adapter = component_block(self.scene, self.adapter_id)
        code_button = component_block(self.scene, 205016628)
        code_ui = component_block(self.scene, 205016629)
        button = component_block(self.scene, 205016631)
        self.assertNotRegex(manager, r"(?m)^  codePresentationComponent:")
        self.assertNotRegex(manager, r"(?m)^  codeUI:")
        self.assertIn("m_GameObject: {fileID: 914}", adapter)
        self.assertIn("codeUI: {fileID: 205016629}", adapter)
        self.assertIn("m_Name: CodeButton", code_button)
        self.assertIn("m_IsActive: 1", code_button)
        code_button_components = set(re.findall(r"(?m)^  - component: \{fileID: (\d+)\}", code_button))
        self.assertEqual({"205016630", "205016633", "205016632", "205016631", "205016629", "196579845"}, code_button_components)
        self.assertNotRegex(code_ui, r"(?m)^  codeText:")
        code_adapter = component_block(self.scene, 196579845)
        self.assertIn("codeText: {fileID: 1173420129}", code_adapter)
        self.assertIn("copyButton: {fileID: 0}", code_ui)
        self.assertIn("m_Calls: []", button)
        image = component_block(self.scene, 205016632)
        self.assertIn("guid: c455b1264e8b29940858489929fbd43b", image)
        self.assertIn("m_RaycastTarget: 1", image)
        code_text_go = component_block(self.scene, 1173420128)
        text_components = set(re.findall(r"(?m)^  - component: \{fileID: (\d+)\}", code_text_go))
        self.assertEqual({"1173420131", "1173420130", "1173420129"}, text_components)

    def test_adapter_script_guid_resolves_and_codeui_is_not_embedded_in_prefabs(self):
        meta = (ROOT / "Assets/Scripts/05_UI/MultiplayerCodePresentationAdapter.cs.meta").read_text(encoding="utf-8")
        guid_match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta)
        self.assertIsNotNone(guid_match)
        adapter = component_block(self.scene, self.adapter_id)
        self.assertIn("guid: " + guid_match.group(1), adapter)
        code_ui_guid = re.search(
            r"(?m)^guid: ([0-9a-f]{32})$",
            (ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/CodeUI.cs.meta").read_text(encoding="utf-8"),
        ).group(1)
        prefab_references = [str(path.relative_to(ROOT)) for path in (ROOT / "Assets").rglob("*.prefab")
                             if code_ui_guid in path.read_text(encoding="utf-8", errors="ignore")]
        self.assertEqual([], prefab_references)

    def test_code_button_has_no_animator_or_persistent_unityevent(self):
        code_button = component_block(self.scene, 205016628)
        self.assertNotRegex(code_button, r"(?m)^  - component: \{fileID: \d+\}.*Animator")
        self.assertFalse(any(row["source_gameobject_path"] == "Canvas/CodeButton" for row in self.events))

    def test_migration_map_and_exact_report_preserve_adapter_ownership(self):
        self.assertEqual(1, len(self.mapping))
        row = self.mapping[0]
        self.assertTrue(row["source_global_object_id"].endswith("-196579827-0"))
        self.assertTrue(row["previous_target_global_object_id"].endswith("-205016629-0"))
        self.assertTrue(row["new_owner_global_object_id"].endswith("-" + str(self.adapter_id) + "-0"))
        self.assertIn("Serialized scene load and all GlobalObjectId checks: PASS", self.summary)
        self.assertIn("four connection-form roots and nine TMP input fields", self.summary)
        self.assertIn("hostStatusText, joinStatusText, relayHostStatusText and relayJoinStatusText are null", self.summary)
        with (ROOT / "AuditReports/57-multiplayer-code-presentation-port-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            exact = list(csv.DictReader(stream))
        self.assertEqual(1, len(exact))
        self.assertEqual({"codeUI"}, {item["property_path"] for item in exact})
        self.assertEqual({"IMultiplayerCodePresentation"}, {item["port_contract"] for item in exact})

    def test_canvas_field_inventory_uses_adapter_not_multiplayerui(self):
        old = [row for row in self.canvas_fields
               if row["source_component"] == "MultiplayerUI" and row["source_property"] == "codeUI"]
        new = [row for row in self.canvas_fields
               if row["source_component"] == "MultiplayerCodePresentationAdapter" and row["source_property"] == "codeUI"]
        self.assertEqual([], old)
        self.assertEqual(1, len(new))
        self.assertEqual("914", new[0]["source_gameobject_file_id"])
        self.assertEqual("205016629", new[0]["target_fileids"])


if __name__ == "__main__":
    unittest.main()
