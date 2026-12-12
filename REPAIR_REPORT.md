# Repair report — pvzecopavo

Base branch: `main`
Base commit: `f8492b85f86cf8606419d5f54b80739b93e51bc7`
Working branch: `repair/full-project-audit`

## Applied changes

- Preserve the original Z scale when `PlantBase` flips or resets its horizontal facing. The previous two-component `Vector3` constructors implicitly set Z to zero.
- Guard `PlantBase` animation coroutine reads when the Animator has no current or next clip.
- Guard Vase Breaker and I, Zombie map loaders when the level data has fewer entries than the active maps.
- Guard column-grid lookups when the map, grid list, or resolved grid is missing; skip null grid entries.
- Skip custom-map tiles whose component or `CurrGrid` reference is missing.
- Make grave-stone and crater creation/cleanup tolerate missing prefabs, components, maps, or runtime objects. A failed obstacle creation no longer marks the grid as occupied by a nonexistent object.
- Guard portal creation when no active map exists or its prefab/component is missing, map lookup when a map entry has been destroyed, and mouse-to-grid lookup when no main camera exists.
- Guard scene-pointer release so a missing camera or disconnected pointer device does not leave a pressed scene object without `OnMouseUp`.
- Guard map-prefab resolution when `GameManager`/`GameConf` is unavailable; skip destroyed obstacle, puddle, and ice-road entries during cleanup and obstacle queries.
- Validate ladder prefabs/components before creating them, preserve grid state when creation fails, and avoid network sends when the server singleton is unavailable.
- Skip null vase entries during light updates and null water-grid entries during random water-grid selection.
- Harden map-grid queries for empty/sparse grids: random-grid selection preserves the original random-map-then-random-grid behavior, while safely skipping maps/grids that cannot provide a valid result; guard light/heat/cover updates, nearest/farthest/adjacent grid lookups, plant queries, and empty water-grid choices.
- Guard map reset and map initialization against null map/grid entries; skip missing maps, grids, zombie instances, and incomplete Vase Breaker rows/entries.
- Resolve column lookups from the first valid grid instead of assuming the first list entry is populated; skip null selectors when building the grid HUD.
- Guard map-light toggling when the light list or light component is incomplete.
- Guard zombie spawn-line selection when a map has no rows.
- Set PlayerSettings `activeInputHandler` to `2` (Both) because the Boot scene contains a legacy `StandaloneInputModule`, while gameplay scripts use the new Input System. The legacy Input Manager contains the required Horizontal, Vertical, Submit, Cancel, and Mouse ScrollWheel axes.
- Enable the declared mask and normal texture contributions in `LitBaseShader`; the prior interpolation factors were both hard-coded to zero. The default white mask and neutral bump texture remain neutral.
- Restore the six FlashTools shader implementations from the upstream MIT-licensed project and add the shared `SwfBaseCG.cginc` include. Existing shader asset metadata was kept so current material references continue to point to the same shader GUIDs.
- Add third-party attribution and the MIT notice for the restored FlashTools shader source.
- Make custom map and custom level storage use `Application.persistentDataPath` on mobile while preserving the previous project-relative PC storage location.
- Fix level-save lookup so `GetLvSave(LVid)` selects the correct save collection from the requested ID rather than the currently active level; skip null save entries and handle empty series data.
- Make custom-map loading skip corrupt files and initialize missing tile/map-type collections.
- Fix custom-map editor save accumulation: clear the saved tile list before serializing the current grid, preserve grid order, and write files through a directory-safe path.
- Validate custom-map dimensions, tile prefabs, sprite arrays, neighbor references, decoration assets, and editor UI actions; prevent invalid dimensions or missing components from crashing map editing.
- Harden `PoolManager` against null prefabs, destroyed pooled objects, missing pool buckets, and invalid objects returned to the pool.
- Harden plant creation and cleanup, including required subtype components, missing plant prefabs, level-start plant data, and null plant entries.
- Validate all 83 zombie-type prefab/component mappings before pooled spawn; guard random-line and bungee/ground spawn paths, avoid null zombie registry entries, and fix mass-damage loops to iterate their snapshot instead of a live list that can shrink during damage.
- Validate multiplayer level payloads before applying them: four required level flags, non-negative zombie split counts, and exact agreement between split totals and the received zombie list.
- Reject malformed client/server message payloads at the dispatcher boundary; validate plant/zombie spawn placement and avoid leaving failed spawn objects active.
- Harden SeedBank card creation, network card-spawn handling, random sky-card placement, card-slot prefab validation, and plant/zombie placement checks before charging resources.
- Harden player resource accounting and PvP synchronization when UI, team, or network services are missing; guard money and coin cleanup.
- Harden vase, I-Zombie, coin, melt, hail, and other level-item creation and cleanup.
- Harden sun collection, pooled sun creation, effect-audio playback, weather/wind audio transitions, and effect cleanup when objects or scene services are missing.
- Make player-save, statistics, level-progress, settings, and custom-content writes go through a guarded temporary-file replacement path with backup recovery; log storage failures instead of allowing unhandled write exceptions.
- Prevent custom-map/custom-level loaders from recursively retrying forever when the default content cannot be created; retry the read once and return an empty list with a logged error if storage remains unavailable.
- Initialize level collections before reset, normalize null collections read from sub-level data, validate zombie split counts without integer overflow, and guard level-preview, PvP selector, reward UI, and optional player services.
- Fix PvP starting-sun fallback so a failed numeric parse really uses 50 instead of overwriting the fallback with zero.
- Initialize the random plant-type pool in `Awake` (and lazily if needed), avoiding calls before `Start` from receiving `PlantType.Nope`; make statistics access safe when `GameManager` is absent.
- Guard zombie spawning when the pool, level manager, PvP selector, or required prefab component is unavailable; avoid unsafe PvP synchronization when team-selection state is missing.
- Harden level settlement and reward spawning: validate the moneybag prefab and map placement, destroy failed reward instances, guard optional achievements/UI/network services, and avoid marking the reward as spawned until placement succeeds.
- Guard sub-level transitions, rest-wave spawning, auto-next-wave callbacks, wave timing, and weight-table calculations against missing maps, empty zombie rows, and mismatched weight tables.

## Project inventory and spot checks

The Assets tree contains 469 C# files, 416 animation clips, 155 Animator Controllers, 250 prefabs, 58 shaders, and 2 scenes. Fifteen representative Animator Controllers were inspected for state/motion structure; all sampled controllers had non-zero motion references. The GridSelector, CustomTile, and CustomYard prefabs and the Boot scene were checked for obvious null script references. Both Boot and level0 are enabled in EditorBuildSettings. The full level0 scene is very large and could not be parsed in full through the available GitHub file interface.

Project settings identify Unity 2022.3.62f3 and URP 14.0.12.

## Known items not marked as fixed

- FlashTools `SwfMaskedGrab` and `SwfSimpleGrab` now use URP 14 opaque-scene sampling instead of Built-in `GrabPass`, and all six quality-tier assets enable opaque texture. This is not pixel-identical to `GrabPass`: URP opaque texture excludes previously drawn transparent layers. Shader compilation, blend-mode visual comparison, transparent overlap, GPU cost, and platform rendering remain unverified.
- `LitBaseShader` mask and normal contributions were enabled by changing the hard-coded interpolation factors from zero to one. This is a source-level correction, but the resulting appearance still needs validation against the project's actual materials and sprite assets.
- This is a static-source repair pass, not a completed Unity validation. No Unity Editor import, shader compilation, Android/PC build, or Play Mode test was run in this environment. The full set of 469 scripts, 155 controllers, and 250 prefabs has not yet been individually validated.

## Validation status

The changed C# files were re-fetched from the branch and checked for balanced braces and expected guard changes across the world, plant/zombie, item, UI, audio, save, and multiplayer systems, including the latest `GameManager`, `LV`, `LVManager`, `ZombieManager`, `PlantManager`, and `StatsManager` passes. The custom-map save path and tile-list serialization were checked against the model fields. These checks do not establish that every method or asset reference is valid at runtime. The six restored shader files were re-fetched and confirmed not to contain the generated placeholder exporter; the shared include and metadata are present. These checks are not a substitute for Unity compilation.

Do not merge until the project is opened in Unity 2022.3.62f3, all shader compilation errors are reviewed, and representative scenes/gameplay are tested under the project's URP quality profiles.

## Follow-up audit — LVManager and scene bootstrap (2026-11-30)

### LVManager hardening added

- Guarded level-start callbacks when the LV, zombie, seed-bank, audio, sky, or UI services have not initialized.
- Made the normal and PvP game-over flows tolerate missing optional scene services and missing network server instances; audio and result-panel references are checked before use.
- Guarded the Last Stand transition when its seed bank or button is unavailable.
- Guarded the rest-wave button and wave-start audio callbacks so a missing optional UI/audio service does not interrupt the wave flow.
- Kept the normal level data and wave progression logic unchanged; these edits only add dependency checks and safe fallbacks.

### Additional static findings

- Boot.unity is present and references level0 as the first scene through its loader component.
- level0.unity is present in the repository tree, but the GitHub contents response did not return its serialized body in this pass; its complete scene object/reference graph is therefore still unverified.
- No files are present under .github/workflows/; there is no repository Actions workflow available to provide automated Unity compilation or asset validation.
- LVManager brace-balance check passes after the edits. This is only a structural text check, not a C# compiler result.

### Remaining work

- Continue checking every LVManager singleton access and all branches for incomplete runtime dependencies.
- Inspect the complete level0 scene and compare every serialized script GUID, prefab GUID, and component fileID against the asset metadata.
- Continue prefab and Animator Controller reference validation; the inventory counts do not mean every asset has been inspected.
- Open with Unity 2022.3.62f3 and run import, C# compilation, shader compilation, Play Mode, and PC/Android builds before treating these repairs as verified.

## Follow-up audit — zombie spawning and pooled prefab safety (2026-11-30)

### Confirmed findings and changes
- Audited `ZombieManager.GetSummonZombie`, the zombie-type-to-prefab/component mappings, special spawn branches (water, ice, bungee, digger, gargantuar, swamp and plant-zombie variants), and the `PoolManager` acquisition/return paths.
- Found that the spawn switch performed 87 direct `GetObj(...).GetComponent<T>()` chains. A failed instantiate or an invalid pooled instance could therefore cause a null-reference exception before the existing final null check.
- Added a single typed acquisition helper, `GetPooledComponent<T>`, which checks the prefab/pool, checks the returned instance, verifies the required component, logs the exact zombie type and component on failure, and destroys malformed instances instead of leaving them active.
- Replaced all 87 direct pooled-component chains with the checked helper. Added 46 guards around component configuration assignments so a failed acquisition exits the switch cleanly and reaches the existing null-safe return path.
- Re-read the committed file after the change: no direct `PoolManager.Instance.GetObj(...).GetComponent<T>()` chains remain in `ZombieManager.cs`; brace balance is zero.

### Remaining audit findings / limits
- `ZombieBase.Init` still assumes its prefab hierarchy is complete (for example, child objects named `Animation`, `icetrap`, and `Shadow`, plus at least one child `SpriteRenderer`). These are serialized prefab-contract requirements and still need a prefab-by-prefab validation pass before changing runtime initialization behavior.
- `ZombieBase.Dead` and several gameplay paths still rely on scene singletons and required prefab references being present. Those require call-site and scene-contract verification rather than blanket null checks that could silently leave zombies half-cleaned or desynchronized.
- The current work is static source inspection and GitHub content validation only. No Unity Editor import, C# compilation, play-mode test, or player build has been run in this environment.
### Spawn mapping consistency check
- Compared the `GetZombiePrefab` and `GetZombieComponentType` switch expressions: all 83 zombie-type entries have a corresponding prefab mapping and component mapping; neither switch contains an unmatched entry. This confirms mapping coverage at source level, not the actual serialized component contents of every prefab.
### Serialized GameConf assignment check
- Parsed the serialized `Assets/Resources/GameConf.asset` and checked every distinct prefab field used by the 83 zombie-type mappings: all 51 referenced GameConf prefab fields are assigned non-zero object references with GUIDs. This verifies assignment presence in the asset text; it does not yet prove each GUID resolves to the intended prefab or that every prefab hierarchy satisfies `ZombieBase.Init`.

## Follow-up audit — serialized zombie prefab contracts and pool lifecycle (2026-11-30)

### Prefab hierarchy checks performed
- Inspected the serialized YAML for eight representative prefabs: `Zombie`, `Zombie_bobsled`, `Zombie_gargantuar`, `Zombie_digger`, `Zombie_pogo`, `Zombie_snorkle`, `IZombieBrain`, and `PvPTarget`.
- All eight contain the hierarchy nodes required by `ZombieBase.Init`: `Animation`, `icetrap`, `Shadow`, and `WaterMask`.
- All eight `Animation` nodes contain an Animator (class ID 95) and SortingGroup (class ID 210). Each inspected prefab has SpriteRenderer children under the animation hierarchy (3–39 in this sample), so the `sprites[0]` initialization assumption is met in these examples.
- All eight root zombie components have a non-zero serialized `WaterMask` reference. The `icetrap` and `Shadow` nodes each contain a SpriteRenderer. No unresolved local fileID references were detected among the inspected root component's serialized references.
- The sample supports the current prefab contract, but it is not a full validation of all 51 GameConf prefab references or every zombie variant.

### Pool lifecycle review
- Re-read `PoolManager.GetObj`, `PushObj`, and `ClearPool`. The current implementation rejects null prefab/object returns, removes destroyed entries before reuse, prevents duplicate list entries, deactivates and parents returned objects, activates and unparents reused objects, and clears the dictionary after destroying pooled instances.
- No additional change was made to `PoolManager.cs`: the inspected paths already contain defensive handling, and changing pool lifecycle behavior without a Unity play-mode test could introduce regressions.
- Re-read `ZombieManager.GetSummonZombie`: it now validates the configured prefab and required root component before acquiring an instance, then uses the checked pool helper. Failed acquisitions return null through the existing final path instead of continuing into `SummonInit`.

### Validation boundary
- These checks inspect serialized text and C# source. They do not execute Unity's prefab deserializer, validate imported asset dependencies, or exercise pooled reuse across scene transitions. Full prefab coverage and runtime pool stress testing remain outstanding.

## Follow-up audit — zombie death cleanup and gameplay effect pooling (2026-11-30)

### Confirmed issues and changes
- A second pass over `ZombieBase.cs` found five unsafe effect-pool chains: water splash, unfreeze particle, equipment drop, arm drop, and head drop. Each previously chained `GetObj(...).GetComponent<T>()` or dereferenced the returned object without checking it.
- Added typed and untyped checked effect acquisition helpers. They validate configured prefabs and returned pooled objects; typed effects also validate their required component and destroy malformed instances with a diagnostic.
- Updated all five effect paths to skip only the missing visual effect instead of aborting the zombie gameplay callback. Water-entry and head-drop audio calls now also check their audio/config references before playing.
- Found that zombie death cleanup directly returned through the abstract `Prefab` property. If the game configuration became unavailable during a delayed death fade, the getter could fail or the pool could reject the null prefab while leaving the dead instance active. Added `ReturnToPool`: it returns normally when the configured prefab exists, and otherwise deactivates and destroys the dead instance with an error message.
- Re-read the updated `ZombieBase.cs`: brace balance is zero and all remaining `PoolManager.GetObj` calls in that file are inside the two checked helper methods.
- Re-read the additional `ZombieManager` pool paths (`OutGround` and both `CreateOneZombie` overloads); they already validate the returned object/component and clean up malformed instances, so no redundant changes were made.

### Limits
- These are source-level safeguards only. Network synchronization, delayed coroutine completion, pooled object reuse, and visual effect behavior still need play-mode and multiplayer testing in Unity.

### Additional death-cleanup hardening
- Hardened `ZombieBase.Dead` against optional scene services disappearing during teardown: the death-panel notification, collider disable, coin-drop service, and zombie-manager removal are now guarded. Missing zombie-manager cleanup emits a warning instead of throwing before the object can be returned or destroyed.
- The coin drop is skipped only when its level/item service is unavailable or the level is the IZombie mode; normal configured gameplay retains the existing coin-drop behavior.
- No Unity runtime test has been performed, so scene teardown and multiplayer death synchronization still require play-mode validation.

## Follow-up audit — boot scene, build scene list and render-pipeline references (2026-11-30)

### Confirmed checks
- `ProjectSettings/EditorBuildSettings.asset` enables both `Assets/Scenes/Boot.unity` and `Assets/Scenes/level0.unity`; their serialized GUIDs match their respective scene meta files.
- The Boot scene's serialized `BootLoader` component references the script GUID declared by `Assets/Scripts/00_Core/BootLoader/BootLoader.cs.meta`. Its `firstScene` value is exactly `level0`, which is present and enabled in Build Settings. Its progress slider and TMP text references are non-zero local scene fileIDs.
- Parsed all 50 local document IDs in `Boot.unity` and checked local fileID references: no unresolved local fileID references were found.
- The project version is Unity `2022.3.62f3`. The package manifest declares URP `14.0.12`.
- Verified all six quality-tier custom render-pipeline references against the six pipeline asset meta GUIDs. The Graphics Settings default pipeline points to the Ultra pipeline asset, and the serialized quality tiers point to their matching Very Low, Low, Medium, High, Very High and Ultra assets.
- The quality configuration currently selects tier index 5 (Ultra). This was recorded, not changed: silently lowering the default quality would alter intended visual quality and needs a deliberate platform/performance target.

### Startup code review
- `BootLoader` keeps its progress UI alive across the scene load, scales scene-load progress to 80%, then uses `GameManager.StartupProgress` for the remaining 20%, and checks its serialized UI references before updating them.
- `GameManager.InitializeStartup` sets `IsStartupReady` on both the no-save and loaded-save paths. The boot sequence is therefore internally consistent at source level.
- The full 4.59 MB `level0.unity` serialized scene graph has not yet been exhaustively parsed. This check does not claim all objects and references in that scene are valid.

## Follow-up audit — specialized zombie variants and bobsled spawning (2026-11-30)

### Confirmed unsafe paths and changes
- Extended the checked typed pooled-effect helper in `ZombieBase` to protected scope so specialized zombie classes can reuse it.
- Hardened `Gargantuar` water splash and charred-death effects, plus its animation-event imp throw. A missing imp prefab/component or invalid landing grid no longer causes an immediate null dereference; an incomplete spawned imp is removed from the manager and destroyed.
- Hardened the charred-death effects in `DiggerZombie` and `SwampZombie`. Missing effect configuration/components no longer prevent the zombie's death path from completing.
- Hardened `BobsledZombie` setup: it validates the sled prefab and `Sled` component, falls back to ordinary walking if the sled cannot be constructed, validates each passenger before configuration, cleans up invalid passenger instances, and sets the network passenger count/IDs from the passengers actually created.
- Re-read the updated scripts and ran lexical delimiter checks (braces, brackets and parentheses, ignoring comments and string literals): all seven checked C# files were balanced. No direct `PoolManager.GetObj(...).GetComponent<T>()` chains remain in the audited zombie files.

### Serialized effect prefab checks
- Confirmed the `GameConf` GUID assignments for `Sled`, `Splash`, the three charred-zombie variants, and the unfreeze/arm/head/equipment effects resolve to matching prefab meta GUIDs.
- The `Zombie_Sled` prefab has the `Sled` component and non-zero serialized `SledOut`/`SledInn` references.
- The charred prefab script GUIDs match their intended concrete classes (`CharredNormal`, `CharredDigger`, `CharredGargantuar`); the charred animation roots contain Animator and SortingGroup components.
- These checks validate serialized assignments and component presence in the inspected prefabs, not actual Unity import or runtime animation behavior.

### Remaining risks
- Bobsled passenger initialization and multiplayer synchronization have not been exercised in play mode. Partial passenger creation now keeps IDs/count consistent at source level, but network behavior still needs a live session test.
- Several specialized zombie animation/audio callbacks still assume normal gameplay services exist; this pass targeted the unsafe pooled-effect and passenger-creation paths rather than applying blanket guards to every callback.

## Follow-up audit — plant zombie callbacks and optional water assets (2026-11-30)

### Confirmed findings and changes
- Reviewed `PlantZombie` initialization, attack/production gates, damage audio, water-entry visuals and death cleanup.
- Guarded the plant-head Animator and its `PlantZombieAnimEvent` lookup so a missing optional animation-event component is diagnosed instead of causing an immediate null-reference exception.
- Guarded the plant-head animation speed updates, level-start checks, and hit/door audio against missing scene services.
- Hardened `OutInWaterEvent` for plant variants with an empty seaweed list (present in inspected `SnowpeaShooterZombie` and `TorchwoodZombie` prefabs), missing seaweed sprite assets, null list entries, or a missing white-water door. Normal populated lists retain their existing random selection and visibility behavior.
- Guarded plant zombie death cleanup against null seaweed renderers.
- Inspected serialized references in `PeaShooterZombie`, `SnowpeaShooterZombie`, `TorchwoodZombie`, and `Zombie_digger` prefabs. Their plant-head Animator references, water-door references, and digger-specific pickaxe/dirt/question-mark/light/mask references are populated in the serialized root components. This was a focused sample, not all plant variants.

### Validation boundary
- Source delimiters are checked after edits; prefab references are inspected as serialized YAML. Unity import, prefab deserialization, animation-event execution, and water gameplay remain untested in Play Mode.

## Follow-up audit — plant effects, bungee targets and shared effect lifecycle (2026-11-30)

### Confirmed findings and changes
- Scanned all 64 C# scripts under `Assets/Scripts/01_Gameplay/Zombies` for direct pooled-object/component chains and spawn calls. Repaired the remaining unsafe pooled acquisitions in the zombie variants, including projectiles, charred effects, water splashes, particles, cages, diamonds and wheels. The audited zombie scripts now have no direct `PoolManager.GetObj(...).GetComponent<T>()` chains; checked helpers validate returned objects/components before use.
- Hardened additional special spawns: bungee target instantiation, jalapeño explosion prefab/component, thrown imp/crocodile landing-grid handling, slime split children, bobsled sled/passenger construction, and zamboni ice-road creation.
- Hardened `ZombieOutGround` lifecycle. It validates its target/grid and required serialized components, returns a success result from initialization, and the `ZombieManager` caller now removes/destroys the spawned zombie if the emergence effect cannot initialize.
- In `PlantBase`, added checked pooled effect acquisition for entry, frozen-evolution and unfreeze particles. Guarded butter-overlay instantiation and dizzy-effect prefab/SortingGroup validation. Missing visual effects no longer abort the plant's gameplay/death path.
- Reviewed `AudioManager.PlayEFAudio`: it already checks audio clip, manager/config, pool, map/camera context, and validates the pooled `EFAudio` component; no redundant change was needed.
- Reviewed `PlantManager.GetNewPlant`: it already validates configured prefab, pooled object, `PlantBase`, and special plant component requirements.
- Revalidated all 65 modified C# files with a lexical delimiter scanner that ignores comments and string literals: braces, brackets and parentheses are balanced in every file. The scan also found no remaining direct pooled `GetObj(...).GetComponent<T>()` chains in the modified C# files.

### Validation boundary
- The delimiter scan is not a C# compiler. No Unity import, Roslyn compilation, Editor build, player build, or multiplayer play-mode test has been run. Serialized prefab dependencies and animation events still require validation inside Unity.

## Follow-up audit — plant initialization visuals and dynamic seed-bank cards (2026-11-30)

### Confirmed findings and changes
- `PlantBase` previously dereferenced pooled water/dirt entry particles, frozen-evolution particles and unfreeze particles without checking configuration or pool results. These now use a checked pooled-effect helper and skip only the missing visual.
- Hardened the butter overlay clone against a missing `Icetrap` renderer or missing plant-butter sprite source.
- Hardened plant dizzy visual creation: it now checks the game/config, dizzy prefab and required SortingGroup before enabling the status; missing visuals no longer cause a null-reference exception.
- `SeedBank.AddCard` was the remaining dynamic CardSlot path that instantiated and immediately dereferenced `PlantCard` without validating the prefab/component. It now validates the config, instantiated object and component, destroys malformed instances, and logs a clear error. Its PvP level check now tolerates an unavailable LV singleton.
- Re-read `AudioManager.PlayEFAudio` and `PlantManager.GetNewPlant`: both already validate configuration, pool returns and required components, so no changes were needed there.

### Validation
- Rechecked delimiter balance for `PlantBase.cs`, `SeedBank.cs`, `ZombieOutGround.cs` and `ZombieManager.cs`: all are balanced. This is static source validation, not a Unity or C# build.

## Follow-up audit — FlashTools grab shaders under URP (2026-11-30)

### Confirmed rendering defect and changes
- Inspected the generated FlashTools material set. It contains many `SwfMaskedGrabShader_*` materials with active blend-mode keywords (Darken, Difference, Invert, Overlay and Hardlight), so the grab shaders are actively part of the project's material pipeline rather than unused legacy files.
- Confirmed the project uses URP 14 and all six quality-tier pipeline assets had `m_RequireOpaqueTexture: 0`. The two FlashTools grab shaders still used ShaderLab `GrabPass` and sampled `_GrabTexture`, a Built-in Render Pipeline mechanism that URP does not provide.
- Replaced `SwfMaskedGrab` and `SwfSimpleGrab` with URP HLSL passes using `DeclareOpaqueTexture.hlsl` / `SampleSceneColor`, proper URP pipeline and forward-pass tags, and equivalent Darken/Difference/Invert/Overlay/Hardlight blend calculations. The masked variant retains its stencil test and both retain material-driven BlendOp/Blend properties.
- Enabled URP opaque texture in all six quality-tier pipeline assets so the new grab blend passes receive scene color at every quality level. Existing opaque downsampling settings were preserved.

### Validation boundary
- Verified both updated shaders contain no `GrabPass`, include the URP opaque-texture library, have balanced ShaderLab braces, and are tagged for URP. Verified all six pipeline assets now request opaque texture.
- This is a source/asset configuration repair only. Shader compilation, visual blend comparison, GPU cost and platform rendering still need Unity Editor/player validation. URP opaque texture samples the opaque scene buffer; unlike Built-in GrabPass, it does not include previously drawn transparent layers, so overlapping transparent blend effects require visual comparison.

## Follow-up audit — LVManager startup, wave controls and reset dependencies (2026-11-30)

### Confirmed findings and changes
- Hardened `ResetScence` so a missing `PoolManager` no longer interrupts the rest of level teardown.
- Hardened the wave-advance button path against a missing map list, missing/null wave-weight rows, a missing zombie manager, or an unavailable `NextWaveBtn`.
- Guarded the `LastStand` and `RainPlant` state-list lookups when a level/sub-level has not populated `LvSpStates`.
- Guarded the delayed card-selection audio callback when `GameManager` is unavailable.
- Guarded the initial seed-bank animation and camera movement when `SeedBank`, `LV`, or `CameraControl` is missing.
- Guarded card-slot creation after the startup coroutine yields, and made fixed-card loading validate `GameManager`, `SeedBank`, the card list, network server, and spectator list before distributing cards.
- Guarded the zombie-game-over audio path against a missing `GameManager`.

### Validation
- Re-fetched the updated `LVManager.cs` from the pull-request branch after both commits.
- Checked the edited dependency guards and ran a lexical delimiter scan over the complete 2,516-line source file; braces, brackets, and parentheses are balanced.
- These checks are static only. No Unity 2022.3.62f3 import, C# compilation, Play Mode, multiplayer test, shader compilation, or player build was run.

## Follow-up audit — ZombieBase initialization, HP states and pooled effects (2026-11-30)

- Hardened the sprite-mask setup so an empty child-renderer collection does not index `sprites[0]`, and skip null entries while applying mask settings.
- HP threshold changes now tolerate incomplete `E1HpStateSprite` data and a missing equipment renderer; the HP UI callback is optional when `CreatePanel` is not present.
- Door and armor initialization now tolerates missing state sprites/renderers rather than indexing beyond the sprite lists.
- Zombie death fading returns the object to its pool when no sprite renderer exists. Brightness effects invoke their completion callback and exit cleanly when no usable sprite/material exists.
- Validation was static source inspection and targeted replacement checks only. Unity import, C# compilation, prefab-reference validation, Play Mode, networking, and player builds remain unverified.


### ZombieBase follow-up — door/armor damage transitions (2026-11-30)

- Door and armor HP transitions now check the corresponding visual-state sprite list before indexing it, and safely disable the renderer when the sprite or renderer is missing.
- Invincibility checks no longer dereference a missing `ZombieManager` during teardown/partial initialization. Server-side HP death handling also avoids dereferencing a missing `GameManager`.
- Validation remains static; prefab data, runtime manager lifecycle, Unity compilation and gameplay behavior still require editor/device testing.


### ZombieBase follow-up — manager lifecycle and damage handling (2026-11-30)

- Guarded armor invincibility checks when `ZombieManager` is not available, matching the door/HP transition handling.
- Hardened zombie state changes when `LVManager` or `GameManager` is not yet available; server synchronization is sent only when both the server manager and network server exist.
- Made all invincibility reads in the damage paths tolerate a missing `ZombieManager` during teardown.
- Corrected a duplicated `GameManager.Instance.isServer` condition in `BoomHurt` and guarded the associated network send; offline death handling now tolerates a missing `GameManager`.
- Validation remains static source inspection only. Unity import/compilation, prefab references, Play Mode, multiplayer synchronization, and platform builds have not been run.


### PlantBase follow-up — damage, death and visual effects (2026-11-30)

- Plant damage no longer dereferences a missing `PlantManager` to read the invincibility flag; absent manager defaults to normal damage processing.
- Death cleanup tolerates absent UI and network services, and avoids accessing a missing grid when selecting the flattened-death path.
- Flattened death now safely handles absent grid, optional squash-achievement services, optional shadow/ZZZ objects, and a PlantManager that disappears before pool cleanup.
- Plant hurt audio now checks that the audio manager, game manager, and audio configuration exist before playing sounds.
- Brightness effects now exit cleanly when their renderer/material is missing, and bulk brightness updates skip null renderer/material entries.
- Static delimiter scan passed. Unity import/compilation, prefab hierarchy validation, Play Mode, multiplayer and platform builds remain untested.


### PlantBase follow-up — synchronization and placement paths (2026-11-30)

- Hardened server-to-client plant synchronization against missing managers, network service, malformed/null synchronization payloads, and missing map manager during grid relocation.
- Plant hypnosis, rat conversion, freezing, ice, butter, dizzy and custom-stat paths now tolerate absent game/network managers and only send synchronization when the server transport exists.
- Frozen evolution now checks the network service and reports when SeedBank is unavailable instead of dereferencing it.
- Normal production/attack conditions stop safely when level services are unavailable; plant placement tolerates missing map/audio services and optional shadow references.
- Static delimiter scan passed for the complete 2,107-line PlantBase source. Unity compilation, prefab validation, Play Mode, network behavior and platform builds remain untested.


### PlantBase follow-up — lifecycle and weather guards (2026-11-30)
- Plant initialization now tolerates unavailable level/game services and an uninitialized special-state list when applying level-specific behavior.
- Sleep/wake transitions no longer assume `GameManager`, `PlantManager`, the ZZZ indicator, or the network transport is present during teardown or offline initialization.
- Pooled plant effects now report and skip spawning when `PoolManager` is unavailable.
- Freeze/ice weather checks and damage modifiers now validate the weather manager and current grid; the ice-trap visual is optional.
- Dizzy audio/effect setup now handles a missing game manager/configuration; level-type checks in plant initialization, color reset and animation waiting are guarded.
- Static check of the complete 2,112-line `PlantBase.cs`: raw brace, parenthesis and bracket counts are balanced. This is not a C# parser or Unity compilation.
- SplitPea/GloomShroom animation assets were not changed: repository code search did not return the `.anim`/controller assets, so changing animation curves without inspecting their serialized bindings would be unsafe. Their visual alignment still requires targeted asset inspection and Unity validation.


### Animator asset audit — SplitPea and GloomShroom (2026-11-30)
- Located and inspected the actual `.controller`, `.anim` and prefab YAML assets from the recursive repository tree; the earlier code-only search had missed these serialized Unity assets.
- **GloomShroom confirmed defect:** its prefab references `GloomShroom_Controller.controller`, and that controller's only Base Layer had `m_DefaultWeight: 0`. With a zero layer weight, its idle/shooting state animations do not contribute to the Animator output. Changed the layer weight to `1`, matching the active Base Layer convention in the SplitPea controller.
- SplitPea's controller has separate Base, Stem and Head layers with default weights `1`; its two dedicated head clips bind to the existing `anim_idle/...` child paths. No mismatched child path or negative scale curve was found in those two clips during this pass.
- GloomShroom's prefab intentionally contains several layered sprite renderers at a shared animation pivot, including paired sprite variants. Their positions alone are not sufficient evidence of a defect; the referenced GloomShroom clip GUIDs still need deeper curve inspection before changing those transforms.
- This is a serialized-asset correction based on controller/prefab references. Unity Animator playback, transitions, sprite layering and visual alignment have not been tested in Editor/Play Mode.


### Animator asset audit — SplitPea stem curves (2026-12-01)
- Resolved the SplitPea Stem Layer motion GUID to `Assets/AnimationClip/anim_stem.anim` using its `.meta` GUID; the controller reference is valid and is not the similarly named `anim_stem_0.anim` duplicate.
- Inspected the serialized stem clip's animated paths: it targets `PEASHOOTER_BACKLEAF`, both back-leaf tips, `PEASHOOTER_STALK_BOTTOM`, `PEASHOOTER_STALK_TOP`, `PEASHOOTER_FRONTLEAF`, both front-leaf tips, and the `anim_idle` child. The clip contains position curves and rotation data for these parts; the negative numeric values found are not evidence of negative scale, and the clip does not serialize scale curves.
- Rechecked the dedicated SplitPea head idle/shooting clips; their bindings are under the `anim_idle` hierarchy and likewise contain no scale curves. No transform was edited because the serialized data does not yet prove which part is visibly inverted in the user's scene.
- The SplitPea Base Layer motion GUID and the GloomShroom idle/shooting motion GUIDs are still not mapped to their `.anim.meta` assets in this pass. Those references remain the next target; no claim is made that the full controller animation set has been audited.
- Unity playback and visual alignment remain unverified; only controller, meta, prefab and clip YAML were inspected.


### Animator asset audit — complete referenced clips for SplitPea and GloomShroom (2026-12-01)
- Resolved every state motion GUID in both controllers to its exact clip asset through the `.anim.meta` GUIDs. SplitPea Base uses `anim_idle_29.anim` and `anim_shooting_8.anim`; Stem uses `anim_stem.anim`; Head uses `anim_splitpea_idle.anim` and `anim_splitpea_shooting.anim`. GloomShroom Base uses `anim_idle_42.anim` and `anim_shooting_15.anim`.
- Compared the named animation binding paths with each prefab hierarchy. The SplitPea Base/Head/Stem clips bind to the expected `anim_idle`, head, mouth, blink, leaf and stalk objects; the GloomShroom idle/shooting clips bind to the named base, head, stem, shooter, face and blink objects present in its prefab. No missing named child path was identified in these clips.
- Parsed the actual serialized float-curve blocks rather than treating tangent slopes or unrelated numeric values as scale. No negative `material._ScaleX` or `material._ScaleY` values were found in the inspected SplitPea or GloomShroom clips. The SplitPea head/stem clips also have no Transform scale curves.
- Confirmed that GloomShroom's `_IsVisible = -1` keys are intentional hidden-state values: `LitPlantShader.shader` declares `_IsVisible` in the range `[-1, 0]` and clips fragments with `clip(_IsVisible + 0.5)`. Likewise, `_AngleY = 3.1415927` on paired GloomShroom sprite layers is a deliberate 180-degree shader-space rotation; the shader applies `_AngleY` to vertex positions. These values are not evidence of accidental negative scale or broken visibility.
- The GloomShroom clips animate material-space scale/visibility and local positions; their scale ranges remain positive. No animation curves were modified in this pass because the inspected serialized data does not prove an incorrect transform. The earlier confirmed GloomShroom Base Layer weight fix remains the only animation configuration change.
- Validation remains static YAML/shader-source inspection. Animator playback, sprite sorting, the exact visual complaint, and animation timing must still be checked in Unity 2022.3.62f3 Play Mode.


### Complete scene-reference audit — Boot and level0 (2026-12-01)
- Retrieved and inspected the complete serialized YAML for `Assets/Scenes/Boot.unity` (30,069 characters / 1,086 lines) and `Assets/Scenes/level0.unity` (4,590,495 characters / 170,138 lines), rather than relying on the truncated contents response.
- Boot: 50 serialized Unity objects; no duplicate local object IDs and no unresolved local fileID references were found.
- level0: 6,559 serialized Unity objects; 14,061 local fileID references; no duplicate local object IDs and no unresolved local fileID references were found. All 1,544 serialized MonoBehaviour entries inspected had nonzero script references.
- EditorBuildSettings enables both `Assets/Scenes/Boot.unity` and `Assets/Scenes/level0.unity`.
- Project package manifest confirms Input System 1.14.2, Netcode for GameObjects 1.12.2 and URP 14.0.12; ProjectVersion remains Unity 2022.3.62f3.
- Scope limitation: this pass validates local scene-object references, not every external asset GUID, prefab dependency, component type compatibility, or runtime singleton dependency. Unity import and Play Mode remain required.


### LVManager follow-up — BattleUI startup timeout and scene-service lifetime (2026-12-01)
- Found that `WaitForBattleUI()` logs a timeout but returns normally, allowing `StartLv()` to continue after its wait even when UI services were unavailable.
- Added a post-wait revalidation of UIManager, FlagMeter, SeedBank, GameManager, LV, SpectatorList, MapManager and CameraControl before player data is read or level startup continues.
- If any required service is absent after the wait, `FailLevelStart()` resets the startup flags/coroutine references and the coroutine exits without continuing into level setup.
- Re-fetched the complete 2,534-line LVManager source after the edit; lexical delimiter scan found balanced braces, brackets and parentheses, and the new guard is present.
- Static validation only. C# compilation, Unity import, scene lifecycle simulation and Play Mode remain unverified.

- Additional startup cleanup: removed the redundant outer BattleUI wait in `StartGameRoutine`; `StartLv` remains the single owner of the initial BattleUI wait and its post-wait dependency revalidation, avoiding an unnecessary second 10-second timeout window. Other BattleUI waits belong to separate level/sub-level flows and were retained.


## Prefab and Animator Controller structural audit — 2026-12-02

A second structural pass inspected ten high-impact prefabs: `Zombie`, `Peashooter`, `Sunflower`, `LawnMower`, `UICard`, `CustomYard`, `PvPYard`, `PortalController`, `Zombie_gargantuar`, and `DebugUICanvas`.

- All ten prefabs parsed as Unity YAML text and had unique local object IDs.
- No nonzero local `fileID` reference without a corresponding object in the same prefab was found.
- No `MonoBehaviour` in this sample had a null `m_Script` reference.
- The sample contains 29 script-component records. Their external script GUIDs still require resolution against the corresponding `.meta` files; these checks do not prove that the scripts exist or compile.
- Prefab source-level structural checks do not validate serialized field compatibility, missing external assets, nested prefab overrides, or runtime behavior.

A focused Animator Controller pass inspected ten gameplay controllers: `Zombie`, `Zombie_gargantuar`, `PeaShooter_Controller`, `Sunflower_Controller`, `Lawnmower`, `Zombie_boss`, `Zombie_dancer`, `Zombie_football`, `CustomPlantern`, and `PvPTarget`.

- All ten controllers had unique local serialized object IDs.
- The inspected controllers contain 38 external motion references in total; none was serialized as a null motion reference.
- Their local serialized object counts ranged from 3 to 37. No duplicate local IDs were detected.
- External motion GUIDs have not yet been resolved to AnimationClip assets, and state/transition parameter compatibility has not been validated in Unity.
- Repository inventory at this pass: 250 prefabs, 155 Animator Controllers, 416 AnimationClips, and 469 C# files. Only the named ten prefabs and ten controllers received this detailed structural pass; the inventory is not a claim that all assets were validated.

## Remaining verification boundary

No Unity Editor import, C# compilation, shader compilation, Play Mode test, or PC/Android build was run in this pass. Do not interpret text-level YAML integrity as a successful Unity project validation. The pull request remains a draft and must not be merged until the remaining GUID resolution, asset import, compilation, and runtime checks are completed.


### Additional Animator Controller batch — 2026-12-02

A further ten controllers were inspected: `Zombie_imp`, `Zombie_pogo`, `Zombie_yeti`, `Zombie_zamboni`, `GatlingPea_Controller`, `GloomShroom_Controller`, `Chomper_Controller`, `CobCannon_Controller`, `CherryBomb_Controller`, and `WallNut_Controller`.

- All ten had unique local serialized object IDs.
- Across this batch, 35 non-null external motion references were present; no serialized null motion was found.
- Transition data was present in all ten controller files.
- This is structural evidence only. Motion GUIDs, transition parameter names/types, and clip compatibility still need validation against their referenced assets and Unity import.

### Project settings and prefab structural audit (2026-12-02)
- Confirmed the project editor version is Unity 2022.3.62f3 (revision 96770f904ca7).
- Checked the package manifest and lockfile: URP 14.0.12, Input System 1.14.2, Netcode for GameObjects 1.12.2, Lobby 1.3.0, Relay 1.2.0, Test Framework 1.1.33, TextMeshPro 3.0.9 and Timeline 1.7.7 are pinned. The lockfile resolves the URP config dependency to 14.0.10; no incompatibility is inferred from that alone.
- QualitySettings contains six profiles (Very Low, Low, Medium, High, Very High, Ultra); current quality index 5 maps to Ultra. Each profile's custom render-pipeline GUID resolves to its matching pipeline asset, and all six pipeline assets' renderer GUIDs resolve to their matching ForwardRenderer assets.
- Opaque Texture is enabled on all six URP pipeline assets. Depth Texture is enabled on Very High and Ultra only; this is recorded as a profile difference, not treated as a defect without a demonstrated consumer requirement.
- PlayerSettings uses activeInputHandler=2 (Both), consistent with retaining legacy Input Manager and the new Input System. Both configured build scenes (Boot and level0) are enabled.
- Expanded the structural prefab sample by 18 assets: Achievement, AlmanacCard, ArmDropEF, BackSwamp, BackYard, BigGreenStar, BigHailParticle, Blover, Booty, BootyParticle, BungeeTarget, Butter, Cabbage, Cabbagepult, CabbagepultZombie, Cactus, Cage and Caltrop.
- Across these 18 additional prefabs: no duplicate local object IDs, no unresolved local fileID references, and no MonoBehaviour with a null m_Script reference were detected. Script GUID resolution against all .meta files was not part of this pass.
- Combined with the previous 10-prefab sample, 28 of 250 prefabs have now received this structural check. This is a sample, not a complete prefab audit.
- Checks are static YAML/config inspection only. Unity import, C# compilation, shader compilation, Play Mode and target builds remain unrun.

### Animator base-layer weight correction (2026-12-02)
- Extended the controller sample by eight assets: AlmanacZombie, BackCenter, BackLeft, BackYardLeaf, Blover_Controller, BoomLight, Booty and Cabbagepult_Controller. All eight had unique local object IDs and one Base Layer serialized with default weight 0.
- Confirmed three of those controllers are actually assigned to Animator components in project prefabs: BackYardLeaf in BackYard, Blover_Controller in Blover, and Cabbagepult_Controller in Cabbagepult.
- Corrected the Base Layer default weight from 0 to 1 in those three referenced controllers. This follows the same confirmed inactive-base-layer issue previously corrected in GloomShroom_Controller.
- Left AlmanacZombie, BackCenter, BackLeft, BoomLight and Booty unchanged because their usage was not established in this pass; their zero-weight base layers remain candidates for reference tracing.
- BackYardLeaf contains one state with a null motion reference. Subsequent inspection of BackYard.cs and the controller transitions established that it is the intentional neutral/no-wind state; no clip was assigned.
- Static YAML changes only. Animator import/playback and visual validation in Unity remain pending.

## Extended audit — rendering, quality profiles and remaining Animator candidates (2026-12-02)

### Rendering and project configuration

- Rechecked `ProjectVersion.txt` and `Packages/manifest.json`: the project remains on Unity 2022.3.62f3, URP 14.0.12, Input System 1.14.2 and Netcode for GameObjects 1.12.2.
- Compared every `customRenderPipeline` reference in `ProjectSettings/QualitySettings.asset` against the six pipeline asset `.meta` GUIDs. All six references resolve exactly to the matching Very Low, Low, Medium, High, Very High and Ultra assets.
- Confirmed all six pipeline assets have opaque texture enabled. Depth texture is disabled in Very Low through High and enabled in Very High and Ultra. MSAA is 1x through High and 2x in Very High/Ultra. Render scale is 1 in all six.
- The Android default quality tier is Medium; the Standalone default is Ultra. The active editor quality index is Ultra. The six profile references are internally consistent; no profile remapping was changed.
- Rechecked build scene configuration: Boot and level0 are both enabled. Player settings declare Android minimum API 22 and target architectures value 3; the project remains configured for both supported Android CPU architectures. No platform setting was changed during this audit.
- The global GraphicsSettings pipeline reference resolves to the Ultra pipeline asset GUID. QualitySettings supplies the per-tier overrides as expected.

### Animator controller follow-up

- Expanded the structural sample to 23 of 155 Animator Controllers. Eight additional controllers were inspected: AlmanacZombie, BackCenter, BackLeft, BackYardLeaf, Blover_Controller, BoomLight, Booty and Cabbagepult_Controller.
- BoomLight was the only remaining controller in this five-controller candidate set with Base Layer default weight 0 after scene and prefab tracing. It remains unchanged because no use was found in the inspected scenes or matching prefab names; runtime instantiation still needs a broader search. AlmanacZombie, BackCenter, BackLeft and Booty were confirmed used and corrected; see the follow-up below.
- BackYardLeaf's default state is named `New State` and has a null motion. This is intentional, not a missing-clip defect: `BackYard` sets `Change` to 0 when wind is absent, to 1 when wind blows left, and to 2 when wind blows right; the controller's empty neutral state transitions to `LeafRight`/`LeafLeft` for 1/2, and both animated states transition back to the empty state for 0. No clip was assigned.
- Blover_Controller and Cabbagepult_Controller have nonzero state motion GUIDs and their controller references were confirmed in the Blover and Cabbagepult prefabs. BackYardLeaf's controller reference was confirmed in BackYard. Their Base Layer weights are now 1. GloomShroom's previously corrected Base Layer also remains at 1.

- Cross-checked the two corrected plant controllers against their scripts: Blover calls `SetAnimChange(11)` and `SetAnimChange(13)`, matching its `Change` transitions; Cabbagepult calls `SetAnimChange(11)` and `SetAnimChange(12)`, matching its idle/shooting transitions. Their serialized controller state references are nonzero. This validates the parameter mapping at source/asset level, not actual Animator playback.
- This is serialized-asset inspection only. Animator transitions, parameter values, clip playback and visual output still require Unity Editor/Play Mode verification.

### FlashTools shader source correction

- Reworked the Overlay and Hardlight blend helper expressions in `SwfBaseCG.cginc` to use component-wise `step` and `lerp` instead of vector-valued ternary conditions. The formulas preserve the per-channel Overlay/Hardlight thresholds while avoiding reliance on conditional-operator handling for a bool4 expression.
- Re-fetched the committed include and confirmed both vector ternaries are gone and the new expressions are present.
- This is a source-level compatibility correction only. Shader compilation and blend-mode output have not been tested in Unity.

### Package lock and shader structural checks

- Parsed `Packages/manifest.json` and `Packages/packages-lock.json`: all 45 direct manifest dependencies have an exact matching locked version; the lock contains 70 package entries in total.
- Re-fetched all six modified FlashTools shader assets. All six have balanced braces, one matching shader program/end marker, and no generated `DummyShaderTextExporter` placeholder. The four non-grab shaders include `SwfBaseCG.cginc`; the two grab shaders use URP opaque-scene sampling.
- Added a stable `.meta` file for the new third-party notices TextAsset so Unity does not need to generate an untracked importer GUID on first import.
- The six pipeline assets each point to a renderer-data GUID through `m_RendererDataList`; those six renderer-data GUIDs and their importer metadata remain to be resolved against the full asset tree. Matching the QualitySettings-to-pipeline GUIDs does not by itself prove those downstream references exist.

### Current audit coverage and validation boundary

- Structural prefab checks: 28 / 250.
- Animator Controller structural sample: 23 / 155.
- URP quality profiles: 6 / 6, with all QualitySettings asset GUIDs matched to their corresponding `.meta` files.
- Scenes: 2 / 2 previously parsed; local scene-object reference checks passed.
- No Unity Editor import, C# compilation, shader compilation, Play Mode, multiplayer test, or PC/Android build has been run. No GitHub Actions workflow/status check currently supplies that validation.
- Do not merge until the remaining asset-reference audit is complete and the project is opened in Unity 2022.3.62f3 for import, compilation and representative gameplay/rendering tests.

### Renderer-data GUID closure and Booty Animator correction (2026-12-02)
- Retrieved the complete recursive Git tree for the PR head (13,238 entries; not truncated) and resolved all six renderer-data GUIDs. Each GUID maps to the expected forward-renderer asset and its .meta: Very Low fa1fc168ca42c204d80c8a556316138d, Low dfbfb77816fc3ec4a8737ec2db8efc00, Medium dceca184846678a4dacfe4e58b65308b, High 8ef35a47c99b21b4ebbbf5c95439edf9, Very High a67a2426ea79659429963a0c6228d15e, and Ultra 7533ef84fa681c4478b6a8c85c73c931. All six assets exist and have matching .meta GUIDs; no missing renderer-data reference was found.
- Confirmed a further real zero-weight Animator defect: Assets/GameObject/Booty.prefab assigns Booty.controller to its enabled Animator. The controller has three real motion-backed states (BootyArrow, BootyShine, BootyNormal), and Booty.cs explicitly plays BootyShine and BootyNormal. Its sole Base Layer had m_DefaultWeight: 0, which disables its animation contribution. Changed the weight to 1 in commit 5cf83f4b5a114836198a60cd2bc2be9fac6ce0fd.
- BoomLight is the sole remaining zero-weight controller from this candidate set. No assignment was found in Boot.unity, level0.unity, or the obvious matching prefab assets. It remains unchanged until runtime usage can be ruled out.
- The tree retrieval and asset-reference checks are static repository inspection. Unity import, Animator playback, and visual behavior remain untested.

### Scene-referenced Animator repairs (2026-12-02)
- Expanded the controller reference trace into both enabled build scenes. The complete level0.unity scene contains three active Animator components assigned to the candidate controllers: AlmanacZombie on the active GameObject named Animation, BackCenter on the active BackCenter object, and BackLeft on the active BackLeft object.
- These scene references prove the three controllers are used; their Base Layers each had default weight 0 and each has a motion-backed state. Corrected all three Base Layer weights to 1 in commits f258951f985e3a124214e318697f328864616859, d4860ec8bb5928564734f676b82e43ece2c3a3d9 and 7138085fcf95a7ce777ff8deef51d378cd9cac1a, respectively.
- Booty was independently confirmed through its enabled prefab Animator and script Play calls, and was also corrected to weight 1. This makes four additional evidence-backed controller repairs in this follow-up (Booty, AlmanacZombie, BackCenter, BackLeft).
- BoomLight remains a candidate only; no reference was found in either build scene or the obvious matching prefab paths. It was not modified because absence from this limited trace does not prove it is unused.
- Static scene/prefab/controller YAML inspection only. Animator import, clip playback, scene visuals and Play Mode remain unverified.

### Follow-up static audit: return paths and pooled-object failure handling (2026-12-02)
- Rechecked all 65 changed C# source files after the latest edits. A lightweight lexical scan found balanced braces in every file and no bare `return;` statements inside methods with non-void return types. This is a source-level heuristic, not a substitute for Unity/C# compilation.
- The scan exposed a real compile blocker in `ZombieOutGround.CreateInit`: the method had been changed from `void` to `bool`, but the water-grid early-exit path still used a bare `return`. Corrected it to `return true` after the water emergence coroutine and disabled water-entry visuals are configured (commit f6e628d3970eed09a55a934deeee62203100e1bc).
- Hardened `ZombieBase` pooled effect acquisition and return paths: both typed and untyped effect helpers now handle an unavailable PoolManager; dead-zombie cleanup destroys the finished object instead of dereferencing a missing pool (commit c741def0f48d4e69790310c3dc99d14658789659).
- Hardened `ZombieOutGround` and `CharredZombie` cleanup so a missing PoolManager falls back to destroying the finished effect rather than throwing (ZombieOutGround commit f6e628d3970eed09a55a934deeee62203100e1bc; CharredZombie commit b9d0945caf8286282203892fff46497bbb094808).
- Fixed a nullable pooled-component path in `ZombieManager`: the SwampGargantuarBlueEyeNoCro branch previously assigned `component.Type` without checking whether `GetPooledComponent` succeeded. It now safely skips configuration when acquisition fails (commit 8c628c682bfb2deac7c98955aa2b818da213e763).
- Hardened `CharredZombie1` completion cleanup for a missing PoolManager; the completed SWF effect is destroyed instead of calling PushObj on null (commit 8d5fad957e5a3445b1a81c07d09220e04dfd5c1d).
- The new pooled-object helpers in PlantBase, PlantManager, ZombieManager, AudioManager, LvItemManager and CustomYard were cross-checked for pool availability guards. This remains static review only; no play-mode behavior or resource-pool lifecycle has been exercised.

### FlashTools generated-material reference audit (2026-12-02)
- Resolved the six restored FlashTools shader GUIDs against their `.shader.meta` files. Sampled generated materials from masked/unmasked grab and non-grab families point to the corresponding shader GUIDs.
- Checked representative Darken, Difference, Invert, Overlay and Hardlight generated grab materials. Their serialized `m_ValidKeywords` match the corresponding `SWF_*_BLEND` pragma variants; masked-grab samples also preserve their serialized stencil IDs.
- Checked representative masked/unmasked non-grab materials and increment/decrement mask materials. Their shader GUIDs resolve to the intended restored shader assets, and blend properties are present in the serialized material data.
- This is a representative material-reference check, not an exhaustive scan of every generated material and not a shader compilation/render test.

### Changed Unity asset metadata closure (2026-12-02)
- Compared the current PR's complete changed-file list with the recursive repository tree (13,238 entries, not truncated). Every changed Unity asset in the PR has a corresponding `.meta` file in the branch tree; no changed Unity asset was missing metadata. The only changed path without a `.meta` is `REPAIR_REPORT.md`, which is a documentation file and does not require Unity metadata.
- This check confirms presence of sidecar metadata, not GUID uniqueness across the entire project or correctness of every asset's importer settings.


## Client level-payload overflow follow-up (2026-12-02)
- Hardened the client-side `LoadLVBag.ZTypesSplit` validation in `LVManager.StartLv`: each split length must be nonnegative and no greater than the remaining zombie-entry count before it is added to the running total.
- This prevents integer overflow from making a malformed split appear to match `ZombieTypes.Count`. The downstream `LV.ClientLoadLv` already used the bounded-addition pattern; the startup validator now applies the same invariant before continuing level initialization.
- Static source change only. No Unity compilation, multiplayer test, or build was run.


## Follow-up audit — network-created world objects and map bootstrap (2026-12-03)

- Hardened the client puddle-spawn path. It now rejects malformed/incomplete puddle spawns before initialization when the Puddle component, SpriteRenderer, owning map, or resolved grid list is missing. If the instantiated prefab is invalid, its GameObject is destroyed instead of being left orphaned in the scene. The puddle is added to the map registry only after the required dependencies have been validated (commits 3f019a927fce2cd1806099133739994ae51e62eb and 2f0e5568352bf01fe71c0a02eb376a81b812a00b).
- Hardened MapManager.CreateAllBrain: it now checks the GameManager, ZombieManager, LvItemManager and map-list dependencies before iterating. If the spawned I-Zombie brain object lacks its required IZombieBrain component, the invalid object is destroyed and the loop continues rather than leaking an active orphan (commit 2e4e50558d0e109939579b1d457439a856d3dbd2).
- Re-fetched the modified source blocks and confirmed the guards and cleanup paths are present. The MapManager.puddles collection is initialized by the component; the client-side null fallback remains defensive.
- Rechecked the save pipeline (TryWriteSaveFile, player/settings/statistics/level saves, and custom map/level loading) and found no additional confirmed regression to change in this pass. The save format continues to use the existing XOR transform and JSON model; compatibility with real legacy save files and platform filesystem behavior still requires runtime testing.
- Reviewed PoolManager.GetObj, PushObj, and ClearPool; no additional proven defect was changed in this pass. Pool growth/performance and scene-transition behavior still need profiling and play-mode testing.
- Static source inspection only. No Unity import, C# compilation, Play Mode, network session, or PC/Android build was run.


## Multiplayer ingress and map-wide lifecycle hardening (2026-12-03)

- Client named-message ingress now verifies that the sender is the NGO server before parsing or dispatching a message. Messages with another sender are ignored.
- Client and server now reject received message bodies whose UTF-8 payload exceeds the existing 1 MiB protocol limit. This complements the outgoing-size checks; it does not avoid the initial NGO string decode allocation.
- Server dispatch now rejects stale/disconnected client IDs at the public message-entry point, while retaining the explicit local-host (`ServerClientId`) path used by host-side actions.
- `MapManager.PlantFlash` and `PlantnoFlash` now tolerate missing maps, grid lists and destroyed grid entries during scene transitions.
- `AllGraveOutZombie` and `AllMapWaterOutZombie` now validate level lists/managers and skip missing maps/grids; empty zombie-type lists no longer reach random indexing.
- Re-fetched all four modified C# sources and ran a lexical delimiter scan: balanced braces, no negative balance, and no unfinished string/comment state. This is not C# or Unity compilation.
- Changes: OnlineNetworkClient (`0d86095`), OnlineNetworkServer (`1de48a7`, `35031b6`), MapManager (`ffc07d1`). No protocol fields, message type IDs, or save formats were changed.
- No Unity import, C# compilation, Play Mode, network session, or PC/Android build was run.


## ServerRpc ingress parity and pooled-object audit (2026-12-03)

- A second inbound path was found: `ReceiveMessageServerRpc` accepted `content` and called `HandleClientMessage` directly, bypassing the 1 MiB UTF-8 body check added to the named-message handler. It now applies the same size limit and verifies that the sender ID is still present in NGO's connected-client collection before dispatch.
- The existing `PoolManager` implementation was reviewed together with `PlantManager.GetNewPlant` and `ZombieManager.GetSummonZombie` / `GetPooledComponent`: stale destroyed entries are skipped when retrieving, duplicate returns are not re-added, pooled instances are deactivated and parented, and component mismatches are destroyed rather than reused. No speculative pool rewrite was made.
- Server gameplay handlers were sampled: plant/zombie placement already checks player context, target grid and `SeedBank` validation before confirmation; tool actions overwrite the payload's user name with the authenticated `PlayerInfo.Name`. Card/prepare/cooldown synchronization and anti-spam policy need a wider behavioral audit before changing their authority model.
- Note: the message-size checks happen after NGO has decoded the string, so they limit application processing but do not prevent transport/deserialization allocation. A true pre-allocation cap must be configured at the NGO transport/message layer and verified against the project's NGO version.
- No runtime, network-session, C# compiler, Unity import, or build validation was performed.


## PvP column-propagation and rejected-placement audit (2026-12-03)

- `SeedBank.LikeColumnPlace` previously validated zombie propagation against the original clicked grid and then confirmed the zombie on that same grid for every column candidate. This could place propagated zombies at the wrong location and bypass the intended per-column validation. It now validates and confirms against the actual `candidateGrid`.
- The same routine now guards missing level/map/manager/list/grid dependencies and skips failed pooled plant/zombie allocations instead of dereferencing null objects.
- Server `PlacePlant` and `PlaceZombie` previously called `LikeColumnPlace` after both successful and rejected primary placements. The propagation call is now inside the success branch, so a rejected placement cannot trigger additional column placements.
- Existing card/resource checks and confirmation APIs were preserved; no network message schema or save format changed.
- Static review only. No Unity compile, Play Mode, PvP session, or gameplay test was run; placement behavior must still be verified in a multiplayer runtime session.


## Client sun-collection authority check (2026-12-03)

- Client message type 2 previously deserialized `ClickedSun` and forwarded it directly to `SkyManager.OnlineCollectSun`. The payload includes `FlyPos` and `pos`, fields used by the server to synchronize tomb-driven sun absorption. A forged client request could therefore invoke `TombFlyToPosDes` on a server-owned sun, moving it to an arbitrary client-supplied position and allowing it to fade out without granting its resource value.
- The server now accepts only ordinary collection requests: payload must deserialize, `FlyPos` must be false, and `OnlineSunId` must be positive. Invalid requests are logged and discarded. Server-originated tomb absorption continues through the server broadcast path.
- The legitimate client collection path sends only `OnlineSunId`, so the normal click flow is unchanged.
- Static source review only; no multiplayer runtime test, Unity compile, or build was run.


## Save recovery and filesystem enumeration hardening (2026-12-03)

- Startup player-save loading now tries the primary `Player.config` and then its `.bak` recovery copy when the primary is absent, unreadable, or invalid JSON. A successful backup recovery is logged. This uses the existing encrypted format and does not rewrite or migrate save data during recovery.
- Statistics/achievement loading now also tries `SAAInfo.config.bak` when the primary file cannot be read or parsed, and reports failed candidates instead of silently discarding the reason.
- Save-directory enumeration is now guarded; filesystem exceptions are logged and startup falls back cleanly instead of allowing `GetDirectories()` to escape unhandled.
- `GameManager.cs` was re-fetched after the edits and passed a lexical delimiter scan (balanced braces, no negative balance, no unfinished string/comment state). This is not a C# compiler check.
- No save-corruption simulation, filesystem fault injection, Unity import, compilation, Play Mode, or platform build was run. Recovery behavior remains to be tested against actual files on supported platforms.


## Client item-sync authority follow-up (2026-12-03)

- The client game-message handler previously accepted every `SynItemType` and passed the client payload directly into the server's entity synchronization dispatcher. A forged zombie item message with `SynCode[0] = 1` and `SynCode[1] = 0` reaches `ZombieBase.OnlineSynZombie`, which sets the selected server-side zombie's HP to zero and transitions it to Dead. Other operation codes can alter entity state without server authorization.
- The legitimate client-originated use found in `PlantCard` is dropped-card collection: `Type = Card`, `SynCode[0] = 1`, with the clicked grid position. Client requests are now restricted to that operation, require a positive online ID and a complete code array, and the server overwrites the payload player name with the authenticated connection's `PlayerInfo.Name`.
- Client requests can no longer directly invoke plant, zombie, puddle, portal, vase, or card-destruction synchronization operations. Those remain server-originated.
- Re-fetched the modified `OnlineNetworkServer.cs` block and confirmed the restriction is present. Static inspection only; no Unity compilation, Play Mode, or live PvP test was run.

## Slot-machine authority finding — pending repair

- The client message type 14 currently deserializes `SlotMchBag` and calls `SlotMachine.ClientSyn` directly on the server. The payload controls the spin request/result fields (`num`, `card`, and `mapPos`).
- The current server handler increments a shared `OutAwardNum` after a client-supplied `num = -1` request and deducts 50 sun using `GameManager.LocalPlayerSave.playerName` (the host identity), not the authenticated requesting player. A subsequent client payload can choose the reward type and quantity while consuming that shared pending count. This permits reward spoofing and can charge the host for a remote client's spin.
- This requires a server-authoritative spin/result flow, with per-player payment and pending-spin state. It is intentionally recorded as unresolved; no speculative patch was applied because merely clamping client-supplied reward fields would still allow outcome selection.
- No runtime test was run.


## PvP tool and client-reported UI state audit — pending repair (2026-12-03)

- The client tool message path overwrites `ToolApply.User` with the authenticated player name, and shovel requests pass through `Shovel.ClearPlant`, which performs a PvP team check. This is a useful identity boundary, but it does not fully validate all tool actions.
- The glove path remains insufficiently authoritative: `ApplyTool` forwards the client-supplied `OnlineId` and `GridPos` to `Glove.SynClient`. That method resolves any plant/zombie by online ID and moves/teleports it when the global glove mode allows it; it does not re-check the requesting player's permission, source entity ownership/team, source proximity, or all destination constraints. A null destination grid can also be dereferenced in the zombie branch. This is a pending server-side validation task; no speculative change was made because plant and zombie glove targeting use different client coordinate semantics.
- Client message type 8 (`UpdateCardCD`) can set an arbitrary card ID and boolean for the authenticated player's remote card display, and the server broadcasts that state to other players. The inspected path changes the mirrored `OnlineSeedBank` cooldown display; it is not currently proven to bypass the authoritative `SeedBank` placement/resource checks. Treat as a UI-state integrity issue pending call-site and gameplay verification, not a confirmed resource exploit.
- No Unity compilation, Play Mode, or live PvP session was run.


## Multiplayer preview identity hardening (2026-12-03)

- Plant, zombie, and shovel preview messages previously forwarded the client-supplied `PlayerName` into the server-side preview UI and broadcasts. A modified client could therefore draw or clear a preview under another player's displayed identity.
- The server now overwrites `PlayerName` with the authenticated connection's `PlayerInfo.Name` before applying or relaying all three preview types (commit 5198c5465ee1c0a2d8acaa237f5f70626ed7f034).
- Preview coordinates and selected preview type remain client-controlled presentation data; this change prevents identity spoofing but does not claim to validate gameplay placement.
- Re-fetched source and verified all three handlers bind the name before any UI update or broadcast. Static source inspection only; no Unity compilation, Play Mode, or live multiplayer test was run.


## PvP spectator and team-transition authority hardening (2026-12-03)

- The server accepted message type 12 (team selection) throughout a match. `PvPSelector.JoinRed/JoinBlue` can move a player between team lists, while their team determines placement permissions and which shared resource pool `PlayerManager` uses. A client could therefore change sides after gameplay began.
- The server now rejects team-selection messages once `LVManager.InGame` is true. This follows the existing `PvPSelector.ClearQuitPlayer` lifecycle rule, which already freezes team removal while a level is active (commit a506fba41f0eeb0a1a080ca7c7e28d2c10118866).
- A connection listed as a PvP spectator could still submit ordinary game messages because the server did not consult `SpectatorList` before dispatch. The server now rejects all type-1 game messages from a PvP spectator except type 13, which is required to leave spectator mode. This prevents spectator connections from placing plants/zombies, using tools, collecting suns, requesting item/slot actions, changing teams, or publishing previews/cooldown state.
- The existing spectator transition may intentionally preserve a player's team membership during a live match; the new ingress gate makes that membership non-actionable while the player is spectating. Leaving spectator mode restores normal message processing.
- Re-fetched source and verified the spectator gate runs before message dispatch and the team lock runs before team mutation. Static source inspection only; no Unity compilation, Play Mode, or live PvP test was run.


## Glove destination safety follow-up (2026-12-03)

- `Glove.SynClient` previously dereferenced `gridByWorldPos.Position.y` in the zombie branch without requiring the destination grid to exist. A malformed/out-of-map destination could therefore throw during server-side tool processing.
- The handler now rejects non-positive online IDs, missing map/player/level managers, and unresolved destination grids before resolving or moving an entity. It also handles missing PlantManager/ZombieManager instances without dereferencing them (commit 9b4245e29b12df014674096518ab001c3f624e1d).
- This is defensive crash prevention, not a complete authorization fix. The server still needs a dedicated design for validating which player may move a specific plant/zombie and for validating target selection semantics; that larger glove authority issue remains open.
- Re-fetched the changed method and verified all dependency and destination guards precede entity movement. Static source inspection only; no Unity compilation, Play Mode, or live PvP test was run.


## Per-player reconnection credential isolation (2026-12-03)

- The previous server used one six-digit `reConnectCode` for the entire match and broadcast it in the shared `LoadLVBag`. During a match, reconnect eligibility was determined by the disconnected player's name, so any still-connected client that knew that shared code could submit a `PlayerInfo` using the disconnected player's name and impersonate that player.
- The server now generates a distinct reconnect code for each connected remote player and sends each `LoadLVBag` only to its corresponding client. The server stores the expected code by authenticated player name and checks it during reconnect validation (commit c340cb7c5824563af494a6a61f0aaf7a9b182916).
- Credentials are cleared when the server state resets and when a player is fully removed; a temporarily disconnected player retains their own credential for the reconnect window.
- This removes the trivial shared-code impersonation path. The legacy six-digit integer credential remains low-entropy and is not a replacement for a stronger authenticated session token or rate-limited challenge protocol.
- Static verification confirmed there are no remaining references to the old global `reConnectCode`, that each active client receives an individualized payload, and that reconnect validation compares against the name-specific stored code. No Unity compilation or live reconnect test was run.


- Follow-up review caught an important lifecycle edge case: a host restart can occur while a disconnected player is still inside the reconnect window. `LoadLv` therefore refreshes credentials for currently connected clients without clearing credentials for pending disconnected players (commit 87a4239cde296cbfd29f986efcd56f93a4922ac9).


## PvP tool coordinate and ownership validation (2026-12-03)

- Server tool handling now applies the same PvP X-coordinate reflection used by plant/zombie placement before resolving shovel/glove destination grids. This fixes blue-side requests being interpreted in the host-side coordinate space.
- The authenticated connection name is now passed into `Glove.SynClient`. In PvP, plant and zombie targets must have a non-empty `PlacePlayer` belonging to the requester's team; missing PvP selector/identity or cross-team targets are rejected. Dead zombies are rejected before teleporting.
- Existing non-PvP glove behavior is preserved; the PvP ownership checks only run for PvP levels. Destination-grid and manager guards from the earlier repair remain in place (commits 32b604620bde35f013ebef9598376adad1ff1fca and 46f78959734bbb547598717f21a0706c7c57752b).
- Static review confirmed the authenticated name reaches the glove authorization check and coordinate reflection precedes grid lookup. No Unity compilation, PvP runtime session, or regression test was run.


## Per-connection message flood controls (2026-12-03)

- The authenticated message ingress previously accepted game and chat messages without a per-client rate budget. Packet size was bounded, but a connected client could still send many individually valid messages and force repeated deserialization, scene lookups, entity operations, or chat fan-out.
- Added independent fixed-window budgets keyed by NGO client ID: at most 90 game messages per second and 8 chat messages per 10 seconds. Messages over budget are dropped before parsing and dispatch.
- Rate-window state is removed when the client is removed and cleared when server state resets (commit cde2f76dba2a5299ffa6f2ee5c623b96fcdaf44c).
- The thresholds are conservative initial limits, not a substitute for per-message semantic validation; gameplay with unusually high legitimate preview traffic should be profiled in Play Mode before tuning. No compilation or runtime network load test was run.


## Slot machine client reward exploit containment (2026-12-03)

- The legacy type-14 handler accepted a client-supplied `SlotMchBag` containing the claimed prize type, quantity, and map position. `SlotMachine.ClientSyn` used a shared `OutAwardNum` counter and the host's local player identity when charging resources, rather than tracking a paid spin per authenticated sender. A client could therefore claim a chosen prize and consume another player's pending-spin count; the host resource identity was also wrong for remote clients.
- Full server-authoritative redesign needs a per-player payment ledger, server-generated random outcome, and server-owned reward spawning/replication. The current client result protocol cannot be safely patched by trusting or clamping its fields.
- As an immediate containment, multiplayer clients can no longer activate the slot machine, and the server rejects all client type-14 prize/result messages. The host and offline slot machine remain available. The UI explicitly reports that the feature is unavailable online (commits 0f909c31c973eeeaa417cfc62cbafeb71149e09c and 929aa14c4c31661f62cd9999055e08121fc22a5f).
- This is an intentional multiplayer feature restriction, not a completed replacement implementation. A future protocol revision must restore multiplayer slot-machine play only after payment, RNG, prize selection, and spawning are server-authoritative. Static inspection only; no Unity build or live multiplayer test was run.

## Follow-up audit — connection handshake and chat abuse limits (2026-12-03)

### Confirmed ingress gaps and changes
- The existing per-connection rate controls covered gameplay and chat packets, but the unauthenticated connection-message route (type1 == 0) was dispatched before any limiter. Repeated malformed or forged handshake payloads could therefore trigger repeated JSON parsing and validation work.
- Added a separate connection-ingress window of 30 messages per 10 seconds. This leaves headroom for the normal heartbeat cadence while bounding handshake and connection-control processing. The window is cleared on disconnect and server reset, including clients that never completed authentication.
- Added an 8,192-character pre-deserialization ceiling for chat payloads and a 512-character limit for public/private message bodies. Private messages now also require a non-empty recipient and a present body before routing.
- The existing 1 MiB transport/application message ceiling remains unchanged for other protocol messages. These new chat limits do not change serialized gameplay payloads.

### Validation and limits
- Re-read the changed ingress and disconnect paths after the edit. This is source-level validation only; no Unity compilation, NGO load test, chat UI test, or live multiplayer session was run.
- The rate thresholds are conservative starting values and should be profiled with real heartbeat and gameplay traffic before release.

## Follow-up audit — server-side card ownership and cooldown enforcement (2026-12-03)

### Confirmed gameplay authorization gap and changes
- The remote plant/zombie placement handlers validated resources and grid legality, but did not verify that the requesting player's corresponding multiplayer seed-bank slot had actually been selected or that its host-side cooldown had expired. A modified client could therefore submit a different card type or repeat placement while its legitimate card was cooling down, subject only to resource/grid checks.
- Added host-side authorization helpers to OnlineSeedBank and BattlePlayerList. A placement now requires the local card ID to map to a selected slot belonging to the authenticated player, the slot's selected plant/zombie type (and Imitater state for plants) to match the request, and the host-side cooldown timer to be at or below zero.
- Plant requests now accept only the two SPcode values used by the normal and Imitater client placement paths (0 and 2). Unsupported client values are rejected before prefab creation.
- The check is performed before spawning/acquiring the requested plant or zombie. It uses the existing per-player card-slot mapping populated by the server when it processes that player's card-selection messages; the client-provided name is not used as identity.

### Validation and limits
- Re-read the new OnlineSeedBank and BattlePlayerList authorization methods and both server placement entry points after committing. No Unity compile or multiplayer runtime test was run.
- The cooldown check depends on the host-side UIPlantCard timer being kept in sync by the existing server flow. A live test must verify initial cooldowns, successful placement, failed placement recovery, Imitater selection, and reconnect/level transitions.
- Card-selection protocol ordering and duplicate-selection behavior remain under audit; this change does not claim the complete multiplayer economy is now server-authoritative.

### Card-selection consistency follow-up
- The remote selection handler now rejects negative local slot IDs instead of allowing an untracked selection that could consume a visible slot but never pass placement authorization.
- OnlineSeedBank now refuses to map the same source card into multiple remote slots. This mirrors the normal local chooser's one-selection-per-card behavior and prevents a modified client from duplicating a card by varying the submitted slot ID.
- These checks are source-level only. The card-selection handshake and level-start initialization still need an end-to-end multiplayer test to confirm all legitimate initial selections carry stable, non-negative local IDs.

### Initial deck synchronization compatibility correction
- The stricter host authorization exposed a legacy setup detail: SeedBank.AddCards previously sent every initial selection without its actual local slot ID (defaulting to zero). That would have left the host unable to map most legitimate remote cards to their slots.
- Added a lookup for the newly selected local PlantCard slot and included its actual CardId in both client-to-host and host-to-client initial selection messages. If no matching slot was created, the invalid negative ID is rejected rather than creating an untracked selection.
- This source-level correction is intended to keep all normal initial cards authorizable under the new host-side checks. It still requires a real two-client level-start and card-placement test.
- The placement authorization also checks the host-side UIPlantCard.CanPlace readiness flag in addition to its remaining cooldown timer, so a missing/paused cooldown coroutine cannot be treated as a ready card merely because the timer field is zero.

## Follow-up audit — replay protection for online sun collection (2026-12-03)

### Confirmed exploit and change
- The server looked up a client-supplied OnlineSunId and called Sun.OnlineSyn without checking whether that sun was still collectible. Sun.CollectSun(synClient: true) intentionally bypasses its local duplicate-click guard, so replaying the same valid ID could execute the resource-award path repeatedly.
- SkyManager.OnlineCollectSun now checks the matched sun's existing CanGet state before invoking OnlineSyn. The first accepted request marks the sun collected; subsequent replays find it no longer collectible and do not award resources again.
- The client-side FlyPos and positive-ID validation remains in place. This patch does not add a player-distance/visibility rule; collection-range policy remains a separate gameplay design question.

### Validation and limits
- Re-read the server lookup and Sun.CanGet/CollectSun behavior after the change. Static source review only; no multiplayer replay test, Unity compilation, or Play Mode test was run.

## Follow-up audit — forged cooldown and spectator-state requests (2026-12-03)

### Confirmed cooldown bypass and containment
- Client message type 8 accepted an arbitrary card ID and client-selected boolean, then updated the host's mirrored OnlineSeedBank card readiness. A modified client could send `OK=true` for any selected card and bypass the server-side cooldown gate added earlier.
- The server now rejects all client-originated type-8 cooldown updates. SeedBank.ClearCD also returns false for online clients before mutating local cooldown state, preventing the normal client code path from presenting a locally cleared cooldown that the host will not accept.
- This is a deliberate multiplayer feature restriction: online clients cannot currently clear card cooldowns through this legacy mechanism. A future implementation must derive the clear event from a server-verifiable gameplay action rather than trusting a card ID and boolean supplied by the client.

### Spectator re-entry containment
- The PvP spectator gate allowed type 13 so a spectator could use the spectator control. The server previously accepted both joining and leaving spectator mode during an active match; a spectator could send `isJoin=false`, remove the server-side spectator flag, and regain access to other gameplay message types.
- The server still allows a player to join spectator mode during a match, but rejects a request to leave spectator mode until the match is no longer active. This keeps the gameplay gate authoritative for the duration of the match.

### Validation and limits
- Reviewed the server message dispatch and the corresponding SeedBank.ClearCD and SpectatorList.ClientJoinSpect call paths after editing. No Unity compilation, Play Mode test, or multiplayer exploit test was run.

## Follow-up audit — cooldown forgery and spectator re-entry (2026-12-03)

### Client-controlled cooldown bypass
- The server's type-8 handler accepted a client-supplied card ID and boolean, then called BattlePlayerList.UpdateCardCD. A client could send `OK=true` for a selected slot and mark the host's mirrored card as ready, bypassing the host-side `CanPlace`/timer checks.
- The server now rejects all client-originated type-8 cooldown messages. SeedBank.ClearCD returns false for online clients before mutating their local cooldown, and the legacy client update call has been removed. Online-client cooldown-clearing effects are therefore temporarily unavailable until they can be triggered and verified by authoritative server state.

### Spectator re-entry
- The active-match spectator gate intentionally permits type-13 messages so players can join spectator mode. However, the same handler also let an existing spectator send `isJoin=false`, removing the server-side spectator flag and restoring access to gameplay message types.
- During an active match, the server now permits joining spectator mode but rejects leaving it. The restriction is lifted outside an active match.

### Validation and limits
- Re-read the changed message handlers and SeedBank.ClearCD implementation. Source-level checks confirmed type-8 rejection, the client cooldown guard, the active-match spectator-exit rejection, and continued spectator-join handling.
- No Unity compilation, Play Mode test, or adversarial multiplayer session was run.

## Follow-up audit — shovel and glove network action hardening (2026-12-03)

### Confirmed input-validation gaps and changes
- The server's tool handler accepted any ToolType value and forwarded arbitrary shovel Sound integers into the animation path. It now accepts only Shovel and Glove, and only the two shovel variants emitted by the normal UI (1 and 2).
- Tool destination coordinates are rejected when either component is NaN or infinite, before PvP coordinate conversion and grid lookup. Glove requests also require a positive OnlineId.
- Tool actions now require an active game and are subject to a stricter per-connection budget of 6 actions per second, separate from the general gameplay-message limit. The new rate-window state is cleared on disconnect, player removal, and server reset.
- A shovel animation/replication event is now sent only after ClearPlant confirms that an actual target was cleared. Previously the event was broadcast even when the requested clear operation failed.

### Validation and limits
- Re-read the complete ApplyTool method and confirmed the new enum, coordinate, sound, ID, game-state, rate-limit, and success-only broadcast guards are present. Source review only; no Unity build or multiplayer runtime test was run.
- The rate threshold is an initial abuse-control value and requires gameplay profiling. This does not yet add a per-action nonce, so it is not a complete replay-proof protocol for repeated valid tool requests.
- Glove target ownership and destination placement legality remain separate audit items; existing PvP team checks in Glove.SynClient are preserved.

## Follow-up audit — authoritative glove relocation legality (2026-12-03)

### Confirmed server-side validation gap and change
- The normal client glove path checked SeedBank.CheckPlant before moving a plant, but the server's Glove.SynClient previously trusted the submitted entity ID and destination grid and called MoveToGrid directly. A modified client could skip the local placement rules.
- The server now reruns the same CheckPlant validation with NeedSun=-2 and the target plant's recorded PlacePlayer before moving it. This preserves the existing no-extra-cost relocation behavior while reusing host-side grid, team, occupancy, grave, and special-placement rules.
- Zombie glove relocation now runs CheckZombie on the host using the target zombie's recorded type and owner before teleporting it. This validates the destination lane/team rules rather than trusting the client to have selected a legal destination.

### Validation and limits
- Re-read the modified Glove.SynClient and the SeedBank.CheckPlant/CheckZombie implementations. The new checks use the same host-side placement rules as the existing normal gameplay paths. No Unity build or multiplayer runtime test was run.
- These checks validate destination legality but do not yet add a per-action nonce or server-issued target-selection token; tool action rate limiting remains the current replay-abuse mitigation.

## Follow-up audit — finite-coordinate validation for multiplayer actions (2026-12-03)

### Changes
- Added a shared finite-position predicate in the authoritative network server and applied it before processing client plant placement, zombie placement, and dropped-card use requests.
- Dropped-card use requests still require a positive server-issued card ID, the Card message type, a complete action code array, and the supported play action; they now also reject NaN and infinite destination coordinates before forwarding to the card handler.
- Plant and zombie placement requests now reject NaN/infinite grid coordinates before PvP coordinate reversal, entity creation, or map-grid lookup.

### Validation and limits
- Source review confirms the finite-coordinate guard is evaluated before world-space conversion and entity creation in the affected handlers. No Unity build or multiplayer runtime test was run.
- This hardening rejects malformed numeric payloads; it does not replace the existing server-side card ownership/cooldown/resource checks or prove that a player is physically near a dropped card. Those gameplay semantics require a separate design review.

## Follow-up audit — authoritative dropped-card pickup lifecycle (2026-12-03)

### Confirmed gap and change
- The server previously forwarded a client type-1 dropped-card request directly to `PlantCard.OnlineSyn`. That method trusted the client request path without checking whether the card's interaction collider had become enabled; normal drop-card animation disables that collider until the card lands.
- The authoritative host now accepts pickup/use requests only for a matching positive OnlineId, a valid four-entry action code, a drop card, an enabled interaction collider, an available map, and a resolved destination grid.
- The type-1 placement/use branch is host-only. Type-2 removal synchronization remains applicable on remote clients, but a client-originated type-2 request cannot remove a card through this method.
- Added null/component-state guards before plant/zombie confirmation. Existing host-side CheckPlant/CheckZombie and resource checks remain in place.

### Validation and limits
- Static source checks confirmed payload shape, positive matching ID, host-only type-1 handling, drop-card restriction, enabled collider requirement, map/grid guards, and client-only application of server removal events.
- The protocol still does not carry a trustworthy player-world position, so this change does **not** claim to prove pickup distance or prevent a modified client from requesting a known active card ID from afar. A server-tracked player position/interaction authority is needed for that.
- No Unity compilation, Play Mode, network session, or build was run.

### Reconnect identity validation — 2026-12-03
- Moved player-name validation and active-identity collision checks ahead of the reconnect fast path, so reconnect credentials cannot bypass them.
- Rejects empty/whitespace names, names longer than 64 characters, and names containing control characters.
- Rejects identities colliding with the host, an already-listed player, or another authenticated connection before checking the reconnect token.
- The existing per-player reconnect token check remains required. This does not upgrade the legacy six-digit token entropy or replace it with a cryptographic session credential.
- Static checks confirmed all guards execute before the reconnect branch and the file's brace balance is zero. No Unity compile, authentication integration test, or live network test was run.


## Follow-up audit — resource authority and shared-object replay review (2026-12-03)

### Resource synchronization findings
- Traced PlayerManager.SunNum, MoonNum, team-pool setters, AddSunNum, SetSunNum, and ClientUpdateSunNum together with the server's inbound message dispatcher and the client's server-message receiver.
- The resource setters refuse client-side mutation. The SunNumBag update path is server-to-client (game message type 3); no matching client-to-server handler accepts a SunNumBag or an arbitrary resource total.
- The client receiver rejects named messages not originating from NetworkManager.ServerClientId. The special one-million sentinel that toggles SunInfinite is therefore only reachable through the authenticated server-to-client message path in the inspected protocol.
- No confirmed client packet path was found that directly sets, increments, or replays an arbitrary sun/moon balance. No speculative resource clamp or gameplay restriction was added.

### Sun collection replay and object lifecycle review
- Re-traced the client request (game message type 2), server OnlineCollectSun lookup, Sun.CanGet, Sun.OnlineSyn, and CollectSun(synClient: true).
- The server checks the matched sun's CanGet state before invoking the reward path. CanGet requires both an unclicked state and an enabled interaction collider; the first accepted collection marks the sun clicked, so a repeated request for the same live object no longer passes the gate.
- The reward is applied on the authoritative host through PlayerManager.AddSunNum; clients request collection but do not directly award their local balance.
- The server rejects client-supplied FlyPos instructions and non-positive sun IDs. FlyPos remains a server-originated visual synchronization event.

### Dropped-card replay and lifecycle review
- Traced inbound type-6 validation through OnlineNetworkServer.SynItem, SeedBank.SynDropCard, and PlantCard.OnlineSyn.
- A client request is restricted to a positive matching card ID, Card type, the supported pickup action code, and finite target coordinates. The host then requires the card to remain in DropCards, be a drop card with an enabled collider, and resolve the target grid before checking placement legality and resources.
- A successful use removes the drop card from the authoritative list; subsequent requests no longer resolve that card. Client-originated removal codes are not applied as removal events; removal synchronization is applied on remote clients when received from the host.
- The request protocol still lacks a trustworthy player-world position, so distance/visibility authorization is not proven. This remains an explicit design limitation, not a confirmed arbitrary-resource exploit.

### Validation boundary and next work
- Static review only: no Unity compilation, Play Mode test, packet replay harness, or live two-client test was run.
- No source change was made in this pass because the examined balance and object lifecycle paths already enforce the relevant host-side state checks; adding an ungrounded restriction could break legitimate collection behavior.
- Follow-up work should add server-verifiable player position/interaction authority before enforcing collection distance, and should exercise repeated sun/card requests against a live host to verify the source-level one-time transitions.


### Dropped-card failed-placement abuse and authoritative consumption — 2026-12-03
- Confirmed a concrete griefing path in `PlantCard.OnlineSyn`: after a client requested use of a shared dropped card, the host removed the card even when plant/zombie initialization failed or `CheckPlant`/`CheckZombie` rejected the destination (including insufficient resources or illegal placement).
- Changed `SeedBank.PlantConfirm` and `ZombieConfirm` to return explicit success/failure results. The zombie confirmation now also fails closed if the selected card metadata needed to resolve a `NeedMoon == -1` cost is unavailable.
- The host now removes a dropped card only after the matching authoritative placement confirmation succeeds. Failed checks, missing managers/prefabs, and failed confirmation leave the shared card available.
- Remote clients no longer optimistically delete a dropped card in `PlantOver`; they wait for the host's server-originated type-2 removal event. This keeps the requesting client consistent when the host rejects a placement.
- Plant spawn replication for Imitater is now emitted only after the replacement Imitater component exists. Previously the host could broadcast the spawn before discovering the required component was missing, creating a ghost plant on clients.

- Follow-up through the remote `ProcessSpawn` path found that `Imitater.CopyPlantInfo` does not copy `OnlineId`. `PlantConfirm` now explicitly preserves the temporary plant's network ID on the replacement Imitater, so subsequent `SynItem` events can resolve the same entity on clients.
- Added null checks around dropped-card plant/zombie preview instantiation so missing managers or pooled objects do not cause a null dereference.
- Static review confirmed the changed methods have explicit boolean returns and both edited C# files have balanced braces. Existing callers may ignore the bool result as ordinary invocation statements.
- No Unity compilation, Play Mode, packet replay, or two-client test was run. The change does not solve the separately documented missing trustworthy player-world position/distance authorization for dropped-card pickup.


### Dropped-card request throttling and zombie reward authority audit — 2026-12-03
- Added a dedicated per-connection budget of 6 dropped-card interaction requests per second. It is independent of the general 90-game-message budget and is cleared on disconnect, player removal, and server reset.
- Rechecked the full client-to-server item dispatcher: type-6 requests are restricted to active dropped-card use; client-supplied plant, zombie, puddle, portal and vase synchronization is rejected. Thus a client cannot directly submit a zombie-death event or force the host to apply arbitrary zombie state through this route.
- Traced replicated zombie death into `ZombieBase.Dead` and `LvItemManager.DropCoin`. Coin objects and `PlayerManager.Money` are local to each game instance; they are not the shared host sun/moon pools and are not accepted as a client-supplied host balance. The local coin presentation/reward path was preserved rather than disabling legitimate per-player drops.
- Static review confirmed the dedicated rate window is checked before dropped-card JSON parsing/entity work and has cleanup paths. No Unity compilation, Play Mode, network stress test, or two-client session was run.


### Confirmación autoritativa de colocaciones de plantas y zombis — 2026-12-03
- En el receptor de spawn remoto de plantas (`OnlineNetworkClient.ProcessSpawn`) también se añadieron validaciones de ID positivo, códigos SP admitidos y coordenadas finitas. Si la cuadrícula no existe o `PlantConfirm` falla, se destruye la instancia temporal en lugar de dejar un objeto activo sin registrar.
- Se detectó que `OnlineNetworkServer.PlacePlant` y `PlaceZombie` ignoraban el booleano devuelto por `SeedBank.PlantConfirm`/`ZombieConfirm`. Ante un fallo tardío de inicialización o confirmación, el servidor podía comunicar el uso exitoso de la carta y actualizar el cooldown aunque el objeto no hubiera quedado colocado.
- Ambas rutas ahora comprueban el resultado real. Si la confirmación falla, limpian la instancia temporal que siga existiendo, devuelven `cd.OK = true` solo al cliente solicitante y salen sin difundir una colocación exitosa ni actualizar el cooldown de los demás jugadores.
- La ruta exitosa conserva el flujo previo: difunde el resultado y actualiza el cooldown compartido únicamente después de una confirmación verdadera.
- Revisión estática del orden de operaciones y de ambos call sites. No se ejecutó Unity, compilación, Play Mode ni una sesión multijugador; las rutas de fallo deben probarse con Imitater, prefabs incompletos y dependencias de escena ausentes.


### Bloqueo de cambios de mazo durante la partida — 2026-12-04
- La ruta cliente→servidor de selección/cancelación de cartas ahora exige que `LVManager` exista y que `InGame` sea falso antes de mutar el mazo autoritativo.
- Se cierra la posibilidad de que un cliente modificado envíe paquetes type-4 para cambiar o cancelar ranuras después de comenzar el juego. La selección normal del lobby se conserva.
- Revisión estática del guard y de los dos destinos de la ruta (selección y cancelación). Sin compilación Unity, Play Mode ni sesión multijugador; la fase exacta de transición lobby→partida debe validarse en una prueba de dos clientes.

### Revisión de transición de lobby, selección de cartas y autorización del guante — 2026-12-05

- Se rastreó `LVManager.InGame`: depende de que exista al menos un mapa cargado; `GameIsStart` representa únicamente el estado `Fighting`. Por ello, el guard de selección remota basado en `InGame` bloquea las modificaciones del mazo desde la carga del mapa y cubre también la transición previa al combate. No se sustituyó por `GameIsStart`.
- Se releyó el mapeo entre el ID local enviado por el cliente y la ranura autoritativa de `OnlineSeedBank`. La selección rechaza ranuras negativas, evita seleccionar dos veces la misma carta fuente y las colocaciones posteriores exigen que la ranura siga seleccionada, coincida el tipo/variante y el cooldown autoritativo esté listo. Las cancelaciones eliminan el mapeo de esa ranura.
- Se revisó la sincronización de selección/cancelación y el ciclo de vida de las ranuras al recargar los bancos de jugadores. No se encontró evidencia suficiente para cambiar el formato del paquete ni para imponer límites de enum adicionales sin conocer el catálogo completo de cartas válidas.
- Se re-auditó `Glove.SynClient`: valida ID, mapa, destino, equipo del propietario en PvP, estado vivo del zombi y reglas host-side `CheckPlant`/`CheckZombie` antes de mover la entidad. El control de equipo usa la identidad autenticada del solicitante, no un nombre del payload.
- Limitación que permanece: el paquete heredado del guante solo contiene ID de entidad y destino, no una posición del jugador certificada por el servidor ni un nonce de acción. Por eso no se afirma que esté protegida la distancia de interacción ni que exista protección criptográfica contra replay; el rate limit es mitigación, no reemplazo de esos controles.
- No se aplicaron cambios de código en esta pasada: las rutas revisadas ya tenían validaciones autoritativas y no se confirmó un defecto adicional que justificara una modificación segura.
- Validación estática por lectura de código y seguimiento de llamadas. Sin Unity, compilación, Play Mode, prueba de dos clientes ni build.

### Auditoría de reconexión y ciclo de vida de cartas del suelo — 2026-12-05

- Se siguió el handshake de reconexión: el servidor exige que el nombre esté en la lista de desconectados y compara el código individual guardado para ese nombre antes de registrar el nuevo `clientId`. Los nombres activos duplicados se rechazan; al desconectar se limpian los contadores de mensajes asociados al `clientId`.
- La credencial se genera por jugador al cargar el nivel y se conserva para jugadores que ya estaban desconectados, según el diseño actual. No se cambió su política de rotación: el protocolo cliente no muestra un canal de actualización independiente para rotar el código al reconectar, por lo que eliminarlo al primer uso podría impedir una segunda reconexión legítima durante la misma partida.
- Se siguió el ciclo de las cartas soltadas: el servidor solo admite solicitudes de tipo carta, ID positivo, código de acción de uso y coordenadas finitas; `PlantCard.OnlineSyn` vuelve a comprobar que la carta exista, sea de tipo suelo, tenga el collider habilitado y que la colocación sea legal. La carta se elimina solo después de una colocación confirmada. Las solicitudes repetidas posteriores no encuentran ya la carta en `DropCards`.
- Hallazgo pendiente de diseño/protocolo: la solicitud de uso de una carta caída lleva el destino de colocación, pero no una prueba de que el jugador esté cerca de la carta ni una posición de jugador mantenida por el servidor. Por tanto, el servidor no puede verificar la distancia real de interacción con el objeto usando el paquete actual. No se añadió una comprobación contra `syn.Twofloat` y la posición de la carta porque ese campo es el destino de colocación, no la posición del jugador ni el punto de recogida; compararlos impediría usos legítimos.
- El contador de IDs de objetos se reinicia al limpiar el estado del servidor y se incrementa al crear cartas del host. No se observó evidencia suficiente en esta pasada para atribuir colisiones entre objetos simultáneos; queda pendiente auditar el ciclo de vida de IDs de plantas, zombis, jarrones y objetos temporales, que usan gestores distintos.
- Sin cambios de código en esta pasada: se documentan los límites reales del protocolo en lugar de introducir validaciones que rompan la mecánica. Revisión estática únicamente; sin compilación, Unity, Play Mode ni prueba multijugador.


### Auditoría de IDs compuestos y ciclo de vida de entidades — 2026-12-05

- Se rastreó el contador autoritativo `OnlineNetworkServer.ItemId`: es monotónico durante la sesión del servidor y se reinicia únicamente al limpiar el estado del servidor. La limpieza de listas de plantas, zombis y jarrones no reinicia por sí misma ese contador; por tanto, no se observó reutilización de IDs dentro de una misma sesión por cambios de mapa.
- Los zombis compuestos reservan un bloque de `OnlineIdNum` IDs al preparar el paquete de aparición. El cliente asigna al componente auxiliar el ID `spawnInfo.OnlineId - OnlineIdNum`, mientras el servidor estaba consumiendo un ID nuevo adicional al crear ese componente. Esa diferencia dejaba al componente auxiliar con un ID distinto entre host y clientes, por lo que sus sincronizaciones por ID podían no encontrar la entidad correspondiente.
- Corrección aplicada en `ZombieManager.OutBungiSky`: el host ahora asigna al componente auxiliar el mismo ID reservado que calcula el cliente (`Azombie.OnlineId - Azombie.OnlineIdNum`). No se altera el formato del paquete ni la reserva del bloque.
- Las búsquedas de plantas y zombis filtran referencias nulas y buscan por ID en sus respectivas colecciones; las operaciones de jarrones también resuelven por ID y destruyen/remueven la instancia al finalizar. El espacio numérico es compartido por el contador del servidor, mientras el tipo de entidad dirige la colección de destino.
- Límite de verificación: revisión estática del flujo y de las asignaciones. No se ejecutaron Unity, Play Mode, pruebas de red ni compilaciones; queda pendiente validar en runtime la sincronización de los zombis compuestos y revisar los demás objetos temporales que tienen IDs propios.


### Auditoría de economía, soles y monedas — 2026-12-05

- El flujo de soles del cliente llega a `OnlineNetworkServer.ProcessGameMessage` con la identidad autenticada `PlayerInfo`; se valida el JSON, se rechaza `FlyPos=true` y se exige `OnlineSunId > 0`. La operación se resuelve contra la lista autoritativa `SkyManager.sunList` y solo se procesa si el sol continúa con `CanGet=true`. La comprobación de disponibilidad impide que la repetición del mismo ID vuelva a ejecutar la concesión.
- `SkyManager.OnlineCollectSun` busca el ID activo en el servidor; los soles del cielo se crean con `Player=null`, mientras los soles de plantas conservan el nombre de jugador asociado en `SunSpawn.Player`. El método que aplica la recompensa reside en el componente `Sun`, que no forma parte de los archivos modificados accesibles en esta pasada; por ello no afirmo que la propiedad del sol se valide contra `PlayerInfo.Name` ni que exista una comprobación de distancia.
- Hallazgo pendiente de protocolo/autoridad: la solicitud de recolección solo identifica el sol. No transporta una posición de jugador autenticada ni una prueba de proximidad; el servidor tampoco compara en este punto el propietario del sol con el solicitante. No añadí una comparación improvisada porque los soles del cielo son compartidos y los soles de plantas pueden tener reglas de equipo. Se necesita revisar el componente `Sun` y definir las reglas de PvP antes de cerrar este vector.
- El contador `SkyManager.OnlineSunId` incrementa un contador monotónico local del gestor y `ResetAll` limpia las instancias, pero no reinicia el contador. No se encontró una ruta de reutilización de IDs durante la vida del gestor.
- La economía de monedas de tienda usa `Allcoin` y `PlayerManager.Money`: las monedas se agregan a la lista local al aterrizar, se retiran al recoger/desvanecerse y el importe se aplica al terminar la animación de vuelo. `SetMoney` limita el saldo entre 0 y 9.999.999. Este flujo de clic/animación es local y no se identificó un RPC de monedas en el servidor multijugador revisado; no debe confundirse con la economía de soles sincronizada en PvP.
- No se aplicaron cambios de código en este bloque porque no se pudo demostrar una corrección segura sin inspeccionar el componente `Sun` y las reglas de propiedad/equipo. Auditoría estática únicamente; sin pruebas Unity, Play Mode, red ni compilación.

## Follow-up audit — zombie coin rewards and multiplayer economy replication (2026-12-05)

### Confirmed multiplayer consistency issue

- Traced the authoritative zombie-death notification from `ZombieBase.State`, `DirectDead`, `CleanerDead`, and the server's `SynItem` broadcast into `OnlineNetworkClient` and `ZombieBase.OnlineSynZombie`.
- The client handles the server's death codes by calling the same `Dead(canDropItem, delay)` cleanup path as the host. That method invokes `LvItemManager.DropCoin` whenever `canDropItem` is true and the level is not I-Zombie.
- `LvItemManager.DropCoin` has no client/server authority guard for non-PvP levels. Each peer therefore rolls its own random reward and instantiates its own coin locally when processing the same death. PvP is explicitly excluded by an early return, so this finding concerns non-PvP online sessions.
- `Allcoin.DoFly` and `Allcoin.Fly` award currency by directly incrementing the local `PlayerManager.Instance.Money`. The reviewed online client/server message dispatch contains sun-resource updates and entity synchronization, but no corresponding coin-spawn or money-award message. Consequently, coin visibility and earned-money results are not replicated or server-authoritative through the inspected paths.

### Why no narrow patch was applied

- Simply suppressing `DropCoin` on clients would remove reward visuals and collection opportunities for those clients; allowing it to run causes independent random drops and local-only currency changes.
- A correct repair needs a defined multiplayer reward model (shared pickup versus per-player reward), a server-originated coin spawn/identity message, and an authenticated server-side collection/award transaction. The current `Allcoin` pickup path has no network identity or player proximity validation, so adding a client-side guard alone would be incomplete.
- No code behavior was changed in this block. The issue is documented as a confirmed protocol/design gap pending a complete authoritative reward flow.

### Validation boundary

- Confirmed by static source tracing in `ZombieBase.cs`, `LvItemManager.cs`, `Allcoin.cs`, `OnlineNetworkClient.cs`, and `OnlineNetworkServer.cs` on `repair/full-project-audit`.
- No Unity runtime, multiplayer session, Play Mode, or build test was run. The finding should be validated with a host and at least two clients after the protocol redesign.

## Follow-up audit — vase interaction requests rejected by server dispatcher (2026-12-05)

### Confirmed multiplayer interaction failure

- `Vase.OnMouseDown` handles a client click by setting `isClicked = true`, incrementing `VaseBreakNum`, and sending a `SynItem` with `Type = Vase` and `SynCode[0] = 1` through `OnlineNetworkClient.SendSynBag` (message type 6).
- The server's `ProcessGameMessage(type == 6)` currently accepts only `SynItemType.Card`, requires `SynCode[0] == 1`, and rejects every other item type before calling its item dispatcher. Therefore the vase request emitted by the client is rejected and never reaches `LvItemManager.SynVase` / `Vase.OnlineSyn`.
- The client has already set `isClicked` before sending the rejected request. Since the server never broadcasts the accepted break, the vase remains present but locally marked clicked, preventing another click attempt during that instance's lifetime. The client-side vase-break statistic is also incremented before server acceptance.
- The host-side flow is different: the host directly calls `BreakVase`, broadcasts the vase break, and later broadcasts the destruction event. This explains why the same interaction can work for the host but fail for remote clients.

### Why no permissive server exception was added

- Allowing arbitrary client `Vase` IDs through the existing type-6 path would let a modified client request the break of any known vase ID; the current request contains no independently verified player position or proximity proof.
- A safe repair needs a dedicated, rate-limited vase interaction request, lookup of the active vase by ID, server-side phase/state checks, and a server-verifiable interaction-range rule. The current inspected request path does not establish that range, so no authorization bypass was introduced.
- No code behavior was changed in this block. The mismatch and required protocol work are documented for the next multiplayer repair pass.

### Validation boundary

- Confirmed by static tracing of `Vase.OnMouseDown`, `Vase.BreakVase`, `Vase.OnlineSyn`, `OnlineNetworkClient.SendSynBag`, and `OnlineNetworkServer.ProcessGameMessage(type == 6)`.
- No live multiplayer session or Unity Play Mode test was run. Verify with a remote client after implementing the dedicated validated request path.

## Follow-up audit — sun collection identity and PvP ownership (2026-12-05)

### Confirmed server-side behavior

- Completed the previously pending inspection of `Sun.OnlineSyn`, `Sun.CollectSun`, `PlayerManager.AddSunNum`, and `SkyManager.OnlineCollectSun`.
- The server resolves the requested `OnlineSunId` against its active `sunList` and checks `target.CanGet` before applying collection. The first accepted request consumes the sun; replayed requests do not repeat the award.
- The server-side award uses the sun's stored `OwnerPlayer`. In PvP, `PlayerManager.AddSunNum` maps that owner to the red or blue team pool; it does not award the resource to the authenticated requester.
- Sky-generated suns are created with `OwnerPlayer = null`; plant-generated suns carry the originating player name.

### Remaining authorization ambiguity

- `OnlineNetworkServer.ProcessGameMessage(type == 2)` has the authenticated `PlayerInfo`, but calls `SkyManager.OnlineCollectSun(clickedSun)` without passing that player identity.
- `OnlineCollectSun` checks only that the ID is active and the sun is still collectible. It does not validate requester ownership/team or a server-observed interaction range.
- Consequently, the server cannot distinguish a legitimate click from a client submitting another active sun's ID. The resource still goes to the sun owner's team in PvP, but a client may be able to trigger collection of a sun belonging to another player/team. Whether that is intended shared-world behavior or an authorization defect requires an explicit PvP gameplay rule.
- No code change was made: enforcing same-team collection without confirming the intended rules could break shared/neutral sky suns or existing PvP mechanics. A complete repair should pass the authenticated `PlayerInfo` through to the collection service and enforce the agreed owner/team rule there, with a server-side range check only if the game defines one.

### Validation boundary

- Static tracing completed in `Sun.cs`, `SkyManager.cs`, `PlayerManager.cs`, and `OnlineNetworkServer.cs`.
- No live multiplayer or Unity runtime test was run. The exact PvP interaction policy remains unverified.

## Follow-up audit — authoritative sun balance updates and placement costs (2026-12-05)

### Controls confirmed

- Reviewed `PlayerManager.SunNum`, `MoonNum`, `SunNumTeam`, and `MoonNumTeam`: their setters return without changing balances when `GameManager.Instance.isClient` is true. Client-side gameplay code therefore cannot directly assign or deduct the authoritative sun pools through these properties.
- Reviewed the outbound resource path: only the server-side setters broadcast `SunNumBag` through `OnlineNetworkServer.UpdateSunNum` (game message type 3). The client handles that server-originated message with `PlayerManager.ClientUpdateSunNum` and updates the local mirror/UI.
- Reviewed plant and zombie placement: the server validates selected card ownership/cooldown, resolves the target grid, calls `CheckPlant` / `CheckZombie`, and commits through `PlantConfirm` / `ZombieConfirm`. Resource deduction then flows through `PlayerManager.AddSunNum` on the host. Client-side mirror writes are blocked by the client guard and are replaced by the server's `SunNumBag` broadcast.
- In PvP, the host selects the resource pool using the authenticated placement player's name, mapped to red/blue team membership; the client-supplied player name is overwritten with `player.Name` in the server placement path.

### Remaining gaps and scope

- This confirms the reviewed balance-update and card-placement paths are host-authoritative; it does not prove every resource-affecting action elsewhere in the project follows the same model.
- The previously documented sun-collection request still lacks the authenticated requester identity at the `OnlineCollectSun` boundary. This block does not change that unresolved PvP policy question.
- No code change was needed for the confirmed balance setters and placement transaction path.

### Validation boundary

- Static source tracing in `PlayerManager.cs`, `SeedBank.cs`, `OnlineNetworkServer.cs`, and `OnlineNetworkClient.cs`.
- No Unity runtime, Play Mode, live multiplayer session, or build was run.

## Follow-up audit — shovel snow clearing in PvP (2026-12-05)

### Finding

- The authenticated server tool handler overwrites `ToolApply.User` with `player.Name`, applies the PvP coordinate transform, resolves the authoritative grid, and then calls `Shovel.ClearPlant(grid, apply.GridPos, player.Name)`. The client cannot choose the applicant identity for this path.
- In `Shovel.ClearPlant`, the snow branch runs before the PvP team/ownership checks: when `grid.snow` exists and `SnowLvl > 0`, it calls `DirctClear(2, synClient: false)` and returns immediately. The later PvP logic that mirrors the grid for the applicant and rejects plants owned by the opposing team is therefore bypassed for snow.
- Result: the host currently accepts a shovel request to clear snow on the resolved grid without applying the same PvP ownership/team gate used for plants. This is a server-side rule inconsistency, not a client-only visual effect.

### Why no automatic patch was applied

- Snow has no `PlacePlayer` ownership field in this path, so the plant ownership check cannot simply be reused.
- The source reviewed does not establish whether PvP intentionally allows either side to clear snow globally, or whether snow belongs to a side based on board coordinates/team orientation. Adding a guessed coordinate boundary could break intended maps or game modes.
- A safe correction needs the authoritative PvP board-side rule (or explicit confirmation that snow clearing is team-restricted) and should validate that rule before calling `DirctClear`.

### Other tool checks

- `ApplyTool` rejects unsupported tool types, non-finite coordinates, invalid shovel variants, non-positive glove entity IDs, and applies a per-connection rate limit.
- It replaces the request identity with the authenticated `PlayerInfo.Name` and transforms coordinates before resolving the grid.
- Glove requests resolve the entity by server-side ID. Plant moves check PvP ownership and rerun `SeedBank.CheckPlant`; zombie moves reject dead entities, check PvP ownership, and rerun `SeedBank.CheckZombie` before teleporting.

### Validation boundary

- Static source tracing only: `OnlineNetworkServer.ApplyTool`, `Shovel.ClearPlant`, `Glove.SynClient`, and `PvPSelector.IsSameTeam`.
- No Unity runtime, Play Mode, multiplayer session, or build was run.


## Follow-up audit — client-originated previews and lobby state (2026-12-05)

### Preview messages (game message types 7, 9, and 11)

- Traced the server dispatch for plant, shovel, and zombie previews. The server correctly replaces the supplied player name with the authenticated connection's `player.Name` before broadcasting the preview, so a client cannot draw a preview under another player's identity.
- These preview messages are cosmetic and do not directly instantiate or move gameplay entities. Actual plant/zombie placement and shovel/glove actions use separate server handlers with their own authoritative checks.
- The preview handlers currently deserialize and forward the supplied positions without checking that coordinates are finite or within the active board bounds. The general gameplay-message budget limits each connection to 90 messages per second, but there is no preview-specific budget.
- A modified client can therefore submit malformed or extreme preview coordinates and make other clients process/display an invalid preview. This is a presentation/integrity issue, not evidence that the sender can place an entity or mutate the board through the preview packet.
- A safe follow-up is to validate preview coordinates against the active map's actual world bounds and apply a small per-connection preview budget. No arbitrary coordinate limits were added because map dimensions and valid preview regions vary by level.

### Lobby and player-state dispatch

- Rechecked the remaining client game-message dispatch types. Team changes (type 12) are rejected once `LVManager.InGame` is true; spectator exit is also rejected during an active match, while joining spectator mode remains permitted. Spectators are blocked from all other PvP game message types during that phase.
- Card selection (type 4) is lobby-only and rejects negative local slot IDs. Team and spectator names are taken from the authenticated connection rather than trusted from payload identity fields.
- The ready-state message (type 5) is bound to the authenticated player, but its handler does not independently reject changes after the level enters gameplay. The inspected path updates the battle-player ready state; it does not itself grant gameplay authority or alter the active level. Treat this as a lobby-state consistency gap to verify against intended UI behavior, not as a demonstrated gameplay bypass.
- Map-position messages (type 3) are similarly bound to the authenticated player name and are used to update the player's map sprite; this path does not use the supplied position to resolve a gameplay grid or place an entity.
- Client-controlled slot-machine outcomes (type 14) remain explicitly rejected pending an authoritative per-player transaction design.

### Validation boundary

- Static tracing only: `OnlineNetworkServer.HandleClientMessage`, `ProcessGameMessage`, preview dispatch methods, `SelectCard`, `SelectPrepare`, `ChangeMap`, and the server's game-message rate limiter.
- No Unity runtime, Play Mode, build, or live multiplayer test was run. The preview bounds and ready-state phase policy should be confirmed against representative level layouts and intended lobby behavior before implementing stricter rules.


## Follow-up audit — server-only command and world-state channels (2026-12-05)

### Directionality check

- Compared the client receive dispatch (`ProcessWorld`, `ProcessGame`, and `ProcessCommand`) with the server's client-originated `ProcessGameMessage` dispatcher.
- Client-side command handlers that toggle invincibility, zombie movement, day/night cycling, infinite sun, no-cooldown, vase visibility, weather, time, or achievements are reached only from server-to-client command messages (message family 4). The server does not dispatch client-originated family-4 packets into those handlers; unknown client game-message types are ignored by the server.
- Likewise, client world handlers for zombie/grave/puddle/lightning/map/portal/grid/booty/vase/drop-card events are fed by server-originated world messages. The inspected client-to-server message type 6 is restricted to dropped-card requests and cannot directly invoke those world-spawn handlers.
- Game-over, team-list, PvP-mode, spectator-list, flag-meter, and timetable client handlers are also receive-side handlers. The server's client request dispatcher does not accept corresponding client-authored state snapshots as authoritative updates.

### Result

- No client-to-server path was found in these dispatchers that lets a modified client directly invoke the host's command toggles, set authoritative world state through the server's outbound world channel, or submit a client-authored game-over result.
- This is a static directionality result for the inspected dispatchers, not a claim that every gameplay subsystem has been exhaustively proven authoritative. The previously recorded preview, sun-collection identity, snow ownership, and vase-request gaps remain separate items.

### Validation boundary

- Static comparison of `OnlineNetworkClient.ProcessWorld`, `ProcessGame`, `ProcessCommand`, and `OnlineNetworkServer.ProcessGameMessage` / `SynItem` / outbound message helpers.
- No Unity runtime, Play Mode, build, or live multiplayer test was run.


### Lobby ready-state phase enforcement — 2026-12-05
- Closed the remaining ready-state phase gap: client-originated `SelectPrepare` messages are now ignored if the level manager is unavailable or the authoritative match has already entered `InGame`.
- The server continues to overwrite the payload's player name with the authenticated connection identity before updating the lobby UI. This prevents delayed/forged ready toggles from changing lobby state during an active match.
- Static source review only. No Unity compilation, Play Mode, lobby transition test, or multiplayer session was run.


## Auditoría general — rutas de perfiles y persistencia local (2026-12-05)

### Hallazgo corregido: la ruta de perfil restaurada desde ajustes no estaba restringida

- LoadSetting leía lastLoadSavePath del archivo de ajustes y lo asignaba directamente a lastSavePath.
- Esa ruta se utilizaba después para abrir Player.config, estadísticas y progreso de niveles, y también como destino de guardado. Un ajuste inválido o manipulado podía desviar la carga y escritura del perfil fuera de la carpeta administrada saves.
- Se añadió IsValidProfileDirectory: normaliza las rutas con Path.GetFullPath, exige que el directorio del perfil sea un hijo directo de SavePath, compara respetando el sistema operativo y requiere que el directorio exista.
- Si el valor guardado no cumple esas condiciones, se descarta y el inicio continúa con la selección automática de un perfil válido. No se modifica ni elimina ningún archivo de la ruta rechazada.
- También se reemplazó el catch silencioso de carga de ajustes por un aviso diagnóstico, sin interrumpir el arranque.

### Otros sistemas revisados en este bloque

- Perfiles: alta, enumeración, selección, renombrado y borrado; guardado de usuario y recuperación desde .bak.
- Persistencia: modelos de usuario, progreso de niveles, ajustes, estadísticas y logros; escritura temporal/backup de los archivos principales.
- Contenido personalizado: lectura de mapas y niveles desde custom/maps y custom/levels; los archivos malformados se omiten y se registran.
- Ciclo de vida: PoolManager, creación y limpieza de mapas, grillas y objetos agrupados.

### Pendientes que no se corrigieron por falta de contrato funcional

- Los archivos de mapas personalizados aceptan dimensiones, enumeraciones y listas de tiles procedentes del JSON sin una validación de coherencia centralizada. Antes de imponer límites hay que contrastar el rango válido con CustomYard y el editor, para no invalidar mapas existentes.
- CustomLevelPanel.SaveCurrMap y el renombrado de perfil todavía usan escritura directa en algunos caminos de UI, en vez del escritor temporal/backup de GameManager. Son riesgos de pérdida ante interrupción de escritura; requieren unificar el punto de persistencia sin cambiar el formato de los archivos.
- La auditoría de estos sistemas es estática. No se ha comprobado la compatibilidad de archivos antiguos ni el comportamiento de las rutas en dispositivos reales.

### Validación

- Revisión estática de GameManager, ChooseSave, AddUser, EditUser, SaveOption, los modelos SaveClass, CustomLevelPanel, MapManager y PoolManager.
- No se ejecutó Unity, Play Mode, pruebas ni compilación.


## Auditoría general — editor de mapas y audio (2026-12-05)

### Hallazgo corregido: selección personalizada obsoleta al cambiar de tema

- CustomLevelPanel.ChangeThemeBtnEvent limpiaba la lista de tipos de mapa, pero conservaba las referencias temporales de mapas personalizados en LvCustomMaps.
- Al volver al tema de mapas personalizados, una selección ya presente en esa lista podía ser rechazada por el control Contains y no volver a incorporarse al nuevo conjunto de mapas.
- Ahora el cambio de tema limpia también LvCustomMaps. La selección anterior no contamina el nuevo tema; el usuario puede volver a elegir los mapas personalizados.

### Hallazgo corregido: fuente secundaria de audio ambiental opcional

- AudioManager.SetWeatherVolume asumía que weatherAudio y weatherAudio2 siempre estaban asignados al detener el clima, aunque el método ya contempla referencias nulas en otros puntos.
- El cambio podía lanzar NullReferenceException en escenas o prefabs configurados con una sola fuente de clima.
- Ahora cada fuente se detiene solo si existe. Si falta la segunda fuente durante un cambio de clip, se reutiliza la fuente activa en lugar de desreferenciar null.

### Gaps de contenido personalizado observados

- CustomMapPanel guarda el contenido del mapa directamente en el archivo del mapa. CustomYard reconstruye tiles desde la lista serializada y usa valores predeterminados cuando faltan entradas; los índices de decoración se acotan a las listas de sprites disponibles.
- CustomLevelSave solo serializa los tipos MapType; las referencias a CustomMapSave se mantienen en la lista temporal LvCustomMaps del panel. La asociación persistente entre una ranura de nivel y un archivo de mapa personalizado no queda representada en ese modelo. No se añadió un campo nuevo sin definir primero cómo debe migrarse y resolverse esa referencia al cargar un nivel antiguo.
- El guardado del mapa personalizado todavía escribe directamente con File.WriteAllText. Una interrupción durante esa operación puede dejar el archivo incompleto; debe migrarse al escritor temporal/backup centralizado antes de considerar cerrada la auditoría de persistencia.

### Validación

- Revisión estática de CustomLevelPanel, CustomMapPanel, CustomYard, CreatePanel y AudioManager.
- No se ejecutó Unity, Play Mode, pruebas ni compilación.


### Persistencia personalizada — escritura atómica aplicada

- Se centralizó el guardado de CustomMapSave y CustomLevelSave en GameManager.
- Los métodos nuevos verifican que el destino sea un archivo .config hijo directo de la carpeta administrada correspondiente (custom/maps o custom/levels); no aceptan rutas arbitrarias desde el objeto serializado.
- Ambos usan TryWriteSaveFile, que escribe primero un temporal y conserva/restaura backup cuando corresponde.
- CustomMapPanel.SaveCurrMap y CustomLevelPanel.SaveCurrMap ya no abren StreamWriter/File.WriteAllText directamente; delegan la escritura al servicio administrado y registran el fallo.
- La verificación es estática. No se han probado migraciones, fallos de disco ni compatibilidad de Unity en ejecución.


### Persistencia de perfiles — escritura atómica aplicada

- Se añadió GameManager.SaveUserProfile, que exige que el directorio sea un perfil existente dentro de la carpeta saves y escribe Player.config mediante el mecanismo temporal/backup.
- AddUser ya no escribe el perfil inicial con File.WriteAllText directamente; solo continúa con la carga del perfil si el guardado administrado tuvo éxito.
- EditUser ahora valida las referencias necesarias, recorta el nombre nuevo y usa SaveUserProfile. Si la escritura falla, restaura el nombre anterior en memoria y registra el error.
- Con esto, las rutas de guardado de alta/renombrado de perfil y mapas/niveles personalizados usan el escritor atómico común. El flujo de borrado de perfiles y archivos personalizados permanece separado y se revisa por sus propias reglas.


## Auditoría general — confirmaciones y transacciones de UI (2026-12-05)

### Hallazgo corregido: callbacks de confirmación reutilizables

- ConfirmPanel conservaba el delegado Action después de ejecutar Confirm o Cancel.
- Como el panel usa escala cero para ocultarse y el callback puede representar compras, borrados u otras acciones, conservar el delegado permitía que una invocación repetida del método reutilizara la misma operación.
- Confirm ahora copia y limpia Action antes de invocarlo, oculta el panel antes de ejecutar el callback y limpia focusOn. Esto también permite que un callback abra una segunda confirmación sin que la primera la oculte al terminar.
- Cancel limpia Action y restaura el foco previo una sola vez.
- Se revisó el flujo de compra de StoreGoods: la confirmación es el punto que descuenta dinero, registra el gasto y guarda el perfil. No se alteraron precios ni reglas de desbloqueo.

### Validación

- Revisión estática de ConfirmPanel, StoreGoods y StoreScence.
- No se ejecutó Unity, Play Mode, pruebas de UI ni compilación.


### Hallazgo corregido: crossfades de viento y clima compartían el identificador de coroutine

- AudioManager reutilizaba CrossFadeRoutine para viento y clima, pero la rutina siempre limpiaba WindMixCoroutine al terminar.
- Si el crossfade del clima terminaba mientras el del viento seguía activo, borraba el identificador del viento. Un cambio posterior ya no podía detener la transición anterior y podía dejar dos crossfades de viento actuando a la vez.
- CrossFadeRoutine ahora recibe el tipo de transición y limpia exclusivamente WindMixCoroutine o WeatherMixCoroutine según corresponda. Se conserva la posibilidad de ejecutar ambos efectos en paralelo sin perder sus referencias de control.


## Auditoría general — restauración de ajustes gráficos y de audio (2026-12-05)

### Hallazgo corregido: valores persistidos se aplicaban sin normalización ni tolerancia a referencias ausentes

- SetPanel.SaveInit asignaba directamente los volúmenes serializados y asumía que los sliders, SkyManager, SeedBank, indicadores y objetos de UI estaban disponibles.
- Un archivo de ajustes con NaN/Infinity o referencias incompletas podía dejar valores de audio inválidos o abortar la restauración a mitad del proceso.
- Los volúmenes ahora se validan como números finitos, se limitan al intervalo 0..1 y se aplican explícitamente a AudioManager. Los accesos a sliders, managers y FrameDisObj se protegen con comprobaciones de null.
- SetCheck tolera imágenes o NormalSprite ausentes; SetFrameType y ApplyResolution ya no fallan si faltan sus textos informativos.
- No se alteró el formato SettingSave ni el significado de las opciones guardadas.

### Validación

- Revisión estática de SetPanel.SaveInit, SetFrameType, ApplyResolution y GameManager.LoadSetting.
- No se ejecutó Unity, Play Mode, pruebas ni compilación.


## Auditoría general — reinicio del registro de soles (2026-12-05)

### Hallazgo corregido: reasignación ilegal de un campo readonly

- SkyManager declara sunList como readonly, pero ResetAll intentaba asignarle una nueva List<Sun> cuando era null.
- Esa asignación no es válida fuera del inicializador/constructor y constituye un error de compilación de C#.
- Se eliminó la reasignación imposible. La lista se inicializa una sola vez en su declaración y ResetAll conserva su limpieza de elementos activos.
- No se cambió el contador onlineSunId: sigue siendo monotónico para evitar reutilizar IDs de soles durante una sesión.

### Validación

- Inspección estática de la declaración de sunList y de SkyManager.ResetAll.
- No se ejecutó compilador, Unity, Play Mode ni build.


## Auditoría general — limpieza del registro de portales (2026-12-05)

- MapManager.ResetScence destruía los mapas que contienen los PortalController, pero no vaciaba portalCs.
- El registro no se consulta actualmente en otras rutas del archivo, por lo que no se observó una mutación de gameplay; sí retenía referencias Unity destruidas durante reinicios repetidos dentro de la misma escena.
- Ahora portalCs se limpia después de destruir los mapas. Los portales siguen destruyéndose junto con su mapa y no se añade una segunda destrucción.
- Revisión estática de ResetScence y de todos los usos de portalCs; sin ejecución runtime.


## Auditoría general — cancelación de rutinas de nivel (2026-12-05)

### Hallazgo corregido: callbacks diferidos podían sobrevivir a un reinicio

- LVManager lanzaba varias rutinas WaitTimeDo directamente con StartCoroutine sin guardar sus Coroutine handles. Entre ellas hay acciones diferidas de inicio de cámara y de preparación de oleadas.
- StopLevelCoroutines solo detenía cuatro rutinas cuyos handles estaban almacenados. Las WaitTimeDo podían seguir activas después de reiniciar o cambiar de nivel.
- Algunas acciones diferidas consultan levelReady al ejecutarse. Si el nuevo nivel ya había marcado levelReady=true, una callback del nivel anterior podía confundirse con el estado nuevo y disparar una transición/oleada fuera de tiempo.
- StopLevelCoroutines ahora llama StopAllCoroutines y limpia todos los handles/flags conocidos. Se verificaron sus dos puntos de llamada: antes de iniciar una nueva partida y durante ResetScence; ambos son límites de ciclo de vida donde deben cancelarse todas las rutinas de LVManager.
- No se detienen coroutines de otros componentes ni se modifican los tiempos de oleadas.

### Validación

- Trazado estático de los usos de WaitTimeDo, StopLevelCoroutines, StartCurrGame y ResetScence.
- No se ejecutó Unity, Play Mode, reinicios reales ni compilación.


## Auditoría general — economía local y estadísticas (2026-12-05)

### Hallazgo corregido: EarnMoney contaba ingresos que el límite de cartera descartaba

- PlayerManager.Money registraba value - money en EarnMoney antes de aplicar el límite de cartera de 9.999.999.
- Si el jugador ya estaba cerca del límite, las monedas que excedían el máximo no se acreditaban, pero sí incrementaban la estadística y podían adelantar logros basados en ingresos acumulados.
- El setter ahora limita primero el valor al rango 0..9.999.999 y registra únicamente la diferencia que realmente se acredita. SetMoney sigue aplicando la misma protección de cartera.
- No se cambió el máximo de dinero ni los precios de tienda.


## Auditoría general — navegación de aventura y almanaque (2026-12-05)

- Adventure.OnMouseDown ahora bloquea un segundo clic mientras se reproduce la transición de entrada. Antes, varios clics podían iniciar varias coroutines PlayZombieHand y solicitar StartAdvcGame repetidamente al terminar.
- AlmanacScence tenía comparaciones cardSlots.Count >= i en tres recorridos de tarjetas; el índice igual al Count pasaba el guard y podía acceder fuera de rango. Los recorridos ahora exigen i < cardSlots.Count y que el slot exista.
- No se modificaron los contenidos ni el orden de páginas del almanaque.
- Revisión estática únicamente; no se ejecutó la transición ni la UI en Unity.


### Hallazgo corregido: el inicio de oleada podía programarse varias veces

- StartButton permite que el evento de UI llegue más de una vez y StartRunLv programaba una callback diferida en PvP sin un guard de idempotencia.
- Una segunda pulsación antes de completar la transición podía dejar varias WaitTimeDo activas; cada una podía terminar llamando LVStartCameraBackAction y mostrar/reanudar el inicio más de una vez.
- LVManager ahora conserva runStartRequested por nivel, rechaza solicitudes repetidas o cuando el nivel ya está iniciando/en combate y lo reinicia en ResetLv. También valida CameraControl antes de marcar la transición como solicitada en niveles no PvP.
- No se modificó el protocolo ni la secuencia de preparación de cartas.


## Auditoría general — eliminación de perfiles (2026-12-05)

### Hallazgo corregido: se podía borrar el perfil que seguía cargado en memoria

- EditUser.DeleteConfirm eliminaba el directorio seleccionado sin comprobar si era el perfil activo de GameManager.
- LocalPlayerSave y lastSavePath seguían apuntando al perfil eliminado. Un guardado posterior podía volver a crear su directorio y Player.config, haciendo que el borrado pareciera no funcionar.
- GameManager ahora permite comparar la ruta seleccionada con el perfil activo usando rutas normalizadas y comparación adecuada al sistema operativo.
- EditUser bloquea el borrado del perfil activo y explica que primero debe cambiarse a otro perfil. Los demás perfiles siguen pudiendo eliminarse tras la confirmación.
- También se eliminó una recarga duplicada de la lista de perfiles después de renombrar o borrar.


### Perfiles — errores de filesystem controlados

- ChooseSave.LoadSavegroup ahora captura fallos al crear/acceder/enumerar la carpeta saves. Un permiso denegado o error del filesystem ya no escapa sin manejarse desde la UI.
- Los perfiles ilegibles siguen omitiéndose, pero ahora generan un aviso con el nombre del directorio y el error concreto.
- SaveOption.DeleteSave ahora devuelve éxito/fracaso y captura errores de borrado. EditUser solo refresca la lista cuando la eliminación se completó; si falla, conserva la selección y muestra un aviso.
- No se cambió la estructura de directorios ni el formato de Player.config.


### Hallazgo corregido: renombrar el perfil activo podía revertirse en el siguiente guardado

- ChooseSave reconstruye cada UserSave desde disco, por lo que el objeto mostrado en SaveOption no es necesariamente la misma instancia que GameManager.LocalPlayerSave.
- EditUser podía escribir el nuevo nombre en Player.config mientras LocalPlayerSave conservaba el nombre anterior; el siguiente SaveUserInfo podía sobrescribir el cambio.
- Al renombrar el directorio activo, EditUser ahora actualiza también LocalPlayerSave, refresca el nombre visible en ChangeUser y guarda el estado vivo mediante SaveUserInfo. Los perfiles no activos siguen guardándose sin alterar el perfil actualmente cargado.


## Auditoría general — efectos de UI y callbacks diferidos (2026-12-05)

### Hallazgos corregidos

- EffectPanel.LvReset ocultaba el panel, pero no detenía PanelColorEF ni WaitTime. Una coroutine de victoria podía sobrevivir a un reinicio y llamar GameWin en el siguiente nivel. Ahora el reset cancela rutinas, limpia Displaying y restablece el alpha.
- EffectPanel.WinGame ahora impide iniciar una segunda secuencia mientras ya hay una victoria en curso. Los destellos Spark reemplazan su temporizador anterior, para que un timeout viejo no oculte un destello más reciente.
- LogPanel conservaba la acción de confirmación cuando se cerraba o cancelaba. Ahora la limpia y Confirm cierra el panel antes de invocar una copia de un solo uso; una acción puede abrir otro diálogo sin que el diálogo anterior lo cierre después.
- BigTitle.DisPlayInfo podía dejar varias coroutines activas; la primera podía ocultar un título nuevo antes de tiempo. Ahora cada título reemplaza la rutina anterior y LvReset también limpia el estado de brillo.
- Se añadieron comprobaciones de dependencias opcionales en los puntos de audio/gestión afectados.

### Validación

- Trazado estático de EffectPanel, LogPanel, BigTitle y sus puntos de reset/llamada en LVManager.
- No se ejecutaron animaciones, Play Mode, pruebas de UI ni compilación.


## Auditoría general — editor de creación y selección por arrastre (2026-12-05)

- CreatePanel.SelectorMouseUp podía dereferenciar el grid de destino aunque el usuario soltara el arrastre fuera del tablero. Ahora limpia el origen antes de salir, cancela si no existe grid/mapa o si el destino pertenece a otro mapa y omite selectores/grids destruidos.
- Se simplificó el cálculo del rectángulo de selección con límites min/max, conservando la regla original de seleccionar o cancelar según el estado del selector inicial.
- CreatePanel.Update ahora tolera que falten MapManager o Camera.main; AddGridSelection y SelectorMouseDown rechazan selectores sin grid.
- Revisión estática de los caminos de entrada y selección del editor. No se ejecutó el editor en Unity.


### Editor de creación — acciones sobre selecciones obsoletas

- PlacePlant y PlaceZombieBtnEvent ahora omiten selectores/grids que hayan sido destruidos y comprueban los managers requeridos antes de crear entidades.
- SetNopeGrid, SetGrassGrid, SetWaterGrid y SetStoneGrid ya no asumen que cada selector y su CustomTile siguen vivos.
- Esto complementa la cancelación segura del arrastre fuera del tablero y evita excepciones al operar con una selección que quedó obsoleta durante un cambio/reset de mapa.


### Editor de creación — limpieza tras fallo de confirmación de planta

- CreatePanel.PlacePlant comprobaba CheckPlant, pero ignoraba el booleano devuelto por PlantConfirm.
- Si las dependencias del nivel desaparecían entre ambas comprobaciones, PlantConfirm podía rechazar la instancia temporal y esta quedaba activa sin registrarse en el grid ni en PlantManager.
- El editor ahora exige que ambas operaciones tengan éxito y destruye la instancia temporal si la confirmación falla. El flujo usa SPcode 3, por lo que no interviene el reemplazo de Imitater que gestiona su propia instancia.


### Editor de mapas — no cerrar después de un guardado fallido

- CustomMapPanel.SaveCurrMap ahora devuelve un resultado explícito: false si faltan datos/servicios o falla la escritura administrada; true solo cuando el archivo se guardó.
- CreatePanel.CustomSaveClose comprueba ese resultado y mantiene abierto el editor si el guardado falla. Antes, el método solo registraba el error y el editor cerraba la partida de edición de todos modos, con riesgo de perder los cambios de mapa.
- Se añadieron comprobaciones de estado del editor y de referencias opcionales de nombre/descripción antes de cerrar.


### Reemplazo de plantas — limpieza ante rechazo

- SeedBank.ReplacePlant destruía la planta original antes de comprobar que tenía una cuadrícula y los servicios requeridos para confirmar el reemplazo.
- Si PlantConfirm rechazaba la instancia temporal, el objeto nuevo podía quedar activo sin registro. Ahora se validan las dependencias y currGrid antes de iniciar; si PlantConfirm devuelve false, se destruye la instancia temporal.
- Se mantiene el comportamiento de coste cero y el mismo SPcode de reemplazo.


## Auditoría general — cámara y transiciones entre mapas (2026-12-05)

### Hallazgo corregido: handles de coroutines quedaban obsoletos al interrumpir movimiento

- CameraControl.SetPosition, MoveForLVStart, MoveBackForLVStart y MoveTo detenían coroutines, pero no siempre limpiaban sus referencias. GoOtherYard podía creer que la cámara seguía moviéndose y rechazar cambios de mapa; ShakeCamera podía quedar bloqueada por un handle de shake ya detenido.
- Se añadió StopCameraMotion para detener y limpiar ambas referencias y reiniciar la velocidad acumulada de SmoothDamp antes de iniciar un nuevo movimiento o fijar posición.
- DoMove ahora limpia MoveCoroutine antes de invocar el callback, para que una acción que inicie otro movimiento no pierda el handle nuevo al volver de la callback.
- GoOtherYard valida mapa/lista/índice/entrada y trata Timetable, GobalEffManager y SkyManager como servicios opcionales; SetPosition, MoveForLVStart y ShakeCamera toleran MapManager ausente.


## Auditoría general — orden de reactivación del pooling (2026-12-05)

- PoolManager.GetObj activaba una instancia reciclada antes de separarla del bucket PoolObj. Los callbacks OnEnable podían ejecutarse mientras el objeto aún tenía como padre el contenedor oculto del pool.
- Ahora la instancia se separa primero y se activa después, de modo que OnEnable observa una jerarquía de gameplay neutral y no el bucket de almacenamiento.
- Se mantienen las claves por prefab, la deduplicación de retornos y la limpieza de objetos destruidos.


### PoolManager — retorno reentrante

- PushObj registraba el objeto en la lista del pool antes de ejecutar SetActive(false). OnDisable podía disparar código que solicitara otro objeto del mismo prefab y recuperar esa instancia antes de que el retorno terminara de reparentarla.
- Ahora elimina entradas destruidas, rechaza retornos duplicados, crea/resuelve el bucket, desactiva y reparenta el objeto, y solo entonces lo agrega al registro.
- Esto evita que GetObj observe una instancia a medio devolver durante callbacks de desactivación.


## Verificación estática de delimitadores — 2026-12-05

- Se recorrieron comentarios y literales de C# y se comprobaron los pares de llaves, paréntesis y corchetes en 26 archivos modificados durante esta ampliación: GameManager, AudioManager, CameraControl, AddUser, EditUser, ChooseSave, SetPanel, ConfirmPanel, LogPanel, EffectPanel, BigTitle, MapManager, SkyManager, LVManager, PlayerManager, CreatePanel, CustomMapPanel, CustomLevelPanel, SeedBank, PoolManager, Adventure, AlmanacScence y SaveOption.
- Los 26 archivos quedaron balanceados en esta comprobación léxica.
- Esta comprobación no es un parser ni un compilador C#: no valida tipos, overloads, referencias Unity, serialización, shaders, assets ni comportamiento runtime.


## Auditoría general — cinta transportadora y generación de cartas (2026-12-05)

### Hallazgo corregido: una reserva vacía podía bloquear el hilo principal

- BeltCardSpawner entraba en un while(true) sin yield si GeneralCardPool estaba vacío: la lista local no tenía elementos y el bucle externo se repetía indefinidamente en el mismo frame.
- Ahora la rutina termina con un aviso si no hay cartas para generar y verifica que LV/GeneralCardPool sigan disponibles durante la generación.
- StartMove detiene rutinas anteriores antes de iniciar una nueva, evitando spawners duplicados; StartMoveBack cancela rutinas incluso si LV ya no existe.
- Update limpia referencias Transform destruidas antes de mover cartas y tolera Belt ausente. AddCard/RemoveCard rechazan cartas nulas.
- No se cambió la frecuencia, el límite de diez cartas ni el contenido de la reserva.


## Auditoría general — pantalla de premio y contador FPS (2026-12-05)

- AwardScence conservaba ContinueEvent y permitía invocar la continuación más de una vez con clics repetidos. Ahora cada presentación reinicia el estado, y el primer clic válido consume la callback y bloquea nuevas pulsaciones hasta la siguiente presentación.
- FpsDisplay ahora evita dividir por Time.deltaTime cero, tolera la ausencia del componente Text y no muestra valores infinitos.
- No se modificó la navegación de premios ni el cálculo normal del promedio de FPS.


- La comprobación se amplió también a ConveyorBelt, AwardScence y FpsDisplay: los tres archivos quedaron balanceados. El total verificado en esta revisión pasa a 35 archivos únicos.


## Auditoría general — inicio, audio de efectos y efectos globales (2026-12-05)

- BootLoader ahora detecta que LoadSceneAsync no haya podido iniciar la primera escena, registra el nombre de escena y termina el loader en vez de permanecer como objeto persistente con progreso detenido.
- EFAudio ahora valida AudioSource/AudioClip, establece el volumen antes de PlayOneShot y hace Close idempotente. Si el prefab no contiene AudioSource, destruye esa instancia inválida en lugar de devolverla repetidamente al pool.
- GobalEffManager tolera listas/elementos de imagen ausentes, comprueba sus managers antes de recalcular efectos y no accede a NormalSprite cuando todavía no existe.
- AcvmentManager ahora rechaza valores de enum fuera del rango real antes de ampliar la lista de logros, evitando asignaciones desproporcionadas por un identificador inválido.


### Audio de efectos — liberación del límite si el prefab no puede inicializarse

- La primera protección de EFAudio descartaba el objeto sin AudioSource, pero AudioManager podía continuar registrando esa instancia y mantener incrementado el contador por nombre de clip.
- EFAudio.Init ahora devuelve bool. AudioManager solo registra/adjunta la instancia si la inicialización tuvo éxito; si falla, revierte el contador del clip y devuelve null.
- Así un prefab inválido no deja una referencia destruida en CurrEFAudios ni bloquea permanentemente el límite de cinco reproducciones simultáneas.


## Auditoría general — selección de cartas y efectos de interfaz (2026-12-05)

- UIPlantCardNC ahora comprueba que la lista de estados especiales del nivel exista antes de consultar FreeDay al restaurar el coste mostrado. Esto evita una excepción si se carga una definición de nivel antigua/incompleta sin esa lista.
- Revisión estática de PlantCard, UIPlantCardNC, UIPlantCardAnimation y SeedBank: los caminos principales de creación/limpieza de animaciones están asociados a ClearCardSlot y a la desactivación de objetos; no se alteraron sus reglas de selección/cooldown.


### Selección de cartas — limpieza al cambiar a un perfil con menos desbloqueos

- UIPlantCardNC.IsChoosed ignoraba cualquier cambio cuando isUnLock era false. Si una carta seleccionada pasaba a estar bloqueada al cambiar de perfil, ResetThis no podía limpiar su estado interno y la imagen podía conservar el sombreado de selección.
- Ahora el setter siempre normaliza el estado: una carta bloqueada nunca queda seleccionada y su color vuelve al estado neutro. Al desbloquearla se restaura el sprite y el color coherente con su selección actual.
- No se modifican los desbloqueos guardados ni la selección de cartas durante la partida.


### Inicio — errores de inicialización no deben dejar el loader esperando indefinidamente

- InitializeStartup ejecutaba FirstLoadLvSeries y LoadStatsAndAchievements sin capturar excepciones. Si una referencia de escena/serie o un modelo de estadísticas fallaba, la coroutine podía terminar antes de establecer IsStartupReady y BootLoader quedaba esperando para siempre.
- Ambas etapas ahora registran el error y permiten que la secuencia alcance IsStartupReady; si falla la carga de estadísticas, se crea un modelo vacío para mantener el estado consistente.
- BootLoader también espera hasta diez segundos por GameManager después de cargar la escena. Si no aparece, informa el error y deja de persistir en pantalla.
- No se ocultan errores: quedan registrados. La disponibilidad de series/estadísticas puede quedar limitada si falla su inicialización, pero la pantalla de carga no queda bloqueada sin diagnóstico.


## Auditoría general — diálogo de Crazy Dave (2026-12-05)

- CrazyDave.StoreOpneInit ahora reinicia IsSpeak al abrir la tienda. Antes, si la animación anterior no emitía SpeakOver antes de cerrar la tienda, el personaje podía quedar bloqueado sin volver a hablar al reabrirla.
- Los métodos de diálogo toleran Animator o AudioConf ausentes y centralizan la reproducción de clips. La ausencia de configuración ya no deja IsSpeak activado sin una animación que pueda terminar.


- BootLoader actualiza ahora el progreso con Time.unscaledDeltaTime y usa WaitForSecondsRealtime para el cierre. La pantalla de carga ya no depende de que el tiempo de juego esté avanzando.


- Se extendió la comprobación léxica a BootLoader, EFAudio, GobalEffManager, AcvmentManager, CrazyDave, UIPlantCardNC, ConveyorBelt, AwardScence y FpsDisplay. Los nueve también quedaron balanceados; el total de archivos únicos comprobados asciende a 35.

## Persistencia y perfiles — compatibilidad entre formatos antiguos y actuales (2026-12-09)

### Correcciones aplicadas

- Se detectó una incompatibilidad entre ChooseSave (buscaba Pinfo.smf) y GameManager (escribía Player.config). El selector ahora utiliza el lector centralizado de perfiles y reconoce ambos formatos.
- GameManager.TryReadUserProfile prueba el archivo canónico, su respaldo y los dos nombres heredados. Cuando recupera un respaldo o un formato antiguo, intenta migrarlo al archivo canónico mediante escritura temporal/atómica, sin borrar el original antiguo.
- La carga de estadísticas reconoce SAinfo.smf además de SAAInfo.config, y migra la información recuperada.
- La carga de progreso de niveles reconoce WsaveN.smf además de WsaveN.config, recupera .bak y migra el progreso normalizado al nombre actual.
- Los cargadores de mapas y niveles personalizados enumeran .smf heredados y .config actuales. Si existe el formato actual, tiene prioridad; si solo existe el antiguo, se importa al nuevo nombre sin eliminar el archivo original.
- GameManager.LoadSave rechaza directorios fuera de la carpeta administrada de perfiles.
- AddUser maneja errores de creación de carpetas, sanea el nombre del directorio y elimina una carpeta vacía si falla el primer guardado.
- La eliminación del perfil activo ahora se bloquea también en SaveOption.DeleteSave, no solo en la interfaz de confirmación.
- EditUser tolera referencias ausentes en la confirmación y en el flujo de edición.
- StatsManager reconstruye las filas de estadísticas si Unity destruye objetos UI asociados, evitando referencias Text obsoletas.

### Verificación realizada

- Revisión estática de los flujos de lectura/escritura, rutas canónicas y formatos heredados.
- Comprobación léxica de delimitadores en los seis archivos C# modificados en esta pasada: todos balanceados.
- No se ejecutaron pruebas de Unity ni compilación; la auditoría general sigue abierta y no se declara validación runtime.

- Se ajustó la prioridad de migración del contenido personalizado: un archivo .config solo desplaza al .smf si se pudo leer correctamente. Si el archivo actual está corrupto y el heredado sigue siendo válido, ahora se recupera el antiguo en lugar de ocultarlo.
- La validación de rutas de perfil también se aplica al método de borrado de SaveOption; además se protegió el cierre del diálogo de borrado ante un panel ausente.

- Los importadores de mapas/niveles personalizados también intentan recuperar archivos .config.bak. La copia actual válida tiene prioridad; si está dañada, se restaura desde respaldo y luego desde el formato .smf.
- Al borrar contenido personalizado, el servicio elimina el archivo actual, su respaldo y el archivo heredado equivalente; así una importación antigua no reaparece después de que el usuario lo haya borrado.
- Se endurecieron los paneles de niveles personalizados y sus opciones: creación de filas, selección, carga, confirmación de borrado y componentes UI ausentes ya no provocan desreferencias directas en los caminos revisados.
- AcvmentManager ahora persiste también los incrementos posteriores de logros repetibles y reconstruye su interfaz si Unity destruye una fila; StatsManager limita contadores a Int32 para evitar overflow.

- Se añadió recuperación de archivos de contenido personalizado .config.bak: el cargador prefiere el .config válido, luego recupera el respaldo y finalmente el .smf heredado. La eliminación explícita limpia también el respaldo y el archivo heredado para que no reaparezca tras reiniciar.
- CustomLevelPanel ahora valida sus dependencias de UI/editor, crea opciones con comprobación de prefab, limpia referencias nulas y evita fallos al cambiar tema o abrir el selector de mapas.
- CustomSaveOption valida datos y paneles antes de ejecutar acciones.
- CustomYard calcula el índice de cada baldosa usando el ancho real con el que se creó la cuadrícula, no un valor antiguo/inválido almacenado dentro del archivo. Las dimensiones y listas incompletas siguen degradando las celdas ausentes a césped.

## Editor de mapas personalizados y panel de creación (2026-12-09)

- CreatePanel ahora valida los servicios y componentes antes de abrir páginas de mapa/entidad, cambiar decoraciones o ajustar el clima. Los toggles de creación comprueban los managers y las imágenes disponibles; el envío de comandos de red solo se realiza si existe el servidor.
- Se añadió limpieza de selecciones de cuadrícula destruidas antes de modificar escaleras, lápidas, cráteres, plantas o limpiar selecciones, evitando referencias Unity obsoletas.
- Los controles de clima y tiempo toleran sliders, sprites y managers ausentes. Los controles de decoración resuelven el mapa personalizado activo mediante una validación común.
- CustomScence ahora tolera referencias ausentes a Plantern, Selector y paneles.
- Verificación estática adicional: los 13 archivos C# revisados en esta tanda quedaron con delimitadores balanceados. No se ejecutó Unity ni se compiló el proyecto.

## Mundo, portales y cortacéspedes (2026-12-09)

- Se encontró un bucle potencialmente infinito al crear portales: el código reintentaba elegir una cuadrícula distinta sin límite. Si había menos cuadrículas válidas que portales solicitados, la generación podía bloquearse. Ahora se seleccionan posiciones únicas sin reemplazo, se limita la cantidad a las cuadrículas disponibles y se registra el caso.
- El cambio periódico de portales también elegía posiciones con bucles de reintento; ahora calcula posiciones libres y omite el movimiento si no existe destino. Se validan paquetes de creación/reubicación, índices y destinos antes de acceder a listas.
- Portal valida Grid, Animator, SortingGroup, Collider2D, AudioConf y el portal destino antes de activar teletransporte.
- PoolCleaner ahora reinicia el parámetro de animación cuando la animación termina (normalizedTime >= 1), no en cada frame (la condición anterior >= 0 era siempre verdadera durante la reproducción). Se añadieron protecciones a Animator y audio.
- LawnMower valida la cuadrícula actual, la lista de zombis, el grid de destino y los componentes de animación/audio. Las transiciones al agua ya no dereferencian prefabs o managers ausentes y el audio de motor se cierra al destruir el cortacésped.
- MapManager ahora valida listas y entradas al crear mapas/portales/obstáculos y al consultar grids dispersos; WarmGrid y CoverGrid ya no acceden a celdas nulas.

- GetGridPointByMouse ahora exige que el puntero esté dentro de los límites de un mapa; GetGridByWorldPos continúa conservando su búsqueda de cuadrícula más cercana para los sistemas que la necesitan. Esto hace efectiva la cancelación de selección al soltar fuera del tablero.
- MapManager reconstruye sus registros si una lista pública llega nula tras una transición y GetCurrMap/GetNearestMap devuelven null de forma segura sin mapa registrado.

- MapBase.GetRandomLine ya no devuelve una fila prohibida tras agotar reintentos: devuelve -1 cuando todas las filas están excluidas. ZombieManager cancela la generación antes de instanciar el zombi si no existe una fila válida.
- MapBase.SynMap valida el paquete, su vector de códigos y la lista/índice del cortacésped; SkySunCondition tolera una lista de estados especiales ausente.
- GridSelector protege los callbacks del editor y componentes SpriteRenderer ausentes. MapBase reconstruye selectores destruidos en vez de mantener una lista no vacía de referencias muertas.
- MapCloud valida mapa, índice de sprite, SpriteRenderer y SkyManager, y elimina instancias que no pueden inicializarse.

## Efectos de terreno y obstáculos (2026-12-09)

- Puddle valida sus cuadrículas y renderer al inicializarse, ignora grids nulos al aplicar daño, y hace idempotente StartDisappear. Ahora detiene las rutinas de aparición/daño antes de desaparecer, evitando que el fade inicial vuelva a iniciar daño sobre un charco que ya se está retirando.
- Iceroad valida MapManager, mapa y nodos visuales, evita ejecutar dos coroutines de desaparición, y libera IceRoadNum una sola vez con límite inferior cero. ChangeLong ya no accede a una cuadrícula nula.
- Obstacle tolera un Collider2D ausente y se elimina del registro de MapManager cuando el objeto se destruye, incluso si la destrucción no pasó por DestroyThis.

## Clima, niebla y efectos de impacto (2026-12-09)

- Cloud ya no entra en un bucle infinito al elegir dos sprites si la lista tiene un solo elemento o sprites duplicados; valida renderer, animador y lista.
- FallHail marca la comprobación de paraguas como completada y, cuando el paraguas intercepta el granizo, devuelve el objeto al pool antes de aplicar daño al suelo. También valida grillas, prefabs de splash/partículas, managers y SpriteRenderer.
- Snow valida grid/renderers y dependencias de tiempo/red, detiene las coroutines cuando falta la configuración y limita el alpha para evitar valores fuera de rango.
- Lightning valida grid, mapa, luces, partículas, managers y listas de objetivos durante el efecto, y desactiva su luz al terminar.
- Fog valida sus prefabs/mapa/sprites, usa el número real de sprites en vez de asumir ocho, detiene coroutines de subniebla al reconstruirla y cancela movimientos opuestos antes de iniciar una nueva transición.

- Vase valida componentes, renderer, grid y managers antes de iniciar interacción/rotura; las recompensas y efectos de rotura no dereferencian servicios ausentes, y los paquetes de sincronización se validan antes de leer sus códigos.
- GraveStone comprueba partículas, SortingGroup, máscara y lista de sprites antes de crearse; ClientSynType rechaza índices inválidos.
- Ladder valida mapa y componentes del prefab antes de parentar y configurar sorting.
- Crater valida grid/renderer y comprueba que sigan vivos tras cada espera de la rutina de expiración.

- SkyManager limita lluvia/nieve/granizo a escalas 0–10 y viento a 0–5. SnowScale=0 ya no genera un objetivo negativo para ParticleSystem, que podía impedir que ChangeSnow alcanzara su condición de salida.
- Se corrigió un fallo funcional de iluminación: SnowScaleChange estaba ejecutando RainFade y no se llamaba desde SetSnowScale. Ahora usa SnowFade, se invoca al cambiar la nieve y conserva también el método sin parámetros para no romper posibles UnityEvents existentes. InitIntensity contempla nieve al restaurar la iluminación.

- Los fades de nieve y el oscurecimiento de jarrones limitan alpha a 0–1 y toleran la destrucción del renderer durante una coroutine.
- Lightning ahora comprueba que MapManager siga disponible después de la espera visual antes de consultar cuadrículas cercanas.
- Fog ignora entradas de subniebla destruidas al devolverlas a su posición normal.

- Grid.IsIce antes eliminaba plantas incompatibles cada vez que se asignaba false, incluso si la cuadrícula ya estaba descongelada. Ahora la eliminación solo ocurre en una transición real de hielo a no-hielo, evitando muertes colaterales al inicializar o actualizar una cuadrícula que nunca estuvo congelada.

- Se validan los códigos de sincronización de BackYard, FrontYard y Roof antes de leer el tercer entero del paquete de MapCloud; se comprueban también prefab, pool y lista de nubes. BackSwamp limita el número de soles visibles y tolera referencias de renderer ausentes.
- MapCloud limpia su referencia de mapa anterior al reutilizarse desde el pool, evitando que un paquete inválido herede una referencia válida de una instancia previa.

## SeedBank y animaciones de selección (2026-12-09)

- AddCard incrementaba ChoosedNum y bloqueaba la carta antes de comprobar que existiera un slot libre. Si no podía crear un slot, la cuenta quedaba desincronizada. Ahora el conteo y el bloqueo se aplican solo después de asignar una ranura, y las cartas bloqueadas se rechazan antes de ocuparla.
- AddCards ya no envía una selección con CardId -1 cuando no pudo asignar una ranura. SendSelect comprueba las conexiones y la identidad local antes de enviar.
- RainCardSpawner valida managers y la reserva de cartas después de cada espera; ya no dereferencia LV/LVManager/SkyManager destruidos mientras espera.
- ChooseCard y PlayClearChooseAnimation validan el resultado del pool antes de acceder al componente. ClearCardSlot destruye animaciones en orden inverso, porque DestroyThis las elimina de la lista mientras se recorre.
- UIPlantCardAnimation ahora detiene sus coroutines antes de volver al pool, elimina su referencia de SeedBank y limpia los objetos asociados. Evita que una animación cancelada al reiniciar el nivel vuelva a modificar una carta destruida o reutilizada.
- Los selectores de cartas toleran slots destruidos, y la carga de cartas guardadas utiliza los lookups validados de SeedBank.

## Economía del jugador (2026-12-09)

- PlayerManager.SunInfinite al desactivarse en un cliente utilizaba setters que ignoran escrituras locales, por lo que los cuatro fondos podían permanecer en 1.000.000 después de apagar el modo infinito. Ahora el cliente reinicia sus cuatro reservas internas y actualiza la interfaz del equipo local.
- ClientUpdateSunNum valida el paquete y limita los valores ordinarios recibidos a 0–10.000; el valor 1.000.000 queda reservado exclusivamente como señal del modo infinito.

## Temporizador de descanso y subniveles (2026-12-09)

- LVManager.LvTotalTime antes comprobaba el parámetro solicitado (value == 0) para avanzar al siguiente subnivel, incluso si StopSpawn impedía actualizar el contador real. Ahora la transición depende de lvTotalTime == 0 después de aplicar la pausa, por lo que congelar el spawn no adelanta accidentalmente el nivel.

- La comprobación léxica se amplió a 48 archivos C# modificados/revisados en la pasada actual; los 48 quedaron balanceados. Esta comprobación solo valida delimitadores, no sustituye compilación ni análisis semántico.
- EFAudio ahora destruye la instancia si el prefab existe pero PoolManager ya no está disponible, en vez de lanzar una segunda excepción durante la limpieza.

## Carga y definición de niveles (2026-12-09)

- Corregido un error de tipo en LV.ReadSubLv: la lista de respaldo de BigWaveNum era List<ZombieType>, aunque el campo es List<int>. Ahora el fallback tiene el tipo correcto.
- LoadLocalLevel ahora captura errores de los inicializadores invocados por reflexión, registra el nivel y la excepción, restablece los datos parciales y utiliza el nivel de respaldo predeterminado. Evita que un inicializador defectuoso deje la carga del nivel a medio camino.

- ConveyorBelt.BeltCardSpawner ahora termina al aparecer el jefe o desaparecer LV/LVManager/SeedBank. Antes reintentaba indefinidamente aunque la fase de generación ya hubiera terminado.

- Corregida la exclusividad de lluvia/nieve/granizo: al apagar una condición (escala 0) ya no se desactivan las otras. Solo se retiran los otros tipos cuando la nueva condición tiene escala positiva.
- GobalLight calcula el objetivo de iluminación a partir del clima que realmente permanece activo. Esto evita que apagar nieve o granizo restablezca la luz a un valor neutro mientras sigue lloviendo, y mantiene la fórmula de intensidad original de lluvia.

- SkyManager.PlayWeather rechaza entradas nulas; DirectSetTime y cambios de dirección/escala de viento toleran la transición de escena si ya no existen mapa, timetable o socket.
- WindScaleReSet ahora valida sus dependencias antes de actualizar mapas y volumen de viento.

- SkyManager elimina entradas nulas de la cola de clima antes de procesarlas, protege callbacks temporales ausentes y omite mapas destruidos durante los ticks de tiempo.
- TimeAdd termina de forma segura si el nivel o sus managers desaparecen durante una espera; la sincronización de tiempo ya no presupone que el socket siga conectado.

- Los setters de RainScale/SnowScale/HailScale y el cambio de trueno toleran que timetable o mapas ya estén desmontados, evitando una excepción secundaria al limpiar el clima durante un cambio de escena.

- Tras las últimas correcciones de clima, niveles y SeedBank, se volvió a comprobar el balance léxico de 30 archivos C# adicionales/actualizados: los 30 quedaron balanceados. No se ejecutó Unity ni compilador, así que no se declara éxito de build.

## PoolManager — retornos reentrantes (2026-12-09)

- PushObj podía recibir una segunda llamada para la misma instancia desde OnDisable mientras la primera llamada todavía la estaba desactivando y reparentando. Como el objeto aún no figuraba en la lista del pool, ambas llamadas podían insertarlo y provocar que GetObj entregara dos veces la misma instancia.
- Se agregó un conjunto de retornos pendientes por instancia. También se reconstruyen listas de pool nulas y se vuelve a crear el contenedor si ClearPool se ejecuta durante OnDisable.

- SetRainScale, SetSnowScale, SetHailScale e IsThunder ahora comprueban las referencias de GameManager/LVManager antes de acceder a su estado durante la limpieza de escena.

- Se repitió la verificación de delimitadores tras las correcciones del pool y clima: otros 30 archivos C# quedaron balanceados, sin errores léxicos detectados en esta pasada.

- LVManager.ClientShowBigWave ignora anuncios nulos antes de consultar WaveType, evitando una excepción ante un paquete incompleto.

- LawnMower.Launch ya no incrementa MowerStartNum al reproducir una activación sincronizada del servidor en clientes remotos; el contador local solo registra la acción iniciada en ese peer.

## Persistencia, tienda, audio, utilidades y contenido personalizado (2026-12-09, continuación)

### Perfiles y estadísticas

- Se corrigió el aislamiento de estadísticas entre perfiles: LoadStatsAndAchievements crea un contenedor nuevo antes de buscar archivos del perfil seleccionado, evitando que un usuario herede estadísticas/logros del anterior si no tiene archivo propio o está corrupto.
- LoadSaveInternal guarda el perfil saliente mientras lastSavePath todavía apunta a su carpeta original, antes de cambiar al siguiente usuario.
- Los contadores de logros repetibles se saturan en int.MaxValue y no pueden desbordarse a valores negativos.
- La validación de rutas gestionadas se aplica tanto a lectura/escritura como a borrado directo de perfiles.

### Tienda

- Se detectó que los desbloqueos de plantas llamaban a AddNewPlant, que guardaba el perfil antes de descontar el precio. La tienda ahora descuenta primero, de modo que la escritura inmediata del desbloqueo incluye también el pago.
- La transacción vuelve a validar saldo y disponibilidad después de abrir el diálogo, y rechaza valores GoodsType fuera del conjunto soportado.

### Audio

- Se corrigió la limpieza de fuentes secundarias tras cancelar un cross-fade de clima/viento; ya no queda la fuente antigua reproduciendo en segundo plano después de detener la capa.
- SetVolume limita los volúmenes a [0,1]. AudioFade usa MoveTowards y detiene la fuente al terminar, evitando overshoot y volúmenes negativos.
- FadeBg evita volúmenes negativos y StopBgAudio restaura el volumen de música antes de pausar si interrumpe una transición.

### Utilidades y editor de mapas

- MergeTex tenía los ejes y el índice de destino cruzados (fallaba en texturas no cuadradas) y los píxeles transparentes de capas superiores borraban las capas inferiores. Se corrigió el mapeo x/y, el escalado, el filtrado de texturas no legibles y la composición alpha por capas.
- RandomOne, Shuffle, MoveFirstToLast, conversiones de matrices, SplitByNumberOfLists y Remap ahora toleran entradas nulas/vacías y el caso de dominio de entrada degenerado.
- CustomTile normaliza valores TileType fuera de rango a Grass antes de modificar flags y sprites de la grilla.
- CustomYard.ChangeDecoration valida listas/renderers y no presupone que FenceShadowSprites tenga la misma longitud que FenceSprites.
- MapManager.CreateMap inicializa únicamente los mapas creados por esa llamada y calcula sus offsets a partir de los mapas ya registrados. Antes reejecutaba BaseInitMap sobre todos los mapas previos, duplicando coroutines y reinicializando su estado si se añadían mapas en más de una llamada.
- Los nombres por defecto de mapas/niveles personalizados también consideran archivos .smf y .config.bak, para no ocultar contenido heredado con un nuevo archivo de igual nombre.

### Almanaque

- AlmcPlantLoader destruye y limpia referencias de previews anteriores, evita recrear el mismo preview, y valida managers/componentes antes de crear previews de plantas o zombis. También tolera componentes de texto/mapa ausentes.

### Verificación

- Comprobación léxica de delimitadores en los archivos modificados de esta continuación: todos balanceados.
- Revisión estática de los caminos de guardado, carga, migración y callbacks; no se ejecutaron Unity, Play Mode ni compilación. No se declara validación de runtime/build.

## Mapas, editor por selección y almanaque (2026-12-09, continuación)

- MapManager.ResetScence recorre una copia de la lista de charcos antes de limpiar el registro, para que la limpieza no dependa de cambios de pertenencia hechos por los callbacks de ciclo de vida.
- GridSelector ahora cancela el rectángulo de selección si el botón/dedo se suelta sobre la interfaz; antes se conservaba LastSelector y el siguiente clic fuera de la UI podía completar una selección arrastrada antigua.
- CreatePanel también limpia el origen de arrastre al cerrar o cambiar páginas del editor.
- AlmanacScence valida el prefab y componente de cada slot, no indexa la ranura cero si no se pudo crear, comprueba las listas de páginas y limpia slots sobrantes al navegar.
- AlmanacCardSlot tolera datos nulos, perfiles sin lista de plantas desbloqueadas y referencias UI ausentes; el clic no presupone que el cargador o el audio estén disponibles.
- AlmcPlantLoader evita mantener previews destruidos, comprueba los managers y los objetos generados antes de inicializarlos y tolera campos visuales ausentes.
- La interacción inicial del almanaque ya no presupone que AudioManager, AudioConf, AlmanacScence o CameraControl estén activos.

### Verificación de esta tanda

- Comprobación estática de los cambios de selección, generación de mapas y previews.
- Sin Unity, Play Mode ni compilación; no se declara validación runtime/build.

- Se corrigió además la paginación del almanaque de zombis: NextPage utilizaba siempre las páginas de SeedChooser, incluso cuando se estaba mostrando ZombieChooser. Ahora conserva el tipo de página activa y consulta su paginación correspondiente.

- Se amplió la revisión del flujo de tienda: navegación de páginas vacía/fuera de rango, coroutines de diálogo que seguían activas al cerrar la tienda, botones que podían quedar deshabilitados al cancelar una espera y dependencias opcionales de audio/cámara/animator. La tienda ahora valida las páginas, detiene los diálogos al cerrar y restablece los botones; los controles de entrada toleran referencias ausentes.
- La creación de slots del almanaque ahora reconstruye una lista parcial o con referencias destruidas en vez de asumir que el primer intento produjo siempre los 48 slots.

- ChooseSave ahora destruye la instancia de opción de perfil si el prefab no tiene el componente esperado o si la inicialización falla, evitando objetos huérfanos fuera del registro de opciones.
- AddUser normaliza nombres de directorio para compatibilidad con Windows: evita nombres reservados de dispositivos y limita la longitud del segmento sin alterar el nombre visible del jugador.

## Tienda, configuración y máquina tragamonedas (2026-12-09)

- StoreScence valida la lista de páginas antes de navegar, no accede a una página fuera de rango, restaura botones si una coroutine de espera se cancela y detiene el diálogo de Crazy Dave al cerrar la tienda. Los controles Store/StoreButton validan sus dependencias opcionales.
- SetPanel protege las acciones de audio, resolución, estadísticas, chat rápido y toggles ante managers/controles ausentes. Se corrigió también que el botón de volver al menú se reactivara incondicionalmente después de ocultarlo para clientes multijugador.
- La máquina tragamonedas solo estaba bloqueada para clientes: el host todavía podía cobrar y generar recompensas localmente sin enviar el resultado ni los objetos a los demás peers. Ahora queda deshabilitada en cualquier sesión online hasta que el giro, el pago, el resultado aleatorio y las recompensas sean una transacción autoritativa sincronizada.
- SlotMachine.ClientSyn valida el paquete, el contador pendiente y el tipo de premio; además ahora entrega correctamente diamantes (antes rechazaba otherType == 2 y descontaba el contador de premio antes de salir).
- No se ejecutaron pruebas de red ni gameplay; estas correcciones siguen pendientes de validación runtime.

## Persistencia de estadísticas durante la sesión (2026-12-09)

### Hallazgo y corrección

- Se encontró que las estadísticas generales se incrementaban en memoria, pero GameManager solo guardaba el archivo de estadísticas/logros durante la inicialización y al desbloquear un logro. Por tanto, los contadores que no provocaban un logro podían perderse al cerrar la aplicación.
- Ahora GameManager guarda el perfil, las estadísticas/logros y la configuración al recibir OnApplicationPause(true) y OnApplicationQuit().
- Al cambiar de perfil, se guardan las estadísticas del perfil saliente antes de cambiar lastSavePath y cargar los datos del siguiente usuario.
- SaveUserInfo y SaveSAInfo ahora verifican que lastSavePath siga siendo un directorio de perfil administrado antes de escribir, evitando que una ruta vacía, desaparecida o externa se use como destino.

### Verificación

- Se revisaron los puntos de entrada de guardado, carga y cambio de perfil.
- Se comprobó el balance de delimitadores en los siete archivos de persistencia/UI modificados en esta pasada; todos quedaron balanceados.
- No se ejecutó compilación ni pruebas Unity/runtime. La validación estática no sustituye la prueba de cierre/reanudación en Windows, Android y otras plataformas objetivo.

## Economía visual: monedas y estadísticas de clic (2026-12-09)

- Se corrigió un reinicio accidental de StatsEnum.ClickMoney en Allcoin.DeadEffect: una moneda que expiraba sin ser recogida ponía a cero el contador acumulado de clics, aunque ese contador representa progreso histórico. El contador ahora solo aumenta al hacer clic y no se borra cuando desaparecen monedas no recogidas.
- Se endureció el ciclo de vida de Allcoin: valida collider/animator/renderers al inicializar, tolera la ausencia de UI/cámara/servicios opcionales, evita duplicar una moneda en PlayerManager.Coins y devuelve o destruye el objeto de forma segura cuando no existe el prefab del pool.
- La recolección por imán ahora no lanza una excepción si PlayerManager no está disponible.
- Coinbank ahora valida el hijo Cointext, protege las llamadas a su Text y evita que instancias duplicadas reemplacen el singleton activo.

Verificación estática: revisión del flujo de creación, caída, clic, atracción magnética, expiración y devolución al pool. No se ejecutó Unity ni pruebas de juego.

- En SceneInputCompat se actualizó la resolución de cámara: ahora detecta una nueva Camera.main después de cambiar de escena aunque la cámara anterior continúe activa, evitando que el raycast táctil/mouse quede asociado a una cámara obsoleta.
- La pasada final de monedas también cubrió la recolección magnética y los renderers destruidos: el premio no intenta acceder a PlayerManager inexistente y el desvanecimiento ignora renderers nulos antes de devolver el objeto al pool.

## Robustez de contenido personalizado y entrada en dispositivos móviles (2026-12-09)

- CreateNewCustomMap y CreateNewCustomLv ahora capturan fallos al crear las carpetas administradas; un disco sin permisos o una ruta inaccesible ya no propaga una excepción desde el botón de creación al flujo de UI.
- MyTool.IsPointerOverGameObject reutiliza PointerEventData y el buffer de RaycastResult en vez de crear ambos en cada llamada. Reduce asignaciones repetidas durante el uso de la entrada táctil/mouse, especialmente en interacciones frecuentes de escena.
- SceneInputCompat invalida la cámara cacheada mediante SceneManager.sceneLoaded, evitando buscar Camera.main cada frame y evitando mantener una cámara anterior después de una transición de escena.

## Transiciones visuales y callbacks de UI (2026-12-09)

- FadeEffPanel ahora mantiene una única transición activa. Un FadeIn/FadeOut/FadeOutIn nuevo cancela el anterior antes de iniciar; así se evita que varias rutinas compitan por el alpha o ejecuten callbacks de una transición que ya fue reemplazada.
- Al deshabilitar o destruir el panel se detiene y limpia la rutina activa, y el singleton se libera al destruirse.

## Editor de niveles personalizados — persistencia real de ajustes y mapas (2026-12-09)

### Hallazgo confirmado

- CustomLevelPanel modificaba los valores de nombre/descrición, tipo, temática y mapas en campos temporales, pero SaveCurrMap serializaba CurrLvSave sin copiar esos valores. Por ello, volver a abrir el nivel descartaba cambios de la sesión de edición.
- La selección de mapas personalizados solo existía en memoria (LvCustomMaps); CustomLevelSave no guardaba una referencia para reconstruirla.

### Correcciones aplicadas

- SaveCurrMap ahora copia los valores actuales de la UI al modelo antes de guardar.
- CustomLevelSave incorpora customMapFiles, una lista alineada con mapTypes que almacena solo nombres de archivo, no rutas absolutas.
- Al reabrir un nivel, CustomLevelPanel resuelve esos nombres contra los mapas que GameManager cargó desde la carpeta administrada. Las referencias ausentes o eliminadas se muestran como "sin mapa" en vez de apuntar a rutas arbitrarias.
- La selección de mapas ahora mantiene las listas de mapas y referencias alineadas, y evita insertar silenciosamente un mapa de la tercera ranura en la segunda cuando faltan ranuras previas.
- Los niveles nuevos inicializan la lista de referencias. Los saves antiguos sin customMapFiles siguen cargando; si contenían CustomYard sin una referencia persistida, no es posible reconstruir de forma inequívoca cuál mapa se había elegido.

### Verificación

- Revisión estática del modelo, carga, edición, serialización y reconstrucción de referencias.
- Delimitadores balanceados en CustomLevelSave.cs, CustomLevelPanel.cs y GameManager.cs.
- No se ejecutó compilación ni Unity; la serialización real de JsonUtility y el flujo de UI aún necesitan prueba en Editor.

- Se añadió una variante de LoadCustomMapFile(createDefault) y la restauración de referencias de niveles usa createDefault=false. Abrir un nivel que referencia mapas personalizados ya no crea un mapa predeterminado como efecto secundario de la búsqueda.

- Se corrigió la entrada al editor desde CustomLevelPanel: ahora usa la referencia de mapa personalizado guardada en la ranura seleccionada (o la primera referencia válida), asigna esa misma referencia a CustomMapPanel y ejecuta CustomMapEditInit con sus dimensiones/datos. Antes abría un CustomYard genérico y dependía de un CurrMapSave posiblemente obsoleto.
- Tanto CustomLevelPanel como CustomMapPanel limpian mapas de previsualización anteriores antes de crear el mapa único que el editor espera en mapList[0].

- Los paneles de mapas y niveles ahora se ocultan solo después de que el mapa del editor se haya creado e inicializado correctamente. Si falla la creación, el usuario conserva el panel desde el que puede reintentar o cancelar.

### Límite funcional pendiente detectado

- El inventario de referencias a CustomLevelSave muestra el flujo de lista/edición/serialización en GameManager, CustomLevelPanel y CustomSaveOption, pero no una ruta de ejecución desde LV/LevelSelector/LVManager. Por tanto, esta reparación preserva los ajustes y mapas elegidos en el editor, pero no afirma que los niveles personalizados ya puedan iniciarse como partidas. Integrar su ejecución requiere definir cómo se traducen tipo de nivel, oleadas, recursos, clima y mapas personalizados al modelo runtime LV; no se inventó un formato de oleadas ni se alteró el cargador de niveles estándar.

- Se completó la recuperación de respaldos heredados: los cargadores de mapas y niveles ahora enumeran .smf.bak, derivan el nombre canónico .config y restauran el respaldo válido. Se mantiene la prioridad .config → .config.bak → .smf → .smf.bak; los respaldos/formatos heredados solo se usan si no se cargó una versión canónica válida.
- La creación de contenido nuevo también evita reutilizar nombres que aún existan únicamente como .smf.bak.

## Limpieza de monedas al reiniciar el nivel (2026-12-09)

- La inspección del estado actual confirmó que ClearMoney ya usa una copia de la lista para evitar que Allcoin.Destroy modifique el índice recorrido. El hueco restante era que las entradas nulas/destruidas que no ejecutaran Destroy podían permanecer en la lista original.
- Se añadió Coins.Clear() después de procesar la instantánea para garantizar que el siguiente nivel no herede referencias obsoletas. La corrección conserva la devolución individual al pool de cada moneda activa.

- Verificación léxica posterior a las últimas reparaciones: delimitadores balanceados en 17 archivos C# implicados en perfiles, niveles/mapas personalizados, monedas, entrada, audio/efectos y UI. Esta comprobación no valida tipos, API de Unity, referencias serializadas ni compilación.

- LvItemManager.SynVase ahora termina el recorrido tras procesar el OnlineId coincidente. La sincronización puede destruir y retirar el jarrón de AllVase; continuar recorriendo la lista mutada no tenía sentido y podía saltar entradas o procesar IDs duplicados.

- CustomYard.CustomMapEditInit ahora rechaza dimensiones fuera del rango soportado por la UI (5–7 filas y 9–11 columnas) y valida que el prefab de CustomTile tenga el componente requerido. CustomLevelPanel normaliza dimensiones heredadas antes de abrir el editor. Esto evita que un save dañado provoque una cantidad arbitraria de instancias o un mapa parcial.
- Los paneles solo cierran tras comprobar que todas las celdas se inicializaron con CustomTile; si falta un tile o el prefab, limpian el mapa parcial y dejan el panel disponible.

## Economía, monedas, tienda, mapas e interfaz de inicio (2026-12-10)

### Correcciones aplicadas

- Allcoin: la recogida por imán ya no intenta escribir el saldo si PlayerManager desapareció durante la animación; la moneda termina su ciclo de destrucción/retorno sin lanzar NullReferenceException.
- Goldcoin y Silvercoin: los accesos a AudioConf y GameConf ahora toleran la ausencia de GameManager o de las configuraciones, evitando excepciones en inicialización/cambio de escena.
- Tienda: la estadística SpendMoney se guarda junto con el perfil al completar una compra; antes se persistía el saldo/perfil, pero no se forzaba el guardado del archivo de estadísticas.
- Options y Quit: se protegen referencias de SpriteRenderer, AudioManager, GameManager, AudioConf y ConfirmPanel.
- MapStoneBase: se protegen SelectMap, SpriteRenderer y configuración de audio en hover/selección/cambio de escena.
- MapManager: GetMinDisPlant(direction) ignora entradas Grid nulas; GetWaterGrid() tolera mapList nula; GetNoWaterGrid y GetHavePlantGrid verifican listas vacías antes de pedir un índice aleatorio.

### Revisión estática

- Se inspeccionaron los flujos de compra, wallet, recompensas, pool, audio, tienda, selección de mapas y editor de contenido personalizado.
- Se revisaron los recorridos de mapas y grids para detectar dereferencias de elementos nulos.
- Comprobación léxica de delimitadores en 15 archivos C# de esta tanda: todos balanceados.
- No se ejecutaron compilaciones ni pruebas Unity/Play Mode: la auditoría de los 469 scripts aún no está cerrada.

## Selector de niveles y recuperación de inicio de partida (2026-12-10)

### Correcciones aplicadas

- LevelDisPlay conserva el estado de bloqueo lógico del nivel, calculado a partir del resultado del nivel anterior. La selección ya no depende exclusivamente de que el objeto visual LockImg esté asignado: un prefab incompleto no permite saltarse el bloqueo.
- LevelDisPlay comprueba que la lista de miniaturas de minijuego exista antes de acceder a ella.
- LevelSelector no inicia partidas sin un ID válido ni una selección coherente; valida la instancia creada para los iconos de mapas y descarta entradas nulas de la lista de clima.
- LVManager.FailLevelStart ahora limpia el estado parcial de la partida cuando la inicialización falla después de haber empezado. La limpieza es idempotente para evitar repetir ResetScence cuando StartLv y StartGameRoutine reportan el mismo fallo.

### Verificación

- Revisión estática del flujo StartGame → WaitForBattleUI → StartLv → preparación de UI/cartas/cámara, y de los caminos de error.
- Comprobación léxica de delimitadores en los tres archivos C# modificados: todos balanceados.
- No se ejecutaron Unity, Play Mode ni compilación. Quedan por inspeccionar otros caminos de subnivel y el resto de los sistemas de gameplay.

- LevelDisPlay también limpia la miniatura de premio antes de reutilizar la tarjeta, evitando mostrar el premio del nivel anterior cuando el nuevo no tiene planta especial o falta SeedChooser.
- LVManager: si no puede inicializar un subnivel intermedio, sale de la partida de forma controlada en vez de dejar levelReady=false con el mundo activo; si falla el arranque inicial, restaura el menú mediante QuitBattleGame sin animación y limpia el mundo parcial.
- LvItemManager reinicia el contador total de cerebros de IZombie entre niveles; FlagMeter.IZUpdate admite el total cero, limpia el texto y restablece la barra sin dividir por cero.
- Comprobación léxica de delimitadores en los cinco archivos C# de esta ampliación: todos balanceados.

- LVManager.GameWin ahora tolera AwardScence ausente y la pérdida de GameManager/LV/MapStoneBase/LevelSelector durante la transición de premio; si no puede continuar la campaña, vuelve al menú en vez de dereferenciar una selección inexistente.
- LVManager.StartLv verifica después de crear/cargar el mundo que todos los mapas configurados se hayan instanciado y que no haya entradas nulas. Un prefab ausente o sin MapBase ya no deja iniciar silenciosamente una partida incompleta; activa la recuperación de fallo.

- SkyManager: la configuración de viento ya no dereferencia GameManager/socketServer ausentes al cambiar escala; la inicialización de partículas y audio ambiental tolera referencias opcionales nulas en vez de bloquear el arranque de escena.
- Comprobación léxica adicional de delimitadores en SkyManager, LVManager, FlagMeter y LvItemManager: todos balanceados.

- LawnMower: las transiciones de entrada/salida del agua cancelan su coroutine y liberan el indicador going si el Grid se destruye durante el movimiento, evitando dejar la segadora bloqueada en transición.
- PoolManager/PoolCleaner se revisaron estáticamente; no se cambió el contrato público del pool ni su ciclo de activación. Comprobación léxica en LawnMower, PoolManager, PoolCleaner y SkyManager: todos balanceados.

## UI general y paneles de diálogo (2026-12-10)

- UIManager.SetChooserType tolera que los botones de cambio de selector no estén asignados, sin dejar de mostrar/ocultar los selectores disponibles.
- ConfirmPanel.InitEvent tolera referencias de texto opcionales nulas y mantiene la acción de confirmación.
- LogPanel.DisplayLog tolera referencias opcionales de botón y texto nulas; la acción sigue siendo one-shot.
- OverPanel protege el Animator y LVManager durante eventos de animación.
- Se revisaron estáticamente SetPanel, BattlePlayerList y el ciclo de diálogo; no se modificó el contrato de selección de cartas ni el flujo de chat.
- Comprobación léxica de delimitadores en cinco archivos UI: todos balanceados.

- AudioManager: se admite una única fuente configurada para viento (windAudio2 si windAudio no existe); al cambiar de clip sin segunda fuente se actualiza el clip activo en vez de conservar sonido antiguo. El crossfade dual conserva su ruta original.
- Revisión estática adicional de CameraControl, InputCompat, SceneInputCompat y AudioManager; no se modificó la traducción general de eventos OnMouse porque no se encontró uso de OnMouseUpAsButton en el repositorio.
- Comprobación léxica en ocho archivos de audio, cámara, entrada y UI: todos balanceados.

- MapBase.DisplayGridSelector detecta overlays incompletos o vinculados a grids obsoletas, reconstruye el conjunto cuando cambian los datos del mapa y reposiciona los selectores con la posición actual de cada Grid. HideGridSelector tolera la lista no inicializada.
- Revisión estática de ciclo de vida de PlantBase, ZombieBase, Grid y MapBase; se conservaron los contratos de muerte/pooling y la sincronización ya auditada. MapBase quedó con delimitadores balanceados.

## Verificación estática global de los archivos C# del PR (2026-12-10)

- Se enumeraron los nombres de archivo del PR #1 y se inspeccionaron los 141 archivos C# modificados.
- Se ejecutó un escaneo léxico de llaves, paréntesis y corchetes que ignora comentarios y literales de texto; los 141 archivos quedaron balanceados, sin desajustes detectados.
- Esta verificación no sustituye el compilador de C# ni el importador de Unity; no detecta referencias a ensamblados, símbolos ausentes, errores de tipos ni problemas de escenas/prefabs.

- Almanac: las páginas de mapas, clima, comandos y otros contenidos ya no dereferencian textos, paneles o botones opcionales ausentes; el slot de carta tolera un SpriteRenderer no asignado durante Awake/Start.
- Revisión estática del cargador de previews de plantas/zombis y de la transición entre páginas. Los tres archivos de almanaque quedaron balanceados.

- Adventure: se protegieron renderer, UI, AudioConf, audio y callbacks de la animación de entrada; la falta del objeto decorativo AdventureHand ya no bloquea el inicio de aventura.
- Verificación léxica de delimitadores en Adventure y los dos scripts de almanaque: todos balanceados.

- StoreScence.DaveLoadInfo ahora invalida el handle de la coroutine de cierre de burbuja después de detenerla; antes el handle no nulo podía bloquear los siguientes diálogos breves de Crazy Dave.

## Controles del menú principal y selección de mapas (2026-12-10)

- Se protegieron los botones de logros, ayuda, personalización y regreso multijugador frente a referencias ausentes de GameManager, CameraControl, AudioManager, AudioConf, renderer y paneles.
- AdventureHand ahora valida Animator/Masks y limpia su singleton al destruirse.
- Los marcadores antiguos YardStone/SwampStone dejan de depender de EventSystem.current y de un SpriteRenderer no comprobado; su click sigue sin alterar la selección, que corresponde a SelectMap.
- StoreScence limpia el handle de cierre de burbuja después de cancelar su coroutine.
- Comprobación léxica en nueve archivos del menú: todos balanceados.

- AlmcPlantLoader: cambiar a una planta o zombi ahora elimina también el preview opuesto aunque el preview solicitado coincida con el anterior; pedir ambos tipos vacíos limpia el preview. Se invalidan las referencias, el tipo de zombi y el texto/arte anterior para evitar que la selección nueva conserve elementos obsoletos.
- BigTitle protege sus textos opcionales y limpia su singleton al destruirse. UIPlantCardNC y UIPlantCardAnimation fueron revisados estáticamente sin cambios adicionales.
- Comprobación léxica de delimitadores en cuatro archivos de almanaque/UI: todos balanceados.

- StartButton: el highlight opcional ya no provoca NullReferenceException si falta el hijo Light. Se eliminó el registro de diagnóstico excesivo por cada clic (más de veinte Debug.Log por inicio) y se conservó la validación de SeedBank, perfil, espectador, lista de jugadores, red y selectores; se mantiene el flujo host/cliente/offline.
- Comprobación léxica en StartButton y tres controles de menú: todos balanceados.

- LVManager: los callbacks diferidos de Game Over y GameWin toleran que GameManager/LV ya no existan cuando se pulsa la confirmación o se dispara la transición de premio; el flujo de retorno usa la limpieza existente.

- SkyManager: los setters de lluvia, nieve y granizo validan las partículas/audio requeridos antes de iniciar transiciones; las actualizaciones de luz, grids, plantas y envío de comandos de clima toleran referencias opcionales ausentes. No se altera el protocolo de WeatherChange.

- SceneInputCompat: al perder foco o entrar en pausa, libera el objeto que recibió el press y limpia el hover, evitando que OnMouseUp quede pendiente indefinidamente tras Alt+Tab, suspensión o cambio de aplicación. El archivo quedó balanceado.

- BootLoader: progressSpeed y finalDelay se normalizan para evitar un bucle de carga infinito por valores de Inspector inválidos; LoadSceneAsync ahora captura excepciones de escena vacía/no válida y continúa por la ruta de error existente. Archivo balanceado.

- GameManager.InitializeStartup ahora captura excepciones independientes al cargar settings, último perfil, descubrir perfiles y preparar estado vacío; un error de disco/ruta ya no deja IsStartupReady=false indefinidamente y bloquea BootLoader. El archivo quedó balanceado.

- MapManager.CreateMap captura fallos de Instantiate y BaseInitMap, elimina referencias de mapas que no pudieron inicializarse y permite que la validación de LVManager rechace un mundo incompleto antes de iniciar la partida. MapManager quedó balanceado.

- LVManager amplía la validación de mundo: cada mapa debe tener GridList no vacía y sin entradas nulas. Los prefabs incompletos ya no pueden marcar el arranque como exitoso aunque el GameObject MapBase exista.

## Editor de niveles personalizados — integridad de referencias de mapas (2026-12-10)

- Se encontró que CustomLevelPanel.EditBtnEvent podía sustituir silenciosamente una referencia de mapa personalizado ausente por el primer mapa personalizado disponible, incluso cuando el nivel tenía varios mapas. Eso podía abrir un mapa distinto del slot elegido y permitir sobrescribirlo desde el editor.
- Se eliminó esa sustitución ambigua. Ahora se abre únicamente el mapa asociado al slot elegido; para saves antiguos sin la lista de nombres de archivo se conserva una recuperación limitada cuando existe exactamente un mapa personalizado disponible. Si hay más de uno, se solicita volver a seleccionar el mapa en vez de adivinar.
- Revisión estática del guardado de customMapFiles, carga por nombre de archivo y flujo de selección de los tres slots. No se ejecutaron pruebas de editor Unity ni compilación.

- Revisión léxica posterior a los últimos cambios: MapManager, LVManager, GameManager y BootLoader balanceados. Sigue pendiente la validación del compilador y de los prefabs/escenas reales.

## Integridad entre mapas y niveles personalizados (2026-12-10)

- Se detectó que borrar un mapa personalizado podía dejar niveles guardados apuntando a un archivo inexistente mediante customMapFiles.
- GameManager ahora busca referencias explícitas en los niveles personalizados antes de borrar el mapa. Si encuentra una referencia, rechaza la operación y registra el nivel que lo utiliza.
- CustomMapPanel muestra un aviso en español indicando qué nivel debe actualizarse antes de eliminar el mapa.
- La comprobación usa el nombre de archivo persistido por el formato actual. Los saves heredados que no guardaban nombres de archivo siguen siendo ambiguos; no se bloquea indiscriminadamente el borrado de todos los mapas por esa razón.
- Verificación estática de las rutas de guardado, carga y borrado. No se ejecutó Unity ni compilación.

- La eliminación de mapas y niveles personalizados ahora captura el objeto exacto mostrado en el diálogo de confirmación. Si la selección cambia mientras el diálogo está abierto, no se elimina accidentalmente el elemento que quedó seleccionado después.
- El borrado de mapas también vuelve a comprobar referencias al confirmar; no depende solo de la comprobación previa al abrir el diálogo.

- LVManager: la fase posterior a la creación del mapa (reinicio de soles, mapa secundario, plantas iniciales y timetable) se ejecuta ahora bajo una frontera de excepción; si falla, la recuperación devuelve al menú en vez de dejar levelReady=false con una partida parcialmente iniciada.

- CustomLevelPanel.SaveCurrMap conserva ahora el nombre de archivo anterior cuando un slot sigue siendo CustomYard pero su mapa no pudo resolverse al cargar. Así, guardar el nivel durante una ausencia temporal o un fallo de lectura no borra la referencia persistida; al cambiar el tipo de mapa o seleccionar otro mapa, se actualiza normalmente.

## Configuración del juego, recursos y soporte de mods — 2026-12-10

### Configuración verificada

- Se comparó la clase GameConf (223 referencias serializadas) con Assets/Resources/GameConf.asset. Hay 217 referencias con fileID no nulo y seis campos vacíos: Hepatica, BossZombie, BloverZombie, CornpultZombie, CharredZombie1 y WaterFlower.
- Los seis campos vacíos no se completaron con prefabs parecidos por inferencia: Hepatica está excluida de la lista de plantas; BossZombie no existe en el enum ZombieType; BloverZombie y CornpultZombie no tienen prefabs propios y sus fábricas de spawn no los mapean; CharredZombie1 no está adjunto al prefab Zombie_charred (ese prefab usa CharredZombie); WaterFlower no tiene un consumidor confirmado en esta pasada. Requieren decidir si son contenido retirado, incompleto o reservado antes de asignar referencias.
- Se compararon los 174 campos AudioClip de AudioConf con AudioConf.asset: los 174 tienen referencias serializadas no nulas. Esto confirma asignación en YAML, no la resolución de todos los GUID ni la reproducción real.
- SwfSettings.asset tiene valores serializados dentro de los rangos declarados: atlas 2048, padding 1, PPU 100, mipmaps desactivados, potencia de dos/cuadrado activados, filtro bilinear y formato truecolor automático. SwfSettingsData.CheckEquals compara también AtlasTextureFormat.
- SetPanel/SettingSave mantienen ajustes globales (volumen, resolución, pantalla completa, VSync, límite FPS, lluvia/niebla y selector de cartas); las opciones de juego y chat rápido se guardan en Player.config por perfil.

### Configuración de mods — bloqueo de arquitectura

- El árbol de este repositorio no contiene carpeta de mods, cargador de mods, API de plugins, esquema de configuración de mod ni archivos de configuración por mod. Los assets GameConf/AudioConf/SwfSettings son ScriptableObjects internos del proyecto, no una configuración de mods externa.
- No se creó un archivo mod-config ficticio sin consumidor ni formato compatible. Para integrar valores en una configuración de mod real primero debe existir/identificarse el cargador o el contrato de configuración; mientras tanto, la auditoría cubre las configuraciones nativas que sí existen.

### Higiene de datos locales

- Se eliminó el path absoluto de una máquina Windows del archivo de preferencias de muestra saves/Setting.smf; los demás valores se conservaron.
- Se añadió /saves/ a .gitignore para que nuevas partidas y preferencias locales no se agreguen accidentalmente al repositorio. Los archivos saves/fdg ya versionados no se borraron ni se quitaron del historial en esta pasada.
- No se modificó main. Revisión estática solamente; sin Unity, compilación, Play Mode ni builds.

## UI de selección, economía y contenido personalizado — continuación (2026-12-10)

- ZombieChooser ahora tolera listas de páginas ausentes, IDs de carta no válidos, referencias de UI faltantes y dependencias de escena no disponibles; la coroutine de movimiento termina si no existe RectTransform. Se añadió guard al botón de preparación.
- SeedChooser resuelve dependencias desde los singletons del juego cuando no fueron asignadas en el Inspector, valida el perfil/label antes de enviar ready-state, evita acceder a listas de estados nulas y elimina trazas de depuración por cada pulsación. Se conservaron los textos originales del botón.
- Allcoin ya no responde a clics sobre UI ni inicia cobros sin PlayerManager. La animación de salto se cancela al recoger por clic o imán, y el timeout de desaparición se cancela al iniciar la recogida para evitar dos coroutines moviendo el mismo objeto.
- CustomMapPanel comprueba que GameManager exista antes de crear un mapa.
- Se encontró que GetCustomMapReference ignoraba los niveles heredados sin customMapFiles. Ahora un slot CustomYard sin nombre de archivo explícito bloquea conservadoramente el borrado de mapas hasta que el nivel se resuelva y guarde, evitando borrar un mapa posiblemente referenciado.
- El borrado de contenido personalizado elimina primero respaldos y copia heredada, y deja el archivo canónico para el final; si una operación falla, se conserva una copia primaria siempre que sea posible.
- SaveSetting ahora conserva valores previamente cargados cuando SkyManager, SeedBank, AudioManager o SetPanel no están vivos en la escena actual; solo sobrescribe cada preferencia cuando su manager está disponible. Esto evita que salir al menú restablezca lluvia/niebla, selector de cartas, volumen o ajustes de pantalla a valores por defecto.
- Verificación estática de delimitadores en los ocho archivos principales de esta pasada: balanceados. No se ejecutaron pruebas runtime ni compilación.


## Auditoría estructural global del proyecto — 2026-12-10

### Inventario del árbol Git

- Se recorrió el árbol completo de la rama (13.238 entradas; respuesta no truncada).
- Inventario confirmado: 469 scripts C#, 2 escenas, 250 prefabs, 155 Animator Controllers, 416 clips de animación, 2.536 assets `.asset`, 155 materiales, 58 shaders, 2.318 PNG y 174 OGG.
- No se encontraron archivos `.asmdef` ni rutas/archivos de pruebas en el árbol. Aunque el manifiesto incluye Unity Test Framework 1.1.33, no hay una suite de tests identificable en el repositorio.
- La versión del proyecto es Unity 2022.3.62f3. El manifiesto fija Input System 1.14.2, Netcode for GameObjects 1.12.2 y URP 14.0.12.

### Escenas y configuración del editor

- Se inspeccionaron las dos escenas incluidas en Build Settings: `Assets/Scenes/Boot.unity` y `Assets/Scenes/level0.unity`.
- Los GUID de ambas escenas coinciden con sus respectivos archivos `.meta` y están habilitadas en `EditorBuildSettings.asset`.
- Escaneo estructural de YAML: Boot contiene 50 bloques y level0 contiene 6.559 bloques. No se detectaron componentes con `m_Script` nulo, GUIDs externos completamente a cero, referencias `m_SourcePrefab` nulas ni referencias de componente con fileID cero.
- Se revisaron además GraphicsSettings, QualitySettings, TagManager, InputManager, TimeManager y Physics2DSettings. Los nombres de capas/tags y los ejes de entrada heredados se conservan; no se alteraron configuraciones sin una prueba de incompatibilidad.
- Los seis perfiles de calidad y sus referencias URP requieren todavía validación mediante importación del Editor; el análisis YAML no demuestra que Unity resuelva todos los GUID ni que los renderers funcionen en ejecución.

### Límites y siguiente fase

- Esta pasada cubre el árbol completo, las dos escenas y la configuración principal del proyecto, pero no equivale a inspeccionar semánticamente cada uno de los 250 prefabs, 2.536 assets, 155 controladores y 416 clips.
- El siguiente bloque de auditoría debe cruzar referencias GUID de prefabs/ScriptableObjects, revisar estados y transiciones de Animator, y recorrer los ciclos de vida de entidades/escenas aún no modificados.
- No se ejecutaron Unity Editor, compilación C#, importación, Play Mode, pruebas ni builds. No declarar el proyecto validado ni fusionar el PR.


### Revisión estructural de prefabs críticos — 2026-12-10

- Se inspeccionaron 15 prefabs representativos de mapas, tiles, selector de grid, zombis, sol, monedas, pool cleaner, portales, charcos, segadora y cartas.
- En los 15 archivos no se detectaron componentes MonoBehaviour con `m_Script` nulo, GUID externo completamente a cero ni `m_SourcePrefab` nulo.
- Se cruzaron los campos públicos serializables de `CustomYard` con su componente dentro de `CustomYard.prefab`: los 19 campos públicos declarados están presentes en el YAML del prefab. Esto confirma serialización de los campos, no que cada referencia apunte a un objeto funcional en runtime.
- La muestra no representa una validación de los 250 prefabs. Continúa pendiente el cruce completo de GUID y referencias de componentes para el conjunto total.


## Eliminación de perfiles — callback ligado a la selección confirmada (2026-12-10)

- Se encontró que `EditUser.OpenDelete` mostraba el nombre del perfil seleccionado, pero el callback ejecutaba después `DeleteConfirm()`, que volvía a leer la selección global. Si la selección cambiaba mientras el diálogo estaba abierto, podía eliminar un perfil distinto del que el usuario había confirmado.
- El callback ahora captura la instancia exacta de `SaveOption` y su nombre al abrir el diálogo; la eliminación recibe esa instancia y no consulta una selección global nueva.
- La ruta de eliminación ahora se detiene si el perfil capturado, sus datos/ruta o `GameManager` ya no están disponibles. La protección contra eliminar el perfil activo permanece obligatoria.
- Se conserva el método público sin argumentos como punto de entrada compatible con llamadas existentes; delega al método privado que recibe la selección.
- Verificación estática de presencia de captura, guardas y protección de perfil activo: registrada por el escaneo de fuente. No se ejecutaron Unity, compilación ni pruebas de UI; el cambio requiere prueba manual de cambiar la selección con el diálogo abierto.


## Visor de estadísticas — estadísticas persistidas que no aparecían (2026-12-10)

- Se detectó que `StatsEnum` y `GetStatsName` definían `CheatSquashNum`, `EatGraveNum` y `WakeUpNum`, pero la lista `StatsList` no las incluía. Los valores podían guardarse y mantenerse en el perfil sin aparecer nunca en el visor.
- Se añadieron las tres entradas a la lista de presentación, conservando los IDs/índices serializados existentes y el orden de los valores del enum.
- Verificación estática: las tres entradas están presentes en `StatsList`, el enum y `GetStatsName`; no se cambió el formato del guardado. No se ejecutó Unity ni una prueba visual del panel.

- Verificación adicional posterior a los cambios: los 19 valores de `StatsEnum` aparecen exactamente una vez en `StatsList`; no hay valores omitidos, duplicados ni extras. El escaneo léxico de llaves/paréntesis/corchetes de `EditUser.cs` y `StatsManager.cs` quedó balanceado.


## Persistencia de opciones de perfil fuera de escenas de juego — 2026-12-10

- Se encontró una pérdida de preferencias en `GameManager.SaveUserInfo`: el método vaciaba `MoreOptions` y escribía `false` cuando `SeedBank`, `PlayerManager`, `SkyManager` o `GobalLight` no estaban disponibles. Al guardar/cerrar desde una escena que no contiene esos managers, podía sobrescribir preferencias válidas del perfil con valores por defecto.
- Ahora la lista se normaliza a cinco entradas sin borrarse. Cada índice solo se actualiza cuando su manager está vivo; las opciones de managers ausentes y las entradas futuras adicionales se conservan.
- También se conserva `LastSelectedCard` cuando `SeedBank` no está cargado.
- Verificación estática: no hay `MoreOptions.Clear()` en `SaveUserInfo`, la lista se amplía hasta cinco elementos y los cinco índices solo se asignan bajo la presencia del manager correspondiente. No se ejecutó Unity ni una prueba de cierre/cambio de escena.


## Barrido completo de prefabs y Animator Controllers — 2026-12-10

### 250 prefabs
Se inspeccionaron los 250 archivos `.prefab` del árbol Git mediante sus blobs YAML. En el conjunto completo:
- No aparecen componentes con `m_Script: {fileID: 0}`.
- No aparecen GUID serializados completamente a cero.
- No aparecen `m_SourcePrefab` con `fileID: 0`.
- No se detectaron fileIDs de anclaje duplicados dentro de un prefab.
- La muestra incluye prefabs de escenas/tableros, UI/debug, plantas, zombis, proyectiles, efectos, cartas, monedas, recursos y portales.

Este barrido valida patrones estructurales obvios; todavía no demuestra que todos los GUID no nulos se resuelvan a assets existentes ni que cada referencia de componente apunte a un objeto válido.

### 155 Animator Controllers
Se inspeccionaron los 155 controladores. Se detectaron seis estados con `m_Motion` nulo, todos llamados `New State` y con una transición configurada:
- BackYardLeaf
- Cage_Controller
- FrontYardLeaf
- ScaredyShroom_Controller
- SlotMachine_Controller
- Squash_Controller

No se asignó un clip automáticamente: el nombre genérico y la presencia de transición no permiten inferir qué animación debería reproducir cada estado. Se dejan como candidatos para comparar con los controladores equivalentes y el código que modifica sus parámetros. No se encontraron decisiones seguras para corregirlos sin validación visual en Unity.

No se ejecutaron importación, compilación ni pruebas de Animator en runtime.


## Validación de rutas en progreso por nivel — 2026-12-10

- Se encontró que `LoadLvInfo` y `SaveLvInfo` usaban `lastSavePath` comprobando únicamente que no estuviera vacío. A diferencia de los guardados de perfil y estadísticas, esos dos métodos no volvían a validar que la ruta siguiera dentro del directorio administrado.
- Ambos métodos ahora requieren `IsValidProfileDirectory(lastSavePath)` antes de combinar rutas, leer archivos, migrar respaldos o escribir progreso.
- Se mantiene el formato de archivos `Wsave*.config` y la recuperación/migración existente.
- Verificación estática: ambos métodos contienen la guarda de ruta y ya no usan la comprobación débil de cadena vacía. No se ejecutó Unity ni pruebas de migración/runtime.


- La misma revisión de todas las combinaciones con `lastSavePath` encontró dos guardas débiles adicionales: `TryLoadLastSave` y `LoadStatsAndAchievements` solo comprobaban que la cadena no estuviera vacía. Ahora ambos exigen `IsValidProfileDirectory` antes de abrir el archivo del perfil. Verificación estática de las cuatro rutas de lectura/escritura (perfil principal, estadísticas y progreso de nivel): registrada; sin pruebas de ejecución.


## Confirmación de borrado de mapas personalizados — 2026-12-10

- Se encontró que el método público sin argumentos `CustomMapPanel.DeleteConfirm()` todavía eliminaba directamente `CurrMapSave`, aunque el flujo nuevo de confirmación ya capturaba el objeto exacto.
- Ese punto de entrada público puede permanecer referenciado por eventos serializados de Unity. Ahora redirige a `DeleteBtnEvent()` para volver a solicitar confirmación, en lugar de borrar directamente el mapa actualmente seleccionado.
- El callback de confirmación sigue usando el objeto capturado al abrir el diálogo y la eliminación final conserva las comprobaciones de referencias desde niveles.
- Verificación estática: el método público solicita confirmación, el callback usa el objetivo capturado y el borrado final recibe el objetivo como parámetro. No se ejecutó la escena ni se inspeccionaron los listeners serializados en runtime.


- La misma protección se aplicó a `EditUser.DeleteConfirm()`: el método público sin argumentos ahora vuelve a abrir la confirmación en vez de borrar el perfil seleccionado directamente. El callback interno conserva el `SaveOption` capturado y ejecuta la eliminación solo después de la confirmación. Comprobación estática de ambos caminos completada; pendiente validar listeners UnityEvent y el diálogo en Play Mode.


### Comprobación léxica tras las últimas correcciones — 2026-12-10
- `GameManager.cs`, `EditUser.cs`, `StatsManager.cs` y `CustomMapPanel.cs` se volvieron a escanear después de los cambios: llaves, paréntesis y corchetes balanceados; sin cadenas ni comentarios de bloque sin cerrar.
- Esta comprobación no sustituye el compilador C# de Unity ni valida símbolos, tipos, referencias o API disponibles en el perfil .NET del proyecto.


### Contexto de los seis estados Animator sin Motion
Se cruzaron los estados candidatos con sus scripts controladores antes de decidir si corregirlos:
- `Cage_Controller`: el estado base vacío funciona como estado estático; `Cage.cs` reproduce explícitamente `CageSplit` al recibir el impacto.
- `SlotMachine_Controller`: `SlotMachine.cs` reproduce explícitamente `down`, `up` y vuelve a `New State` al finalizar el giro; el estado sin clip es el reposo esperado.
- `BackYardLeaf` y `FrontYardLeaf`: sus scripts actualizan el parámetro entero `Change`; el estado vacío es el punto de partida y las transiciones dependen de ese parámetro. No se alteró el comportamiento de viento sin una prueba de Animator.
- `ScaredyShroom_Controller` y `Squash_Controller`: el estado vacío pertenece a la capa secundaria `Eye Layer`; sus scripts no muestran una llamada directa que justifique asignarle un clip.
- Resultado: no se aplicaron asignaciones especulativas de clips. Quedan documentados para una comprobación visual en Editor, especialmente las transiciones de hojas con `m_HasExitTime`.


## Corrección crítica: modelos usados por JsonUtility sin [Serializable] — 2026-12-10

- La inspección de los modelos de guardado encontró cinco clases raíz sin el atributo requerido por el serializador estándar de Unity: `UserSave`, `StatsAndAcvSave`, `SettingSave`, `CustomLevelSave` y `LvSeries`.
- Se añadió `[Serializable]` y el namespace `System` cuando faltaba. No se renombraron campos, no se modificaron tipos ni se cambió el esquema JSON, por lo que los nombres de propiedades de archivos anteriores se mantienen.
- Se comprobó también el conjunto completo de nueve modelos en `Assets/Scripts/04_Save/Models`: ahora todos declaran `[Serializable]`. Los tipos anidados usados por los cinco modelos son listas de enums, strings, enteros o `LvSave` (también serializable).
- Los puntos de serialización/deserialización revisados en `GameManager` incluyen perfil, estadísticas/logros, ajustes, progreso de series y niveles/mapas personalizados.
- Importante: esta corrección está respaldada por las reglas documentadas de Unity `JsonUtility`, pero aún requiere una prueba real de ida y vuelta con datos antiguos/nuevos en Unity 2022.3.62f3. No se ha ejecutado compilación ni Play Mode.


- Verificación posterior de los nueve modelos de `04_Save/Models`: todos tienen `[Serializable]`; los cinco modelos modificados y los cuatro que ya lo tenían pasan el escaneo léxico de delimitadores y cadenas. Los campos y sus nombres permanecen intactos.


### Recuperación ante perfiles vacíos o JSON válido pero incompleto
- Tras añadir `[Serializable]`, se reforzó la lectura: `TryReadUserProfile` ya no acepta un objeto JSON vacío como perfil válido. Si falta `playerName`, registra el candidato y continúa con el respaldo o archivo legacy, evitando que un archivo canónico incompleto tape una copia recuperable.
- `SaveUserProfile` y `LoadSave` también rechazan perfiles sin nombre. El flujo de alta ya normaliza y exige un nombre no vacío.
- Verificación estática: las tres rutas rechazan perfiles sin nombre y la lectura sigue iterando candidatos alternativos. Pendiente probar con un perfil canónico corrupto y un `.bak` válido en Unity.


## Recuperación de mapas y niveles personalizados con JSON vacío — 2026-12-10

- Se encontró que `JsonUtility` puede devolver una instancia no nula para un objeto JSON vacío. En los cargadores de mapas/niveles, eso podía hacer que un archivo canónico incompleto se considerara válido y ocultara un respaldo `.bak` recuperable.
- Los mapas con dimensiones no positivas ahora se omiten antes de marcar su ruta como recuperada; si el nombre falta pero las dimensiones son válidas, se deriva del nombre del archivo.
- Los niveles que carecen tanto de nombre como de tipos de mapa se omiten para permitir que se intente el respaldo/legacy; si solo falta el nombre, se usa el nombre del archivo.
- Verificación estática: ambas validaciones ocurren antes de añadir la ruta a `loadedCanonicalPaths`, de modo que el siguiente candidato sigue disponible. No se ejecutaron pruebas de recuperación con archivos reales en Unity.


### Revisión de UnityEvents serializados de eliminación
- Se inspeccionó `Assets/Scenes/level0.unity`: el botón activo de eliminación de perfil está enlazado a `EditUser.OpenDelete`, y el callback de confirmación actual captura el `SaveOption` concreto.
- La escena conserva un panel antiguo `ConfirmDelete` con `m_IsActive: 0` y un botón serializado a `EditUser.DeleteConfirm`; el flujo actual no activa ese panel. El método público se mantiene como entrada segura que vuelve a pedir confirmación, evitando una eliminación directa si un listener legado se ejecutara.
- `DeleteCancel` también pertenece a ese panel inactivo. No se modificaron los listeners YAML de la escena para evitar cambios innecesarios en UI serializada.


### Compatibilidad tras activar la serialización de los modelos
- Se cubrieron los casos en que una versión anterior pudo dejar JSON vacío/incompleto: `LoadSetting` distingue un campo de volumen ausente de un volumen cero intencional y usa 1.0 solo cuando falta la propiedad.
- `LoadStatsAndAchievements` y `LoadLvInfo` ahora omiten candidatos vacíos y siguen intentando .bak/legacy, en lugar de aceptar una instancia vacía y tapar un respaldo con datos.
- Junto con las validaciones ya añadidas para perfiles, mapas y niveles personalizados, se evita aceptar objetos JSON vacíos como guardados válidos.
- Verificación estática de las siete guardas/defaults: todas presentes; escaneo léxico de `GameManager.cs` sin delimitadores o cadenas sin cerrar. Sigue pendiente una prueba de recuperación con copias de respaldo reales y round-trip de JsonUtility en Unity.


- `LoadSetting` también recupera desde el respaldo `Setting.smf.bak` (nombre derivado de `FixedInfo.SettingInfoName`) si el archivo principal es inválido o un JSON vacío. No reescribe el respaldo durante la recuperación; conserva volúmenes en cero cuando están presentes explícitamente y solo usa 1.0 cuando falta la propiedad.


- Escaneo estático posterior a la ampliación de recuperación: `GameManager.cs` y los nueve modelos de guardado quedaron con delimitadores y cadenas balanceados; los nueve modelos declaran `[Serializable]`. Este resultado no reemplaza la compilación.


- Verificación de estadísticas refinada: los 19 valores de `StatsEnum` son consecutivos (0–18) y `StatsList` contiene exactamente los mismos 19 elementos en el mismo orden, sin huecos ni duplicados. La capacidad de `OtherStats` calculada con `Enum.GetValues` coincide con esos índices.


- Comparación de los cinco modelos modificados contra el estado previo de esta rama (`7a81cda`): todos los campos públicos, nombres, tipos y valores iniciales permanecen idénticos. El cambio de serialización solo añade `[Serializable]` y `using System`; no altera el esquema JSON existente.


## Inventario de clips y metadatos de assets — 2026-12-10
- Los 416 archivos `.anim` tienen contenido no vacío; el más pequeño ocupa 1.293 bytes. Se encontraron seis pares con contenido binario/textual idéntico (12 archivos en total), sin modificar porque pueden ser duplicados intencionales usados por objetos distintos.
- Los 6.593 archivos `.meta` tienen 6.593 blobs distintos: no se detectaron archivos meta completamente idénticos. Esto no sustituye la validación exhaustiva de GUID únicos, ya que dos archivos meta podrían compartir GUID y diferir en otros campos.
- El cruce completo de GUID de cada referencia externa sigue pendiente de una herramienta de importación de Unity o un índice de GUID generado sobre todo el árbol.


## Corrección de variantes de zombis no conectadas al spawner — 2026-12-10

- El cruce entre `ZombieType`, `GetZombiePrefab`, `GetZombieComponentType` y `GetSummonZombie` encontró tres variantes que existían en el enum y tenían nombres, pero no tenían prefab/componente/initialización:
  - `FlagConeZombie`: ahora usa el prefab `GameConf.Zombie`, componente `Zombie` y `NormalZombieType.FlagCone`.
  - `FlagStoolZombie`: ahora usa `GameConf.SwampZombie`, componente `SwampZombie` y `SwampZombieType.FlagStool`.
  - `FlagBucketSwampZombie`: ahora usa `GameConf.SwampZombie`, componente `SwampZombie` y `SwampZombieType.FlagBucket`.
- `FlagBucketSwampZombie` aparece 12 veces en los datos de niveles de `LV.cs`; antes su spawn fallaba porque el tipo no tenía ruta de creación. Ahora las tres rutas (prefab, componente e inicialización de variante) están presentes.
- No se añadieron asignaciones especulativas para `BloverZombie`/`CornpultZombie`: sus campos correspondientes están nulos en `GameConf.asset` y `CornpultZombie` es un MonoBehaviour vacío, no un `ZombieBase`. `DiscoZombie`/`BackupZombie` tampoco tienen campos de prefab/clases específicas en el proyecto; quedan como tipos incompletos para revisión.
- Verificación estática: las nueve comprobaciones de mapping/initialization, el enum `SwampZombieType` y las 12 referencias de nivel pasaron. Pendiente probar los spawns reales en Play Mode.


## Follow-up audit — Jackson/Dancer transform preservation (2026-12-11)

- Found the same two-component `Vector3` transform regression previously corrected in `PlantBase`: `JacksonZombie` and `DancerZombie` flipped animator child scale and local position while implicitly resetting their Z components to zero.
- Updated both turn directions to preserve the existing `localScale.z` and `localPosition.z` values. This keeps the horizontal flip behavior while avoiding accidental depth collapse or transform-offset loss.
- Confirmed both prefabs are assigned in `GameConf.asset` and both scripts are the components used by those special zombie types.
- Static source re-fetch and exact replacement checks only. No Unity import, compilation, Play Mode, network session, or build was run.


## Follow-up audit — remaining zombie facing transforms (2026-12-11)

- Extended the transform audit across the special-zombie scripts and found two additional horizontal-facing paths that reset Z scale: `ZombieBase` root facing changes and `FumeShroomZombie` projectile orientation changes.
- Updated those assignments to preserve the current Z scale while changing only the X sign/absolute value. The existing 2D orientation behavior is unchanged.
- Re-fetched the modified sources and confirmed the exact assignments are present. A broader scan also found two-component position/scale assignments in animation/offset code (including Pogo, Bungee and Bobsled); these were not changed because their intended local-plane values need prefab-level verification first.
- Static source review only. No Unity import, C# or shader compilation, Play Mode, network session, or build was run.


## Follow-up audit — Bungee heavy variant scale (2026-12-11)

- Found that `BungiZombie` explicitly sets the normal animator scale to `Vector3.one` but set the heavy variant to a two-component `Vector3(1.2f, 1.2f)`, which implicitly sets Z scale to zero.
- Changed the heavy variant to `Vector3(1.2f, 1.2f, 1f)`. Its intended 20% X/Y enlargement is retained and the depth scale now matches the normal variant.
- Static source check only; no Unity compilation or runtime test was run.



## Revisión de variantes incompletas de zombis — 2026-12-11

- Se volvió a cruzar `ZombieType` con las tres rutas centrales de `ZombieManager`: selección de prefab, selección de componente e inicialización mediante `GetSummonZombie`.
- `BloverZombie`: el enum, el nombre y el coste existen; también existe `BloverZombie.cs`, derivado de `PlantZombie`, cuya propiedad `Prefab` lee `GameConf.BloverZombie`. Sin embargo, el campo está serializado como nulo en `GameConf.asset` y el tipo no tiene caso en las tres rutas del manager. Por tanto, no es suficiente asignarle el prefab de la planta Blover: no se encontró evidencia de un prefab de zombi Blover ni de una ruta completa de inicialización.
- `CornpultZombie`: el enum, nombre y coste existen, pero `CornpultZombie.cs` solo declara una clase vacía derivada de `MonoBehaviour`; el campo `GameConf.CornpultZombie` está nulo y el tipo tampoco tiene mapeo de prefab/componente/inicialización. El prefab `Cornpult.prefab` corresponde a la planta, no demuestra que exista una variante zombi.
- `DiscoZombie` y `BackupZombie`: se confirmaron en el enum, en los textos de nombre y en el cálculo de coste, pero no tienen casos de prefab, componente ni inicialización. Los tipos `JacksonZombie` y `DancerZombie` sí tienen rutas independientes, pero no se debe reinterpretar automáticamente los dos valores restantes como alias sin revisar datos de niveles/compatibilidad.
- `GetSummonZombie` ya rechaza explícitamente cualquier tipo sin prefab o componente y registra un error, por lo que estas entradas no se convierten silenciosamente en un zombi genérico. No se eliminaron valores del enum ni se asignaron prefabs arbitrarios: ambos cambios podrían romper datos serializados o crear entidades incompatibles.
- Resultado: cuatro tipos quedan documentados como variantes incompletas/no conectadas al spawner. La corrección requiere decidir si son contenido legado que debe conservarse como no soportado o variantes que necesitan nuevos prefabs y lógica; no hay evidencia suficiente para implementar una de esas dos opciones de forma segura.
- Verificación estática: se inspeccionaron el enum, las tres rutas del manager, los nombres/costes, las clases de Blover/Cornpult y los campos serializados de `GameConf.asset`. Sin Unity, compilación, Play Mode ni pruebas de niveles.



## Verificación de transforms 2D en Pogo, Digger y Bobsled — 2026-12-11

- Se compararon las asignaciones de dos componentes en `PogoZombie.cs`, `DiggerZombie.cs` y `BobsledZombie.cs` con los transforms serializados de sus prefabs reales, identificados por los GUID de `GameConf.asset`.
- `Zombie_pogo.prefab`: el transform raíz y el hijo `Animation` tienen Z=0 y escala Z=1. Las asignaciones de `PogoZombie` que reposicionan `anim` a (-6, 4) y (-6.3, y) mantienen el plano Z=0 que ya define el prefab. No se modificaron.
- `Zombie_digger.prefab`: el hijo `Animation` parte de Z=0 y escala Z=1. La inicialización y la salida de tierra cambian X/Y, y el código vuelve a fijar Y=1.55; el prefab confirma que el plano local esperado es Z=0. No se modificaron.
- `Zombie_bobsled.prefab`: raíz y jerarquía visual inspeccionada con transforms locales Z=0 y escala Z=1. El trineo se coloca con offset 2D y los pasajeros se mueven en coordenadas 2D; no se encontró un offset Z serializado que esas operaciones deban conservar. No se modificaron.
- Resultado: las asignaciones 2D revisadas en estos tres scripts son coherentes con sus prefabs y no se clasifican como regresiones. Se evita introducir cambios de Z innecesarios.
- Verificación estática de YAML y código solamente. No se abrió Unity ni se ejecutaron compilación, Play Mode o pruebas de animación.



## Auditoría ampliada de prefabs, mapeos y ciclo de vida — 2026-12-11

### Prefabs de zombis y referencias locales

- El árbol completo del commit de la rama contiene 54 prefabs bajo `Assets/GameObject` con nombres relacionados con zombis (incluye los prefabs auxiliares de cenizas, salida de tierra, cerebro y trineo).
- Se inspeccionaron los 54 YAML de prefab. Para cada archivo se compararon los `fileID` locales no nulos usados como referencias con los identificadores de objeto declarados en el propio YAML.
- Resultado: 54/54 prefabs sin referencias locales rotas detectadas. Esto comprueba integridad de referencias internas; no sustituye una validación de importación de Unity ni confirma que los assets externos referenciados existan o se importen correctamente.
- Se cruzaron además los 21 prefabs de zombis-planta con el campo heredado `PlantHeadAnimator`: los 21 tienen un `fileID` local no nulo asignado. Los campos de listas de brazos/algas vacíos en las variantes que no los usan son listas serializadas vacías, no referencias locales rotas.

### Cobertura de ZombieType y GameConf

- Se volvió a comparar el enum completo (91 miembros, incluido el sentinel `Nope`) con las tres rutas de `ZombieManager`: `GetZombiePrefab`, `GetZombieComponentType` y el switch de `GetSummonZombie`.
- Las tres rutas contienen 86 mapeos y coinciden: los únicos cuatro valores no conectados son `DiscoZombie`, `BackupZombie`, `BloverZombie` y `CornpultZombie`. No se trata de un parser parcial: se extrajeron las expresiones switch y los casos de inicialización de la versión exacta de la rama.
- Los 86 mapeos existentes apuntan a campos de prefab no nulos en `GameConf.asset`; no se encontró un tipo actualmente mapeado cuyo campo de prefab esté vacío.
- Los seis campos de GameConf serializados como nulos son `Hepatica`, `BossZombie`, `BloverZombie`, `CornpultZombie`, `CharredZombie1` y `WaterFlower`. Los dos últimos tipos de zombi del enum que faltan en el spawner siguen siendo Blover/Cornpult; `Hepatica` se excluye expresamente de la lista aleatoria de plantas, y los demás campos no tienen un tipo equivalente en el enum de zombis actual. No se rellenó ninguno con un prefab arbitrario.
- Se confirmó que `CharredZombie1` es un componente legado cuyo propio callback intenta devolver el objeto a `GameConf.CharredZombie1`; el campo es nulo y no aparece un prefab correspondiente en el inventario de prefabs de zombis. Se mantiene como pendiente de determinar si el efecto antiguo debe restaurarse o retirarse, no se altera su comportamiento sin localizar su flujo de creación.

### Ciclo de vida y red

- Se revisaron `PoolManager.GetObj/PushObj/ClearPool`, la inicialización `ZombieBase.Init`, la muerte/devolución al pool y la sincronización de estado por `OnlineId`.
- `ZombieBase.Init` reinicializa el tamaño corporal mediante `BodyScale = 1f` (aplicando después el modificador de zombi pequeño), limpia estados de daño/armadura y restaura posición/animación base. `PushObj` evita reentradas durante `OnDisable` y `GetObj` separa el objeto del contenedor antes de activarlo.
- El flujo de colocación de zombis en el host comprueba jugador/carta seleccionada, cooldown, coordenadas finitas, grid y restricciones de equipo PvP antes de confirmar el spawn. La creación se transmite a clientes mediante `ZombieSpawn`, que se resuelve en `ZombieManager.UpdateZombie`.
- En esta pasada no se encontró un defecto de ciclo de vida o sincronización que justifique un cambio de código seguro solo con inspección estática. Se deja constancia para no presentar una hipótesis como fallo confirmado.

### Alcance de validación

- Solo inspección estática de C#, YAML de prefabs, enum y asset de configuración. No se ejecutó Unity, importación, compilación, Play Mode, pruebas de red ni pruebas de guardado.



## Auditoría de plantas y reinicio de estados al reutilizar objetos — 2026-12-11

### Cobertura de PlantType y GameConf

- El enum contiene 63 miembros, incluido `Nope`. `PlantManager.GetPlantByType` contiene 62 mapeos, sin tipos reales del enum omitidos.
- `Hepatica` es el único mapeo cuyo campo de prefab en `GameConf.asset` es nulo. `InitializePlantTypes` lo excluye expresamente de `AllType`; `MoonTombStone` también se excluye porque pertenece a la lista de plantas-zombi. Tras excluir `Nope`, `Hepatica` y `MoonTombStone`, quedan 60 tipos en el conjunto aleatorio y todos sus campos mapeados están asignados.
- No se cambió el campo de Hepatica ni se asignó un prefab de otra planta: el tipo tiene clase, pero no un prefab configurado y no es elegible para la selección aleatoria actual.

### Defecto confirmado: estados de mantequilla y mareo persistían en plantas del pool

- `PlantBase.Butter` activa `isButter`, muestra el overlay y programa `UnButter`; `PlantBase.Dizzy` activa `isDizzy`, incrementa `dizzyTime`, muestra `DizzyObject` y programa `DeDizzy`.
- Si la planta muere antes de terminar esos efectos, `WaitDead` ejecuta `StopAllCoroutines` antes de devolver el objeto al pool. Eso cancela los temporizadores sin garantizar que se ejecuten `UnButter` o `UnDizzy`.
- El antiguo `InitForAll` restablecía el hielo, hipnosis y escala, pero no restablecía `isButter`, `isDizzy`, `dizzyTime`, las referencias a las corrutinas ni los objetos visuales de mantequilla/mareo. El análisis de los 68 scripts de plantas no encontró overrides de `OnInitForAll` que corrigieran estos estados de forma general.
- Corrección aplicada en `PlantBase.InitForAll`: restablecer ambos flags, el temporizador de mareo y las referencias a corrutinas; desactivar el overlay de mantequilla y el objeto visual de mareo. El reset ocurre en el punto común utilizado al reutilizar una planta, antes de inicializar la nueva colocación.
- Verificación estática posterior: se volvió a leer el archivo de la rama y se confirmó la presencia de los cuatro grupos de reset (flags/temporizador, referencias de corrutina, overlay de mantequilla y visual de mareo).
- No se ejecutaron compilación ni pruebas de Unity; el arreglo requiere validación posterior de reutilización en juego, especialmente matar una planta mientras está buttered/dizzy y volver a generar la misma instancia.



## Cruce completo del enum PlantType — 2026-12-11

- Se compararon los 63 miembros de `PlantType` con el switch completo de `PlantManager.GetPlantByType`: 62 miembros tienen una entrada, sin tipos reales omitidos; `Nope` es el sentinel sin prefab.
- Se cotejaron los campos de esas entradas con `GameConf.asset`: solo `Hepatica` está vacío. Ese tipo se excluye explícitamente de `AllType` y no forma parte de la selección aleatoria; `MoonTombStone` también se excluye por estar declarado como planta-zombi. Los 60 tipos restantes del conjunto aleatorio tienen campo de prefab asignado.
- Se revisó `PlantManager.GetNewPlant`: además de exigir `PlantBase`, valida los componentes concretos de las variantes `WallNut/ExplodeNut/HugeNut` y `Repeater/RepeaterReverse`, configura el subtipo y limpia `PlacePlayer` antes de entregar la instancia.
- Se revisaron los 68 scripts del directorio de plantas para comprobar si alguno de sus overrides de `OnInitForAll` compensaba el reset incompleto de mantequilla/mareo. Ninguno restablecía de forma común esos flags; por eso la corrección quedó en `PlantBase.InitForAll`, que es el punto común de reutilización.
- Sin cambios adicionales en los mapeos de plantas. Inspección estática solamente.



## Validación de grupos de zombis por mapa en la carga de niveles — 2026-12-11

- `LVManager.StartLv` y `LV.ClientLoadLv` validaban que las longitudes de `ZTypesSplit` sumaran exactamente `ZombieTypes.Count`, pero no que la cantidad de grupos correspondiera a la cantidad de mapas. `ZombieManager` consume esos grupos por índice de mapa y usa `Mathf.Min`, por lo que una lista incompleta podía dejar mapas sin sus grupos de zombis sin cancelar el inicio.
- Se cruzaron los 130 inicializadores `LoadMapTypes` del catálogo `LV.cs`: 119 tienen un inicializador correspondiente de `ZombieTypes` y los 119 coinciden exactamente en cantidad de grupos/mapas. Los otros 11 son modos de un mapa sin oleadas regulares (PvP, IZombie y Vase Breaker), que intencionalmente no asignan `ZombieTypes`.
- Corrección: ambos puntos de entrada ahora exigen que, cuando haya grupos de zombis, `ZTypesSplit.Count` sea igual a `LoadMapTypes.Count`. Se conserva explícitamente el caso válido de cero grupos para los modos especiales sin oleadas regulares. `LV.ClientLoadLv` también rechaza una lista de mapas nula o vacía.
- Verificación estática posterior: ambos archivos se volvieron a leer desde la rama y se confirmó que contienen la validación y la excepción de cero grupos. El catálogo se volvió a analizar: 119/119 asignaciones con oleadas coinciden; 11/11 casos sin oleadas son mapas individuales.
- No se ejecutaron compilación, pruebas de red ni Play Mode.



## Cruce de MapType y revisión estática del almacenamiento — 2026-12-11

### Mapas

- `MapManager.GetMapPrefab` contiene rutas para los ocho valores de `MapType` distintos del sentinel `Nope`; los siete campos de prefab distintos usados por esas rutas están asignados en `GameConf.asset`.
- `MapType.Basement` es un alias explícito de `GameConf.BackSwamp` y se muestra como “沼泽地下”; no tiene un campo/prefab propio y no aparece en el catálogo actual de niveles `LV.cs`. Se documenta como compatibilidad/alias legado, no se sustituye por un prefab inventado.
- Los seis tipos de mapa usados directamente por `LV.cs` tienen una ruta configurada. `CustomYard` se resuelve por la ruta del editor de mapas personalizados.
- `MapManager.CreateMap` destruye un objeto si falta `MapBase` o si falla `BaseInitMap`; `LVManager` comprueba después cantidad de mapas y grids antes de dar por iniciado el nivel.

### Guardado y recuperación

- Se revisaron los modelos serializables de perfil, progreso de niveles, estadísticas, logros, mapas personalizados, niveles personalizados y ajustes.
- El guardado escribe primero un archivo temporal y usa reemplazo/respaldo; los lectores prueban el archivo canónico, respaldo y formatos legados. Las rutas de perfiles y contenido personalizado se limitan a carpetas administradas y a hijos directos de esas carpetas.
- Las listas nulas de perfil, progreso, estadísticas y logros se normalizan antes de usarse. Los modelos de mapas/niveles personalizados restauran sus referencias no serializadas al cargarse.
- Riesgo de compatibilidad pendiente, sin cambio: `LoadLvInfo` reduce las listas de minijuegos y puzles si el número de niveles configurado es menor que el guardado. Eso elimina registros de niveles retirados; conservarlos sin más también podría hacer que el selector muestre niveles que ya no existen. Hace falta decidir la política deseada para progreso de contenido retirado antes de modificarlo.
- No se encontró en esta pasada otro fallo de lectura/escritura que justifique una modificación segura. Sin pruebas de archivos reales ni ejecución en plataformas.



## Referencias de enums en el catálogo de niveles — 2026-12-11

- Se compararon todas las referencias `ZombieType`, `PlantType`, `MapType`, `LVType` y `LVSpState` de `LV.cs` con sus enums: no hay nombres de miembros inexistentes.
- El catálogo usa 77 valores de `ZombieType`; ninguno de los cuatro tipos sin ruta de spawn (`DiscoZombie`, `BackupZombie`, `BloverZombie`, `CornpultZombie`) aparece en ese catálogo. Esto apoya que son entradas heredadas/no conectadas, aunque no descarta referencias externas en modos o herramientas.
- El catálogo usa 52 valores de `PlantType`; todos los tipos reales tienen mapeo y prefab configurado. `PlantType.Nope` sí aparece como marcador de casilla vacía en `StartPlants`; `PlantManager.GetNewPlant` lo rechaza explícitamente y `LoadLvStartPlant` omite el resultado nulo, por lo que no debe tratarse como un prefab faltante.
- Los valores de mapa usados por el catálogo tienen rutas configuradas. `MapType.Basement` y `MapType.CustomYard` no aparecen en el catálogo estático: el primero queda como alias legado de BackSwamp y el segundo pertenece al editor de mapas personalizados.
- Resultado: no se hicieron cambios de enum ni se renumeraron valores serializados.


## Follow-up audit — Animator base-layer metadata correction (2026-12-11)

- Reviewed the eight Animator Controller changes that set `m_DefaultWeight` from 0 to 1.
- Unity documents that `AnimatorControllerLayer.defaultWeight` is not taken into account for the first layer (the Base Layer). These edits therefore did not change runtime blending behavior.
- Reverted those eight metadata-only edits to avoid presenting ineffective changes as animation fixes. No changes were made to `Zombie.controller` or `PlantZombie.controller` based on their Base Layer weight values for the same reason.
- Verified that the serialized `Zombie.prefab` Animator references `Zombie.controller` and `PeaShooterZombie.prefab` references `PlantZombie.controller` through matching GUIDs. This confirms those references, not runtime animation playback.
- This is a source/YAML audit only; no Unity import, Animator preview, Play Mode, or build was run.


## Follow-up audit — slot machine reward packet parity (2026-12-11)

- Traced the three-reel matching logic in `SlotMachine.Roll`: a two-symbol match is encoded as `num == 1`, while a three-symbol match increments all three pair comparisons and is encoded as `num == 3`.
- Found that `SlotMachine.ClientSyn` rejected every packet with `num > 2`, which discarded all synchronized three-symbol plant, zombie, sun, and diamond prizes if the legacy receiver was reached.
- Updated the receiver to accept only the actual encoded values (`-1`, `0`, `1`, `3`), removed a duplicate non-positive-count check, and moved the pending-spin decrement after validation that the required reward manager exists.
- This does not re-enable multiplayer slot-machine use: the client-controlled type-14 server message remains rejected and online activation remains disabled until a server-authoritative spin transaction is implemented. Offline/host rolling is unchanged.
- Static source inspection only; no Unity compilation, Play Mode, or multiplayer test was run.


## Auditoría de estados de zombis reutilizados — 2026-12-11

- Se comparó la inicialización de `ZombieBase.Init` con los efectos temporizados que se cancelan al devolver un zombi al pool.
- Defecto confirmado: `Init` llamaba a `UnDizzy`, pero `UnDizzy` solo apagaba el estado visual y no reiniciaba `dizzyTime`. Si el zombi moría mareado, `StopAllCoroutines` cancelaba el contador; al reutilizar la instancia, un nuevo mareo sumaba su duración al tiempo residual de la vida anterior.
- Corrección: `UnDizzy` ahora limpia también `dizzyTime` y la referencia `dizzyCoroutine`. Esto cubre tanto el fin normal del efecto como la limpieza por muerte/reutilización.
- Verificación estática: se comprobó el flujo `Dizzy -> DeDizzy`, `Dead -> StopAllCoroutines -> ReturnToPool` y `Init -> UnDizzy`, y se preparó una comprobación exacta del bloque modificado. No se ejecutaron Unity, compilación ni Play Mode.

- Ajuste de ciclo de vida adicional: `UnDizzy` ahora detiene la corrutina anterior antes de limpiar su handle. Sin esa cancelación, una limpieza externa seguida de un nuevo mareo podía dejar dos corrutinas vivas decrementando el mismo contador.


## Follow-up audit — full zombie prefab reference contracts (2026-12-11)

- Extracted all 51 distinct prefab fields used by `ZombieManager.GetZombiePrefab` and compared each `GameConf.asset` GUID with the corresponding `.prefab.meta` GUID. All 51 references match exactly; no missing or mismatched prefab GUID was found.
- Inspected the serialized hierarchy of all 51 referenced prefabs. Every prefab has direct root children named `Animation`, `Shadow`, and `icetrap`; each also has a non-zero `WaterMask` reference and a `WaterMask` child.
- The `Animation` child in every inspected prefab has an Animator and SortingGroup component. Every prefab contains SpriteRenderer components; the earlier eight-prefab sample also confirmed SpriteRenderers beneath the Animation hierarchy.
- Special variants retain additional expected children such as digger dirt/mask objects, snorkel/dolphin masks, spotlight, bungee cords, and Zomboni smoke; these were not removed or normalized.
- This closes the static serialized-reference/hierarchy check for the 51 GameConf zombie prefab fields, but does not prove Unity import success, component script type compatibility, animation clip binding validity, or runtime spawning/pooling behavior. No Unity compile or Play Mode test was run.


## Follow-up audit — missing Spike plant prefab reference (2026-12-11)

- `PlantManager.GetPlantByType(PlantType.Spike)` resolves `GameConf.Spike`, whose serialized reference is `{fileID: 1709254077376921, guid: 36a74619e0949224e8ef3dd20181176a, type: 2}`. No `Spike.prefab` or matching `.meta` exists in the current Assets tree, and the expected reference does not match either `Thorn.prefab` or `SpikeRock.prefab` metadata.
- `PlantType.Spike` is not dead enum data: `LV10007` unlocks it as the level reward and the level's `GeneralCardPool` includes it. `PlantManager.GetNewPlant` safely logs an error and returns null when the prefab is missing, so the card/reward cannot produce the intended plant.
- `Thorn.prefab` is not a safe substitute: its root script GUID does not match `Spike.cs`, and its hierarchy lacks the PlantBase-required `Animation`, `icetrap`, and `WaterMask` objects. `SpikeRock.prefab` is a different plant with a different script and visuals. No replacement was assigned.
- `Hepatica` is another enum/name-map entry whose `GameConf.Hepatica` reference is null, but no active card-pool or level use was found in the inspected level/seed-bank sources. It remains an apparently unimplemented placeholder, not a confirmed progression blocker.
- This is a pre-existing asset/reference gap in the working branch. Repair requires recovering or authoring the intended Spike prefab, controller, clips, and sprite hierarchy; no placeholder prefab was fabricated. Static inspection only; no Unity import or runtime test was run.


## Auditoría de reinicio de zombis especiales — 2026-12-11

- Se inspeccionaron los campos de estado privado de `DiggerZombie` frente a `ZombieBase.Init` y `InitZombieHpState`.
- Defecto confirmado: `isDigging` solo se establecía a `true` en la rama de aparición en tierra; la rama de agua llamaba a `SpecialAnimEvent3` sin limpiarlo. Si la instancia regresaba al pool mientras excavaba y luego aparecía sobre agua, conservaba el estado de excavación anterior y ejecutaba `UpdateThis` como si siguiera bajo tierra.
- Corrección: `InitZombieHpState` limpia `isDigging` antes de elegir la rama de aparición. La rama de tierra vuelve a activarlo explícitamente; la rama de agua lo conserva desactivado.
- Verificación estática del orden de inicialización y de las dos ramas. No se ejecutaron Unity, compilación ni Play Mode.


## Follow-up audit — plant prefab references and hierarchy (2026-12-11)

- Extracted the 59 distinct prefab fields referenced by `PlantManager.GetPlantByType`. Of these, 57 non-Spike, non-Hepatica fields were resolved to their intended prefab paths; every one of those 57 `GameConf.asset` GUIDs matches its prefab `.meta` GUID exactly.
- Inspected all 57 resolved plant prefabs. Each root contains a `PlantBase` component and direct children `Animation`, `icetrap`, and `Shadow`; each `Animation` child has an Animator and SortingGroup, and the prefab contains SpriteRenderer components. Optional/extra children such as `ZZZ`, light objects, and plant-specific particles were preserved.
- Two exceptions remain documented separately: `Spike` has an unresolved non-zero GUID and is used by the LV10007 reward/card pool; `Hepatica` has a null GameConf reference but no active use was found in the inspected level/card sources.
- These checks validate serialized references and required hierarchy presence, not exact subtype component compatibility, Animator clip bindings, imported Unity assets, or runtime plant placement/attacks. No Unity compilation or Play Mode test was run.


## Auditoría del ciclo de vida de Bungee Zombie — 2026-12-11

- Se siguió el ciclo `ZombieManager -> BungiZombie.DropInit -> MoveDown/MoveUp -> ZombieOnDead` y se contrastó con el retorno del padre al pool.
- Defecto confirmado: si el Bungee moría antes de completar `MoveUp`, no se liberaba `SpawnGrid.isZombieSigned`; el mapa podía seguir excluyendo esa casilla de nuevas selecciones de Bungee. Además, el zombi padre podía desactivarse mientras llevaba una planta/zombi hijo y un `Cage`, dejando esos objetos unidos a una instancia del pool y pudiendo interrumpir la corrutina de retirada de la planta.
- Corrección: `ZombieOnDead` ahora libera la reserva de la cuadrícula, finaliza la retirada inmediata de la planta y del zombi transportado mediante los mismos métodos de limpieza que usa `MoveUp`, destruye la jaula aún no colocada y limpia las referencias/acción pendientes.
- Verificación estática: se comprobó que `MoveUp` ya ejecuta esas mismas retiradas en el camino normal y que `ZombieOnDead` se ejecuta antes de desactivar/devolver el Bungee al pool. Sin Unity, compilación ni Play Mode.

- Se evitó además una doble retirada en el camino normal: `MoveUp` ahora vacía las referencias de la planta/zombi transportados antes de ejecutar su retirada, por lo que `ZombieOnDead` no repite la operación al terminar el propio Bungee.


### Plant prefab subtype compatibility follow-up

- For all 57 resolved plant prefabs, compared the root MonoBehaviour `m_Script` GUID with the expected plant-class `.cs.meta` GUID. All 57 match.
- Fetched the corresponding 57 plant class declarations; all 57 classes directly inherit `PlantBase`, satisfying `PlantManager.GetNewPlant`'s root `GetComponent<PlantBase>()` requirement.
- The special alias cases remain explicitly handled by `PlantManager.GetNewPlant`: `ExplodeNut`/`HugeNut` use the WallNut component and `RepeaterReverse` uses the Repeater component. Their prefabs were included in the resolved set and their existing component guards remain in place.
- This verifies the root subtype contract for the 57 available prefabs, not every serialized subtype field, child component reference, Animator clip/event binding, or runtime behavior.


### Hepatica implementation completeness follow-up

- The tree contains `Hepatica.cs` and the `Hepatica_ice` / `Hepatica_bigIce` sprite assets, but no Hepatica prefab, Animator Controller, or animation clips. `GameConf.Hepatica` remains a null reference.
- The current `Hepatica.Shoot` method only disables its collider and stores the target position. `CreateIcecone` and `WaitCharge` are declared but are not invoked by the class, and there is no animation event override that completes the shot. Thus this is more than an unassigned prefab: the attack sequence is incomplete in source as well.
- No built-in level/card-pool use was found in the inspected `LV` and `SeedBank` sources, so it is not currently a confirmed built-in progression blocker. It remains unavailable to any custom content that selects the enum value.
- No replacement prefab or firing logic was fabricated because the intended animation timing, cooldown, projectile behavior, and UI interaction need to be established before implementing it.


## Follow-up audit — remaining GameConf prefab aliases

- Verified additional non-plant GameConf aliases by comparing serialized GUIDs with prefab metadata: `CattailBullet` → `TrackBullet`, `AlmanacCardSlot` → `AlmanacCard`, `CardSlot` → `card`, `UICardSlot` → `UICard`, `CardSlotAnimation` → `cardAnimation`, `LawnMover` → `LawnMower`, `Sled` → `Zombie_Sled`, `Snow` → `Snows`, `Vase` → `ScaryPot`, `CarParticle` → `CarPartDrop`, `JackboxCloudParticle` → `JackboxParticle`, six charred-zombie variants, `Basketball` → `catapult_basketball`, `CircleFumeParticle` → `ShroomCircleParticle`, and `CloudParticle` → `ZomboniCloudParticle`. Every tested GUID matched its target prefab metadata.
- `GameConf.Moneybag` has a non-zero GUID but no prefab with a corresponding name was found in the current prefab inventory; its GUID did not match the coin prefabs tested. Repository search and the inspected coin scripts did not locate an active code use. It is recorded as a likely stale/unresolved serialized field, not changed without evidence of an active dependency.


## Auditoría de velocidad de Plant Zombies reutilizados — 2026-12-11

- Se comparó `PlantZombie.BaseAnimSpeed` con las variantes que modifican la velocidad de ataque/cabeza (`FumeShroomZombie`, `CabbagepultZombie`, `GloomShroomZombie`, entre otras).
- Defecto confirmado: el multiplicador podía quedar elevado al morir una instancia. Algunas variantes lo restablecían en `PlantZombieInit`, pero otras no, por lo que la misma instancia podía reaparecer con animación/cooldown acelerados.
- Corrección: `PlantZombie.InitZombieHpState` restablece `BaseAnimSpeed = 1f` antes de ejecutar la inicialización específica; cada variante puede aplicar después su multiplicador propio.
- Verificación estática del setter, del orden `ZombieBase.Init -> InitZombieHpState -> Speed` y de las variantes inspeccionadas. No se ejecutaron Unity, compilación ni Play Mode.


## Follow-up audit — serialized scene structure (2026-12-11)

- Parsed both scene YAML files, `Boot.unity` and `level0.unity`.
- `Boot.unity`: 12 GameObjects, 12 MonoBehaviour blocks, 50 serialized object blocks; no zero script GUIDs, null script references, or duplicate local fileIDs detected.
- `level0.unity`: 1,621 GameObjects, 1,544 MonoBehaviour blocks, 6,559 serialized object blocks; no zero script GUIDs, null script references, or duplicate local fileIDs detected.
- This is a YAML structure check only. It does not prove that every non-zero GUID resolves, that Unity can import the scenes, or that runtime references and UI wiring behave correctly.


### PlantType mapping coverage

- Compared the full `PlantType` enum with `PlantManager.GetPlantByType`: all 62 non-`Nope` enum values have an explicit switch mapping.
- The three special aliases (`ExplodeNut`, `HugeNut`, `RepeaterReverse`) resolve to the existing WallNut/Repeater prefabs and are handled by their component-specific `SetType` logic.
- The only asset exceptions in the 59 distinct fields are the broken `Spike` prefab GUID and null `Hepatica` reference already documented above; the remaining 57 fields resolve and pass the prefab/class/hierarchy checks.


## Auditoría de permisos de estados al reutilizar zombis — 2026-12-11

- Se revisaron los flags de permiso `canIce`, `canButter` y `canFrozen` frente a los métodos de transición y a las inicializaciones de variantes.
- Defecto confirmado: `Crocodile.ThrowInit` desactiva `canIce` y solo lo reactiva al terminar el desplazamiento. Si el zombi muere durante ese desplazamiento, la instancia puede volver del pool con el permiso todavía desactivado. El mismo riesgo existía para cualquier variante que modificara esos permisos durante una vida y no los reescribiera todos en su inicializador.
- Corrección: `ZombieBase.Init` restaura los tres permisos a sus valores predeterminados (`true`) antes de llamar a `InitZombieHpState`; las variantes siguen aplicando sus restricciones específicas después.
- Verificación estática del orden de inicialización y de `Crocodile.ThrowInit`/fin de desplazamiento. Sin Unity, compilación ni Play Mode.


## Follow-up audit — unsupported ZombieType entries (2026-12-11)

- Compared all 90 non-`Nope` `ZombieType` enum values against `ZombieManager.GetZombiePrefab` and `GetZombieComponentType`: 86 have both mappings; four have neither: `DiscoZombie`, `BackupZombie`, `BloverZombie`, and `CornpultZombie`.
- The spawn path safely logs `Missing prefab or component mapping for zombie type` and returns null for these values; they do not produce a valid spawned zombie.
- `DiscoZombie` and `BackupZombie` have enum entries, weight/name cases, but no dedicated classes, GameConf fields, prefab assets, or references in the built-in LV source inspected. They may be legacy aliases for Jackson/Dancer, but this was not assumed.
- `BloverZombie` has a class deriving from `PlantZombie`, but `GameConf.BloverZombie` is null and no prefab exists. Its `DoAction` returns false and its private `Blover` coroutine is not started by the class.
- `CornpultZombie` has a null `GameConf.CornpultZombie` reference and its script is an empty `MonoBehaviour`, not a `ZombieBase` subtype. No prefab exists.
- These are unsupported/incomplete content types, not crashes in the guarded spawn path. No alias mappings or placeholder prefabs were invented. Repair requires deciding whether the two legacy values should be removed/aliased and implementing the two unfinished plant-zombie types with their intended assets/behavior.


## Follow-up audit — remaining null GameConf fields

- Enumerated the null object references in `GameConf.asset`: `Hepatica`, `BossZombie`, `BloverZombie`, `CornpultZombie`, `CharredZombie1`, and `WaterFlower`.
- `BloverZombie` and `CornpultZombie` are covered in the unsupported ZombieType section. `Hepatica` is covered in the incomplete plant section.
- `BossZombie` has a controller and sprite/texture assets, but no matching prefab or gameplay script and no built-in LV/ZombieManager use was found. It appears to be unfinished boss content, not a current spawn path.
- `CharredZombie1` has a legacy SWF effect script but no prefab asset; its only local pool-return path safely destroys the effect when the GameConf prefab/pool is unavailable. No call site for `InitCharred` was found in the inspected gameplay sources.
- `WaterFlower` has no matching script/prefab/assets or active code use found. It appears to be a stale serialized field.
- These null references were not assigned arbitrary substitutes or removed from the serialized GameConf contract.


## Follow-up audit — pooled zombie same-grid movement reset (2026-12-11)

- Found that `ZombieBase.CurrGrid` only rebuilds `NextGrid`, `lastGrid`, and `MoveTarget` when the new Grid reference differs from the previous one. A pooled zombie can be respawned on the exact same Grid object it occupied before death; in that case the setter previously left the prior life’s movement target in place.
- Updated `ZombieBase.Init` to clear `AttackGrid` and `InMoreLines`, set the new facing direction, invalidate the cached `currGrid`, and then assign the spawn grid. This forces the existing setter to recalculate adjacent grids and the movement target on every life, including same-grid reuse.
- Also made `UnButter` cancel and clear its timer handle when explicitly invoked; the normal death path already calls `StopAllCoroutines`, so this is defensive cleanup rather than a separately reproduced pool leak.
- Static path/state review only. No Unity compile, Play Mode, or movement/pooling test was run.


## Auditoría de sincronización de cooldowns PvP — 2026-12-11

- Se trazó el ID de carta desde `OnlineNetworkClient.UpdateCD`/`PlacePlant`, pasando por `BattlePlayerList.UpdateCardCD`, hasta `OnlineSeedBank.UpdateCD` y `CanUsePlantCard`.
- Defecto confirmado: `CanUsePlantCard` validaba el ID local mediante `localCardToOnlineSlot`, pero `UpdateCD` buscaba directamente `UIPlantCard.CardId` (ID compacto asignado por el host). Si el jugador seleccionaba cartas en un orden distinto al de las ranuras remotas, el cooldown se aplicaba a otra ranura o no se aplicaba; la validación podía entonces dejar lista una carta que ya se había usado.
- Corrección: `OnlineSeedBank.UpdateCD` ahora resuelve siempre el ID local mediante `localCardToOnlineSlot`, igual que las validaciones de plantas y zombis. Si el ID no tiene correspondencia, no modifica ninguna ranura.
- Verificación estática del flujo de selección, mapeo, colocación, inicio y finalización del cooldown. No se ejecutaron Unity, compilación ni Play Mode.

- Revisión de seguridad del mismo flujo: el servidor rechaza los paquetes de cliente tipo 8 en `OnlineNetworkServer.ProcessGameMessage`. El `UpdateCD(true)` que sí llega a `OnlineSeedBank` es el broadcast autenticado `SendHostCD` del host, utilizado por `SeedBank.ClearCD` para limpiar cooldowns de forma legítima. Por ello se retiró la condición `card.CanPlace` que se había añadido temporalmente: habría impedido que el host limpiara un cooldown activo. La protección contra clientes se mantiene en el rechazo del tipo 8; el mapeo local→ranura remota sigue corrigiendo la sincronización.
- Robustez adicional: `UIPlantCard.CDEnter` ya no abandona el cooldown cuando `maskImg` falta; bloquea la carta y ejecuta el temporizador igualmente, omitiendo únicamente la animación de la máscara.


## Follow-up audit — pooled plant carry/protection links (2026-12-11)

- Found that `PlantBase.InitForAll` reset status flags but did not clear the per-life `CarryPlant` and `ProtectPlant` references.
- In `ClearGrid`, the carried plant link was cleared after recursively killing the child, and protected-plant links were only cleared in some branches. If a child had already lost its grid reference or the parent was flattened, a stale child reference could remain on a pooled parent and later point at a different reused plant instance.
- Updated `ClearGrid` to copy and clear carry/protect links before recursively invoking child death/detach, and reset both links in `InitForAll` as a final per-life boundary.
- The normal plant death path calls `ClearGrid`, stops coroutines in `WaitDead`, and then returns the instance through `PlantManager.PlantDeadRemove`. The fix preserves that flow and makes link cleanup explicit before pooling.
- Static source review only; no Unity compile, Play Mode, or carry/protection interaction test was run.


### Zombie per-life permission audit

- Scanned all 64 scripts under `Assets/Scripts/01_Gameplay/Zombies` for per-life flags and confirmed that variant restrictions are applied in `InitZombieHpState`/variant initialization where appropriate. Dynamic flags such as `RoadrollerZombie.canDizzy` can change during combat, so their defaults must be restored on reuse.
- Extended the base reset to restore `canDizzy`, `needInWater`, and `needChangeLine` alongside `canFrozen`, `canIce`, and `canButter` before the concrete variant's `InitZombieHpState` applies its own restrictions. `onlyBoomHurt`, `BanAllInmobilize`, `dontCgStCanInwater`, `anCanMove`, and hypno flags are also reset in the base initialization path.
- This is a static cross-reference audit; no pooling stress test or Unity runtime verification was run.

- Cobertura ampliada del mismo reinicio: la revisión de `RoadrollerZombie.HpReduceEvent` encontró que también desactiva `canDizzy` al recibir daño y no lo reactivaba en su inicializador. `ZombieBase.Init` ahora restaura también `canDizzy = true` antes de las restricciones específicas de cada variante.


## Validation infrastructure status — 2026-12-11

- The repository tree contains no paths matching a Unity `Tests` folder or `.asmdef` test assembly in this branch; no automated Unity test suite was available to run in this pass.
- Queried GitHub Actions for the branch head at the end of this pass: no `push` or `pull_request` workflow runs were returned. No build or Unity validation was started by this pass.
- The PR remains open and Draft. Static changes are recorded, but the branch is not considered runtime-validated.


## Optimización de rendimiento sin degradación visual — 2026-12-11

- Modo normal: el pool reutiliza instancias en orden LIFO, elimina duplicados con un `HashSet` y cachea los contenedores por prefab. Se conserva la API pública `Dictionary<GameObject, List<GameObject>>` y el orden seguro de desactivar/desparentar antes de registrar el objeto.
- La búsqueda de zombis por ID online ya no construye ni copia una lista temporal: recorre directamente las listas existentes. Estas optimizaciones no cambian sprites, animaciones, resolución ni calidad visual.
- Los accesos repetidos al mapa y a la cuadrícula (consultados por proyectiles y zombis durante la actualización) comparan distancias al cuadrado en vez de calcular raíces cuadradas y reutilizan posición/límites locales. La selección del mapa y de la celda conserva el mismo criterio de distancia, sin alterar la colocación ni el movimiento.
- La misma optimización se extendió a la selección de zombis por línea, la búsqueda de plantas objetivo, las consultas de radio de plantas/obstáculos y los chequeos de proximidad de ataque. Se calcula una distancia cuadrada por candidato y se reutiliza la posición; no se cambia ningún umbral lógico ni el orden de selección.
- Los zombis conservan su asociación con el mapa actual y validan primero sus límites; solo vuelven a buscar en la lista completa de mapas cuando salen de esos límites o cambian de mapa. Las consultas de targeting reutilizan esa asociación en vez de recalcular el mapa de cada zombi en cada recorrido. También se sustituyó el cálculo de potencia 2 de `HpScale` por una multiplicación directa. La caché conserva el orden de `mapList` incluso si dos límites se solapan.
- Se añadió la opción persistente **Máximo rendimiento** en la página de gráficos. Al activarla guarda el nivel de calidad anterior y usa el perfil Very Low; al desactivarla restaura el nivel previo. No toca `Screen.SetResolution`, el límite de FPS, VSync ni el render scale.
- Comprobación de resolución: el URP asset Very Low mantiene `m_RenderScale: 1`; los seis perfiles URP del proyecto usan escala 1.0. El modo extremo reduce sombras/antialiasing por el perfil de calidad, pero no reduce la resolución interna.
- El modo extremo suprime las emisiones de los `ParticleSystem` presentes y de los nuevos objetos del pool, restaura sus valores originales al desactivarse y vuelve a sincronizar las tasas actuales de lluvia/nieve/granizo. También omite efectos cosméticos de nube, relámpago, fuego de Jalapeño y animaciones de muerte de FirePea/MeltPea. El preset se vuelve a aplicar al inicializar el `SkyManager` de una escena nueva, para no perderse al cambiar de nivel. La ruta de objetos nuevos reutiliza una lista scratch para no asignar un array por cada extracción del pool.
- Se mantienen las animaciones de plantas y zombis que gobiernan ataques, daño, movimiento y estados; desactivarlas globalmente alteraría la jugabilidad. Los sistemas de partículas se limpian sin disparar callbacks de retorno al pool, y tampoco se deshabilita un Animator perteneciente a PlantBase, ZombieBase o BulletBase. Se omiten además el vuelo cosmético de la cabeza zombi y el brillo/partición animada de la jaula; al saltar CageSplit se ejecuta SplitAnim inmediatamente para liberar la cuadrícula y no dejar un obstáculo fantasma. También se cancelan los efectos de caída de cabeza, brazos y equipamiento; se conserva el cambio de estado del zombi y solo se elimina el objeto visual desprendido.
- Starlight reescribe el motor de iluminación y su gestión de secciones/datos para reducir propagaciones redundantes y permitir actualizaciones paralelas. PvZ no tiene un motor de iluminación por chunks equivalente, así que no se porta ese subsistema ni se añade dependencia externa; se aplican únicamente patrones compatibles de menor trabajo redundante, consultas sin copias y caché.
- Estado de validación: revisión estática y cruce de perfiles URP; todavía no se ejecutó Unity Compile ni Play Mode. La siguiente compilación debe ser la prueba integrada, después de cerrar la auditoría y revisar los cambios pendientes.


## Auditoría de contadores de Dancer Zombie — 2026-12-11

- Se siguieron `walkNum` y `armRaiseNum` desde `SpecialAnimEvent1/2` hasta los cambios de animación. Ambos contadores son por vida; `walkNum` se reinicia al completar seis pasos y `armRaiseNum` al volver a caminar, pero podían quedar entre medias si el zombi moría durante el ciclo.
- Defecto confirmado: `InitZombieHpState` reiniciaba `KingEating`, pero no esos dos contadores. Una instancia reutilizada podía entrar prematuramente en la animación de baile/caminata siguiente.
- Corrección: ambos contadores se inicializan a cero en cada spawn.
- Verificación estática del flujo de animación y muerte. Sin Unity, compilación ni Play Mode.


## Auditoría de recursos visibles en PvP — 2026-12-11

- Se trazó `ClientUpdateSunNum` hasta `UIPlantCard.CheckState`, que consulta `PlayerManager.GetSunNum` usando el nombre de cada jugador para mostrar el estado de las cartas remotas.
- Defecto confirmado: el cliente descartaba (`return`) todas las actualizaciones del equipo contrario. Por eso `sunNumTeam`/`moonNumTeam` podían quedar desactualizados y las cartas remotas mostraban disponibilidad incorrecta, aunque el servidor tuviera los valores correctos.
- Corrección: todos los clientes ahora almacenan los dos pools de equipo y notifican `SunNumUpdateAction` para refrescar las cartas remotas; solo el HUD de recursos visible se actualiza con el pool del equipo local.
- Verificación estática del flujo de envío, filtrado local y consulta de `GetSunNum`. Sin Unity, compilación ni partida multijugador ejecutada.

- Ajuste complementario: al recibir el marcador de recursos infinitos, el cliente ahora también dispara `SunNumUpdateAction`; antes solo actualizaba el texto del banco y los valores, dejando potencialmente obsoleto el estado visual `CardState` de las cartas remotas hasta el siguiente cambio de recursos.


## Auditoría de recogida de soles en multijugador — 2026-12-11

- Se siguió el recorrido `ClickedSun -> SkyManager.OnlineCollectSun -> Sun.OnlineSyn -> Sun.CollectSun` y la actualización autoritativa `PlayerManager.AddSunNum -> SunNumBag` del servidor.
- Defecto confirmado: el cliente también ejecutaba `AddSunNum` al recibir el broadcast de recogida, aunque el servidor ya había sumado y enviado el nuevo total. El orden fiable normalmente corregía el valor al llegar `SunNumBag`, pero la UI podía mostrar un incremento doble transitorio y actualizar estados de cartas dos veces.
- Corrección: solo servidor/offline aplica el premio localmente; los clientes reproducen la animación y esperan el total autoritativo del servidor.
- Verificación estática de `GameManager.isClient` (excluye host), del broadcast y de la ruta `SunNumBag`. Sin Unity ni partida multijugador ejecutada.


## Auditoría de propiedad de soles en PvP — 2026-12-11

- Se trazó la petición desde `Sun.OnMouseOver` hasta `OnlineNetworkServer.ProcessGameMessage(type 2)` y `SkyManager.OnlineCollectSun`.
- Defecto confirmado: el servidor comprobaba que el sol existiera y no estuviera recogido, pero no verificaba que el solicitante perteneciera al equipo propietario. Un rival podía consumir el sol del adversario; el valor se acreditaba al dueño original, pero el rival podía privarlo de recogerlo.
- Corrección: el servidor ahora recibe el nombre autenticado del remitente y, en PvP, solo acepta soles con propietario del mismo equipo. El cliente también oculta la interacción con soles enemigos y ya no marca el sol como consumido antes de recibir la confirmación del servidor, por lo que una petición rechazada no desincroniza su pantalla.
- Verificación estática del rechazo de paquetes `FlyPos`, del control `CanGet` contra repetición y de la nueva comprobación de equipo. Sin Unity ni partida multijugador ejecutada.
