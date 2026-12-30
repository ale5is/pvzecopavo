# Chooser presentation adapter moved to the inactive Battle root — 2026-12-20

## Exact move

- Preserved `ChooserPresentationAdapter` component fileID `196579837` and script GUID `2d7e9a4c1b6f4380a5c2e8d1f7093b64`.
- Moved only its owning GameObject from Canvas root `914` to the existing Battle root `1153`. Canvas no longer lists component `196579837`; Battle now lists it immediately after Transform `4619`.
- The adapter's serialized targets are unchanged: `seedChooser` component `5330` / GO `486`, and `zombieChooser` component `4972` / GO `102`.
- Battle remains inactive at startup (`m_IsActive: 0`). SeedChooser and ZombieChooser keep their original GameObjects, controller components, same-object page adapters, page roots, controls and startup activeSelf values.
- The two persistent Button events still target UIManager component `5764`, method `ChangeChooser`, runtime-only call state. No event was retargeted to the adapter.

## Why the inactive owner is safe

- `UIManager.Awake` discovers the provider with `GetComponentsInChildren<MonoBehaviour>(true).OfType<IChooserPresentation>()`, so it includes the inactive Battle child.
- `ChooserPresentationAdapter` has no `Awake`, `OnEnable` or `OnDisable` callbacks and no registration lifecycle that depends on active hierarchy. UIManager caches the provider reference once; direct interface calls remain valid while the provider component is hierarchy-inactive.
- The Editor validator verifies `Battle.activeSelf == false`, `adapter.enabled == true`, `adapter.isActiveAndEnabled == false`, unique provider discovery under Canvas, and successful Almanac plant/zombie page-count queries through the inactive adapter.
- The dependent `ChooserPanelPresentationMigration` was updated to verify the same Battle-root owner, rather than assuming the adapter is on Canvas. This prevents a stale validator from silently undoing the boundary.

## Inventory impact

- Canvas field inventory remains **421 rows**. The two chooser references now have `source_subtree=Battle`, `source_gameobject_path=Canvas/Battle`, and `dependency_class=same Canvas subtree`.
- Cross-subtree dependency count changes from **25 directed pairs / 29 candidate edges** to **25 directed pairs / 27 candidate edges**. The `<CanvasRoot> -> Battle` group falls from five edges to three; the two chooser edges are internal to Battle.
- Exact graph remains **13,219 rows / 9,301 scene-object edges / 3,914 asset references**; component index remains **5,161 rows / 1,636 GameObjects / 5,158 components**. Only the adapter owner path changed.

## Validation

- `ChooserPresentationMigration.RunBatch`: PASS; exact YAML move, provider uniqueness, inactive Battle state, original chooser targets, both persistent events, close/reopen and Almanac page-count access verified.
- `ChooserPanelPresentationMigration`: PASS after updating its old Canvas-owner expectation to the Battle root.
- Full Unity 2022.3.62f3 `ProjectAuditRunner.RunBatch`: PASS, exit code 0. `ChooserPresentationMigration`, `ChooserPanelPresentationMigration` and `ShovelViewPresentationMigration` all logged PASS.
- Focused Python: ChooserPresentationMigration **6/6**, ChooserPanel view **8/8**, field inventory refresh **4/4**, scene dependency matrix **3/3**, SCRIPT_MAP **11/11**, GameplayUI scene **5/5 PASS**. Full Tools suite: **872/872 PASS**; `compileall Tools` and `git diff --check`: PASS.
- Refreshed inventory: 421 Canvas field rows, 25 directed cross-subtree pairs / 27 candidate edges. SCRIPT_MAP: 771 C# paths, zero missing GUIDs/catalog rows/stale rows.
- No Player build or broad gameplay Play Mode parity run is claimed.
