# Battle-entry adapter moved onto inactive Battle root — 2026-12-20

## Exact move

- Preserved `BattleEntryPresentationAdapter` component fileID `1776070185` and its script GUID.
- Moved only its owner from Canvas root GO `914` to the existing inactive Battle GameObject `1153`. Canvas no longer lists component `1776070185`; Battle now lists it after the existing `ChooserPresentationAdapter` component `196579837`.
- Preserved all three serialized targets exactly: Shovel component `4912` on GO `44`, Glove component `5019` on GO `158`, and CreatePanel component `5274` on GO `430`. No controller or target object was moved.
- Battle remains inactive at startup. Shovel GO `44` remains `activeSelf=true` beneath inactive Battle; Glove and CreatePanel remain independent Canvas roots.

## Why the inactive owner is safe

- `UIManager.Awake` calls the extracted `ResolveBattleEntryPresentation()` method. That method discovers `IBattleEntryPresentation` with `GetComponentsInChildren<MonoBehaviour>(true)`, so it finds the adapter under inactive Battle and caches the interface before `OpenBattleUI()` is called.
- `BattleEntryPresentationAdapter` has no Awake/OnEnable/OnDisable callbacks and does not depend on being active to execute its public method. `UIManager.OpenBattleUI()` invokes the provider before `BattleUI.SetActive(true)`; the call order remains Shovel -> Glove -> CreatePanel.
- The Editor fixture creates an inactive Battle child, adds the adapter, runs the same resolver called by Awake, verifies `battleEntryPresentationOwner` is the adapter, and invokes `OpenBattleUI()` while the provider remains inactive. The fixture suppresses expected missing-provider logs and restores `UIManager.Instance`.
- `Shovel.LvStart` lazily resolves `IShovelView` on demand; it does not depend on the inactive Shovel object's Awake having run. The existing inactive-parent state and call order are unchanged.

## Inventory impact

- Canvas field inventory remains **421 rows**. The three `BattleEntryPresentationAdapter` rows now originate at `Canvas/Battle` (source subtree `Battle`, source GO `1153`). `shovel` is internal to Battle; `glove` and `createPanel` remain external targets under `Inicio/Glove` and `CreatePanel`.
- The Shovel edge `<CanvasRoot> -> Battle/Shovel` and the two coordinator edges `<CanvasRoot> -> Inicio/Glove` / `<CanvasRoot> -> CreatePanel` are removed. The latter two are now `Battle -> Inicio/Glove` and `Battle -> CreatePanel`.
- Cross-subtree matrix changes from **24 directed pairs / 26 candidate edges** to **23 directed pairs / 25 candidate edges**. Canvas subtree/root groups remain **28**.
- Exact graph remains **13,219 rows / 9,301 scene-object edges / 3,914 asset references**; component index remains **5,161 rows / 1,636 GameObjects / 5,158 components**.

## Validation

- `BattleEntryPresentationMigration.RunBatch`: PASS; exact YAML move, inactive provider discovery, cached interface invocation, original component fileID and all three target references verified. Evidence: `Logs/BattleEntryPresentationMigration-2026-12-20-battle-root-verify5.log`.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: **PASS**, exit code 0. Evidence: `Logs/PvZ-full-audit-2026-12-20-battle-entry.log`.
- Focused Python: Battle-entry port **7/7**, field inventory refresh **6/6**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**, GameplayUI scene **5/5**, UIManager focus overlay **5/5**, UI focus-overlay port **9/9**, scene dependency report generator **4/4**. Full Tools suite: **875/875 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check`: PASS.
- Static audit: **770** C# scripts, zero duplicate GUIDs, zero missing metadata GUIDs, zero missing/stale SCRIPT_MAP rows. Unity inventory: 770 MonoScripts, 250 prefabs, 13 scenes, zero Missing Scripts; two documented original SWF references remain unresolved.
- No Player build or broad gameplay Play Mode parity run was performed.

## Follow-up: BattleUI and LastStandBtn delegated to this adapter ? 2026-12-20

- Added `BattleRoot => gameObject` and a serialized `lastStandButton` reference to original GO `1022`; the adapter still uses component fileID `1776070185` on inactive Battle GO `1153`.
- `IBattleEntryPresentation` now exposes `BattleRoot` and `LastStandButton`. `UIManager.BattleUI` and `UIManager.LastStandBtn` are read-only properties over the cached inactive-inclusive provider; the two duplicate UIManager serialized fields were removed. Existing runtime read callsites are unchanged.
- The LastStand button retains its activeSelf state and its single persistent `UIManager.StartLastStand` event. UIManager Start and battle-root activation continue through the compatibility properties.
- Canvas inventory falls from 420 to **419 rows**; cross-subtree matrix falls from **22 pairs / 24 edges** to **22 / 22**. The Shovel and LastStand bindings are internal to Battle; Glove and CreatePanel remain external targets.
- Full Unity `ProjectAuditRunner.RunBatch`: PASS, exit code 0, read-only. Full Python Tools suite: **878/878 PASS**; focused BattleEntry **7/7**, inventory **6/6**, matrix **3/3**, UIManager focus **5/5**, read-only guard **2/2**. See `AuditReports/112-battle-ui-root-properties.md`.
