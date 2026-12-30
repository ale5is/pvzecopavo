#!/usr/bin/env python3
"""Guard the cached inactive LogPanel provider and original UnityEvent wiring."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class LogPanelPresentationRegistryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ui_manager = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ASSETS / "Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.panel = (ASSETS / "Scripts/05_UI/LogPanel.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/05_UI/LogPanelPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.view_contract = (ASSETS / "Scripts/05_UI/ILogPanelView.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/ILogPanelPresentation.cs").read_text(encoding="utf-8")
        cls.level = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.GameOver.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Lifecycle.cs").read_text(encoding="utf-8")
        )
        cls.feedback = (ASSETS / "Scripts/05_UI/MultiplayerConnectionFeedbackAdapter.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/LogPanelPresentationRegistryMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene_migration = (ROOT / "Tools/migrate_log_panel_registry_scene_field.py").read_text(encoding="utf-8")
        cls.inventory_refresh = (ROOT / "Tools/refresh_canvas_field_inventory.py").read_text(encoding="utf-8")

    def test_ui_manager_composes_the_inactive_child_by_interface(self):
        self.assertIn("public ILogPanelPresentation LogPanel => logPanelPresentationOwner", self.ui_manager)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.ui_manager)
        self.assertIn("OfType<ILogPanelPresentation>()", self.ui_manager)
        self.assertIn("ResolveLogPanelPresentation();", self.ui_manager)
        self.assertNotIn("LogPanelPresentationRegistry", self.ui_manager)
        self.assertNotIn("[SerializeField] public LogPanel LogPanel", self.ui_manager)
        self.assertIn("MonoBehaviour, ILogPanelPresentation", self.panel)
        self.assertIn("OfType<ILogPanelView>().ToArray()", self.panel)
        self.assertNotRegex(self.panel, r"public\s+(?:Text|Button)\s+(?:logText|ButtonText|Button)\b")
        self.assertIn("interface ILogPanelView", self.view_contract)
        self.assertIn("MonoBehaviour, ILogPanelView", self.adapter)
        self.assertIn("DisplayLog(string logContent, Action confirmAction)", self.panel)
        self.assertIn("void CancelConfirm();", self.contract)
        self.assertIn("public void CancelConfirm()", self.panel)
        self.assertIn("void SetButtonText(string text);", self.contract)
        self.assertIn("void SetButtonVisible(bool visible);", self.contract)

    def test_cached_provider_lifetime_is_owned_by_uimanager(self):
        self.assertNotIn("LogPanelPresentationRegistry.Register", self.panel)
        self.assertNotIn("LogPanelPresentationRegistry.Unregister", self.panel)
        self.assertIn("logPanelPresentationOwner", self.ui_manager)
        destroy = self.ui_manager[self.ui_manager.index("private void OnDestroy()") :]
        self.assertIn("logPanelPresentationOwner = null", destroy)

    def test_original_view_bindings_and_confirm_event_are_preserved(self):
        manager = re.search(r"(?ms)^--- !u!114 &5764\n.*?(?=^--- !u!|\Z)", self.scene)
        panel = re.search(r"(?ms)^--- !u!114 &6016\n.*?(?=^--- !u!|\Z)", self.scene)
        adapter = re.search(r"(?ms)^--- !u!114 &196579853\n.*?(?=^--- !u!|\Z)", self.scene)
        button = re.search(r"(?ms)^--- !u!114 &1554633400\n.*?(?=^--- !u!|\Z)", self.scene)
        inactive = re.search(r"(?ms)^--- !u!1 &1181\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(manager)
        self.assertIsNotNone(panel)
        self.assertIsNotNone(adapter)
        self.assertIsNotNone(button)
        self.assertIsNotNone(inactive)
        self.assertNotRegex(manager.group(0), r"(?m)^  LogPanel:")
        self.assertNotIn("logText:", panel.group(0))
        self.assertNotIn("ButtonText:", panel.group(0))
        self.assertNotIn("Button:", panel.group(0))
        self.assertIn("guid: d7f1a3c5e9b24a6c8d0f1b3e5a7c9d42, type: 3}", adapter.group(0))
        self.assertIn("m_GameObject: {fileID: 1181}", adapter.group(0))
        self.assertIn("logText: {fileID: 2092101504}", adapter.group(0))
        self.assertIn("buttonText: {fileID: 1297773574}", adapter.group(0))
        self.assertIn("button: {fileID: 1554633400}", adapter.group(0))
        self.assertIn("- component: {fileID: 196579853}", inactive.group(0))
        self.assertIn("m_Target: {fileID: 6016}", button.group(0))
        self.assertRegex(button.group(0), r"(?m)^        m_MethodName: Confirm$")
        self.assertRegex(inactive.group(0), r"(?m)^  m_IsActive: 0$")

    def test_consumers_no_longer_mutate_concrete_button_components(self):
        self.assertNotRegex(self.level, r"\.ButtonText\b|\.Button\.gameObject")
        self.assertIn("SetButtonText(", self.level)
        self.assertIn("SetButtonVisible(", self.level)
        self.assertIn("ILogPanelPresentation panel", self.feedback)
        self.assertNotIn("LogPanel panel", self.feedback)

    def test_editor_migration_validates_cached_provider_and_persistent_event(self):
        self.assertIn("LogPanelPresentationRegistryMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ResolveLogPanelPresentation();", self.migration)
        self.assertIn("ValidateCachedProviderDiscovery();", self.migration)
        for provider in ("LogPanel", "ConfirmPanel", "OverPanel", "OutChatTextGroup", "ChatTextGroup"):
            self.assertIn(f"FindSingle<{provider}>(scene)", self.migration)
        self.assertNotIn("ValidateRegistryLifecycle()", self.migration)
        self.assertIn("ValidatePanelBehavior()", self.migration)
        self.assertIn("callbackSawClosedPanel", self.migration)
        self.assertIn("public void CancelConfirm()", self.migration)
        self.assertIn("callbackInvokeIndex <= closeIndex", self.migration)
        self.assertIn("LogPanelPresentationAdapter", self.migration)
        self.assertIn('"old_source": ("LogPanel", _old_field)', self.inventory_refresh)
        self.assertIn('"new_source": ("LogPanelPresentationAdapter", _new_field)', self.inventory_refresh)
        self.assertIn("m_MethodName: Confirm", self.migration)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.migration)
        self.assertIn("UI_MANAGER_GUID", self.scene_migration)
        self.assertIn("os.replace(temporary, SCENE)", self.scene_migration)


if __name__ == "__main__":
    unittest.main()
