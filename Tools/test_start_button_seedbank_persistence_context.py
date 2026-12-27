import unittest
from pathlib import Path
from seedbank_source import read_seed_bank_source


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


class StartButtonSeedBankPersistenceContextTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.button = read("Assets/Scripts/05_UI/StartButton.cs")
        cls.game_manager = (
            read("Assets/Scripts/00_Core/GameManager.cs")
            + read("Assets/Scripts/00_Core/GameManager.Profile.cs")
        )
        cls.contract = read("Assets/Scripts/00_Core/ISeedBankPersistenceContext.cs")
        cls.editor = read("Assets/Editor/GameManagerSeedBankPersistenceContextMigration.cs")
        cls.page_button = read("Assets/Scripts/05_UI/SeedCChangePage.cs")

    def test_start_button_saves_selected_cards_through_game_manager_context(self):
        self.assertNotIn("SeedBank.Instance", self.button)
        click = method_body(self.button, "public void OnPointerClick(")
        self.assertIn("gameManager.TrySaveSelectedCard()", click)
        self.assertIn("SeedBank persistence context is unavailable", click)
        self.assertLess(click.index("TrySaveSelectedCard"), click.index("PlayEFAudio"))

    def test_game_manager_forwards_save_to_the_bound_nonserialized_context(self):
        self.assertIn("void SaveSelectedCard()", self.contract)
        save = method_body(self.game_manager, "public bool TrySaveSelectedCard()")
        self.assertIn("seedBankPersistenceContext == null", save)
        self.assertIn("seedBankPersistenceContext.SaveSelectedCard()", save)
        self.assertIn("return true", save)

    def test_editor_migration_requires_the_save_forwarder(self):
        self.assertIn('"TrySaveSelectedCard"', self.editor)

    def test_seed_card_page_button_loads_saved_selection_through_game_manager(self):
        self.assertNotIn("SeedBank.Instance", self.page_button)
        click = method_body(self.page_button, "public void OnPointerClick(")
        self.assertIn("GameManager.Instance.TryLoadLastCard()", click)
        self.assertIn("SeedBank persistence context is unavailable", click)
        self.assertIn("void LoadLastCard()", self.contract)
        self.assertIn("ISeedBankPersistenceContext.LoadLastCard() => LoadLastCard()", read_seed_bank_source(ROOT))
        self.assertIn("TryLoadLastCard", self.editor)


if __name__ == "__main__":
    unittest.main()
