import re
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
CORE = ROOT / "Assets/Scripts/00_Core"


class UIManagerPartialMigrationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.main = (CORE / "UIManager.cs").read_text(encoding="utf-8")
        cls.partial = (CORE / "UIManager.PresentationResolution.cs").read_text(encoding="utf-8")
        cls.editor = (ROOT / "Assets/Editor/UIManagerPartialMigration.cs").read_text(encoding="utf-8")
        cls.runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        cls.scene = (ROOT / "Assets/Scenes/GameplayUI.unity").read_text(encoding="utf-8")

    def test_original_component_and_awake_order_remain_on_primary_script(self):
        self.assertIn("public partial class UIManager : MonoBehaviour", self.main)
        self.assertIn("public static UIManager Instance;", self.main)
        calls = [
            "ResolveSetPanel();", "ResolveFrameDisplayVisibility();", "ResolveLVStartEffectPresentation();",
            "ResolveBattlePlayerRosterPresentation();", "ResolveMultiplayerCodePresentation();",
            "ResolveFocusOverlay();", "ResolveBattleEntryPresentation();", "ResolveOpenChatButtonPresentation();",
            "ResolveLogPanelPresentation();", "ResolveConfirmPanelPresentation();", "ResolveOverPanelPresentation();",
            "ResolveOutChatMessagePresentation();", "ResolveChatTextHistoryPresentation();",
        ]
        positions = [self.main.index(call) for call in calls]
        self.assertEqual(positions, sorted(positions))

    def test_all_thirteen_provider_resolvers_exist_only_in_the_partial(self):
        names = (
            "ResolveSetPanel", "ResolveFrameDisplayVisibility", "ResolveLVStartEffectPresentation",
            "ResolveBattlePlayerRosterPresentation", "ResolveMultiplayerCodePresentation", "ResolveFocusOverlay",
            "ResolveBattleEntryPresentation", "ResolveOpenChatButtonPresentation", "ResolveLogPanelPresentation",
            "ResolveConfirmPanelPresentation", "ResolveOverPanelPresentation", "ResolveOutChatMessagePresentation",
            "ResolveChatTextHistoryPresentation",
        )
        for name in names:
            pattern = rf"(?m)^\s*private void {name}\s*\("
            with self.subTest(method=name):
                self.assertEqual(0, len(re.findall(pattern, self.main)))
                self.assertEqual(1, len(re.findall(pattern, self.partial)))
        self.assertIn("GetComponentsInChildren<MonoBehaviour>(true)", self.partial)
        self.assertIn("OfType<IUIFocusOverlay>().ToArray()", self.partial)
        self.assertIn("providers.Length != 1", self.partial)

    def test_editor_compiled_contract_is_registered_and_scene_is_untouched(self):
        self.assertIn("typeof(UIManager).IsSubclassOf(typeof(MonoBehaviour))", self.editor)
        self.assertIn("typeof(UIManager).GetMethod(methodName, Flags)", self.editor)
        self.assertIn("UIManagerPartialMigration.ValidateCurrentProject();", self.runner)
        self.assertIn("guid: 8fee9c72e836bc0b2aee6c80f9b602fb", self.scene)
        self.assertIn("guid: 839d81c53cbd428b852f39520f9870f6", self.scene)


if __name__ == "__main__":
    unittest.main()
