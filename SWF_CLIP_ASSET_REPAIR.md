# FTRuntime SwfClipAsset missing-reference repair

## Verified missing references

The full Unity Editor audit (run [49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543)) found two unresolved `FTRuntime.SwfClip._clip` references. Both are non-null YAML references to missing asset GUIDs:

| Asset | GameObject | Component | Sequence | Current frame | Missing asset GUID |
|---|---|---|---|---:|---|
| `Assets/GameObject/Zombie_digger.prefab` | `Zombie_digger/Digger_rising_dirt` | `FTRuntime.SwfClip` | `Default` | 12 | `86d6e12196d2cea418c30c84446ebf2b` |
| `Assets/Scenes/PrototypeStaging.unity` | `New/Zombie_boss.fla._Stage_` | `FTRuntime.SwfClip` | `spawn` | 0 | `e30b2d486f58dfc4f80a90d78687a533` |

Both references use `fileID: 11400000`, `type: 2`. The `SwfClip` script itself resolves (script GUID `57c37112d112a1b20c0a1300a1afd851`); only the referenced `SwfClipAsset` is missing.

## What the referenced asset contains

`FTRuntime.SwfClipAsset` is a ScriptableObject, not a Sprite/atlas. Its serialized data includes:
- `Name`, `Sprite`, `FrameRate`, `AssetGUID`;
- `Sequences` containing named `Frame` arrays;
- per-frame `Labels`, `MeshData` (submeshes, vertices, UVs, add/multiply colors) and `Materials`.

The atlas alone cannot reconstruct sequence timing, frame geometry, labels or material assignment.

## Repository evidence

A recursive Git tree scan of the audit branch (13,271 tracked paths) found:
- `Assets/Sprite/Digger_rising_dirt.fla._Atlas_.asset` and its texture;
- `Assets/Sprite/Zombie_boss.fla._Atlas_.asset` and its texture;
- the `FTRuntime.SwfClipAsset.cs` implementation.

It found no original `.fla` source and no matching `SwfClipAsset` asset for either GUID. The static GUID reference report marks both GUIDs `not-in-Assets-package-or-missing`. This is a genuinely missing serialized asset, not a missing script.

## Prepared repair path (not applied during audit)

1. Restore the original `SwfClipAsset` files and their `.meta` files with the exact GUIDs above; or obtain the original `.fla` sources and reimport with the same FlashTools/FTRuntime importer/version.
2. Do not assign the atlas assets to `_clip`: their type is not `FTRuntime.SwfClipAsset`.
3. Do not create empty placeholder clips or remove the `SwfClip` components; that would hide the missing-reference warning while breaking the `Default`/frame 12 and `spawn`/frame 0 animation behavior.
4. Preserve the sequence names and current frame values. Compare the restored asset's frame rate, sequence names/counts, frame mesh/material data and labels against the expected animation.
5. In Unity Editor, verify Digger rising dirt and Zombie Boss spawn animation in Prefab/Scene view and Play Mode; inspect any associated `SwfClipController` autoplay/loop/playback settings.

## Expected audit deltas

- After the separate six-component Light2D remap: missing references should decrease from `6 → 2`; these two SWF assets remain.
- After restoring both SwfClipAssets: missing references should decrease from `2 → 0`.
- The Light2D missing-script count is unrelated and should decrease from `201 → 195` after its own remap.

No asset, prefab, scene or gameplay script has been modified by this document. The original SWF source/clip assets must be recovered before declaring these two animations repaired.

## Cross-branch recovery search (13-12-2026)

A second recursive tree search covered all six branches currently published by this repository:

- `main`
- `refactor/architecture-audit`
- `repair/full-project-audit`
- `repair/mobile-pc-audit`
- `repair/sun-coin-shader-animation-audit`
- `fix/android-touch-placement`

Across all six trees, the only files matching the two clip names are the atlas assets/textures, their `.meta` files, the `SwfClipAsset.cs` implementation and related sprite/texture assets. No `.fla` source and no serialized `SwfClipAsset` instance carrying either missing GUID is present on another published branch. This rules out a straightforward branch-to-branch restore from the current refs; it does not prove the objects never existed in unreachable/deleted Git history or an external source archive.

**Recovery blocker remains external:** obtain the original FlashTools/FTRuntime clip assets or source `.fla` exports and matching importer version. Do not synthesize `SwfClipAsset` geometry/timing from the atlas.

## Runtime frame material binding restored from upstream

The local `SwfClip.Internal_UpdateMesh()` assigned `Frame.CachedMesh` but omitted the matching `Frame.Materials` array. `SwfClipAsset.Frame` stores both values, and the mesh builder creates one or more submeshes from `MeshData.SubMeshes`; without assigning the frame's material array, a baked frame can render with stale or missing materials when the material set changes.

The missing assignment was restored in `Assets/Scripts/07_Framework/FTRuntime/SwfClip.cs`:

```csharp
_meshFilter.sharedMesh = currentBakedFrame.CachedMesh;
_meshRenderer.sharedMaterials = currentBakedFrame.Materials;
```

This matches the upstream FlashTools implementation in [BlackMATov/unity-flash-tools `SwfClip.cs`](https://github.com/BlackMATov/unity-flash-tools/blob/main/Assets/FlashTools/Scripts/FTRuntime/SwfClip.cs#L281-L293), including clearing materials when no baked frame is selected. A source-level regression test was added at `Tools/test_swf_runtime_material_binding.py`.

The missing Zombie Digger and Zombie Boss `SwfClipAsset` files remain unrecoverable from the published repository branches. This code correction restores the runtime contract for valid clips; it does not recreate those assets or prove their animations visually until the original clip data is restored.

## Missing-clip runtime fail-closed guard — 2026-12-23

The two missing references remain unresolved and their SWF visuals cannot be restored without the original `SwfClipAsset` data. The runtime already handled a null `SwfClip.clip` safely: `ChangeClip()` disables the mesh renderer, `ChangeSequence()` leaves `_curSequence` null, `frameCount` returns zero, and `SwfClipController.Internal_Update()` does not advance without a clip. However, `SwfClipController.Play()` previously set `isPlaying=true` even when the required clip asset was absent; its update loop then remained registered in a permanently-playing/no-clip state.

`Play(bool rewind)` now fails closed when `clip` is null: it clears `_isPlaying` and `_tickTimer` and returns before raising play events or entering the update loop. Valid SWF playback is unchanged. The live `Zombie_digger` prefab's `MeshFilter.m_Mesh` is also null; `DiggerZombie.MoveOut()` previously enabled that empty renderer and called `GotoAndPlay(0)` unconditionally. It now enables the dirt renderer only when its `SwfClipController` has a valid clip, and safely disables it at the end if the renderer still exists. The zombie still emerges normally; only the unavailable dirt animation is omitted.

Added `Tools/test_swf_clip_null_safety.py` (6/6 PASS) and registered it in static CI. GitHub static full-project audit **#391** passed; the Editor audit **#219** completed its license gate but skipped execution because the `UNITY_LICENSE` secret is unavailable. These guards prevent stuck/empty SWF presentation; they do **not** recreate the two missing animations or replace the need for original clip assets.

## Local unreachable Git history completed — 2026-12-21

The previously incomplete dangling-object search is now complete. A read-only `git fsck --full --no-reflogs --unreachable` found 1,626 commits, 4,842 trees and 2,515 blobs (299,623,552 bytes); every unreachable blob was scanned with `git cat-file --batch`. No SWF magic (`FWS`/`CWS`/`ZWS`), `.swf`/`.fla` source, `_Stage_` clip asset, or serialized `SwfClipAsset` instance was present. The Digger GUID has zero blob matches; the Zombie Boss GUID occurs in 182 blobs (32 historical `.unity` scenes, 147 Markdown audit/docs and 3 pathless objects), none an asset file. The two old `.fla._Atlas_.asset` files are texture-atlas metadata with PNG texture references, not clip data. See [`AuditReports/64-swf-clip-recovery-search.md`](AuditReports/64-swf-clip-recovery-search.md) for counts and object-level evidence. No unreachable Git object was deleted or rewritten.
