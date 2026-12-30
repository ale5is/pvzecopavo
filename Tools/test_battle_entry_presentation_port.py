import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class BattleEntryPresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.manager = (ASSETS / "Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ASSETS / "Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.manager_resolution = (ASSETS / "Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/05_UI/BattleEntryPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/00_Core/IBattleEntryPresentation.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/BattleEntryPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.lv_manager = (
            (ASSETS / "Scripts/01_Gameplay/World/LVManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Waves.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/01_Gameplay/World/LVManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        headers = list(re.finditer(r"(?m)^--- !u!(\d+) &(\d+)\s*$", cls.scene))
        cls.yaml_blocks = {}
        for index, header in enumerate(headers):
            end = headers[index + 1].start() if index + 1 < len(headers) else len(cls.scene)
            cls.yaml_blocks[(header.group(1), header.group(2))] = cls.scene[header.start():end]

    @classmethod
    def yaml_block(cls, class_id, file_id):
        key = (str(class_id), str(file_id))
        if key not in cls.yaml_blocks:
            raise AssertionError(f"Missing YAML block {class_id}/{file_id}")
        return cls.yaml_blocks[key]

    def test_contract_discovery_and_compatibility_wrapper(self):
        self.assertIn("interface IBattleEntryPresentation", self.contract)
        self.assertIn("void OpenBattleUI();", self.contract)
        self.assertIn("bool HasLastStandButton { get; }", self.contract)
        self.assertIn("void SetBattleRootActive(bool active);", self.contract)
        self.assertIn("void SetBattleRootScale(UnityEngine.Vector3 scale);", self.contract)
        self.assertIn("void SetLastStandButtonActive(bool active);", self.contract)
        self.assertNotIn("GameObject BattleRoot", self.contract)
        self.assertNotIn("GameObject LastStandButton", self.contract)
        self.assertIn("public bool HasLastStandButton => battleEntryPresentationOwner != null && battleEntryPresentationOwner.HasLastStandButton;", self.manager)
        self.assertNotIn("public GameObject BattleUI", self.manager)
        self.assertNotIn("public GameObject LastStandBtn", self.manager)
        self.assertNotIn("[SerializeField] public GameObject BattleUI;", self.manager)
        self.assertNotIn("[SerializeField] public GameObject LastStandBtn;", self.manager)
        self.assertIn("IBattleEntryPresentation battleEntryPresentationOwner", self.manager)
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.manager)
        self.assertIn("OfType<IBattleEntryPresentation>()", self.manager)
        self.assertIn("ResolveBattleEntryPresentation();", self.manager)
        self.assertIn("private void ResolveBattleEntryPresentation()", self.manager)
        self.assertIn("battleEntryPresentationOwner?.OpenBattleUI()", self.manager)
        self.assertIn("public void OpenBattleUI()", self.manager)
        self.assertIn("battleEntryPresentationOwner = null", self.manager)

    def test_editor_preview_without_canvas_adapter_is_not_reported_as_runtime_error(self):
        awake = self.manager[self.manager.index("private void Awake()"):self.manager.index("private void Start()") ]
        self.assertIn("battleEntryPresentations.Length > 1", self.manager_resolution)
        self.assertIn("else if (battleEntryPresentations.Length == 1)", self.manager_resolution)
        self.assertNotIn("Expected exactly one battle-entry presentation provider", self.manager_resolution)
        self.assertIn("providers.Length != 1", self.migration)

    def test_adapter_preserves_original_null_guards_and_call_order(self):
        self.assertIn("MonoBehaviour, IBattleEntryPresentation", self.adapter)
        self.assertIn("[SerializeField] private Shovel shovel", self.adapter)
        self.assertIn("[SerializeField] private Glove glove", self.adapter)
        self.assertIn("[SerializeField] private CreatePanel createPanel", self.adapter)
        self.assertIn("[SerializeField] private GameObject lastStandButton", self.adapter)
        self.assertIn("public bool HasLastStandButton => lastStandButton != null;", self.adapter)
        self.assertIn("public void SetBattleRootActive(bool active)", self.adapter)
        self.assertIn("public void SetBattleRootScale(Vector3 scale)", self.adapter)
        self.assertIn("public void SetLastStandButtonActive(bool active)", self.adapter)
        self.assertNotIn("BattleRoot =>", self.adapter)
        self.assertNotIn("public GameObject LastStandButton", self.adapter)
        shovel = self.adapter.index("shovel.LvStart()")
        glove = self.adapter.index("glove.LvStart()")
        create = self.adapter.index("createPanel.BattleUIOpen()")
        self.assertLess(shovel, glove)
        self.assertLess(glove, create)
        self.assertIn("if (shovel != null)", self.adapter)
        self.assertIn("if (glove != null)", self.adapter)
        self.assertIn("if (createPanel != null)", self.adapter)
        open_battle = self.manager.index("public void OpenBattleUI()")
        close_battle = self.manager.index("public void CloseBattleUI()", open_battle)
        body = self.manager[open_battle:close_battle]
        delegation = body.index("battleEntryPresentationOwner?.OpenBattleUI()")
        quick_chat = body.index("SetPanel.SetQuickChatGroupActive(SetPanel.OpenQuickChat)")
        battle_activation = body.index("SetBattleRootActive(true)")
        self.assertLess(delegation, quick_chat)
        self.assertLess(quick_chat, battle_activation)

    def test_exact_scene_targets_and_inactive_shovel_are_preserved(self):
        manager = self.yaml_block(114, 5764)
        canvas = self.yaml_block(1, 914)
        battle_parent = self.yaml_block(1, 1153)
        shovel = self.yaml_block(1, 44)
        glove = self.yaml_block(1, 158)
        create_panel = self.yaml_block(1, 430)
        adapter_script_guid = re.search(
            r"guid: ([0-9a-f]{32})", (ASSETS / "Scripts/05_UI/BattleEntryPresentationAdapter.cs.meta").read_text()
        ).group(1)
        adapter_blocks = re.findall(r"(?ms)^--- !u!114 &(\d+)\n.*?(?=^--- !u!|\Z)", self.scene)
        adapter_id = next(
            file_id for file_id in adapter_blocks
            if f"guid: {adapter_script_guid}, type: 3}}" in self.yaml_block(114, file_id)
        )
        adapter = self.yaml_block(114, adapter_id)
        self.assertNotRegex(manager, r"(?m)^  (shovel|glove|createPanel|BattleUI|LastStandBtn):")
        self.assertNotIn(f"- component: {{fileID: {adapter_id}}}", canvas)
        self.assertIn(f"- component: {{fileID: {adapter_id}}}", battle_parent)
        self.assertEqual("1776070185", adapter_id)
        self.assertIn("m_GameObject: {fileID: 1153}", adapter)
        self.assertIn("shovel: {fileID: 4912}", adapter)
        self.assertIn("glove: {fileID: 5019}", adapter)
        self.assertIn("createPanel: {fileID: 5274}", adapter)
        self.assertIn("lastStandButton: {fileID: 1022}", adapter)
        self.assertIn("m_Name: Shovel", shovel)
        self.assertIn("m_IsActive: 1", shovel)
        self.assertIn("m_Name: Glove", glove)
        self.assertIn("m_IsActive: 1", glove)
        self.assertIn("m_Name: CreatePanel", create_panel)
        self.assertIn("m_IsActive: 1", create_panel)
        self.assertIn("m_Name: Battle", battle_parent)
        self.assertIn("m_IsActive: 0", battle_parent)

    def test_adapter_is_cached_and_callable_while_battle_is_inactive(self):
        self.assertNotRegex(self.adapter, r"(?m)\b(?:Awake|OnEnable|OnDisable)\s*\(")
        self.assertIn("ValidateInactiveProviderFixture()", self.migration)
        self.assertIn("battleRoot.AddComponent<BattleEntryPresentationAdapter>()", self.migration)
        self.assertIn("battleEntryPresentationOwner", self.migration)
        self.assertIn("ResolveBattleEntryPresentation", self.migration)
        self.assertIn("adapter.isActiveAndEnabled", self.migration)
        self.assertIn("adapter.OpenBattleUI()", self.migration)
        self.assertIn("manager.HasLastStandButton", self.migration)
        self.assertIn("manager.SetBattleRootActive(true)", self.migration)
        self.assertIn("manager.SetBattleRootScale", self.migration)
        self.assertIn("manager.SetLastStandButtonActive", self.migration)
        self.assertIn("lastStandButton.activeInHierarchy", self.migration)
        self.assertIn('GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)', self.migration)
        self.assertIn("instanceField.SetValue(null, previousInstance)", self.migration)
        self.assertNotIn('GetProperty("Instance"', self.migration)
        self.assertIn('GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)', self.migration)
        self.assertIn("awakeMethod.Invoke(manager, null)", self.migration)
        self.assertIn("File.Replace(temporaryPath, ScenePath, null)", self.migration)
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", self.migration)

    def test_only_lvmanager_calls_the_preserved_open_battle_ui_wrapper(self):
        self.assertEqual(2, self.lv_manager.count("UIManager.Instance.OpenBattleUI();"))
        for path in (ASSETS / "Scripts").rglob("*.cs"):
            if path.name == "UIManager.cs":
                continue
            source = path.read_text(encoding="utf-8", errors="replace")
            self.assertNotRegex(source, r"UIManager\s*\.\s*Instance\s*\.\s*(shovel|glove|createPanel)\b")

    def test_editor_validator_is_wired_and_checks_inactive_reference(self):
        self.assertIn("BattleEntryPresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("shovel.gameObject.activeSelf", self.migration)
        self.assertIn("shovel.gameObject.activeInHierarchy", self.migration)
        self.assertIn("adapter.BoundShovel != shovel", self.migration)
        self.assertIn("adapter.BoundGlove != glove", self.migration)
        self.assertIn("adapter.BoundCreatePanel != createPanel", self.migration)
        self.assertIn('GetField("lastStandButton", flags)', self.migration)
        self.assertIn('GetField("BattleUI", flags) != null', self.migration)
        self.assertIn('GetField("LastStandBtn", flags) != null', self.migration)
        self.assertIn("UIManager.Instance.OpenBattleUI();", self.migration)


if __name__ == "__main__":
    unittest.main()
