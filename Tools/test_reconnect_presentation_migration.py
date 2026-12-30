import re
import unittest
from pathlib import Path
from online_network_server_source import read_online_network_server_source
from online_network_client_source import read_online_network_client_source


ROOT = Path(__file__).resolve().parents[1]


class ReConnectPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = (ROOT / "Assets/Scripts/03_Multiplayer/ReConnect.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/03_Multiplayer/IReConnectPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/ReConnectPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ReConnectPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.yaml = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_contract_exposes_only_reconnect_view_operations(self):
        for signature in (
            "void ClearPlayerNames();",
            "void AppendPlayerName(string name);",
            "void SetAnimationVisible(bool visible);",
        ):
            self.assertIn(signature, self.contract)
        self.assertNotRegex(self.contract, r"\b(?:Text|GameObject|Transform|Button)\b")

    def test_adapter_owns_all_three_original_text_bindings_without_lifecycle(self):
        for field in (
            "[SerializeField] private Text buttonText;",
            "[SerializeField] private Text nameText;",
            "[SerializeField] private Text animationText;",
        ):
            self.assertIn(field, self.adapter)
        self.assertIn('nameText.text += name + "\\n";', self.adapter)
        self.assertIn("animationText.gameObject.SetActive(visible)", self.adapter)
        self.assertNotRegex(self.adapter, r"\b(?:Awake|OnEnable|OnDisable)\s*\(")

    def test_controller_keeps_facade_and_resolves_same_object_provider(self):
        self.assertIn("OfType<IReConnectPresentation>()", self.controller)
        self.assertIn("presentation = providers[0];", self.controller)
        for command in ("OpenInit", "OverClose", "LoadPlayerList", "Reconnect", "ReConnectBtn", "GiveUpBtn"):
            self.assertRegex(self.controller, rf"public\s+void\s+{command}\s*\(")
        for field in ("BtnText", "NameText", "AnimText"):
            self.assertNotRegex(self.controller, rf"(?m)^\s*public\s+Text\s+{field}\s*;")
        self.assertIn("presentation.ClearPlayerNames()", self.controller)
        self.assertIn("presentation.AppendPlayerName(names[i])", self.controller)

    def test_existing_multiplayer_and_seedbank_callers_keep_controller_facade(self):
        seed_bank = (ROOT / "Assets/Scripts/05_UI/SeedBank.cs").read_text(encoding="utf-8")
        client = read_online_network_client_source(ROOT)
        server = read_online_network_server_source(ROOT)
        self.assertIn("ReConnect.Instance.BindSeedBankContext(this)", seed_bank)
        self.assertIn("ReConnect.Instance.UnbindSeedBankContext(this)", seed_bank)
        self.assertIn("ReConnect.Instance.OpenInit(false)", client)
        self.assertIn("ReConnect.Instance.LoadPlayerList(", client)
        self.assertIn("ReConnect.Instance?.OpenInit(false)", server)
        self.assertIn(".LoadPlayerList(names)", server)

    def test_scene_preserves_exact_active_bindings_and_inactive_copy(self):
        active_object = self._block(1, 1438)
        active_controller = self._block(114, 6263)
        adapter = self._block(114, 196579844)
        inactive_object = self._block(1, 429)
        inactive_controller = self._block(114, 5271)
        self.assertIn("- component: {fileID: 196579844}", active_object)
        self.assertIn("guid: a85f2be13042bcf885a2af3a6339d210", active_controller)
        for field in ("BtnText", "NameText", "AnimText"):
            self.assertNotRegex(active_controller, rf"(?m)^  {field}:")
            self.assertNotRegex(inactive_controller, rf"(?m)^  {field}:")
        self.assertIn("guid: e9346d61bfcf4380b4824a6aef2ed78d", adapter)
        self.assertIn("m_GameObject: {fileID: 1438}", adapter)
        self.assertIn("buttonText: {fileID: 344541757}", adapter)
        self.assertIn("nameText: {fileID: 2000656745}", adapter)
        self.assertIn("animationText: {fileID: 1622605444}", adapter)
        self.assertIn("m_Name: HostPassword", inactive_object)
        self.assertIn("guid: a85f2be13042bcf885a2af3a6339d210", inactive_controller)

    def test_persistent_reconnect_event_still_targets_original_component(self):
        events = re.findall(
            r"(?ms)^      - m_Target: \{fileID: 6263\}\n"
            r"        m_TargetAssemblyTypeName: ReConnect, Assembly-CSharp\n"
            r"        m_MethodName: ReConnectBtn\n"
            r"        m_Mode: 1\n        m_Arguments:.*?\n        m_CallState: 2$",
            self.yaml,
        )
        self.assertEqual(1, len(events))

    def test_editor_validator_is_registered_and_reopens_scene(self):
        self.assertIn("ReConnectPresentationMigration.ValidateCurrentProject();", self.runner)
        self.assertIn('Directory.GetFiles(', self.migration)
        self.assertIn('"OnlineNetworkClient.*.cs"', self.migration)
        validate = self.migration.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("scene.isDirty", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn('File.ReadAllText(ScenePath).Replace("\\r\\n", "\\n")', self.migration)
        self.assertIn("AdapterComponentId = 196579844", self.migration)
        self.assertIn("InactiveControllerId = 5271", self.migration)

    def _block(self, class_id, file_id):
        match = re.search(
            rf"(?ms)^--- !u!{class_id} &{file_id}\r?\n.*?(?=^--- !u!|\Z)",
            self.yaml,
        )
        self.assertIsNotNone(match, f"missing YAML block {class_id}/{file_id}")
        return match.group(0)


if __name__ == "__main__":
    unittest.main()
