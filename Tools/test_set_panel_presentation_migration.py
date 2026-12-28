import re
import csv
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


class SetPanelPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (
            (ROOT / "Assets/Scripts/05_UI/SetPanel.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SetPanel.MoreOptions.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SetPanel.BattleFlow.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SetPanel.QuickChat.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/05_UI/SetPanel.SettingsActions.cs").read_text(encoding="utf-8")
        )
        cls.contract = (ROOT / "Assets/Scripts/05_UI/ISetPanelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/SetPanelViewAdapter.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/SetPanelPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.field_inventory = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/41-canvas-cross-subtree-dependency-summary.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.subtree_summary = list(csv.DictReader(stream))

    def test_contract_and_adapter_own_all_ten_view_targets(self):
        declarations = (
            ("Slider MusicSlider", "[SerializeField] private Slider musicSlider;"),
            ("Slider SoundSlider", "[SerializeField] private Slider soundSlider;"),
            ("Text ContinueText", "[SerializeField] private Text continueText;"),
            ("Text ContinueText2", "[SerializeField] private Text continueText2;"),
            ("GameObject BackMenu", "[SerializeField] private GameObject backMenu;"),
            ("GameObject Restart", "[SerializeField] private GameObject restart;"),
            ("GameObject ClientQuit", "[SerializeField] private GameObject clientQuit;"),
            ("GameObject MoreOption", "[SerializeField] private GameObject moreOption;"),
            ("Image FullScreen", "[SerializeField] private Image fullScreen;"),
            ("Image X2Speed", "[SerializeField] private Image x2Speed;"),
        )
        for contract, field in declarations:
            with self.subTest(contract=contract):
                self.assertIn(contract, self.contract)
                self.assertIn(field, self.adapter)
        self.assertIn("MonoBehaviour, ISetPanelView", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable)\s*\(")

    def test_controller_keeps_state_and_resolves_exactly_one_same_object_provider(self):
        for field in (
            "MusicSlider", "SoundSlider", "ContinueText", "ContinueText2", "BackMenu", "Restart",
            "ClientQuit", "MoreOption", "FullScreen", "X2Speed",
        ):
            self.assertNotRegex(self.controller, rf"(?m)^\s*public\s+(?:Slider|Text|GameObject|Image)\s+{field}\s*;")
            self.assertRegex(self.controller, rf"private\s+(?:Slider|Text|GameObject|Image)\s+{field}\s*=>")
        self.assertIn("OfType<ISetPanelView>()", self.controller)
        self.assertIn("views.Length != 1", self.controller)
        for state in ("isOpen", "FrameType", "is1080P", "is2xSpeed", "isVsync", "isOpenMapFade", "isDisFrame", "OpenQuickChat"):
            self.assertRegex(self.controller, rf"(?m)^\s*public\s+(?:bool|int)\s+{state}\b")

    def test_scene_moves_only_view_fields_to_adapter_and_preserves_controller_identity(self):
        game_object = self._block(1, 1375)
        controller = self._block(114, 6204)
        adapter = self._block(114, 196579859)
        self.assertIn("- component: {fileID: 196579859}", game_object)
        self.assertIn("guid: 607870a8075b0994f70a2fda1e74dd46", controller)
        self.assertIn("m_GameObject: {fileID: 1375}", controller)
        for field in (
            "MusicSlider", "SoundSlider", "ContinueText", "ContinueText2", "BackMenu", "Restart",
            "ClientQuit", "MoreOption", "FullScreen", "X2Speed",
        ):
            self.assertNotRegex(controller, rf"(?m)^  {field}:")
        self.assertIn("guid: 3f5a7b9d1e2c4486a0d3f5b7291c8e47", adapter)
        for binding in (
            "musicSlider: {fileID: 1535995653}", "soundSlider: {fileID: 570697298}",
            "continueText: {fileID: 800631389}", "continueText2: {fileID: 73222524}",
            "backMenu: {fileID: 745}", "restart: {fileID: 1016}", "clientQuit: {fileID: 1425}",
            "moreOption: {fileID: 1242}",
            "fullScreen: {fileID: 1904560102}", "x2Speed: {fileID: 217569509}",
        ):
            self.assertIn(binding, adapter)
        for state in ("isOpen", "FrameType", "is1080P", "is2xSpeed", "isVsync", "isOpenMapFade", "isDisFrame", "OpenQuickChat"):
            self.assertRegex(controller, rf"(?m)^  {state}:")

    def test_uimanager_resolves_the_inactive_setpanel_without_a_serialized_pointer(self):
        manager_source = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        manager = self._block(114, 5764)
        panel_object = self._block(1, 1375)
        self.assertIn("private SetPanel setPanelOwner;", manager_source)
        self.assertIn("public SetPanel SetPanel => setPanelOwner;", manager_source)
        self.assertIn("ResolveSetPanel();", manager_source)
        self.assertIn("GetComponentsInChildren<SetPanel>(true)", manager_source)
        self.assertIn("SetPanel.BindSeedBankSettingsContext(SeedBankSettingsContextRegistry.Current)", manager_source)
        self.assertNotRegex(manager, r"(?m)^  SetPanel:")
        self.assertNotIn('typeof(UIManager).GetField("SetPanel", flags) == null', self.editor)
        self.assertIn('typeof(UIManager).GetField("SetPanel", flags) != null', self.editor)
        self.assertIn("m_IsActive: 0", panel_object)
        self.assertIn("UIManager.Instance.SetPanel", (ROOT / "Assets/Scripts/05_UI/SeedBank.cs").read_text(encoding="utf-8"))
        self.assertNotRegex("\n".join(p.read_text(encoding="utf-8", errors="replace") for p in (ROOT / "Assets/Scripts").rglob("*.cs")), r"UIManager\.Instance\.SetPanel\s*=")

    def test_fullscreen_state_has_one_player_level_polling_owner(self):
        manager_source = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        self.assertNotRegex(self.controller, r"(?m)^\s*private\s+void\s+Update\s*\(")
        self.assertIn("SetPanel?.SyncFullScreenState();", manager_source)
        self.assertIn("SetPanel can be under an inactive settings root", manager_source)
        self.assertIn("if (IsMobileResolutionPlatform())", self.controller)
        self.assertIn("Application.isMobilePlatform ||", self.controller)

    def test_all_thirty_one_persistent_events_still_target_the_original_controller(self):
        methods = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 6204\}\r?\n"
            r"        m_TargetAssemblyTypeName: SetPanel, Assembly-CSharp\r?\n"
            r"        m_MethodName: ([A-Za-z0-9_]+)\r?\n",
            self.scene,
        )
        self.assertEqual(31, len(methods))
        self.assertCountEqual(methods, [
            "QuickChat1Btn", "QuickChat2Btn", "QuickChat3Btn", "CloseSetPanel", "BackMainScene",
            "DoClientQuit", "RestartScene", "VolumeChange", "VolumeChange", "FullScreenButton",
            "XSpeedButton", "OpenMoreOption", "MoreOptionBack", "OpenGraphicsPage", "OpenHardPage",
            "OpenQuickChatPage", "OpenStatisticsPage", "FrameDisplayBtn", "CardSlectorBtn", "LightningBtn",
            "CDDownBtn", "NormalSunBtn", "SunUpBtn", "SlowSunBtn", "RainFogBtn", "VsyncBtn",
            "FrameDownBtn", "FrameUpBtn", "ResolutionDownBtn", "ResolutionUpBtn", "OpenQuickChatBtn",
        ])

    def test_editor_validator_is_registered_and_checks_reopen_and_exact_events(self):
        self.assertIn("SetPanelPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.editor)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.editor)
        self.assertIn("ExpectedEvents", self.editor)
        self.assertIn("ValidateControllerBindingFixture()", self.editor)
        self.assertIn('typeof(SetPanel).GetMethod("Awake", privateInstance)', self.editor)
        self.assertIn("RuntimeOnly", self.editor)

    def test_no_external_script_references_removed_public_view_fields(self):
        pattern = re.compile(
            r"\b(?:UIManager\.Instance\.)?SetPanel\.(?:MusicSlider|SoundSlider|ContinueText|ContinueText2|"
            r"BackMenu|Restart|ClientQuit|MoreOption|FullScreen|X2Speed)\b"
        )
        for path in (ROOT / "Assets/Scripts").rglob("*.cs"):
            if path.name == "SetPanel.cs":
                continue
            self.assertIsNone(pattern.search(path.read_text(encoding="utf-8", errors="replace")), str(path))

    def test_refreshed_canvas_inventory_tracks_both_adapter_owners_without_stale_setpanel_fields(self):
        set_panel = [row for row in self.field_inventory if row["source_component"] == "SetPanelViewAdapter"]
        more_option = [row for row in self.field_inventory if row["source_component"] == "MoreOptionPresentationAdapter"]
        stale = [row for row in self.field_inventory if row["source_component"] == "SetPanel"]
        self.assertEqual(10, len(set_panel))
        self.assertEqual(22, len(more_option))
        self.assertEqual([], stale)
        self.assertFalse(any(row["source_property"] == "frameDisObj" for row in set_panel))
        summary = {row["source_subtree"]: row for row in self.subtree_summary}
        self.assertEqual("10", str(summary["SetPanel"]["field_references"]))
        self.assertEqual("25", str(summary["MoreOption"]["field_references"]))

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.scene,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
