#!/usr/bin/env python3
"""Protect the final level0 extraction, staging owners and active runtime Hammer effect."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]


class ResidualSceneRootsMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.level0 = (ROOT / "Assets/Scenes/level0.unity").read_text(encoding="utf-8")
        cls.effects = (ROOT / "Assets/Scenes/GameplayEffects.unity").read_text(encoding="utf-8")
        cls.prototypes = (ROOT / "Assets/Scenes/PrototypeStaging.unity").read_text(encoding="utf-8")
        cls.tools = (ROOT / "Assets/Scenes/InputDebugTools.unity").read_text(encoding="utf-8")
        cls.migration = (ROOT / "Assets/Editor/ResidualSceneRootsMigration.cs").read_text(encoding="utf-8")
        cls.bootstrap = (ROOT / "Assets/Scripts/02_StartScene/FrontendCatalogSceneBootstrap.cs").read_text(encoding="utf-8")
        cls.material_controller = (ROOT / "Assets/Scripts/08_Framework/Reanim2UnityAnim/UniqueMaterialController.cs").read_text(encoding="utf-8")
        cls.build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")

    def test_all_four_remaining_level0_roots_are_extracted(self):
        for name in ("Hammer", "New", "TallNut_1", "debug"):
            self.assertNotRegex(self.level0, rf"(?m)^  m_Name: {re.escape(name)}$")
        self.assertIn("m_Name: Hammer", self.effects)
        self.assertIn("m_Name: New", self.prototypes)
        self.assertIn("m_Name: TallNut_1", self.prototypes)
        self.assertIn("m_Name: debug", self.tools)
        self.assertIn("level0 must remain an empty compatibility/entry scene", self.migration)

    def test_active_hammer_visual_stays_in_runtime_gameplayeffects(self):
        self.assertIn("m_Name: Hammer", self.effects)
        animator = re.search(
            r"(?ms)^--- !u!95 &2292\r?\n.*?(?=^--- !u!|\Z)", self.effects
        )
        self.assertIsNotNone(animator)
        self.assertIn("m_CullingMode: 1", animator.group(0))
        self.assertIn("AnimatorCullingMode.CullUpdateTransforms", self.migration)
        meta = (ROOT / "Assets/Scripts/08_Framework/Reanim2UnityAnim/UniqueMaterialController.cs.meta").read_text(encoding="utf-8")
        guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta).group(1)
        self.assertIn("guid: " + guid, self.effects)
        self.assertIn("GameplayEffectsSceneName", self.bootstrap)
        self.assertIn("GameplayEffects.unity", self.build_settings)

    def test_material_controller_owns_and_releases_only_its_runtime_clones(self):
        self.assertIn("new Material(renderer.sharedMaterial)", self.material_controller)
        self.assertIn("runtimeMaterials[i] = instance", self.material_controller)
        self.assertIn("private void OnDestroy()", self.material_controller)
        self.assertIn("Destroy(instance)", self.material_controller)
        self.assertIn("DestroyImmediate(instance)", self.material_controller)

    def test_unowned_prototypes_and_inactive_debug_tools_are_not_in_player_build(self):
        self.assertIn("e30b2d486f58dfc4f80a90d78687a533", self.prototypes)
        self.assertIn("m_Name: Zombie_boss.fla._Stage_", self.prototypes)
        self.assertIn("m_Name: Icecone", self.prototypes)
        self.assertIn("m_Name: TallNut_1", self.prototypes)
        self.assertIn("m_Name: debug", self.tools)
        debug_meta = (ROOT / "Assets/Scripts/03_Multiplayer/local/Control/GuestInputDebug.cs.meta").read_text(encoding="utf-8")
        debug_guid = re.search(r"(?m)^guid: ([0-9a-f]{32})$", debug_meta).group(1)
        self.assertIn("guid: " + debug_guid, self.tools)
        self.assertNotIn("Assets/Scenes/PrototypeStaging.unity", self.build_settings)
        self.assertNotIn("Assets/Scenes/InputDebugTools.unity", self.build_settings)

    def test_editor_validation_preserves_fileids_counts_and_the_missing_swf_reference(self):
        for token in ("1219, 35, 76", "1245, 4, 10", "1173, 1, 2", "173019035, 1, 2", "MissingSwfGuid", "ValidateUniqueMaterialCleanup"):
            self.assertIn(token, self.migration)


if __name__ == "__main__":
    unittest.main()
