import pathlib
import re
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[1]
CONTROLLER_GUID = "392a8d063293ee1285092bd0d9508bbb"
ADAPTER_GUID = "74c5503356724f32a464cc6ee7b4a1f6"

SCENE_BINDINGS = (
    (55, 4926, 196579883, 1, 3883, 4075, 354, 4076),
    (391, 5233, 196579884, 4, 4097, 4252, 615, 1205973256),
    (410, 5252, 196579885, 3, 4114, 4664, 1218, 4667),
    (413, 5256, 196579886, 2, 4117, 4259, 624, 777725841),
    (784, 5637, 196579887, 1, 4368, 4038, 296, 4043),
    (1206, 6044, 196579888, 4, 4656, 4388, 810, 50094361),
    (1305, 6127, 196579889, 2, 4719, 4384, 804, 4389),
    (1475, 6303, 196579890, 3, 4834, 4352, 759, 672094692),
)


def read(relative_path):
    return (ROOT / relative_path).read_text(encoding="utf-8-sig")


def yaml_block(text, class_id, file_id):
    match = re.search(
        r"(?ms)^--- !u!%s &%s\r?\n.*?(?=^--- !u!|\Z)" % (class_id, file_id),
        text,
    )
    if match is None:
        raise AssertionError("missing YAML block %s/%s" % (class_id, file_id))
    return match.group(0)


class SeedCChangePagePresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = read("Assets/Scripts/05_UI/SeedCChangePage.cs")
        cls.contract = read("Assets/Scripts/05_UI/ISeedCChangePageView.cs")
        cls.adapter = read("Assets/Scripts/05_UI/SeedCChangePageViewAdapter.cs")
        cls.editor = read("Assets/Editor/SeedCChangePagePresentationMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.scene = read("Assets/Scenes/GameplayUI.unity")

    def test_controller_keeps_event_system_and_click_dispatch_api(self):
        self.assertNotIn("LightImage", self.controller)
        self.assertIn("[System.NonSerialized] private ISeedCChangePageView view", self.controller)
        for callback in ("IPointerEnterHandler", "IPointerExitHandler", "IPointerClickHandler", "OnPointerEnter", "OnPointerExit", "OnPointerClick"):
            self.assertIn(callback, self.controller)
        for behavior in ("AudioManager.Instance.PlayEFAudio", "SeedChooser.Instance.CurrPage++", "SeedChooser.Instance.CurrPage--", "GameManager.Instance.TryLoadLastCard()"):
            self.assertIn(behavior, self.controller)
        self.assertIn("public int BtnType", self.controller)

    def test_adapter_owns_only_light_visibility_and_preserves_fail_fast_lookup(self):
        self.assertIn('transform.Find("Light")', self.adapter)
        self.assertIn("GetComponent<Image>()", self.adapter)
        self.assertIn("LightImage.transform.localScale = visible ? Vector3.one : Vector3.zero", self.adapter)
        self.assertIn("MissingComponentException", self.adapter)
        self.assertIn("SetLightVisible(bool visible)", self.contract)
        self.assertIn("SetLightVisible(false)", self.controller)

    def test_all_eight_scene_components_keep_owner_btn_type_and_light_image_identity(self):
        for owner_id, controller_id, adapter_id, btn_type, owner_transform_id, light_transform_id, light_go_id, light_image_id in SCENE_BINDINGS:
            owner = yaml_block(self.scene, 1, owner_id)
            controller = yaml_block(self.scene, 114, controller_id)
            adapter = yaml_block(self.scene, 114, adapter_id)
            self.assertIn("- component: {fileID: %s}" % adapter_id, owner)
            self.assertIn("m_GameObject: {fileID: %s}" % owner_id, controller)
            self.assertIn("guid: " + CONTROLLER_GUID, controller)
            self.assertIn("BtnType: %s" % btn_type, controller)
            self.assertNotIn("LightImage:", controller)
            self.assertIn("m_GameObject: {fileID: %s}" % owner_id, adapter)
            self.assertIn("guid: " + ADAPTER_GUID, adapter)

            owner_transform = yaml_block(self.scene, 224, owner_transform_id)
            self.assertIn("- {fileID: %s}" % light_transform_id, owner_transform)
            light_transform = yaml_block(self.scene, 224, light_transform_id)
            self.assertIn("m_GameObject: {fileID: %s}" % light_go_id, light_transform)
            light = yaml_block(self.scene, 1, light_go_id)
            self.assertIn("m_Name: Light", light)
            self.assertIn("- component: {fileID: %s}" % light_image_id, light)
            image = yaml_block(self.scene, 114, light_image_id)
            self.assertIn("m_GameObject: {fileID: %s}" % light_go_id, image)
            self.assertIn("guid: fe87c0e1cc204ed48ad3b37840f39efc", image)

    def test_editor_validator_is_registered_and_reopens_saved_scene(self):
        self.assertIn("SeedCChangePagePresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ValidateSceneRoundTrip();", self.editor)
        self.assertIn("ValidateSavedYaml();", self.editor)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)


if __name__ == "__main__":
    unittest.main()
