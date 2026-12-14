import unittest
import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(source, signature):
    start = source.index(signature)
    opening = source.index("{", start)
    depth = 0
    for index in range(opening, len(source)):
        if source[index] == "{":
            depth += 1
        elif source[index] == "}":
            depth -= 1
            if depth == 0:
                return source[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class SeedBankCardSelectionPresentationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankCardSelectionPresentation.cs")
        cls.adapter = read("Assets/Scripts/05_UI/SeedBankAuxiliaryPresentationAdapter.cs")
        cls.seed_bank = read("Assets/Scripts/05_UI/SeedBank.cs")
        cls.animation = read("Assets/Scripts/05_UI/UIPlantCardAnimation.cs")
        cls.online_seed_bank = read("Assets/Scripts/03_Multiplayer/OnlineSeedBank.cs")
        cls.editor = read("Assets/Editor/SeedBankAuxiliaryPresentationMigration.cs")

    def test_presentation_contract_is_small_and_adapter_implements_it(self):
        self.assertIn("public interface ISeedBankCardSelectionPresentation", self.contract)
        self.assertIn("PlayChooseAnimation", self.contract)
        self.assertIn("PlayClearChooseAnimation", self.contract)
        self.assertIn("ISeedBankCardSelectionPresentation", self.adapter.split("\n", 12)[7])
        self.assertEqual(4, self.adapter.count("[SerializeField]"))

    def test_choose_animation_keeps_original_pool_camera_parent_and_callback_flow(self):
        body = method_body(self.adapter, "public void PlayChooseAnimation(")
        for marker in (
            "Camera.main.WorldToScreenPoint(target.transform.position)",
            "PoolManager.Instance.GetObj(GameManager.Instance.GameConf.CardSlotAnimation)",
            "animation.transform.SetParent(UIManager.Instance.transform)",
            "animation.CreateInit(cardInfo.transform.position, cardInfo, target)",
            "animation.PlayChooseAnimation(targetScreenPosition, false)",
        ):
            self.assertIn(marker, body)
        self.assertIn("if (!needAnimation", body)

    def test_clear_animation_keeps_original_clear_direction_and_early_outs(self):
        body = method_body(self.adapter, "public void PlayClearChooseAnimation(")
        self.assertIn("Camera.main.WorldToScreenPoint(target.transform.position)", body)
        self.assertIn("animation.CreateInit(initialScreenPosition, cardInfo, target)", body)
        self.assertIn("animation.PlayChooseAnimation(cardInfo.transform.position, true)", body)
        self.assertIn("animation.DestroyThis()", body)
        self.assertIn("if (!needAnimation", body)

    def test_seedbank_retains_selection_mutations_and_delegates_only_visual_animation(self):
        self.assertIn("ISeedBankCardSelectionPresentation CardSelectionPresentation => auxiliaryPresentationComponent as ISeedBankCardSelectionPresentation", self.seed_bank)
        choose = method_body(self.seed_bank, "public bool ChooseCard(")
        self.assertIn("target.AddChoose(nC)", choose)
        self.assertIn("target.isChoosed = true", choose)
        self.assertIn("ChoosedNum++", choose)
        self.assertIn("CardSelectionPresentation?.PlayChooseAnimation(nC, target, needAnimation)", choose)
        self.assertNotIn("Camera.main", choose)
        self.assertNotIn("PoolManager.Instance", choose)
        clear = method_body(self.seed_bank, "public void ClearChoose(\n        UIPlantCardNC nC")
        self.assertIn("pC.ClearChoose(true)", clear)
        self.assertIn("CardSelectionPresentation?.PlayClearChooseAnimation(nC, pC)", clear)
        remote_clear = method_body(self.seed_bank, "public void ClearChoose(\n        int cardId")
        self.assertIn("card.ClearChoose(true)", remote_clear)
        self.assertIn("CardSelectionPresentation?.PlayClearChooseAnimation(nC, card, needAnimation)", remote_clear)

    def test_existing_scene_adapter_binding_is_reused_and_editor_audit_covers_interface(self):
        self.assertIn("auxiliaryPresentationComponent", self.seed_bank)
        self.assertIn("adapter is ISeedBankCardSelectionPresentation", self.editor)
        self.assertIn("selectionPresentation.PlayChooseAnimation(null, null, false)", self.editor)
        self.assertIn("selectionPresentation.PlayClearChooseAnimation(null, null, false)", self.editor)
        self.assertIn("RequireReference(new SerializedObject(seedBank), \"auxiliaryPresentationComponent\", adapter)", self.editor)

    def test_remote_card_animation_accepts_missing_local_plant_card_target(self):
        init = method_body(self.animation, "public void CreateInit(")
        self.assertIn("if (nC == null", init)
        self.assertNotIn("pC == null", init)
        self.assertIn("PlantCard = pC", init)
        self.assertIn("if (PlantCard != null)", method_body(self.animation, "private IEnumerator ChooseAnimation(Vector3 target, bool isBack)"))
        self.assertGreaterEqual(self.online_seed_bank.count("component.CreateInit("), 2)
        self.assertGreaterEqual(len(re.findall(r"component\.CreateInit\(\s*[^;]*?\bnull\b\s*\)", self.online_seed_bank)), 2)
        self.assertIn("ValidateRemoteCardAnimationInitialization(preview)", self.editor)
        self.assertIn("animation.CreateInit(Vector2.one, cardInfo, null)", self.editor)
        self.assertIn("bank.uICardAnims.Contains(animation)", self.editor)


if __name__ == "__main__":
    unittest.main()
