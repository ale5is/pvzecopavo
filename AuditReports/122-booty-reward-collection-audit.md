# Booty reward collection audit — 2026-12-24

## Production path

- `LVManager.SpawnBooty` instantiates `GameConf.Moneybag`, requires the root `Booty` component, initializes the reward, resolves its world position to an active map `Grid`, then sets `BootyIsAppeared` and `OnlyBooty`.
- `Assets/GameObject/Booty.prefab` has a root `Booty` MonoBehaviour, enabled `BoxCollider2D` and enabled `Animator`. The collider is on the same root object as `Booty`, so Unity's `OnMouseDown` message can reach the pickup component. The Moneybag sprite renderer is a child.
- `Booty.OnMouseDown` accepts the pickup only when the game is not a client and `isClicked` is false. It delegates to `CollectBooty`; the click handler's guard is what prevents repeated pointer clicks. `CollectBooty` itself is public and does not independently reject a second direct call.
- `CollectBooty` starts the fly coroutine, obtains the Booty particle from `PoolManager`, invokes `LV.BootyEvent`, optionally invokes `FirstBootyEvent`, advances `LastAdventureId` when the selected adventure bounds allow it, calls `GameManager.AddNewPlant`, plays `BootyShine`, saves profile/level progress, collects all suns, and sends the despawn message when running as server.
- The `BootyShine` animation clip contains an animation event named `FillScreen` at 3 seconds. `Booty.FillScreen` forwards to `EffectPanel.WinGame(this)`, so a complete pickup test must account for the award/scene transition and not merely assert the initial click.

## Level 10014 reward specifics

- Easy level 10014 configures `BootySprite.Almanac` and a `BootyEvent` that sets `GameManager.Instance.LocalPlayerSave.AlmanacUnLock = true`.
- Its `BootyPlant` remains the default `PlantType.Nope`; `GameManager.AddNewPlant` explicitly ignores `Nope`, so this reward does not unlock a plant card through that call.
- The existing nine-wave test uses a fresh in-memory `UserSave` and confirms `lastSavePath` is empty. `SaveUserInfo` and `SaveLvInfo` both fail closed before writing when the profile path is invalid/empty. Keep that isolation in any collection test.

## Coverage gap and safe test shape

- The current nine-wave test proves the real scheduler/death-callback path spawns `OnlyBooty`, but never calls the pickup path. The first-wave combat smoke does not cover Booty collection either.
- A focused extension can use the already spawned `OnlyBooty`, wrap and count the real level `BootyEvent`, call `OnMouseDown` twice, and assert the event is invoked exactly once, Almanac unlock is persisted in the in-memory profile, and the animator enters `BootyShine`. It should then observe the real `FillScreen` animation event and `EffectPanel.WinGame` outcome in the isolated sandbox, while confirming no user save path is active.
- Do not replace the production click handler with a direct `CollectBooty` call in that test: doing so bypasses the `isClicked` guard whose idempotence is part of the user-facing pickup path.
- Do not edit production reward code based on this static review; no runtime failure has been reproduced.
- Added a source-contract assertion for the final award transition: `CollectBooty` plays the `BootyShine` Animator state; `Booty.controller` binds that state to the exact `BootyShine.anim` clip; the clip dispatches `FillScreen` at 3 seconds; `Booty.FillScreen` calls `EffectPanel.WinGame`; and the guarded fade coroutine calls `LVManager.GameWin`. This is serialized/source coverage, not an animation-time runtime test.

## Public collection callers and multiplayer authority

- `Booty.OnMouseDown` is the local pickup entrypoint. It checks `!GameManager.Instance.isClient && !isClicked`, then calls `CollectBooty`. `GameManager.isClient` explicitly excludes a host (`NetworkManager.IsClient && !NetworkManager.IsServer`), so a listen-server host is still allowed to collect by clicking.
- `ChatInput.WinCommand` independently rejects remote clients, spawns the reward and calls `OnlyBooty.CollectBooty()` directly. This is an intentional command path, not a pointer click.
- `CollectBooty` is also the shared client replica handler: on the server it emits `SynBooty { isSpawn = false }` through `OnlineNetworkServer.SendSynBooty` (`type1=3`, `type2=8`); `OnlineNetworkClient.ReceiveMessage` accepts named messages only from `ServerClientId`, then `ProcessWorld(type=8)` calls `CollectBooty` on the client's `OnlyBooty`. The same message handler handles `isSpawn=true` by calling `SpawnBooty`.
- Therefore `CollectBooty` must remain callable on remote clients. Adding the pointer's `!isClient` condition to `CollectBooty`, or moving the current pointer guard there unchanged, would break replicated reward animation/award handling. The current method sets `isClicked=true` but does not reject repeated direct calls; this audit did not establish a duplicate delivery or reproduce double collection, so no production guard was added.
- `GameManager.isServer` is derived from `isOnline && NetworkManager.IsServer`; the host is server-authoritative and also does not satisfy `isClient`. This preserves the intended host click path.

## Validation boundary

- Read-only source/YAML audit plus caller/authority trace. No Unity test, build, visual check or device test was run for this collection path.
- At inspection time C: had 2,635,509,760 bytes free (about 2.45 GiB), below the project's 4 GiB threshold for another Unity build. Recreate the disposable sandbox and rerun the focused/full Editor tests only after sufficient space is available. Never run the test in the source checkout or with user saves mounted.

## Follow-up: reward lifecycle and isolated-runtime retry — 2026-12-24

- Confirmed `LV` is serialized in `Assets/Scenes/GameplayWorld.unity`; `Awake` assigns `LV.Instance` and `OnDestroy` clears it. `LVManager.SpawnBooty` also fails closed when `LV.Instance` is unavailable.
- `Booty.OnMouseDown` is the duplicate-click/client gate. It calls `CollectBooty`, which invokes the level's `BootyEvent` synchronously before playing `BootyShine`. The clip event at 3 seconds calls `FillScreen`; `EffectPanel` then calls `LVManager.GameWin`, which resets gameplay state and opens `AwardScence`. `LVManager.ResetLv` does not clear the level callback; `LV.ResetData` clears it on a subsequent level load. A runtime test should capture/count the callback before wave settlement and assert its invocation immediately after the click, before awaiting the animation transition.
- A fresh disposable retry did not reach gameplay: Unity loaded the Boot scene's `BootLoader`, `GameManager` and `SwfManager` components as missing scripts in that temporary copy (`MonoScript.GetClass` returned null). This is an invalid sandbox/import attempt, not a production runtime failure or a test pass. All unvalidated edits to `GameplayPlacementCombatSmokeTest.cs` were reverted.
- The disposable sandbox and its generated `PavoAuditSandbox/CanvasReadiness` data were removed. No Windows or Android build was generated; the two Android APK artifacts remain untouched until the PC phase is complete. C: currently has about 0.91 GiB free, so do not open Unity or build again until at least 4 GiB is available.
