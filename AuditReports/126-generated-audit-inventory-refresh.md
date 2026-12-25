# Generated audit inventory refresh — 2026-12-25

## Changes

- Regenerated `Assets/SCRIPT_MAP.csv` from the current 807 C# files. The map now has exactly one row per source file, 0 missing `.meta` GUIDs and 0 stale catalog rows. The obsolete `LanTransportSecurity.cs` catalog entry was removed because the DTLS helper was deleted in the UDP restoration.
- Eight newer mobile/GLES2 scripts are present in the complete script map but remain intentionally marked `Needs semantic ownership review` because they have not yet been assessed in the manually curated migration catalog. No migration direction or risk was invented for them.
- Regenerated `AuditReports/45-scene-object-reference-edges.csv`, `46-scene-root-dependency-summary.csv` and `47-canvas-subtree-exact-dependency-summary.csv` from the committed exact source graph. Current totals: 9,335 scene-object edges, 39 root dependency groups, 3 cross-root pairs / 11 edges, and 28 Canvas subtree/root groups.
- Corrected the GameplayUI inventory assertion in `Tools/test_gameplay_ui_scene_migration.py`: the committed exact component index contains 3,659 rows, 1,061 distinct GameObject paths, all under the single `Canvas` root. The test's previous 3,658 count was stale by one component row.

## Validation

- `test_gameplay_ui_scene_migration.py`: 5/5 PASS.
- `test_generate_scene_dependency_reports.py`: 4/4 PASS.
- `test_generate_script_map.py`: 11/11 PASS.
- Full Python Tools suite with `ResourceWarning` treated as an error: **1036/1036 PASS**.
- `compileall Tools`: PASS; `git diff --check`: PASS.

No C# runtime code, Unity scenes, prefabs, packages, Player settings or saved user data were changed. The work only refreshes generated inventories, removes one stale catalog row and corrects the stale test expectation.
