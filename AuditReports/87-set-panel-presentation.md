# SetPanel view adapter extraction — 2026-12-19

## Ownership boundary

`SetPanel` remains the inactive settings/battle-panel controller on its original GameObject. Its eleven scene-view references moved to `SetPanelViewAdapter` on the same GameObject through `ISetPanelView`: two audio sliders, two continue labels, four battle/menu buttons or roots, the MoreOption button root, the separate FrameDisplay root, and the Fullscreen/2xSpeed images. The controller retains all settings state, quality/frame-rate logic, audio behavior, quick-chat accessors, SeedBank settings context, public commands and persistent-event entry points.

The existing `IMoreOptionPresentation` adapter remains the owner of the 22 MoreOption-page bindings. `FrameDisObj` now lives in the SetPanel adapter and still points to the original separate Canvas root GameObject `954`; `MoreOptionPresentationMigration` and its scene-reopen validation were updated to assert this new ownership boundary.

## Exact serialized scene evidence

- Original inactive `Canvas/SetPanel` GameObject `1375` and controller component `6204` are unchanged.
- Same-object `SetPanelViewAdapter` component `196579859` owns the original targets: MusicSlider `1535995653`, SoundSlider `570697298`, ContinueText `800631389`, ContinueText2 `73222524`, BackMenu `745`, Restart `1016`, ClientQuit `1425`, MoreOption `1242`, FrameDisObj `954`, FullScreen `1904560102`, and X2Speed `217569509`.
- The controller no longer serializes those eleven fields; all original settings-state fields remain serialized.
- All 31 persistent Button/Slider events still target component `6204` with their original method names and RuntimeOnly state, including the three quick-chat buttons and both volume sliders.
- No external C# caller references the removed public view fields. `GameManager` continues to call the existing `SetPanel.MoreOptionRead` command.
- Refreshed Canvas field inventory now assigns exactly 22 MoreOption fields to `MoreOptionPresentationAdapter` and 11 SetPanel fields to `SetPanelViewAdapter`; no stale serialized view fields remain under the `SetPanel` controller. `FrameDisObj` is explicitly recorded as the one sibling-subtree reference to `Canvas/FrameDisplay`.

## Validation

- `Tools/test_set_panel_presentation_migration.py`: **7/7 PASS**.
- `Tools/test_more_option_presentation_migration.py`: **13/13 PASS**.
- Unity 2022.3.62f3 full `ProjectAuditRunner.RunBatch`: PASS. The SetPanel validator checked the runtime provider binding fixture, all eleven exact targets, inactive startup identity, all 31 persistent events, and GameplayUI save/close/reopen. The existing MoreOption validator also passed with FrameDisObj now adapter-owned.
- Current Unity inventory: 13 scenes, 250 prefabs, 725 MonoScripts, zero Missing Scripts; two documented original `FTRuntime.SwfClip` references remain unresolved.
- SCRIPT_MAP: 725 C# paths, zero missing metadata GUIDs/catalog rows/stale rows. Exact scene graph: 12,910 rows / 9,144 scene-object edges; 38 root-dependency groups, three cross-root pairs/11 edges, 27 Canvas subtree groups, zero serialized cross-scene references.
- Full Python Tools suite: **761/761 PASS** with `ResourceWarning` treated as an error; `compileall Tools` and `git diff --check` PASS.
- No Player build or broad gameplay Play Mode parity run was performed.

Evidence: `AuditReports/UnityEditor/SetPanel-presentation-validation-pass.log`.
