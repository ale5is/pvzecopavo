# Animation empty-state and frame-callback review — 2026-12-21

Read-only review of the six `AnimatorState` blocks with `m_Name: New State` and `m_Motion: {fileID: 0}`, plus all 38 rows in `AuditReports/25-frame-callback-cost-candidates.csv`. No controller, script, prefab, or scene was changed: the evidence does not justify deleting the states or optimizing the candidates without a runtime Profiler capture.

## Six empty-motion Animator states

All six are default/neutral states in controllers that are assigned to live prefabs/scenes or explicitly used by scripts. They are not proven dead assets.

| Controller / state | Evidence | Decision |
|---|---|---|
| `BackYardLeaf.controller` / `New State` (`1102730242686860875`) | Default Base Layer state. Has two outgoing `Change`-conditioned transitions to directional leaf states and two incoming return transitions from those states. | Keep: neutral graph entry/return state. |
| `FrontYardLeaf.controller` / `New State` (`1102730242686860875`) | Default Base Layer state. Has two outgoing `Change`-conditioned transitions to directional leaf states and two incoming return transitions from those states. | Keep: neutral graph entry/return state. |
| `Cage_Controller.controller` / `New State` (`1102730242686860875`) | Default Base Layer state; `CageSplit` has a real motion clip. `Assets/Scripts/01_Gameplay/CombatEffects/Cage.cs:85` explicitly calls `Animator.Play("CageSplit")` when the cage breaks. | Keep: neutral state before the one-shot break animation. |
| `ScaredyShroom_Controller.controller` / Eye Layer `New State` (`1102705390221481576`) | Base Layer has `anim_idle`, `anim_grow`, `anim_scaredidle`, `anim_scared`, `anim_shooting`, and `anim_sleep` motions. Eye Layer has `anim_blink`; `Assets/Scripts/01_Gameplay/Plants/ScaredyShroom.cs:131` calls `PlayAnim("anim_blink", 1)`. | Keep: neutral eye layer between scripted blink plays. |
| `SlotMachine_Controller.controller` / `New State` (`1102730242686860875`) | Default Base Layer state; `down` and `up` have motion clips. `Assets/Scripts/05_UI/SlotMachine.cs:449,486,578` explicitly plays `down`, `up`, and `New State`. | Keep: explicitly used reset/neutral state. |
| `Squash_Controller.controller` / Eye Layer `New State` (`1102589667821646929`) | Default Eye Layer state. `anim_blink` has a motion clip and a transition back to `New State`; `Assets/Scripts/01_Gameplay/Plants/Squash.cs:255` calls `PlayAnim("anim_blink", 1)`. | Keep: neutral eye layer after blinking. |

Conclusion: deleting or filling these six states would alter controller behavior. Their generic names are untidy, but renaming is also unnecessary and could break the explicit `SlotMachine` state-name call.

## 38 frame-callback candidates

The static report contains 38 rows across 13 scripts:

| Candidate category | Rows | Review |
|---|---:|---|
| `component-search` | 13 | Most are guarded one-shot collision/landing checks or active-tool UI paths. `GuestPlayerManager.Update` does perform one `GetComponent<PlantCard>()` per conveyor-belt card each frame; belt cardinality is small and needs profiling before changing its ownership/cache model. |
| `instantiate-destroy` | 10 | These are terminal event branches (impact, out-of-bounds, invalid pooled object, or one-time cleanup), not unconditional per-frame instantiate/destroy loops. |
| `spatial-query` | 10 | The meaningful recurring candidates are projectile grid/map lookups (`BulletBase`, `BulletPult`, `TrackBullet`), attacking zombie grid refresh (`ZombieBase`), moving mower/wheel lookups (`LawnMower`, `SteelWheel`). `PlantCard` lookup is gated by active placement/drag; some projectile target lookups are gated by a one-time umbrella check. |
| `coroutine-scheduling` | 5 | `LawnMower` sets `going = true` at coroutine entry and guards scheduling with `!going`; `ZombieBase.UpLadder` sets `dontChangeState = true` immediately; `SlotMachine.TextShark` is scheduled after a spin result. These are state/event transitions, not unguarded per-frame starts. |

### Profiler targets if a measured regression is reproduced

1. `BulletBase.Update` and `BulletPult.Update`: `GetGridByWorldPos` while each projectile is active.
2. `TrackBullet.Update`: `GetCurrMap` while the projectile is active.
3. `ZombieBase.Update`: `GetGridByWorldPos` while a zombie is in `Attack`.
4. `SteelWheel.Update`: `GetCurrMap` every update and `GetGridByWorldPos` while moving.
5. `LawnMower.Update`: `GetGridByWorldPos` while the mower is running.
6. `GuestPlayerManager.Update`: conveyor-belt `GetComponent<PlantCard>()` lookups.
7. `Glove.Update`: `GetComponent<Image>()` while the glove tool is active and the pointer is over a valid target.

`Basketball` and `BulletPult` umbrella `GetComponent` calls follow an `is Umbrellaleaf` / `is UmbrellaleafZombie` type check and occur only when the projectile reaches its one-shot umbrella-check threshold; direct casts could remove the lookup but are not a demonstrated frame bottleneck. `FallHail` resolves `Splash` once on water impact. `MapCloud` and projectile `Destroy` calls are terminal event paths.

Decision: keep the current implementation until a representative gameplay capture reports CPU time, GC allocation, and call counts. The source audit labels every row “static candidate only; profile runtime before optimizing”; changing these paths now would be speculative and risks collision, grid, or network behavior.
