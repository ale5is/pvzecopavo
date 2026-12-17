from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[1]


def read(relative_path):
    return (ROOT / relative_path).read_text(encoding="utf-8")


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
                return source[opening + 1:index]
    raise AssertionError(f"Unclosed method body: {signature}")


class ChatTextRichTextSafetyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.chat_text = read("Assets/Scripts/03_Multiplayer/ChatText.cs")
        cls.prefab = read("Assets/GameObject/ChatText.prefab")

    def test_chat_text_prefab_disables_rich_text(self):
        self.assertIn("m_RichText: 0", self.prefab)
        self.assertNotIn("m_RichText: 1", self.prefab)

    def test_both_chat_render_paths_force_plain_text_before_assignment(self):
        for signature in (
            "public void GetContent(string content)",
            "public void GetContent(string content, Color32 color)",
        ):
            body = method_body(self.chat_text, signature)
            self.assertLess(body.index("text.supportRichText = false"), body.index("text.text = content"))


if __name__ == "__main__":
    unittest.main()
