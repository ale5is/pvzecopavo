# LevelSelect card presentation adapters — 2026-12-19

## Ownership boundary

The four existing `LevelDisPlay` controllers retain level-save state, lock decisions, pointer event handling, audio feedback and calls into `LevelSelector`/`LV`. Their five serialized view references are now owned by one same-object `LevelDisplayPresentationAdapter` per card through `ILevelDisplayPresentation`.

| Card | GameObject ID | LevelDisPlay ID | Adapter ID |
|---|---:|---:|---:|
| Level1 | 1296 | 6122 | 196579846 |
| Level2 | 1789396817 | 1789396819 | 196579847 |
| Level3 | 937330540 | 937330542 | 196579848 |
| Level4 | 744667142 | 744667144 | 196579849 |

Each adapter preserves the exact original MapImage, LevelText, REnderer, LvCard and LockImg component references. The duplicate MapImage/REnderer reference to the same original Image is intentional and preserved. No GameObject was moved, no hierarchy/layout changed, and the `LevelDisPlay` component IDs remain stable.

## Validation

- `LevelDisplayPresentationMigration` is registered in `ProjectAuditRunner` and checks all four GameObject/controller/adapter identities, all 20 serialized references, one provider per card and GameplayUI save/close/reopen.
- Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit 0. Evidence: `AuditReports/UnityEditor/LevelDisplay-final-2026-12-19.log`.
- Focused LevelDisplay tests: 5/5 PASS. Full Tools suite: 720/720 PASS with ResourceWarning treated as an error; `compileall Tools`: PASS.
- Exact graph: 12,892 rows / 9,135 scene-object edges; 38 root groups, 3 cross-root pairs/11 edges and 27 Canvas subtree groups. SCRIPT_MAP: 700 C# files, zero missing metadata GUIDs/catalog rows/stale rows.
- Two previously known unresolved original `FTRuntime.SwfClip` references remain; Missing Scripts: 0. No Player build or broad gameplay Play Mode parity run was performed.