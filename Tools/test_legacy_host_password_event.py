#!/usr/bin/env python3
"""Static regression checks for the legacy HostPassword UnityEvent."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
SCENE = ROOT / "Assets/Scenes/GameplayUI.unity"
UI_MANAGER = ROOT / "Assets/Scripts/00_Core/UIManager.cs"
MULTIPLAYER_UI = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs"
MULTIPLAYER_UI_META = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/MultiplayerUI.cs.meta"
HOST_BUTTON = ROOT / "Assets/Scripts/03_Multiplayer/lan/HostButton.cs"
LOCAL_HOST_PRESENTER_META = ROOT / "Assets/Scripts/05_UI/LocalHostConnectionFormPresenter.cs.meta"


def yaml_document(scene: str, file_id: str) -> str:
    pattern = re.compile(r"(?m)^--- !u!\d+ &" + re.escape(file_id) + r"\s*$")
    matches = list(pattern.finditer(scene))
    if len(matches) != 1:
        raise AssertionError(f"Expected one YAML document for fileID {file_id}, found {len(matches)}")
    start = matches[0].start()
    next_doc = re.search(r"(?m)^--- !u!", scene[matches[0].end():])
    end = matches[0].end() + next_doc.start() if next_doc else len(scene)
    return scene[start:end]


class LegacyHostPasswordEventTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.scene = SCENE.read_text(encoding="utf-8")
        cls.ui_manager = UI_MANAGER.read_text(encoding="utf-8")
        cls.multiplayer_ui = MULTIPLAYER_UI.read_text(encoding="utf-8")
        cls.multiplayer_meta = MULTIPLAYER_UI_META.read_text(encoding="utf-8")
        cls.host_button = HOST_BUTTON.read_text(encoding="utf-8")
        cls.local_host_presenter_meta = LOCAL_HOST_PRESENTER_META.read_text(encoding="utf-8")

    def test_legacy_parent_is_inactive_even_though_child_is_active(self):
        parent = yaml_document(self.scene, "429")
        child = yaml_document(self.scene, "1430")
        self.assertIn("m_Name: HostPassword", parent)
        self.assertIn("m_IsActive: 0", parent)
        self.assertIn("m_Name: HostPassword", child)
        self.assertIn("m_IsActive: 1", child)

        child_transform = yaml_document(self.scene, "4802")
        self.assertIn("m_Father: {fileID: 4126}", child_transform)
        parent_transform = yaml_document(self.scene, "4126")
        self.assertIn("m_GameObject: {fileID: 429}", parent_transform)

    def test_inactive_legacy_host_password_button_has_no_stale_listener(self):
        button = yaml_document(self.scene, "1542381416")
        self.assertIn("m_GameObject: {fileID: 191}", button)
        self.assertIn("m_Calls: []", button)
        self.assertNotIn("ConfirmPassword", button)
        self.assertNotRegex(self.ui_manager, r"\bConfirmPassword\s*\(")

    def test_current_host_flow_uses_separate_multiplayer_canvas(self):
        guid_match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", self.multiplayer_meta)
        self.assertIsNotNone(guid_match)
        component = yaml_document(self.scene, "196579827")
        self.assertIn(f"guid: {guid_match.group(1)}", component)
        self.assertIn("m_GameObject: {fileID: 914}", component)
        self.assertIn("connectionFormsComponent: {fileID: 196579834}", component)
        forms = yaml_document(self.scene, "196579834")
        self.assertIn("localHostPresenter: {fileID: 196579900}", forms)
        presenter_guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", self.local_host_presenter_meta).group(1)
        presenter = yaml_document(self.scene, "196579900")
        self.assertIn(f"guid: {presenter_guid}", presenter)
        self.assertIn("m_GameObject: {fileID: 914}", presenter)
        self.assertIn("root: {fileID: 160702175}", presenter)
        self.assertIn("addressInput: {fileID: 2118488488}", presenter)
        host_canvas = yaml_document(self.scene, "160702175")
        self.assertIn("m_Name: HostGameC", host_canvas)

        self.assertIn("public void OpenHostCanvas()", self.multiplayer_ui)
        self.assertIn("public async void CreateGame()", self.multiplayer_ui)
        self.assertNotIn("public void StartHost()", self.multiplayer_ui)
        self.assertIn("MultiplayerUI.Instance?.OpenHostCanvas();", self.host_button)


if __name__ == "__main__":
    unittest.main()
