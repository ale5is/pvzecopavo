# Missing FTRuntime.SwfClip recovery search — 2026-12-18

## Target references

1. `Assets/GameObject/Zombie_digger.prefab`, object `Digger_rising_dirt`, expected clip GUID `86d6e12196d2cea418c30c84446ebf2b`, fileID `11400000`.
2. `Assets/Scenes/PrototypeStaging.unity`, object `New/Zombie_boss.fla._Stage_`, expected clip GUID `e30b2d486f58dfc4f80a90d78687a533`, fileID `11400000`.

## Repository coverage

The read-only search verified HEAD `5ac994dabda1596cb9b6dbd60fdaa0c2544dafbf` on `refactor/architecture-audit`, fetched and recursively inspected all six published branch trees:

- `main`
- `refactor/architecture-audit`
- `fix/android-touch-placement`
- `repair/full-project-audit`
- `repair/mobile-pc-audit`
- `repair/sun-coin-shader-animation-audit`

All six trees produced the same 92 related paths. They include the `FTRuntime.SwfClipAsset` implementation, `Zombie_boss.controller`, the Digger/Zombie atlas assets and textures, and Zombie Boss body-part sprites. No matching `.fla` source or serialized `SwfClipAsset` instance for either missing GUID exists in those branch trees. An exact-GUID history search found only the first tracked commit `023951e654a84e665f465b66338d05c6011eaf2e` for each GUID. In that commit the first reference is in `Zombie_digger.prefab` at line 2681 and the second is in `level0.unity` at line 117332. The atlas blobs added in that commit (`0131665f1893a23d680cbf616ec234ee911c21f2` and `295a248957601ae2b7b20bf4d31391cb39945a33`) are texture/atlas assets, not the missing clip objects.

The remote advertises six branch heads and PR refs #1–#4, with no tags. GitHub reports zero repository releases and no repository package endpoint. Owner-level package listing returned 401 without authorization, so private owner packages cannot be ruled out.

## Upstream/public-source coverage

`BlackMATov/unity-flash-tools` main was inspected; it contains unrelated FLA examples/exports but neither `Digger_rising_dirt` nor `Zombie_boss`. `FluorescentLava/fla-reanim-compiler` v2.0.0 mentions testing with a copy of `Zombie_boss.fla`, but its repository and release contain the compiler/tool only, not that FLA or a Unity `SwfClipAsset`. No exact public source for `Digger_rising_dirt` was found.

## Remaining limitation and disposition

Local `git fsck` reports 1,622 unreachable commits, but a complete scan of all dangling objects was not completed. These unreachable objects, inaccessible private owner packages and user backups are the remaining possible recovery sources. The public branch/release/upstream search did not find a byte-exact clip asset or `.meta` that can safely restore either reference.

No scene/prefab reference was changed, no atlas or substitute was assigned, and no asset was fabricated. Both references remain explicitly unresolved until the exact original clip asset and metadata can be recovered.
