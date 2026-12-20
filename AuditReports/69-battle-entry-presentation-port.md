# Battle-entry presentation port — 2026-12-20

- `UIManager` no longer owns serialized `Shovel`, `Glove` or `CreatePanel` references. Its public `OpenBattleUI()` compatibility method delegates to one `IBattleEntryPresentation` provider before preserving the existing QuickChat and BattleUI activation sequence.
- Preserved `BattleEntryPresentationAdapter` component `1776070185` and moved its owner from Canvas GO `914` to the existing inactive Battle GO `1153`. Its original Shovel component `4912` (GO `44`), Glove component `5019` (GO `158`) and CreatePanel component `5274` (GO `430`) references are unchanged.
- `UIManager.Awake` calls `ResolveBattleEntryPresentation()`, which discovers providers with `GetComponentsInChildren<MonoBehaviour>(true)`. The resolver was extracted from the prior inline scan so the Editor fixture can exercise the exact discovery method. The adapter has no Awake/OnEnable/OnDisable callbacks, so UIManager caches it while Battle is inactive.
- `UIManager.OpenBattleUI()` still invokes the adapter before `BattleUI.SetActive(true)`. The inactive-provider fixture verifies the cached adapter remains callable before Battle activation. The real adapter's dispatch order remains Shovel -> Glove -> CreatePanel; `LVManager` retains its two original `UIManager.Instance.OpenBattleUI()` callsites.
- The Shovel reference is now internal to the Battle subtree. Glove and CreatePanel remain explicit external call-outs from the Battle-entry coordinator. Shovel GO `44` remains `activeSelf=true` under inactive Battle; its `LvStart` lazily resolves `IShovelView` and does not require the Shovel component's Awake to have run.
- `BattleEntryPresentationMigration` performs a guarded YAML owner move, preserves component fileID and serialized targets, validates the inactive Battle owner and all three target identities, and verifies the provider resolver fixture. Scene validation does not call `SaveScene` or reserialize GameplayUI.
- Full Unity `ProjectAuditRunner.RunBatch`: PASS, exit code 0. Focused Battle-entry tests **7/7**; full Python Tools suite **875/875 PASS** with `ResourceWarning` treated as an error. Current regenerated matrix: **23 pairs / 25 edges**; see `AuditReports/110-battle-entry-adapter-battle-root.md`.
- No Player build or broad gameplay Play Mode parity run is claimed.

## Follow-up: Battle root and LastStand properties ? 2026-12-20

- The inactive Battle adapter now owns its own root through `BattleRoot` and the original LastStandBtn GO `1022` through `lastStandButton`.
- `UIManager.BattleUI` and `UIManager.LastStandBtn` are read-only properties over the same cached `IBattleEntryPresentation`; no concrete serialized pointers remain on UIManager for these objects.
- The exact YAML change removes two UIManager lines and adds one adapter line. See `AuditReports/112-battle-ui-root-properties.md` for full evidence and validation.
