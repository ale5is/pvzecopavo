# URP Light2D missing-script remap

## Verified package baseline

- Project Unity: `2022.3.62f3`.
- `Packages/manifest.json` resolves `com.unity.render-pipelines.universal` version `14.0.12`.
- In the matching Unity Graphics `2022.3/staging` branch, `Packages/com.unity.render-pipelines.universal/package.json` reports `14.0.12` / Unity `2022.3`.
- The matching `Runtime/2D/Light2D.cs.meta` GUID is `073797afb82c5a1438f328866b10b3f0`.
- The current `Light2D.cs` declares `UnityEngine.Rendering.Universal.Light2D`, has `[MovedFrom("UnityEngine.Experimental.Rendering.Universal")]`, and retains the serialized fields used by these prefabs (including `m_ComponentVersion`, `m_LightType`, `m_BlendStyleIndex`, `m_Color`, `m_Intensity`, `m_LightCookieSprite`, and normal-map settings). It also uses `FormerlySerializedAs` for renamed fields.

Source references:
- [URP 14.0.12 package.json](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/Packages/com.unity.render-pipelines.universal/package.json)
- [Light2D.cs.meta](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/Packages/com.unity.render-pipelines.universal/Runtime/2D/Light2D.cs.meta)
- [Light2D.cs](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/Packages/com.unity.render-pipelines.universal/Runtime/2D/Light2D.cs)

## Exact broken components found by Unity Editor

The full Editor audit (run [49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543)) confirms six missing scripts. All six YAML components use the same obsolete script reference:

- old `m_Script.fileID`: `796348501`
- old `m_Script.guid`: `c88ab7b37c4f350242674d2efd621c19`
- expected current MonoScript reference: `fileID: 11500000`, `guid: 073797afb82c5a1438f328866b10b3f0`, `type: 3`

| Prefab | GameObject path | Component fileID |
|---|---|---:|
| `Assets/GameObject/RhombusPortal.prefab` | `RhombusPortal/Light 2D` | `114336590748365959` |
| `Assets/GameObject/SquarePortal.prefab` | `SquarePortal/Light 2D` | `114336590748365959` |
| `Assets/GameObject/Star.prefab` | `Star/Light 2D` | `114044625135789424` |
| `Assets/GameObject/Zombie_jackson.prefab` | `Zombie_jackson/spotlight/Light 2D` | `114009931292380359` |
| `Assets/GameObject/Zombie_jackson.prefab` | `Zombie_jackson/spotlight/Light Circle` | `114799762105739359` |
| `Assets/GameObject/Zombie_digger.prefab` | `Zombie_digger/Animation/Zombie_digger_hardhat/Light 2D` | `114808113985169905` |

## Exact object references currently lost

Four serialized fields reference those missing component fileIDs:

| Asset | Object | Component | Property | Target fileID |
|---|---|---|---|---:|
| `Star.prefab` | `Star` | `Star` | `light2` | `114044625135789424` |
| `Zombie_jackson.prefab` | `Zombie_jackson` | `JacksonZombie` | `SpotLight` | `114009931292380359` |
| `Zombie_jackson.prefab` | `Zombie_jackson` | `JacksonZombie` | `CircleLight` | `114799762105739359` |
| `Zombie_digger.prefab` | `Zombie_digger` | `DiggerZombie` | `HatLight` | `114808113985169905` |

Restoring the script reference while preserving each component fileID should reconnect these four fields. `RhombusPortal` and `SquarePortal` have no additional serialized field references to their Light2D components.

## Applied replacement

For each of the six `MonoBehaviour` YAML blocks, change only the `m_Script` reference:

```yaml
m_Script: {fileID: 11500000, guid: 073797afb82c5a1438f328866b10b3f0, type: 3}
```

Preserve the component's own YAML anchor/fileID, `m_GameObject`, `m_Enabled`, and every serialized light property. Do not delete/recreate the components in Prefab Mode, because that would change fileIDs and could leave `Star.light2`, `SpotLight`, `CircleLight`, and `HatLight` disconnected.

## Acceptance checks after applying the remap

1. **PASS:** Unity 2022.3.62f3 Editor imported all five affected prefabs; no Missing Script remains on the six Light2D components.
2. The six component anchors/fileIDs were preserved, so the four serialized object-reference fields still point to their original component IDs. Editor audit now reports only two missing serialized references overall.
3. All light properties outside `m_Script` are preserved by the exact YAML transformation; visual intensity, sorting, cookies and normal-map appearance still require Play Mode review.
4. Portal lights, Star light, Jackson's two lights and Digger's hat light still need visual verification in Play Mode.
5. The combined Editor audit reports `Missing Scripts: 0` and `Missing serialized object references: 2`. The remaining two are the SWF `FTRuntime.SwfClip._clip` references in `Zombie_digger.prefab` and `Assets/Scenes/level0.unity`.
6. The SWF references are not resolved by this remap; they require the separate asset/source recovery documented in `SWF_CLIP_ASSET_REPAIR.md`.

**Applied in the PR branch:** the six exact `m_Script` references were restored across five prefabs by `Tools/apply_unity_script_remaps.py`. The remapper is repeatable and validates the expected source GUID, target GUID, fileID and component anchor before writing.

## AnimationClip bindings repaired — 2026-12-23

The initial component remap left the obsolete Light2D MonoScript reference inside AnimationClip curve bindings. A recursive `Assets` search found **42** `script:` bindings using the same obsolete pair (`fileID: 796348501`, GUID `c88ab7b37c4f350242674d2efd621c19`) across eight clips: `Boom`, `Doom_Normal`, `EnergyBall`, `Fire`, `FirePeaDead`, `FirePeaShark`, `PlanternLgiht` and `Shark`.

These bindings are `classID/typeID: 114` and animate Light2D fields such as intensity, point-light radii and shape falloff; their matching prefab components already use the current URP 14.0.12 `Light2D` MonoScript. The deterministic remapper now verifies the exact per-clip counts and changes only each AnimationClip `script` reference to `fileID: 11500000`, GUID `073797afb82c5a1438f328866b10b3f0`. Curve values, attributes, paths, timing and PPtr curves remain unchanged. The 16 unrelated synthetic uGUI Image animation bindings are handled by a separate exact fileID mapping documented in `DEBUGUI_MISSING_SCRIPT_REMAP.md`.

The remapper dry-run reports `DebugUI=195/195`, `Light2D=6/6`, `DebugUI animation bindings=16/16`, `Light2D animation bindings=42/42`; after applying, a second dry-run reports zero files to update. Static tests verify exact targets, fileID, unrelated data preservation and idempotency. Unity import/visual confirmation of the eight animated lights remains blocked by the missing ULF license token; do not claim Play Mode validation yet.
