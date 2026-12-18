# GameplayUI chooser presentation port — 2026-12-18

## Ownership boundary

`UIManager` component `5764` on Canvas root GameObject `914` no longer serializes the `seedChooser` or `zombieChooser` fields. It discovers `IChooserPresentation` providers under its Canvas hierarchy during `Awake`, retains the single provider when one exists, and clears that reference in `OnDestroy`. Zero providers are tolerated for isolated preview scenes; more than one provider logs an error. The GameplayUI migration validator requires exactly one provider.

`ChooserPresentationAdapter` is attached to the existing Canvas root as component `196579837` (component order 18). It owns the exact existing references: `SeedChooser` component `5330` on GameObject `486`, and `ZombieChooser` component `4972` on GameObject `102`. The chooser GameObjects, components, singleton lifecycle, page transforms, card bindings and activation state were not edited.

`IChooserPresentation` exposes chooser selection/toggle commands, plant/zombie page counts and plant/zombie card-info access. It does not expose either concrete chooser type. `UIManager.SetChooserType` and the public `UIManager.ChangeChooser` facade delegate to the contract. The public method remains available to the two persistent GameplayUI Button events.

`AlmanacScence.OpenPlantPage`, `OpenZombiePage` and `NextPage` use the contract's card/page methods. Existing null/empty guards, `PageNum` reset/increment timing, card `UpdateInfo`/`ResetInfo` calls and page wrapping are preserved.

## Serialized scene evidence

- Canvas root: GameObject fileID `914`.
- UIManager: component fileID `5764`; its YAML block no longer contains either chooser field.
- Adapter: component fileID `196579837`, script GUID `2d7e9a4c1b6f4380a5c2e8d1f7093b64`; YAML references are `seedChooser: {fileID: 5330}` and `zombieChooser: {fileID: 4972}`.
- SeedChooser: component fileID `5330`, GameObject fileID `486`, script GUID `8466c52d214e82d276afb185ab57640e`.
- ZombieChooser: component fileID `4972`, GameObject fileID `102`, script GUID `e4fb64d36261b57f914fb92f9b35391c`.
- Both persistent Button `onClick` events still target UIManager component `5764`, call public `ChangeChooser`, and retain `m_CallState: 2` (`RuntimeOnly`).

## Validation

- `Tools/test_chooser_presentation_migration.py`: 6/6 PASS.
- `Tools/test_gameplay_ui_scene_migration.py`: 5/5 PASS after updating its preserved component-row expectation for the single new Canvas adapter.
- `Tools/test_generate_script_map.py`: 10/10 PASS after the MoreOption ownership fields and both adapters were incorporated into the refreshed reports.
- `Assets/SCRIPT_MAP.csv` now covers 676 current C# paths, including both presentation contracts, adapters and Editor validators, with zero missing metadata GUIDs/catalog rows or stale catalog rows.
- Reports updated with chooser ownership/reference evidence: `22-unity-serialized-field-candidates.csv`, `28-script-migration-catalog.csv`, `32-scene-serialized-reference-index.csv`, `36-script-migration-ownership-review.csv`, `40-canvas-script-field-dependency-audit.csv` and `43-scene-component-fileid-index.csv`. `21-script-scene-prefab-crossref.csv` still needs the adapter instance row so the prime can regenerate complete SCRIPT_MAP scene counts after the parallel MoreOption port.

`ChooserPresentationMigration` is wired into `ProjectAuditRunner`. It checks the source contract, exact YAML component identities and references, removed UIManager fields, both persistent events and exactly one provider in GameplayUI; it then saves, closes, reopens and rechecks GameplayUI. Unity 2022.3.62f3 validation passed in the central `ProjectAuditRunner.RunBatch`, including the concurrent MoreOption migration. The full batch log is retained outside the repository as a local verification artifact; see also `AuditReports/70-more-option-presentation.md`.
