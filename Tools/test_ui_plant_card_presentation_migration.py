import pathlib
import re
import unittest


ROOT = pathlib.Path(__file__).resolve().parents[1]
ADAPTER_GUID = "a89daeb462fe41b685a31050c2d41957"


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


class UIPlantCardPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = read("Assets/Scripts/05_UI/UIPlantCard.cs")
        cls.contract = read("Assets/Scripts/05_UI/IUIPlantCardView.cs")
        cls.adapter = read("Assets/Scripts/05_UI/UIPlantCardViewAdapter.cs")
        cls.editor = read("Assets/Editor/UIPlantCardPresentationMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.scene = read("Assets/Scenes/GameplayUI.unity")
        cls.prefab = read("Assets/GameObject/UICard.prefab")

    def test_controller_keeps_gameplay_state_and_drops_serialized_view_fields(self):
        for field in ("maskImg", "image", "WantSunText"):
            self.assertNotRegex(self.controller, r"\b%s\b" % field)
        self.assertNotRegex(self.controller, r"\[SerializeField\]\s+private\s+Image")
        self.assertIn("[System.NonSerialized] private IUIPlantCardView view", self.controller)
        self.assertIn("components[i] is IUIPlantCardView candidate", self.controller)
        for member in ("CardState", "CanPlace", "WantPlace", "CDEnter", "AddChoose", "ClearChoose", "DestroyCardSlot"):
            self.assertIn(member, self.controller)

    def test_adapter_lazily_resolves_original_targets_and_owns_visual_operations(self):
        self.assertIn("GetComponent<Image>()", self.adapter)
        self.assertIn('transform.Find("mask")', self.adapter)
        self.assertIn('transform.Find("CardSunNumText")', self.adapter)
        for method in (
            "CaptureOriginalSprite", "InitializeMaterials", "ApplyCardState", "SetCooldownFill",
            "ReduceCooldownFill", "SetGray", "SetCardSprite", "SetWantSunText", "RestoreOriginalSprite",
        ):
            self.assertIn("void %s(" % method, self.contract) if method != "ApplyCardState" else self.assertIn("bool ApplyCardState(", self.contract)
            self.assertIn("%s(" % method, self.adapter)
        self.assertIn("Instantiate(MaskImage.material)", self.adapter)
        self.assertIn("Instantiate(Image.material)", self.adapter)

    def test_scene_preserves_four_controller_and_owner_bindings_with_adapters(self):
        bindings = (
            (1504, 6318, 196579879, 5841),
            (1508, 6322, 196579880, 953539086),
            (1511, 6326, 196579881, 71418995),
            (1513, 6330, 196579882, 1341827512),
        )
        for game_object_id, controller_id, adapter_id, owner_id in bindings:
            controller = yaml_block(self.scene, 114, controller_id)
            adapter = yaml_block(self.scene, 114, adapter_id)
            self.assertIn("m_GameObject: {fileID: %s}" % game_object_id, controller)
            self.assertIn("ownerSeedBank: {fileID: %s}" % owner_id, controller)
            self.assertNotRegex(controller, r"(?m)^  (maskImg|image|WantSunText):")
            self.assertIn("guid: " + ADAPTER_GUID, adapter)
            owner = yaml_block(self.scene, 1, game_object_id)
            self.assertIn("- component: {fileID: %s}" % adapter_id, owner)

    def test_uicard_prefab_preserves_controller_and_has_same_object_adapter(self):
        controller = yaml_block(self.prefab, 114, 114099118695303065)
        adapter = yaml_block(self.prefab, 114, 196579883)
        owner = yaml_block(self.prefab, 1, 1709254077376921)
        self.assertNotRegex(controller, r"(?m)^  (maskImg|image|WantSunText):")
        self.assertIn("guid: " + ADAPTER_GUID, adapter)
        self.assertIn("- component: {fileID: 196579883}", owner)

    def test_editor_validator_is_registered_in_full_project_audit(self):
        self.assertIn("UIPlantCardPresentationMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ValidateSceneRoundTrip();", self.editor)
        self.assertIn("ValidateSavedYaml();", self.editor)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)


if __name__ == "__main__":
    unittest.main()
