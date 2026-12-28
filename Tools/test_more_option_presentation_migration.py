import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
VALIDATOR = ASSETS / "Editor/MoreOptionPresentationMigration.cs"
SCENE = ASSETS / "Scenes/GameplayUI.unity"
ADAPTER = ASSETS / "Scripts/05_UI/MoreOptionPresentationAdapter.cs"
SET_PANEL = ASSETS / "Scripts/05_UI/SetPanel.cs"
GAME_MANAGER = ASSETS / "Scripts/00_Core/GameManager.cs"
UI_MANAGER = ASSETS / "Scripts/00_Core/UIManager.cs"

ADAPTER_GUID = "0c3f851ad25c4b5d93e9eda795ba442a"
EXPECTED_BINDINGS = {
    "AllMoreOptionPage": ("GameObject", 653),
    "GrapNoAndroid": ("GameObject", 392),
    "MOMainPage": ("GameObject", 1008),
    "MOHardPage": ("GameObject", 466),
    "MOGraphicsPage": ("GameObject", 642),
    "MOQuickChatPage": ("GameObject", 69),
    "MOStatisticsPage": ("GameObject", 867),
    "CardSlectorBt": ("Image", 527426272),
    "CdDownBt": ("Image", 1748352746),
    "LightningBt": ("Image", 1195925874),
    "NormalSunBt": ("Image", 2090933633),
    "OpenQChatBt": ("Image", 1091118306),
    "RainFogBt": ("Image", 681113992),
    "SlowSunBt": ("Image", 397420664),
    "SunUpBt": ("Image", 856049969),
    "VsyncBt": ("Image", 1188742768),
    "FrameDisplayBt": ("Image", 604851318),
    "FrameText": ("Text", 748999067),
    "ResolutionText": ("Text", 1250268743),
    "QuickChat1": ("InputField", 1249337655),
    "QuickChat2": ("InputField", 517833927),
    "QuickChat3": ("InputField", 527937618),
}


class MoreOptionPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.validator = VALIDATOR.read_text(encoding="utf-8")
        cls.scene = SCENE.read_text(encoding="utf-8")
        cls.adapter = ADAPTER.read_text(encoding="utf-8")
        cls.set_panel = (
            SET_PANEL.read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.MoreOptions.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.BattleFlow.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.QuickChat.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.SettingsActions.cs").read_text(encoding="utf-8")
        )
        cls.game_manager = (
            GAME_MANAGER.read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Profile.cs").read_text(encoding="utf-8")
        )
        cls.ui_manager = UI_MANAGER.read_text(encoding="utf-8")

    def test_validator_and_meta_are_present_with_unique_stable_identity(self):
        meta = Path(str(VALIDATOR) + ".meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta)
        self.assertIsNotNone(guid)
        self.assertNotEqual(ADAPTER_GUID, guid.group(1))
        self.assertIn("public static class MoreOptionPresentationMigration", self.validator)
        self.assertIn('MenuItem("Tools/PvZ/Validate MoreOption presentation port")', self.validator)

    def test_validator_targets_exact_scene_and_component_identities(self):
        for token in (
            'ScenePath = "Assets/Scenes/GameplayUI.unity"',
            "CanvasId = 914", "MoreOptionGameObjectId = 653", "AdapterId = 196579838",
            "SetPanelGameObjectId = 1375", "SetPanelId = 6204",
            f'AdapterGuid = "{ADAPTER_GUID}"',
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.validator)

    def test_validator_encodes_all_22_exact_typed_adapter_targets(self):
        self.assertEqual(22, len(EXPECTED_BINDINGS))
        for name, (type_name, file_id) in EXPECTED_BINDINGS.items():
            pattern = rf'new Binding\("{name}", typeof\({type_name}\), {file_id}, (?:true|false)\)'
            with self.subTest(name=name):
                self.assertRegex(self.validator, pattern)
                self.assertRegex(self.adapter, rf"(?m)^\s*\[SerializeField\]\s+private\s+{type_name}\s+{name}\s*;")
        self.assertEqual(22, len(re.findall(r"new Binding\(", self.validator)))

    def test_scene_contains_exact_adapter_on_inactive_more_option_root(self):
        self.assertRegex(self.scene, r"(?m)^--- !u!114 &196579838$")
        self.assertIn("guid: " + ADAPTER_GUID, self.scene)
        self.assertIn("m_GameObject: {fileID: 653}", self.scene)
        self.assertIn("- component: {fileID: 196579838}", self.scene)
        for name, (_, file_id) in EXPECTED_BINDINGS.items():
            with self.subTest(name=name):
                self.assertRegex(self.scene, rf"(?m)^  {name}: \{{fileID: {file_id}\}}$")
        self.assertIn("FindYamlBlock(yaml, 114, AdapterId,", self.validator)

    def test_saved_yaml_contract_checks_inactive_root_script_guid_and_exact_component_ownership(self):
        for token in (
            'FindYamlBlock(yaml, 1, CanvasId)',
            'FindYamlBlock(yaml, 1, MoreOptionGameObjectId)',
            'FindYamlBlock(yaml, 224, CanvasTransformId)',
            'FindYamlBlock(yaml, 224, MoreOptionTransformId)',
            'FindYamlBlock(yaml, 114, SetPanelId)',
            'FindYamlBlock(yaml, 1, SetPanelGameObjectId)',
            'moreOptionBlock.Contains("- component: {fileID: " + AdapterId + "}")',
            'setPanelGameObjectBlock.Contains("- component: {fileID: " + SetPanelId + "}")',
            'Regex.IsMatch(moreOptionBlock, @"(?m)^  m_IsActive: 0$")',
            'CanvasTransformId + @"\\}$"',
            'adapterBlock.Contains("guid: " + AdapterGuid)',
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.validator)
        for name, (_, file_id) in EXPECTED_BINDINGS.items():
            self.assertIn(f'new Binding("{name}"', self.validator)
            self.assertIn("binding.TargetId", self.validator)

    def test_validator_rejects_any_remaining_setpanel_serialized_field(self):
        for name in EXPECTED_BINDINGS:
            with self.subTest(name=name):
                self.assertRegex(
                    self.validator,
                    rf'Regex\.IsMatch\(setPanelBlock, @"\(\?m\)\^  " \+ Regex\.Escape\(binding\.Name\)',
                )
                self.assertNotRegex(
                    self.set_panel,
                    rf"(?m)^\s*(?:public|private|protected|internal)\s+\w+\s+{name}\s*;",
                )

    def test_fps_visibility_is_not_serialized_by_setpanel_adapter(self):
        self.assertNotRegex(self.set_panel, r"(?m)^\s*private\s+GameObject\s+FrameDisObj\s*=>")
        self.assertNotIn("FrameDisplayGameObjectId", self.validator)
        self.assertIn('FindProperty("frameDisObj")', self.validator)
        self.assertIn('Regex.IsMatch(setPanelAdapterBlock, @"(?m)^  frameDisObj:")', self.validator)
        self.assertNotIn('frameDisObj: {fileID: 954}', self.scene)

    def test_source_contract_checks_inactive_canvas_root_discovery_before_template_creation(self):
        self.assertIn("transform.root.GetComponentsInChildren<MonoBehaviour>(true)", self.validator)
        self.assertIn("descendants[i] as IMoreOptionPresentation", self.validator)
        self.assertIn('IndexOf("moreOptionPresentation = candidate"', self.validator)
        self.assertIn('IndexOf("CreateMaximumPerformanceControl()"', self.validator)
        self.assertNotIn("Awake(", self.adapter)
        self.assertNotIn("OnEnable(", self.adapter)

    def test_source_contract_checks_null_preserving_quick_chat_and_only_slots_one_two_saved(self):
        self.assertIn('.Replace("\\r\\n", "\\n")', self.validator)
        self.assertIn("TryGetQuickChatText(int slot, out string text)", self.validator)
        self.assertIn('TryGetQuickChatText(1, out string quickChat1)', self.validator)
        self.assertIn('TryGetQuickChatText(2, out string quickChat2)', self.validator)
        self.assertIn('save.Groups["body"].Value.Contains("TryGetQuickChatText(3")', self.validator)
        self.assertIn("text = null;\\n        return false;", self.validator)
        save = self.game_manager[
            self.game_manager.index("public void SaveUserInfo()"):
            self.game_manager.index("public void SaveSAInfo()")
        ]
        self.assertIn("TryGetQuickChatText(1, out string quickChat1)", save)
        self.assertIn("TryGetQuickChatText(2, out string quickChat2)", save)
        self.assertNotIn("TryGetQuickChatText(3", save)

    def test_quick_chat_group_visibility_uses_the_existing_more_option_adapter_binding(self):
        method = re.search(
            r"(?s)public\s+void\s+SetQuickChatGroupActive\s*\(bool\s+active\)(?P<body>.*?)\n\s*}",
            self.set_panel,
        )
        self.assertIsNotNone(method)
        self.assertIn("MOQuickChatPage", method.group("body"))
        self.assertIn("SetActive(active)", method.group("body"))
        self.assertIn("[SerializeField] private GameObject MOQuickChatPage;", self.adapter)
        self.assertNotRegex(self.ui_manager, r"(?m)^\s*(?:\[SerializeField\]\s*)?public\s+GameObject\s+QuickChatGroup\s*;")
        manager_block = re.search(r"(?ms)^--- !u!114 &5764\n.*?(?=^--- !u!|\Z)", self.scene)
        self.assertIsNotNone(manager_block)
        self.assertNotRegex(manager_block.group(0), r"(?m)^  QuickChatGroup:")
        open_battle = re.search(
            r"(?s)public\s+void\s+OpenBattleUI\s*\(\s*\)(?P<body>.*?)\n\s*}\s*\n\s*public\s+void\s+CloseBattleUI",
            self.ui_manager,
        )
        self.assertIsNotNone(open_battle)
        self.assertIn("SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat)", open_battle.group("body"))
        self.assertLess(
            open_battle.group("body").index("SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat)"),
            open_battle.group("body").index("SetBattleRootActive(true)"),
        )
        self.assertIn('File.ReadAllText("Assets/Scripts/00_Core/UIManager.cs")', self.validator)
        self.assertIn("Regex.IsMatch(uiManagerBlock, @\"(?m)^  QuickChatGroup:\")", self.validator)

    def test_persistent_button_event_validation_requires_exact_19_targets(self):
        self.assertIn("persistentCalls != 19", self.validator)
        self.assertIn("GetPersistentTarget(index) != setPanels[0]", self.validator)
        self.assertIn("GetPersistentMethodName(index)", self.validator)
        self.assertIn("SetPanelId = 6204", self.validator)

    def test_read_only_close_reopen_validation_never_reserializes_the_scene(self):
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", self.validator)
        self.assertIn("if (scene.isDirty)", self.validator)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", self.validator)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", self.validator)
        self.assertIn("scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", self.validator)
        self.assertGreaterEqual(self.validator.count("ValidateLoadedScene(scene);"), 2)
        self.assertIn("new SerializedObject(adapters[0])", self.validator)
        self.assertIn("new SerializedObject(setPanelAdapter)", self.validator)

    def test_loaded_scene_requires_exactly_one_inactive_adapter_provider_and_typed_targets(self):
        for token in (
            "adapters.Length != 1", "providers.Length != 1", "ReferenceEquals(providers[0], adapters[0])",
            "moreOptionRoots[0].activeSelf", "LocalFileId(adapters[0]) != AdapterId",
            "LocalFileId(adapters[0].gameObject) != MoreOptionGameObjectId",
            "target.GetType() != binding.Type", "LocalFileId(target) != binding.TargetId",
            "LocalFileId(setPanels[0]) != SetPanelId", "LocalFileId(canvases[0]) != CanvasId",
            "setPanels[0].transform.root.gameObject != canvas",
            "adapters[0].transform.root.gameObject != canvas",
        ):
            with self.subTest(token=token):
                self.assertIn(token, self.validator)

    def test_project_audit_runner_executes_the_more_option_validator(self):
        runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("Pavo.EditorAudit.MoreOptionPresentationMigration.ValidateCurrentProject();", runner)


if __name__ == "__main__":
    unittest.main()
