# Empty Animator motion review

Date: 2026-12-28

The static controller audit found six `m_Motion: {fileID: 0}` state nodes. All six are named `New State` and are the default state of their respective state machine. They are intentionally blank entry/idle states, not missing `.anim` references. Two have outgoing Animator transitions; the other four have explicit runtime `Animator.Play`/`PlayAnim` calls into their retained clip-backed states. No clip, state, transition, controller, or serialized reference was replaced.

| Controller | Empty state | Evidence that the controller remains functional |
|---|---|---|
| `BackYardLeaf.controller` | Base Layer / New State | Two outgoing transitions; `LeafRight.anim` and `LeafLeft.anim` remain assigned. |
| `Cage_Controller.controller` | Base Layer / New State | `Cage.cs` calls `Animator.Play("CageSplit")`; `CageSplit.anim` remains assigned. |
| `FrontYardLeaf.controller` | Base Layer / New State | Two outgoing transitions; `LeftLeaf.anim` and `RightLeaf.anim` remain assigned. |
| `ScaredyShroom_Controller.controller` | Eye Layer / New State | `ScaredyShroom.cs` calls `PlayAnim("anim_blink", 1)`; the blink clip and Base Layer idle/grow/scared/shoot/sleep clips remain assigned. |
| `SlotMachine_Controller.controller` | Base Layer / New State | `SlotMachine.cs` calls `SlotAnimator.Play("down")` and `Play("up")`; both clips remain assigned. |
| `Squash_Controller.controller` | Eye Layer / New State | `Squash.cs` calls `PlayAnim("anim_blink", 1)`; blink and Base Layer idle/jump/look clips remain assigned. |

`EmptyAnimatorDefaultStateMigration` loads the six controllers in the Editor and verifies exactly one empty default `New State` per controller, the retained clip-backed motions, and either outgoing transitions or explicit script-driven entry points. It is registered in `ProjectAuditRunner`. This validation does not claim visual parity or execute the animation in Play Mode.
