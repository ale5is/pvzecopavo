import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


class ShovelViewPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.shovel = (ASSETS / "Scripts/05_UI/Shovel.cs").read_text(encoding="utf-8")
        cls.contract = (ASSETS / "Scripts/05_UI/IShovelView.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/05_UI/ShovelViewAdapter.cs").read_text(encoding="utf-8")
        cls.migration = (ASSETS / "Editor/ShovelViewPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ASSETS / "Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.blocks = {}
        headers = list(re.finditer(r"(?m)^--- !u!(\d+) &(\d+)\s*$", cls.scene))
        for index, header in enumerate(headers):
            end = headers[index + 1].start() if index + 1 < len(headers) else len(cls.scene)
            cls.blocks[(header.group(1), header.group(2))] = cls.scene[header.start():end]

    def block(self, class_id, file_id):
        self.assertIn((str(class_id), str(file_id)), self.blocks)
        return self.blocks[(str(class_id), str(file_id))]

    def test_contract_and_adapter_own_cursor_lookup_and_visual_mutations(self):
        for method in (
            "SetToolVisible(bool visible)",
            "SetCursorPosition(Vector3 position)",
            "SetCursorRotation(Quaternion rotation)",
            "SetCursorScale(Vector2 scale)",
            "ResetCursorPose()",
        ):
            self.assertIn(method, self.contract)
            self.assertIn("public void " + method, self.adapter)
        self.assertIn('transform.Find("shovel")', self.adapter)
        self.assertIn("Cursor.localRotation = Quaternion.identity", self.adapter)
        self.assertIn("Cursor.localPosition = Vector3.zero", self.adapter)
        self.assertIn("Cursor.localScale = scale", self.adapter)
        self.assertIn("Cursor.position = position", self.adapter)
        self.assertIn("transform.localScale = visible ? Vector3.one : Vector3.zero", self.adapter)

    def test_shovel_controller_has_lazy_provider_and_no_direct_cursor_cache(self):
        self.assertIn("private IShovelView view;", self.shovel)
        self.assertIn("GetComponents<MonoBehaviour>()", self.shovel)
        self.assertIn("IShovelView candidate = components[i] as IShovelView", self.shovel)
        self.assertNotIn("shovelImg", self.shovel)
        self.assertNotIn('transform.Find("shovel")', self.shovel)
        self.assertNotRegex(self.shovel, r"(?m)^\s*private void Start\s*\(")
        self.assertNotIn("base.transform.localScale", self.shovel)

    def test_gameplay_and_pointer_ownership_stay_on_shovel_controller(self):
        for member in (
            "IPointerClickHandler", "IPointerEnterHandler", "IPointerExitHandler",
            "public void OnPointerClick", "public void OnPointerEnter", "public void OnPointerExit",
            "private void Update()", "public bool ClearPlant(", "public void LvStart()",
            "UpdateOnlinePreview", "SeedBankCardPlacementCancellationRegistry.Current",
            "UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation(",
            "OnlineNetworkClient.Instance.ApplyTool", "OnlineNetworkServer.Instance.SendShovelAnim",
        ):
            self.assertIn(member, self.shovel)
        self.assertEqual(2, self.shovel.count("UIManager.Instance?.BattlePlayerRosterPresentation?.PlayShovelAnimation("))
        self.assertIn("View?.SetCursorRotation(", self.shovel)
        self.assertIn("View?.ResetCursorPose()", self.shovel)
        self.assertIn("View?.SetCursorScale(", self.shovel)
        self.assertIn("View?.SetCursorPosition(", self.shovel)
        self.assertIn("View?.SetToolVisible(true)", self.shovel)
        self.assertIn("View?.SetToolVisible(false)", self.shovel)

    def test_original_shovel_and_cursor_scene_identities_are_preserved(self):
        shovel_go = self.block(1, 44)
        shovel_transform = self.block(224, 3874)
        shovel_component = self.block(114, 4912)
        cursor_go = self.block(1, 407)
        cursor_transform = self.block(224, 4111)
        self.assertIn("m_Name: Shovel", shovel_go)
        self.assertIn("- component: {fileID: 4912}", shovel_go)
        self.assertIn("m_GameObject: {fileID: 44}", shovel_component)
        self.assertIn("m_GameObject: {fileID: 44}", shovel_transform)
        self.assertIn("m_LocalScale: {x: 0, y: 1, z: 1}", shovel_transform)
        self.assertIn("- {fileID: 4111}", shovel_transform)
        self.assertIn("m_Name: shovel", cursor_go)
        self.assertIn("m_GameObject: {fileID: 407}", cursor_transform)
        self.assertIn("m_Father: {fileID: 3874}", cursor_transform)
        self.assertIn("m_AnchoredPosition: {x: 4.8, y: 8.3}", cursor_transform)
        self.assertIn("m_LocalScale: {x: 1, y: 1, z: 1}", cursor_transform)

    def test_editor_migration_is_registered_and_preserves_inactive_hierarchy(self):
        self.assertIn("ShovelViewPresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("shovel.gameObject.AddComponent<ShovelViewAdapter>()", self.migration)
        self.assertIn("RequireIdentity(shovel, 4912", self.migration)
        self.assertIn("RequireIdentity(shovel.gameObject, 44", self.migration)
        self.assertIn("RequireIdentity(cursor, 4111", self.migration)
        self.assertIn("RequireIdentity(cursor.gameObject, 407", self.migration)
        self.assertIn("shovel.gameObject.activeInHierarchy", self.migration)
        validate = self.migration.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.SaveScene(scene)", self.migration.split("public static void ValidateCurrentProject()", 1)[0])
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn("providers.Length != 1", self.migration)

    def test_adapter_is_lifecycle_neutral_and_has_no_serialized_scene_targets(self):
        self.assertNotRegex(self.adapter, r"\b(?:Awake|Start|OnEnable|OnDisable)\s*\(")
        self.assertNotRegex(self.adapter, r"\[SerializeField\]")
        self.assertNotRegex(self.adapter, r"\bpublic\s+(?:Transform|GameObject|Image)\s+\w+\s*;")
        self.assertIn('typeof(ShovelViewAdapter).GetMethod("OnEnable", flags) != null', self.migration)
        self.assertIn('Regex.IsMatch(adapterBlocks[0].Value, @"(?m)^  (cursor|shovel):")', self.migration)

    def test_editor_guid_validation_accepts_windows_crlf_meta_files(self):
        migration = (ASSETS / "Editor/ShovelViewPresentationMigration.cs").read_text(encoding="utf-8")
        adapter_meta = (ASSETS / "Scripts/05_UI/ShovelViewAdapter.cs.meta").read_bytes().decode("utf-8")
        pattern_call = re.search(r'Regex\.Match\(adapterMeta,\s*@"([^"]+)"\)', migration)
        self.assertIsNotNone(pattern_call)
        self.assertIsNotNone(re.search(pattern_call.group(1), adapter_meta))


if __name__ == "__main__":
    unittest.main()
