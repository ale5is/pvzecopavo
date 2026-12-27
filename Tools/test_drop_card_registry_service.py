import unittest
from pathlib import Path
from plantcard_source import read_plant_card_source
from seedbank_source import read_seed_bank_source


ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    return (ROOT / relative).read_text(encoding="utf-8")


def method_body(text, signature):
    start = text.index(signature)
    opening = text.index("{", start)
    depth = 0
    for index in range(opening, len(text)):
        if text[index] == "{":
            depth += 1
        elif text[index] == "}":
            depth -= 1
            if depth == 0:
                return text[opening:index + 1]
    raise AssertionError(f"Unclosed method: {signature}")


class DropCardRegistryServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.service = read("Assets/Scripts/01_Gameplay/DropCardRegistryService.cs")
        cls.seed_bank = read_seed_bank_source(ROOT) + read("Assets/Scripts/05_UI/SeedBank.Selection.cs")
        cls.plant_card = read_plant_card_source(ROOT)
        cls.editor = read("Assets/Editor/DropCardRegistryServiceMigration.cs")
        cls.runner = read("Assets/Editor/ProjectAuditRunner.cs")

    def test_service_uses_a_small_card_lifecycle_port_without_ui_or_singletons(self):
        self.assertIn("public interface IDropCardLifecycleItem", self.service)
        self.assertIn("public sealed class DropCardRegistryService", self.service)
        self.assertNotIn("SeedBank.Instance", self.service)
        self.assertNotIn("GameManager.Instance", self.service)
        self.assertNotIn("PlantCard", self.service)
        for member in (
            "IsDropCardAlive", "DropOnlineId", "SetDropColliderEnabled",
            "ApplyDropSynchronization", "CancelDropPlacement", "DestroyDropCard",
        ):
            self.assertIn(member, self.service)

    def test_registration_removal_and_dead_unity_object_guard(self):
        register = method_body(self.service, "public void Register(")
        remove = method_body(self.service, "public bool Remove(")
        self.assertIn("card.IsDropCardAlive", register)
        self.assertIn("cards.Remove(card)", remove)

    def test_sync_keeps_first_online_id_match_semantics(self):
        body = method_body(self.service, "public void Synchronize(")
        self.assertIn("if (syn == null)", body)
        self.assertIn("card.DropOnlineId == syn.OnlineId", body)
        self.assertIn("card.ApplyDropSynchronization(syn)", body)
        self.assertIn("break;", body)

    def test_bulk_lifecycle_operations_skip_destroyed_unity_objects(self):
        for signature, action in (
            ("public void SetCollidersEnabled(", "SetDropColliderEnabled(enabled)"),
            ("public void CancelAllPlacement(", "CancelDropPlacement()"),
            ("public void DestroyAll(", "DestroyDropCard()"),
        ):
            body = method_body(self.service, signature)
            self.assertIn("IsDropCardAlive", body)
            self.assertIn(action, body)
        self.assertIn("cards.Clear()", method_body(self.service, "public void DestroyAll("))

    def test_seedbank_retains_compatibility_facades_and_delegates_registry_work(self):
        self.assertIn("private readonly DropCardRegistryService dropCards", self.seed_bank)
        for signature, call in (
            ("public void AllDropBox(", "dropCards.SetCollidersEnabled(enable)"),
            ("public void SynDropCard(", "dropCards.Synchronize(syn)"),
            ("public void RemoveDropCard(", "dropCards.Remove(card)"),
            ("public void ClearCardSlot(", "dropCards.DestroyAll()"),
            ("public void AllCancelPlace(", "dropCards.CancelAllPlacement()"),
        ):
            self.assertIn(call, method_body(self.seed_bank, signature))
        self.assertNotIn("DropCards", self.seed_bank)

    def test_clear_preserves_selected_card_then_drop_card_teardown_order(self):
        body = method_body(self.seed_bank, "public void ClearCardSlot(")
        selected_teardown = body.index("card.DestroyCardSlot()")
        drop_teardown = body.index("dropCards.DestroyAll()")
        self.assertLess(selected_teardown, drop_teardown)

    def test_all_three_spawn_paths_register_and_plantcard_adapts_contract(self):
        self.assertEqual(self.seed_bank.count("dropCards.Register(card)"), 3)
        self.assertIn("IDropCardLifecycleItem", self.plant_card)
        self.assertIn("bool IDropCardLifecycleItem.IsDropCardAlive => this != null", self.plant_card)
        self.assertIn("void IDropCardLifecycleItem.ApplyDropSynchronization(SynItem syn) => OnlineSyn(syn)", self.plant_card)
        self.assertIn("void IDropCardLifecycleItem.DestroyDropCard() => DestroyCardSlot()", self.plant_card)

    def test_editor_audit_covers_registry_behavior_and_is_invoked(self):
        self.assertIn("DropCardRegistryServiceMigration.ValidateCurrentProject()", self.runner)
        for expected in (
            "registry.SetCollidersEnabled(false)", "registry.Synchronize(null)",
            "registry.Synchronize(syn)", "registry.CancelAllPlacement()",
            "registry.Remove(second)", "registry.DestroyAll()",
            "first-match synchronization", "teardown",
        ):
            self.assertIn(expected, self.editor)


if __name__ == "__main__":
    unittest.main()
