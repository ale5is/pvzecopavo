from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "Assets/Scripts"
CLIENT = SCRIPTS / "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"
SERVER = SCRIPTS / "03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
MATRIX = ROOT / "NETWORK_MESSAGE_FLOW_MATRIX.md"


def split_arguments(source):
    arguments = []
    start = 0
    depth = 0
    quote = None
    escaped = False
    for index, char in enumerate(source):
        if quote:
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == quote:
                quote = None
        elif char in "\"'":
            quote = char
        elif char in "([{":
            depth += 1
        elif char in ")]}":
            depth -= 1
        elif char == "," and depth == 0:
            arguments.append(source[start:index].strip())
            start = index + 1
    arguments.append(source[start:].strip())
    return arguments


def extract_calls(source, method_names):
    pattern = re.compile(r"\b(" + "|".join(map(re.escape, method_names)) + r")\s*\(")
    for match in pattern.finditer(source):
        opening = source.find("(", match.start())
        depth = 0
        quote = None
        escaped = False
        closing = None
        for index in range(opening, len(source)):
            char = source[index]
            if quote:
                if escaped:
                    escaped = False
                elif char == "\\":
                    escaped = True
                elif char == quote:
                    quote = None
            elif char in "\"'":
                quote = char
            elif char == "(":
                depth += 1
            elif char == ")":
                depth -= 1
                if depth == 0:
                    closing = index
                    break
        if closing is None:
            continue
        arguments = split_arguments(source[opening + 1:closing])
        yield match.group(1), arguments, source[max(0, match.start() - 48):match.start()]


def parse_byte(value):
    value = value.strip()
    if value == "byte.MaxValue":
        return 255
    if value.isdigit():
        return int(value)
    return None


class NetworkMessageFlowMatrixTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.matrix = MATRIX.read_text(encoding="utf-8")

    def test_all_client_sendmsg_pairs_match_the_documented_matrix(self):
        pairs = set()
        for path in SCRIPTS.rglob("*.cs"):
            source = path.read_text(encoding="utf-8", errors="replace")
            for _, arguments, prefix in extract_calls(source, ("SendMsg",)):
                if "void SendMsg" in prefix or len(arguments) < 3:
                    continue
                pair = (parse_byte(arguments[1]), parse_byte(arguments[2]))
                if None not in pair:
                    pairs.add(pair)
        expected = {
            (0, 1), (0, 2), (0, 255),
            (1, 0), (1, 1), (1, 2), (1, 3), (1, 4), (1, 5), (1, 6),
            (1, 7), (1, 9), (1, 10), (1, 11), (1, 12), (1, 13),
            (2, 0), (2, 1),
        }
        self.assertEqual(expected, pairs)
        self.assertNotIn((1, 8), pairs)
        self.assertNotIn((1, 14), pairs)
        self.assertIn("18 active client send pairs", self.matrix)

    def test_all_server_send_pairs_match_the_documented_matrix(self):
        source = SERVER.read_text(encoding="utf-8", errors="replace")
        method_names = (
            "SendJson", "SendJsonToClient", "SendJsonExcept",
            "SendMessage", "SendMessageToClient", "SendMessageExcept",
        )
        pairs = set()
        for name, arguments, prefix in extract_calls(source, method_names):
            if re.search(r"\b(?:void|Task|IEnumerator)\s*$", prefix):
                continue
            indexes = (1, 2) if name in (
                "SendJsonToClient", "SendJsonExcept", "SendMessageToClient", "SendMessageExcept"
            ) else (0, 1)
            if len(arguments) <= max(indexes):
                continue
            pair = (parse_byte(arguments[indexes[0]]), parse_byte(arguments[indexes[1]]))
            if None not in pair:
                pairs.add(pair)
        expected = (
            {(0, 1), (0, 2), (0, 3), (0, 255)}
            | {(1, value) for value in range(15)}
            | {(2, value) for value in range(7)}
            | {(3, value) for value in range(13)}
            | {(4, value) for value in range(7)}
        )
        self.assertEqual(expected, pairs)
        self.assertIn("46 active server→client send pairs", self.matrix)
        self.assertIn("(4,99)", self.matrix)

    def test_directional_collisions_and_host_loopback_are_documented(self):
        self.assertIn("Direction-specific collisions are real", self.matrix)
        self.assertIn("Server → host client", self.matrix)
        self.assertIn("ServerClientId", self.matrix)
        self.assertIn("that is `(2,4)`", self.matrix)


if __name__ == "__main__":
    unittest.main()
