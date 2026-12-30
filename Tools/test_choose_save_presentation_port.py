import csv
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def component_block(scene_text, file_id):
    match = re.search(
        rf"(?ms)^--- !u!114 &{file_id}\nMonoBehaviour:\n(.*?)(?=^--- !u!|\Z)",
        scene_text,
    )
    if not match:
        raise AssertionError(f"Missing MonoBehaviour component {file_id}")
    return match.group(1)


def game_object_block(scene_text, file_id):
    match = re.search(
        rf"(?ms)^--- !u!1 &{file_id}\nGameObject:\n(.*?)(?=^--- !u!|\Z)",
        scene_text,
    )
    if not match:
        raise AssertionError(f"Missing GameObject {file_id}")
    return match.group(1)


class ChooseSavePresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.game_manager = (
            (ROOT / "Assets/Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ROOT / "Assets/Scripts/00_Core/GameManager.Startup.cs").read_text(encoding="utf-8")
        )
        cls.choose_save = (ROOT / "Assets/Scripts/00_Core/ChooseSave.cs").read_text(encoding="utf-8")
        cls.choose_save_adapter = (ROOT / "Assets/Scripts/00_Core/ChooseSavePresentationAdapter.cs").read_text(encoding="utf-8")
        cls.add_user = (ROOT / "Assets/Scripts/00_Core/AddUser.cs").read_text(encoding="utf-8")
        cls.edit_user = (ROOT / "Assets/Scripts/00_Core/EditUser.cs").read_text(encoding="utf-8")
        cls.contract = (ROOT / "Assets/Scripts/00_Core/IProfileSelectionPresentation.cs").read_text(encoding="utf-8")
        cls.registry = (ROOT / "Assets/Scripts/00_Core/ProfileSelectionPresentationRegistry.cs").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/GameManagerChooseSavePresentationMigration.cs").read_text(encoding="utf-8")
        cls.presentation_migration = (ROOT / "Assets/Editor/ChooseSavePresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.workflow = (ROOT / ".github/workflows/pvz-static-audit.yml").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.boot = (ROOT / "Assets/Scenes/Boot.unity").read_text(encoding="utf-8")
        cls.frontend_catalog = (ROOT / "Assets/Scenes/FrontendCatalog.unity").read_text(encoding="utf-8")
        cls.frontend_start = (ROOT / "Assets/Scenes/FrontendStart.unity").read_text(encoding="utf-8")
        cls.lawn_mower = (ROOT / "Assets/GameObject/LawnMower.prefab").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/51-persistent-game-manager-binding-inventory.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.game_manager_bindings = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/56-choose-save-presentation-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.presentation_bindings = list(csv.DictReader(stream))

    def test_game_manager_depends_only_on_profile_selection_contract(self):
        self.assertIn("IProfileSelectionPresentation", self.game_manager)
        self.assertIn("ProfileSelectionPresentationRegistry.Current", self.game_manager)
        self.assertIn("profileSelectionPresentation?.ShowFirstAddUser()", self.game_manager)
        self.assertNotIn("ChooseSave", self.game_manager)
        self.assertIn("public interface IProfileSelectionPresentation", self.contract)

    def test_registry_and_canvas_presenter_handle_both_awake_orders_and_destruction(self):
        self.assertIn("ProfileSelectionPresentationRegistry.Register(this)", self.choose_save)
        self.assertIn("BindProfileSelectionPresentation(this)", self.choose_save)
        self.assertIn("ProfileSelectionPresentationRegistry.Unregister(this)", self.choose_save)
        self.assertIn("UnbindProfileSelectionPresentation(this)", self.choose_save)
        self.assertIn("ReferenceEquals(Current, presentation)", self.registry)
        self.assertIn("RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)", self.registry)
        self.assertIn("private static void ResetForSubsystemRegistration()", self.registry)
        self.assertIn("Current = null;", self.registry[self.registry.index("private static void ResetForSubsystemRegistration()"):])
        self.assertIn('GetMethod(', self.presentation_migration)
        self.assertIn('"ResetForSubsystemRegistration", BindingFlags.Static | BindingFlags.NonPublic', self.presentation_migration)
        self.assertIn("RuntimeInitializeOnLoadMethodAttribute", self.presentation_migration)
        self.assertIn("public class ChooseSave : MonoBehaviour, IProfileSelectionPresentation", self.choose_save)

    def test_registry_imports_unity_namespace_for_subsystem_reset_attribute(self):
        self.assertRegex(self.registry, r"(?m)^using UnityEngine;\s*$")

    def test_registry_compile_regression_test_is_wired_into_static_ci(self):
        self.assertIn('"Tools/test_choose_save_presentation_port.py"', self.workflow)
        self.assertIn("python Tools/test_choose_save_presentation_port.py", self.workflow)

    def test_profile_ui_reopens_its_panel_without_activating_the_canvas_controller(self):
        self.assertIn("public void ShowPanel()", self.choose_save)
        self.assertIn("presentation.ShowPanel()", self.choose_save)
        self.assertIn("showCanvas.SetActive(true)", self.choose_save_adapter)
        display_body = self.add_user.split("public void Display(bool canCancel)", 1)[1].split("public void Confirm()", 1)[0]
        self.assertNotIn("ChooseSave.Instance.ShowPanel()", display_body)
        self.assertIn("ChooseSave.Instance.ShowPanel()", self.edit_user)
        self.assertNotIn("ChooseSave.Instance.gameObject.SetActive", self.add_user + self.edit_user)
        self.assertNotIn("ChooseSave.Instance.transform.localScale", self.edit_user)

    def test_first_profile_creation_does_not_open_the_profile_selector(self):
        contract = (ROOT / "Assets/Scripts/00_Core/IChooseSavePresentation.cs").read_text(encoding="utf-8")
        self.assertIn("void ShowFirstAddUser();", contract)
        self.assertIn("presentation.ShowFirstAddUser();", self.choose_save)
        first_add_user = self.choose_save_adapter.split("public void ShowFirstAddUser()", 1)[1].split("public void ShowEditUser", 1)[0]
        self.assertIn("showCanvas.SetActive(false)", first_add_user)
        self.assertIn("addUser.Display(false)", first_add_user)
        self.assertNotIn("ShowPanel()", first_add_user)

    def test_frontend_background_and_lawn_mower_use_unlit_sprite_materials(self):
        sprite_lit_default = "a97c105638bdf8b4a8650670310a4cd3"
        mower_lit_default = "7b3a32f523b95544381f0a22f8d69938"
        self.assertNotIn(sprite_lit_default, self.frontend_catalog + self.frontend_start)
        self.assertNotIn(mower_lit_default, self.lawn_mower)
        self.assertIn("guid: c5fbb8e77561da446b4ff4b9b91b8fd3", self.frontend_start)
        self.assertIn("guid: 0ccacc35eee34124cb37862146e05e2b", self.lawn_mower)
        self.assertIn("guid: 510f1af58a2d1a245bbf72def84a865b", self.lawn_mower)

    def test_game_manager_is_owned_by_boot_and_choose_save_remains_on_canvas(self):
        game_manager_root = game_object_block(self.boot, 1776070180)
        canvas_root = game_object_block(self.scene, 914)
        game_manager_component = component_block(self.boot, 1776070181)
        choose_save_component = component_block(self.scene, 1776070183)
        choose_save_adapter = component_block(self.scene, 196579841)
        self.assertNotIn("component: {fileID: 1776070183}", game_manager_root)
        self.assertIn("component: {fileID: 1776070181}", game_manager_root)
        self.assertIn("component: {fileID: 1776070183}", canvas_root)
        self.assertIn("m_GameObject: {fileID: 1776070180}", game_manager_component)
        self.assertIn("m_GameObject: {fileID: 914}", choose_save_component)
        for binding in (
            "saveOptionPrefab: {fileID: 1709254077376921, guid: b4fb95f620e442b43bb75532b577e204, type: 3}",
            "content: {fileID: 1075}",
            "addUser: {fileID: 5290}",
            "editUser: {fileID: 5904}",
            "showCanvas: {fileID: 383}",
        ):
            self.assertIn(binding, choose_save_adapter)
        for field in ("SaveOption", "Content", "AddUser", "EditUser", "ShowCanvas"):
            self.assertNotRegex(choose_save_component, rf"(?m)^  {field}:")

        self.assertEqual([], self.game_manager_bindings)
        self.assertEqual(5, len(self.presentation_bindings))
        self.assertEqual(
            {"saveOptionPrefab", "content", "addUser", "editUser", "showCanvas"},
            {row["property_path"] for row in self.presentation_bindings},
        )
        self.assertEqual({"Canvas"}, {row["source_root"] for row in self.presentation_bindings})

    def test_editor_migration_guards_identity_and_unity_event_targets(self):
        self.assertIn("RequireLocalFileId(GlobalObjectId.GetGlobalObjectIdSlow(chooseSave).ToString(), 1776070183", self.migration)
        self.assertIn("button.onClick.GetPersistentTarget(callIndex) != chooseSave", self.migration)
        self.assertIn("SceneManager.GetSceneByPath(ScenePath)", self.migration)
        self.assertIn("SceneManager.GetSceneByPath(BootScenePath)", self.migration)
        self.assertIn('FindRoot(bootScene, "GameManager")', self.migration)
        self.assertIn("bool hasOtherLoadedScene = false", self.migration)
        self.assertIn("hasOtherLoadedScene ? OpenSceneMode.Additive : OpenSceneMode.Single", self.migration)
        self.assertIn("if (closeAfterValidation && scene.IsValid() && scene.isLoaded)", self.migration)
        self.assertIn("GameManagerChooseSavePresentationMigration.ValidateCurrentProject()", self.runner)


if __name__ == "__main__":
    unittest.main()
