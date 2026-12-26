import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
CHAT_INPUT = (ROOT / "Assets/Scripts/03_Multiplayer/ChatInput.cs").read_text(encoding="utf-8")
MAP_MANAGER = (ROOT / "Assets/Scripts/01_Gameplay/World/MapManager.cs").read_text(encoding="utf-8")
WORKFLOW = (ROOT / ".github/workflows/pvz-static-audit.yml").read_text(encoding="utf-8")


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


class ChatInputDebugThreadTests(unittest.TestCase):
    def test_debug_cpu_loop_is_visible_to_worker_and_cannot_block_process_exit(self):
        self.assertIn("private volatile bool testCpuLoopRunning", CHAT_INPUT)
        self.assertIn("IsBackground = true", CHAT_INPUT)
        self.assertIn('Name = "ChatInput.DebugCpuLoop"', CHAT_INPUT)
        self.assertIn("Thread.SpinWait(1)", CHAT_INPUT)

    def test_debug_cpu_loop_can_be_stopped_and_is_not_duplicated(self):
        test_command = method_body(CHAT_INPUT, "private void TestCommand(")
        self.assertIn("testCpuLoopRunning = false", test_command)
        self.assertIn("testCpuLoopThread != null && testCpuLoopThread.IsAlive", test_command)
        self.assertIn("while (testCpuLoopRunning)", test_command)
        on_destroy = method_body(CHAT_INPUT, "private void OnDestroy(")
        self.assertIn("testCpuLoopRunning = false", on_destroy)

    def test_map_manager_no_longer_allocates_an_unused_point_list(self):
        self.assertNotIn("pointList", MAP_MANAGER)

    def test_regression_test_is_included_in_static_ci(self):
        self.assertIn('"Tools/test_chat_input_debug_thread.py"', WORKFLOW)
        self.assertIn("python Tools/test_chat_input_debug_thread.py", WORKFLOW)


if __name__ == "__main__":
    unittest.main()
