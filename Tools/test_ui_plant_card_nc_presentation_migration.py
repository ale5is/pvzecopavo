import hashlib
import pathlib
import re
import tempfile
import unittest
from unittest import mock

import migrate_ui_plant_card_nc_view as migration


ROOT = pathlib.Path(__file__).resolve().parents[1]
CONTROLLER_GUID = "9b65038fc415d893e0795e6792e1a6ab"
ADAPTER_GUID = "59b72e7d859f4ed9b39c0e993294d336"
EXPECTED_OWNER_SPRITES = {
    583: "3c2b8ee5fc0293149824d588b03825a4",
    1017: "5a34f962a8e220445beaf62ca494e986",
    1089: "8f0ca6207fff3d547818057a1d60a970",
}
EXPECTED_IMAGE_TEXT_BINDING_SHA256 = "c3386eb4aeafbd29e609e8849153df078aa773767f834c12219692dc90717702"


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


def has_yaml_block(text, class_id, file_id):
    return re.search(r"(?m)^--- !u!%s &%s\r?$" % (class_id, file_id), text) is not None


class UIPlantCardNCPresentationMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.controller = read("Assets/Scripts/05_UI/UIPlantCardNC.cs")
        cls.interface = read("Assets/Scripts/05_UI/IUIPlantCardNCView.cs")
        cls.adapter = read("Assets/Scripts/05_UI/UIPlantCardNCViewAdapter.cs")
        cls.editor = read("Assets/Editor/UIPlantCardNCViewMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")
        cls.scene = read("Assets/Scenes/GameplayUI.unity")
        cls.seed_bank_context_fixture = read("Assets/Editor/UIPlantCardNCSeedBankContextMigration.cs")
        cls.seed_bank_animation_fixture = read("Assets/Editor/SeedBankAuxiliaryPresentationMigration.cs")
        cls.chooser_fixture = read("Assets/Editor/ChooserPanelPresentationMigration.cs")

    def test_controller_keeps_gameplay_api_and_owner_sprite(self):
        self.assertNotIn("cardImage", self.controller)
        self.assertNotIn("needText", self.controller)
        self.assertIn("[System.NonSerialized] private IUIPlantCardNCView view", self.controller)
        self.assertIn("ResolveViewProvider(GetComponents<MonoBehaviour>())", self.controller)
        self.assertIn("public Sprite OwnerSprite", self.controller)
        for member in ("IsChoosed", "IsUnLock", "ClickThis(bool haveSound)", "OnPointerDown(PointerEventData eventData)", "BindSeedBankContext", "UnbindSeedBankContext", "CardAnimationRegistry"):
            self.assertIn(member, self.controller)
        self.assertIn("LVSpState.FreeDay", self.controller)
        self.assertIn("seedBankContext.ChooseCard(this)", self.controller)
        self.assertIn("more than one IUIPlantCardNCView provider", self.controller)

    def test_adapter_preserves_original_image_and_inactive_text_fallbacks(self):
        self.assertIn("GetComponent<Image>()", self.adapter)
        self.assertIn("GetComponentInChildren<Text>(true)", self.adapter)
        for operation in ("CardImage.color = color", "CardImage.sprite = sprite", "NeedText.text = text"):
            self.assertIn(operation, self.adapter)
        self.assertIn("ResolveTargets()", self.interface)
        self.assertIn("HasCardImage", self.interface)
        self.assertIn("HasNeedText", self.interface)

    def test_all_120_scene_cards_have_deterministic_adapters_and_no_legacy_fields(self):
        controllers, adapters = migration.validate_text(self.scene)
        self.assertEqual(120, len(controllers))
        self.assertEqual(120, len(adapters))
        owner_sprites = {}
        image_text_bindings = []
        for index, record in enumerate(controllers):
            controller_id = record["controller_id"]
            game_object_id = record["game_object_id"]
            adapter_id = migration.BASE_ADAPTER_FILE_ID + index
            controller = yaml_block(self.scene, 114, controller_id)
            adapter = yaml_block(self.scene, 114, adapter_id)
            owner = yaml_block(self.scene, 1, game_object_id)
            self.assertNotRegex(controller, r"(?m)^  (?:cardImage|needText):")
            self.assertIn("guid: " + CONTROLLER_GUID, controller)
            self.assertIn("guid: " + ADAPTER_GUID, adapter)
            self.assertIn("m_GameObject: {fileID: %s}" % game_object_id, adapter)
            self.assertEqual(1, owner.count("  - component: {fileID: %s}" % adapter_id))
            component_ids = re.findall(r"(?m)^  - component: \{fileID: (\d+)\}", owner)
            image_ids = [
                component_id for component_id in component_ids
                if has_yaml_block(self.scene, 114, component_id) and
                "guid: fe87c0e1cc204ed48ad3b37840f39efc" in yaml_block(self.scene, 114, component_id)
            ]
            transform_ids = [component_id for component_id in component_ids if re.search(
                r"(?m)^--- !u!224 &%s\r?$" % component_id, self.scene)]
            self.assertEqual(1, len(image_ids), "root Image on " + str(game_object_id))
            self.assertEqual(1, len(transform_ids), "root RectTransform on " + str(game_object_id))
            transform = yaml_block(self.scene, 224, transform_ids[0])
            child_ids = re.findall(
                r"(?m)^  - \{fileID: (\d+)\}",
                transform.split("m_Children:", 1)[1].split("m_Father:", 1)[0],
            )
            self.assertEqual(1, len(child_ids), "direct child count on " + str(game_object_id))
            child_transform = yaml_block(self.scene, 224, child_ids[0])
            child_game_object_id = re.search(
                r"(?m)^  m_GameObject: \{fileID: (\d+)\}", child_transform
            ).group(1)
            child_owner = yaml_block(self.scene, 1, child_game_object_id)
            self.assertIn("m_Name: CardSunNumText", child_owner)
            child_component_ids = re.findall(r"(?m)^  - component: \{fileID: (\d+)\}", child_owner)
            text_ids = [
                component_id for component_id in child_component_ids
                if has_yaml_block(self.scene, 114, component_id) and
                "m_Text:" in yaml_block(self.scene, 114, component_id)
            ]
            self.assertEqual(1, len(text_ids), "child Text on " + str(game_object_id))
            image_text_bindings.append("%s:%s:%s:%s" % (
                game_object_id, controller_id, image_ids[0], text_ids[0]))
            sprite = re.search(r"(?m)^  OwnerSprite: \{fileID: 21300000, guid: ([0-9a-f]{32}), type: 2\}", controller)
            if sprite:
                owner_sprites[game_object_id] = sprite.group(1)
        self.assertEqual(EXPECTED_OWNER_SPRITES, owner_sprites)
        binding_hash = hashlib.sha256("\n".join(sorted(image_text_bindings)).encode("utf-8")).hexdigest()
        self.assertEqual(EXPECTED_IMAGE_TEXT_BINDING_SHA256, binding_hash)

    def test_migration_script_is_idempotent_and_preserves_owner_sprite_references(self):
        self.assertEqual(196580000, migration.BASE_ADAPTER_FILE_ID)
        self.assertEqual(120, migration.EXPECTED_INSTANCES)
        self.assertEqual(self.scene, migration.migrate_text(self.scene))
        migration.validate_text(self.scene)

    def test_editor_validator_and_all_existing_fixtures_attach_the_adapter(self):
        self.assertIn("UIPlantCardNCViewMigration.ValidateCurrentProject()", self.runner)
        self.assertIn("ValidateSceneRoundTrip();", self.editor)
        self.assertIn("ValidateCompatibilityFixture();", self.editor)
        self.assertIn("ValidateProviderResolutionGuards(adapter, duplicateAdapter);", self.editor)
        self.assertIn("duplicateProviderOwner.AddComponent<UIPlantCardNCViewAdapter>()", self.editor)
        self.assertIn("level.LvSpStates.Add(LVSpState.FreeDay);", self.editor)
        self.assertIn("DestroyFixtureObject(levelObject);", self.editor)
        self.assertIn("LV.Instance = previousLevel", self.editor)
        self.assertIn("UIPlantCardNCViewAdapter", self.seed_bank_context_fixture)
        self.assertIn("UIPlantCardNCViewAdapter", self.seed_bank_animation_fixture)
        self.assertIn("typeof(UIPlantCardNCViewAdapter)", self.chooser_fixture)

    def test_scene_writer_is_atomic_and_preserves_original_on_replace_failure(self):
        with tempfile.TemporaryDirectory() as directory:
            scene_path = pathlib.Path(directory) / "GameplayUI.unity"
            scene_path.write_bytes(b"original-scene")
            with mock.patch.object(migration, "SCENE_PATH", scene_path):
                migration.write_scene_atomic(b"migrated-scene")
                self.assertEqual(b"migrated-scene", scene_path.read_bytes())

                scene_path.write_bytes(b"original-scene")
                with mock.patch.object(migration.os, "replace", side_effect=OSError("simulated replace failure")):
                    with self.assertRaises(OSError):
                        migration.write_scene_atomic(b"migrated-scene")

            self.assertEqual(b"original-scene", scene_path.read_bytes())
            self.assertEqual(["GameplayUI.unity"], [path.name for path in scene_path.parent.iterdir()])


if __name__ == "__main__":
    unittest.main()
