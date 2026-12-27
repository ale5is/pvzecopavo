import re
import csv
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"


FIELDS = {
    "AllMoreOptionPage": "GameObject",
    "GrapNoAndroid": "GameObject",
    "MOMainPage": "GameObject",
    "MOHardPage": "GameObject",
    "MOGraphicsPage": "GameObject",
    "MOQuickChatPage": "GameObject",
    "MOStatisticsPage": "GameObject",
    "CardSlectorBt": "Image",
    "CdDownBt": "Image",
    "LightningBt": "Image",
    "NormalSunBt": "Image",
    "OpenQChatBt": "Image",
    "RainFogBt": "Image",
    "SlowSunBt": "Image",
    "SunUpBt": "Image",
    "VsyncBt": "Image",
    "FrameDisplayBt": "Image",
    "FrameText": "Text",
    "ResolutionText": "Text",
    "QuickChat1": "InputField",
    "QuickChat2": "InputField",
    "QuickChat3": "InputField",
}


SCENE_TARGETS = {
    "AllMoreOptionPage": ("GameObject", 653),
    "GrapNoAndroid": ("GameObject", 392),
    "MOMainPage": ("GameObject", 1008),
    "MOHardPage": ("GameObject", 466),
    "MOGraphicsPage": ("GameObject", 642),
    "MOQuickChatPage": ("GameObject", 69),
    "MOStatisticsPage": ("GameObject", 867),
    "CardSlectorBt": ("Component", 527426272),
    "CdDownBt": ("Component", 1748352746),
    "LightningBt": ("Component", 1195925874),
    "NormalSunBt": ("Component", 2090933633),
    "OpenQChatBt": ("Component", 1091118306),
    "RainFogBt": ("Component", 681113992),
    "SlowSunBt": ("Component", 397420664),
    "SunUpBt": ("Component", 856049969),
    "VsyncBt": ("Component", 1188742768),
    "FrameDisplayBt": ("Component", 604851318),
    "FrameText": ("Component", 748999067),
    "ResolutionText": ("Component", 1250268743),
    "QuickChat1": ("Component", 1249337655),
    "QuickChat2": ("Component", 517833927),
    "QuickChat3": ("Component", 527937618),
}

SCENE_COMPONENT_TYPES = {
    "CardSlectorBt": "Image",
    "CdDownBt": "Image",
    "LightningBt": "Image",
    "NormalSunBt": "Image",
    "OpenQChatBt": "Image",
    "RainFogBt": "Image",
    "SlowSunBt": "Image",
    "SunUpBt": "Image",
    "VsyncBt": "Image",
    "FrameDisplayBt": "Image",
    "FrameText": "Text",
    "ResolutionText": "Text",
    "QuickChat1": "InputField",
    "QuickChat2": "InputField",
    "QuickChat3": "InputField",
}


class SetPanelMoreOptionPresentationPortTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.set_panel = (
            (ASSETS / "Scripts/05_UI/SetPanel.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.DisplaySettings.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/05_UI/SetPanel.MoreOptions.cs").read_text(encoding="utf-8")
        )
        cls.contract = (ASSETS / "Scripts/05_UI/IMoreOptionPresentation.cs").read_text(encoding="utf-8")
        cls.adapter = (ASSETS / "Scripts/05_UI/MoreOptionPresentationAdapter.cs").read_text(encoding="utf-8")
        cls.set_panel_view_adapter = (ASSETS / "Scripts/05_UI/SetPanelViewAdapter.cs").read_text(encoding="utf-8")
        cls.game_manager = (
            (ASSETS / "Scripts/00_Core/GameManager.cs").read_text(encoding="utf-8")
            + (ASSETS / "Scripts/00_Core/GameManager.Profile.cs").read_text(encoding="utf-8")
        )
        cls.scene = (ASSETS / "Scenes/GameplayUI.unity").read_text(encoding="utf-8")
        with (ROOT / "AuditReports/43-scene-component-fileid-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.scene_components = list(csv.DictReader(stream))
        with (ROOT / "AuditReports/44-scene-unityevent-exact-index.csv").open(encoding="utf-8-sig", newline="") as stream:
            cls.unity_events = list(csv.DictReader(stream))

    def test_contract_and_adapter_have_exactly_the_22_audited_typed_bindings(self):
        self.assertEqual(22, len(FIELDS))
        for name, type_name in FIELDS.items():
            self.assertRegex(self.contract, rf"(?m)^\s*{type_name}\s+{name}\s*\{{\s*get;\s*\}}")
            self.assertRegex(
                self.adapter,
                rf"(?m)^\s*\[SerializeField\]\s+private\s+{type_name}\s+{name}\s*;",
            )
            self.assertRegex(
                self.adapter,
                rf"(?m)^\s*{type_name}\s+IMoreOptionPresentation\.{name}\s*=>\s*{name};",
            )

        self.assertEqual(22, len(re.findall(r"(?m)^\s*\[SerializeField\]\s+private\s+", self.adapter)))
        self.assertNotIn("Awake(", self.adapter)
        self.assertNotIn("OnEnable(", self.adapter)

    def test_all_22_serialized_fields_are_removed_from_setpanel(self):
        for name, type_name in FIELDS.items():
            self.assertNotRegex(
                self.set_panel,
                rf"(?m)^\s*(?:public|private|protected|internal)\s+{type_name}\s+{name}\s*;",
            )
            self.assertIn(f"private {type_name} {name} =>", self.set_panel)

        self.assertNotIn("private GameObject FrameDisObj", self.set_panel)
        self.assertNotIn("[SerializeField] private GameObject frameDisObj;", self.set_panel_view_adapter)
        self.assertNotRegex(self.adapter, r"\bFrameDisObj\b")

    def test_provider_is_found_from_shared_canvas_root_before_template_creation(self):
        awake = self.set_panel[
            self.set_panel.index("private void Awake()"):
            self.set_panel.index("private GameObject MOMainPage")
        ]
        self.assertIn("transform.root.GetComponentsInChildren<MonoBehaviour>(true)", awake)
        self.assertIn("descendants[i] as IMoreOptionPresentation", awake)
        self.assertLess(awake.index("moreOptionPresentation = candidate"), awake.index("CreateMaximumPerformanceControl()"))
        self.assertEqual(1, awake.count("CreateMaximumPerformanceControl()"))
        self.assertIn("normalQualityLevel = QualitySettings.GetQualityLevel()", awake)

    def test_maximum_performance_template_cloning_order_and_null_guards_remain(self):
        create = self.set_panel[
            self.set_panel.index("private void CreateMaximumPerformanceControl()"):
            self.set_panel.index("private void RefreshMaximumPerformanceUI()")
        ]
        self.assertIn("if (MOGraphicsPage == null || RainFogBt == null)", create)
        self.assertIn("RectTransform templateRect = RainFogBt.GetComponent<RectTransform>()", create)
        self.assertIn("if (templateRect == null)", create)
        self.assertIn("buttonRect.SetParent(MOGraphicsPage.transform, false)", create)
        for copied in (
            "anchorMin", "anchorMax", "pivot", "sizeDelta", "localScale", "anchoredPosition",
        ):
            self.assertIn(f"buttonRect.{copied} = templateRect.{copied}", create)
        for copied in ("sprite", "color", "type", "preserveAspect"):
            self.assertIn(f"image.{copied} = RainFogBt.{copied}", create)
        self.assertIn("if (templateButton != null)", create)
        for copied in ("transition", "colors", "spriteState", "animationTriggers", "navigation"):
            self.assertIn(f"button.{copied} = templateButton.{copied}", create)
        self.assertIn("Text templateText = RainFogBt.GetComponentInChildren<Text>(true)", create)
        self.assertIn("Instantiate(\n                templateText.gameObject,\n                buttonObject.transform,\n                false", create)
        self.assertIn('labelObject.name = "MaximumPerformanceLabel"', create)
        self.assertIn('MaximumPerformanceText.text = "Máximo rendimiento"', create)
        self.assertIn("buttonObject.transform.SetAsLastSibling()", create)

    def test_quick_chat_accessor_and_game_manager_preserve_missing_input_behavior(self):
        accessor = self.set_panel[
            self.set_panel.index("public bool TryGetQuickChatText(int slot, out string text)"):
            self.set_panel.index("public void BindSeedBankSettingsContext")
        ]
        for slot in (1, 2, 3):
            self.assertIn(f"case {slot}:", accessor)
            self.assertIn(f"if (QuickChat{slot} != null)", accessor)
            self.assertIn(f"text = QuickChat{slot}.text", accessor)
        self.assertIn("text = null;\n        return false;", accessor)

        save = self.game_manager[
            self.game_manager.index("public void SaveUserInfo()"):
            self.game_manager.index("public void SaveSAInfo()")
        ]
        self.assertIn("TryGetQuickChatText(1, out string quickChat1)", save)
        self.assertIn("TryGetQuickChatText(2, out string quickChat2)", save)
        self.assertNotRegex(save, r"SetPanel\s*\.\s*QuickChat[12]\b")
        self.assertNotIn("TryGetQuickChatText(3", save)

    def test_exact_original_scene_targets_remain_present_for_prime_scene_integration(self):
        for name, (kind, file_id) in SCENE_TARGETS.items():
            if kind == "GameObject":
                self.assertRegex(self.scene, rf"(?m)^--- !u!1 &{file_id}\s*$", name)
                rows = [
                    row for row in self.scene_components
                    if row["gameobject_file_id"].endswith(f"-{file_id}-0")
                ]
                self.assertTrue(rows, name)
                self.assertTrue(all(row["gameobject_path"].startswith("Canvas/MoreOption") for row in rows), name)
            else:
                self.assertRegex(self.scene, rf"(?m)^--- !u!\d+ &{file_id}\s*$", name)
                rows = [
                    row for row in self.scene_components
                    if row["component_file_id"].endswith(f"-{file_id}-0")
                ]
                self.assertEqual(1, len(rows), name)
                self.assertTrue(rows[0]["gameobject_path"].startswith("Canvas/MoreOption"), name)
                expected_type = SCENE_COMPONENT_TYPES[name]
                self.assertEqual(f"UnityEngine.UI.{expected_type}", rows[0]["component_type"], name)
        self.assertRegex(self.scene, r"(?m)^--- !u!1 &653\s*$[\s\S]{0,700}?m_Name: MoreOption[\s\S]{0,200}?m_IsActive: 0")
        self.assertRegex(self.scene, r"(?m)^--- !u!114 &6204\s*$")

    def test_all_19_more_option_persistent_button_events_still_target_setpanel(self):
        events = [
            row for row in self.unity_events
            if row["source_gameobject_path"].startswith("Canvas/MoreOption/")
        ]
        self.assertEqual(19, len(events))
        for event in events:
            self.assertEqual("UnityEngine.UI.Button", event["source_component_type"])
            self.assertTrue(event["target_component_file_id"].endswith("-6204-0"))
            self.assertEqual("True", event["method_found"])


if __name__ == "__main__":
    unittest.main()
