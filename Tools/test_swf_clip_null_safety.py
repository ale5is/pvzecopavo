import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
CONTROLLER = (ROOT / "Assets/Scripts/07_Framework/FTRuntime/SwfClipController.cs").read_text(encoding="utf-8")
CLIP = (ROOT / "Assets/Scripts/07_Framework/FTRuntime/SwfClip.cs").read_text(encoding="utf-8")
MANAGER = (ROOT / "Assets/Scripts/07_Framework/FTRuntime/SwfManager.cs").read_text(encoding="utf-8")
DIGGER = (ROOT / "Assets/Scripts/01_Gameplay/Zombies/DiggerZombie.cs").read_text(encoding="utf-8")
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


class SwfClipNullSafetyTests(unittest.TestCase):
    def test_play_with_missing_asset_fails_closed_without_entering_playing_state(self):
        play = method_body(CONTROLLER, "public void Play(bool rewind)")
        self.assertIn("if (!(bool)clip)", play)
        self.assertIn("_isPlaying = false", play)
        self.assertIn("_tickTimer = 0f", play)
        self.assertLess(play.index("if (!(bool)clip)"), play.index("_isPlaying = true"))

    def test_auto_play_and_frame_updates_are_null_safe(self):
        on_enable = method_body(CONTROLLER, "private void OnEnable(")
        self.assertIn("if (autoPlay && Application.isPlaying)", on_enable)
        self.assertIn("Play(rewind: false)", on_enable)
        update = method_body(CONTROLLER, "internal void Internal_Update(")
        self.assertIn("while (isPlaying && (bool)clip)", update)
        next_frame = method_body(CONTROLLER, "private bool NextClipFrame()")
        self.assertGreaterEqual(next_frame.count("if (!clip)"), 2)
        self.assertIn("if (!(bool)clip)", method_body(CONTROLLER, "public void Play(bool rewind)"))

    def test_missing_clip_disables_mesh_and_has_no_frame_sequence(self):
        change_clip = method_body(CLIP, "private void ChangeClip(")
        self.assertIn("_meshRenderer.enabled = clip", change_clip)
        frame_count = method_body(CLIP, "public int frameCount")
        self.assertIn("if (_curSequence == null || _curSequence.Frames == null)", frame_count)
        self.assertIn("return 0;", frame_count)
        change_sequence = method_body(CLIP, "private void ChangeSequence(")
        self.assertIn("if ((bool)clip && clip.Sequences != null)", change_sequence)

    def test_manager_only_advances_controllers_that_are_playing_with_a_clip(self):
        update = method_body(CONTROLLER, "internal void Internal_Update(")
        self.assertIn("while (isPlaying && (bool)clip)", update)
        self.assertIn("swfClipController.Internal_Update", MANAGER)

    def test_digger_does_not_enable_empty_renderer_for_missing_dirt_clip(self):
        move_out = method_body(DIGGER, "private IEnumerator MoveOut(bool goBack)")
        self.assertIn("dirtClipController != null && (bool)dirtClipController.clip", move_out)
        self.assertLess(move_out.index("bool hasDirtClip"), move_out.index("if (hasDirtClip)"))
        self.assertLess(move_out.index("if (hasDirtClip)"), move_out.index("dirtRenderer.enabled = true"))
        self.assertIn("if (dirtRenderer != null)\n\t\t\t\tdirtRenderer.enabled = false;", move_out)

    def test_regression_test_is_in_static_ci(self):
        self.assertIn('"Tools/test_swf_clip_null_safety.py"', WORKFLOW)
        self.assertIn("python Tools/test_swf_clip_null_safety.py", WORKFLOW)


if __name__ == "__main__":
    unittest.main()
