"""Protect the six intentionally empty animator default/entry states."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]
VALIDATOR = ROOT / "Assets/Editor/EmptyAnimatorDefaultStateMigration.cs"
CONTROLLERS = (
    "BackYardLeaf.controller", "Cage_Controller.controller", "FrontYardLeaf.controller",
    "ScaredyShroom_Controller.controller", "SlotMachine_Controller.controller", "Squash_Controller.controller",
)


class EmptyAnimatorDefaultStateTests(unittest.TestCase):
    def test_validator_covers_all_six_exact_controllers(self):
        validator = VALIDATOR.read_text(encoding="utf-8")
        for controller in CONTROLLERS:
            self.assertIn(controller, validator)
        self.assertIn("ExpectedControllers.Length", validator)
        self.assertIn("emptyDefaultStates.Count != ExpectedControllers.Length", validator)

    def test_empty_states_are_default_new_state_nodes(self):
        validator = VALIDATOR.read_text(encoding="utf-8")
        self.assertIn("machine.defaultState != state", validator)
        self.assertIn('state.name != "New State"', validator)
        self.assertIn("state.motion == null", validator)

    def test_no_transition_controllers_require_direct_script_calls_to_clip_states(self):
        validator = VALIDATOR.read_text(encoding="utf-8")
        for token in ("Cage.cs", "CageSplit", "ScaredyShroom.cs", "anim_blink", "SlotMachine.cs", "SlotAnimator.Play", "Squash.cs"):
            self.assertIn(token, validator)
        self.assertIn("clipBackedStates.Contains", validator)

    def test_validator_is_registered_in_project_audit_runner(self):
        runner = (ROOT / "Assets/Editor/ProjectAuditRunner.cs").read_text(encoding="utf-8")
        self.assertIn("EmptyAnimatorDefaultStateMigration.ValidateCurrentProject()", runner)


if __name__ == "__main__":
    unittest.main()
