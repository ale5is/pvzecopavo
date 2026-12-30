#!/usr/bin/env python3
"""Source and serialization guards for the LVStartEF presentation port."""

import importlib.util
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
SPEC = importlib.util.spec_from_file_location(
    "lv_start_effect_presentation_report",
    ROOT / "Tools/generate_lv_start_effect_presentation_report.py",
)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class LVStartEffectPresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = (ROOT / "Assets/Scripts/00_Core/ILVStartEffectPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ROOT / "Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.manager = (ROOT / "Assets/Scripts/00_Core/UIManager.cs").read_text(encoding="utf-8") + (ROOT / "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.effect = (ROOT / "Assets/Scripts/01_Gameplay/CombatEffects/LVStartEF.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        cls.validator = (ROOT / "Assets/Editor/LVStartEffectPresentationMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")

    def test_contract_exposes_only_the_four_presentation_commands(self):
        for signature in ("ShowStart()", "Stop()", "ShowBigWave()", "ShowFinalWave()"):
            self.assertIn("void " + signature, self.contract)
        self.assertNotIn("MonoBehaviour", self.contract)
        self.assertNotIn("LVStartEF", self.contract)

    def test_adapter_is_passive_and_does_not_depend_on_effect_activation_lifecycle(self):
        self.assertFalse((ROOT / "Assets/Scripts/00_Core/LVStartEffectPresentationRegistry.cs").exists())
        self.assertNotIn("LVStartEffectPresentationRegistry", self.adapter)
        self.assertNotIn("private void OnEnable()", self.adapter)
        self.assertNotIn("private void OnDisable()", self.adapter)
        self.assertIn("ResolveLVStartEffectPresentation();", self.manager)
        self.assertIn("OfType<ILVStartEffectPresentation>()", self.manager)
        self.assertIn("behaviour.enabled && behaviour.gameObject.activeInHierarchy", self.manager)
        self.assertNotIn("behaviour.isActiveAndEnabled", self.manager)
        self.assertIn("lvStartEffectPresentationOwner = providers[0]", self.manager)
        self.assertIn("base.gameObject.SetActive(value: false)", self.effect)

    def test_adapter_owns_original_component_and_forwards_commands(self):
        self.assertIn("[SerializeField] private LVStartEF lvStartEf", self.adapter)
        for call in ("lvStartEf.Show()", "lvStartEf.StopAll()", "lvStartEf.ShowBigWave()", "lvStartEf.ShowFinalWave()"):
            self.assertIn(call, self.adapter)

    def test_ui_manager_keeps_public_compatibility_wrappers_without_concrete_field(self):
        import re
        self.assertIsNone(re.search(r"(?m)^\s*(?:\[SerializeField\]\s*)?(?:public|private|protected)\s+LVStartEF\s+\w+", self.manager))
        for call in ("ShowStart()", "Stop()", "ShowBigWave()", "ShowFinalWave()"):
            self.assertIn("lvStartEffectPresentationOwner?." + call, self.manager)
        for method in ("ShowLVStartEF", "StopLVStartEF", "ShowBigWaveEF", "ShowFinalWaveEF"):
            self.assertIn("public void " + method + "()", self.manager)

    def test_original_effect_script_and_animation_commands_are_unchanged(self):
        self.assertIn('animator.Play("LVStartEF", 0, 0f)', self.effect)
        self.assertIn('animator.Play("BigWave", 0, 0f)', self.effect)
        self.assertIn("LVStartShowOver()", self.effect)
        self.assertIn("BigWaveShowOver()", self.effect)
        self.assertIn("CloseLast()", self.effect)

    def test_scene_moves_only_the_canvas_binding_and_preserves_effect_components(self):
        canvas = self.scene.split("--- !u!1 &914", 1)[1].split("--- !u!", 1)[0]
        manager = self.scene.split("--- !u!114 &5764", 1)[1].split("--- !u!", 1)[0]
        adapter = self.scene.split("--- !u!114 &196579836", 1)[1].split("--- !u!", 1)[0]
        effect = self.scene.split("--- !u!1 &911", 1)[1].split("--- !u!", 1)[0]
        self.assertIn("- component: {fileID: 196579836}", canvas)
        self.assertIn("m_IsActive: 1", canvas)
        self.assertNotIn("LVStartEF:", manager)
        self.assertIn("lvStartEf: {fileID: 5758}", adapter)
        self.assertIn("- component: {fileID: 2286}", effect)
        self.assertIn("- component: {fileID: 5758}", effect)
        self.assertEqual(0, self.scene.count("  LVStartEF:"))

    def test_editor_validator_checks_read_only_reopen_and_original_animator(self):
        validate = self.validator.split("public static void ValidateCurrentProject()", 1)[1].split("private static void ValidateSourceContract()", 1)[0]
        self.assertNotIn("EditorSceneManager.SaveScene(scene)", validate)
        self.assertIn("if (scene.isDirty)", validate)
        self.assertIn("refusing to serialize unrelated scene data during a read-only audit", validate)
        self.assertIn("EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)", validate)
        self.assertIn("EditorSceneManager.CloseScene(scene, true)", validate)
        self.assertIn("LocalFileId(animator) != 2286", self.validator)
        self.assertIn("adapter.BoundLVStartEffect != effect", self.validator)
        self.assertIn("animator.runtimeAnimatorController == null", self.validator)
        self.assertIn("LVStartEffectPresentationMigration.ValidateCurrentProject()", self.runner)

    def test_report_matches_current_scene_binding_and_refreshes_canvas_inventory(self):
        row = TOOL.build_report()
        self.assertEqual("196579836", row["source_component_local_file_id"])
        self.assertEqual("5758", row["target_local_file_id"])
        self.assertEqual("Canvas/Battle/LVEF", row["target_gameobject_path"])
        self.assertIn("8798e6ff2052ff34b93b3f0afa08e010", row["source_component_file_id"])
        self.assertIn("ILVStartEffectPresentation", row["migration_boundary"])

        summary = (ROOT / "AuditReports/68-lv-start-effect-presentation.md").read_text(encoding="utf-8")
        self.assertIn("maintained by the Unity graph/report generators", summary)

        with (ROOT / "AuditReports/68-lv-start-effect-presentation-bindings.csv").open(encoding="utf-8-sig", newline="") as stream:
            import csv
            self.assertEqual([row], list(csv.DictReader(stream)))
        with (ROOT / "AuditReports/40-canvas-script-field-dependency-audit.csv").open(encoding="utf-8-sig", newline="") as stream:
            import csv
            rows = list(csv.DictReader(stream))
        self.assertFalse(any(item["source_component"] == "UIManager" and item["source_property"] == "LVStartEF" for item in rows))
        self.assertTrue(any(item["source_component"] == "LVStartEffectPresentationAdapter" and item["source_property"] == "lvStartEf" for item in rows))
        with (ROOT / "AuditReports/43-scene-component-fileid-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            import csv
            component_rows = list(csv.DictReader(stream))
        adapter_rows = [item for item in component_rows if item["script_path"] == "Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs"]
        self.assertEqual(1, len(adapter_rows))
        self.assertTrue(adapter_rows[0]["component_file_id"].endswith("-196579836-0"))
        with (ROOT / "AuditReports/21-script-scene-prefab-crossref.csv").open(encoding="utf-8-sig", newline="") as stream:
            import csv
            crossref_rows = list(csv.DictReader(stream))
        adapter_crossref = [item for item in crossref_rows if item["script_path"] == "Assets/Scripts/05_UI/LVStartEffectPresentationAdapter.cs"]
        self.assertEqual(1, len(adapter_crossref))
        self.assertEqual("1", adapter_crossref[0]["scene_component_instances"])
        with (ROOT / "AuditReports/22-unity-serialized-field-candidates.csv").open(encoding="utf-8-sig", newline="") as stream:
            import csv
            field_candidates = list(csv.DictReader(stream))
        self.assertFalse(any(item["script_path"] == "Assets/Scripts/00_Core/UIManager.cs" and item["field"] == "LVStartEF" for item in field_candidates))


if __name__ == "__main__":
    unittest.main()
