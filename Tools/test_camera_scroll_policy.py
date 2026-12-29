"""Protect pure camera scroll policy and the Unity input adapter boundary."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
POLICY = ROOT / "Assets/Scripts/00_Core/CameraScrollPolicy.cs"
CAMERA = ROOT / "Assets/Scripts/00_Core/CameraControl.cs"
VALIDATOR = ROOT / "Assets/Editor/CameraScrollPolicyMigration.cs"


class CameraScrollPolicyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.policy = POLICY.read_text(encoding="utf-8")
        cls.camera = CAMERA.read_text(encoding="utf-8")
        cls.validator = VALIDATOR.read_text(encoding="utf-8")

    def test_policy_is_pure_and_owns_scroll_delta_and_clamp(self):
        self.assertIn("public static class CameraScrollPolicy", self.policy)
        self.assertNotIn("UnityEngine", self.policy)
        self.assertNotIn("MonoBehaviour", self.policy)
        self.assertIn("ResolveScrollDelta(", self.policy)
        self.assertIn("ApplyScroll(", self.policy)

    def test_mobile_touch_lifecycle_preserves_original_scale_and_order(self):
        for token in ("isMobilePlatform && touchCount == 1", "touchBegan", "touchMoved", "touchEndedOrCanceled", "delta = -(touchY - lastTouchY) * 0.002f", "isDragging = false"):
            self.assertIn(token, self.policy)
        self.assertIn("ref lastTouchPosition.y", self.camera)

    def test_camera_keeps_input_acquisition_and_delegates_policy(self):
        for token in ("InputCompat.GetAxis(\"Mouse ScrollWheel\")", "InputCompat.GetTouch(0)", "CameraScrollPolicy.ResolveScrollDelta(", "CameraScrollPolicy.ApplyScroll(targetY, num, scrollSpeed, minY, maxY)"):
            self.assertIn(token, self.camera)
        self.assertIn("Mathf.SmoothDamp", self.camera)

    def test_editor_validator_checks_gesture_and_clamp_boundaries(self):
        for token in ("Touch begin", "Touch move", "Touch end/cancel", "ApplyScroll", "minimum", "maximum"):
            self.assertIn(token, self.validator)
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("CameraScrollPolicyMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
