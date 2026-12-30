# Remapeo de los 195 Missing Scripts del Debug UI

**Proyecto:** Unity 2022.3.62f3  
**URP Core:** 14.0.12  
**uGUI:** 1.0.0  
**Rama:** `refactor/architecture-audit`

## 1. Resultado

Los 195 Missing Scripts no son componentes aleatorios ni prefabs descartables. Están concentrados en 17 widgets locales `Assets/GameObject/DebugUI*.prefab` y dos recursos `Assets/Resources/DebugUICanvas.prefab` y `DebugUIPersistentCanvas.prefab`. Los dos canvases referencian los widgets locales.

Hay dos GUIDs sintéticos:

- `d3e719b59ab71ba3f6b398058c866280`: 153 componentes uGUI.
- `57c9a3e5193e26c4b968cc86e528416d`: 42 componentes URP Core DebugUI.

Se compararon los widgets locales con los prefabs oficiales de URP Core 14.0.12 de la rama Unity Graphics `2022.3/staging`, y los GUIDs uGUI con los `.meta` de uGUI 1.0.0. La coincidencia usa nombre de GameObject, campos serializados y estructura de los prefabs. Los GUIDs de reemplazo se guardan en `Tools/debugui-script-guid-map.json`.

**No hacer un reemplazo global de GUID.** Cada GUID sintético representa varias clases; se debe remapear por `m_Script.fileID`.

## 2. Reemplazos uGUI — 153 componentes

En la tabla, `synthetic fileID` identifica el tipo dentro del GUID sintético. El reemplazo de cada componente usa `fileID: 11500000` y el GUID real.

| Synthetic fileID | Clase real | GUID real | Cantidad |
|---:|---|---|---:|
| 708705254 | `UnityEngine.UI.Text` | `5f7201a12d95ffc409449d95f23cf332` | 53 |
| 1297475563 | `UnityEngine.UI.VerticalLayoutGroup` | `59f8146938fff824cb5fd77236b75775` | 17 |
| 1301386320 | `UnityEngine.UI.GraphicRaycaster` | `dc42784cf147c0c48a680349fa168899` | 2 |
| 1367256648 | `UnityEngine.UI.ScrollRect` | `1aa08ab6e0800fa44ae55d278d1423e3` | 1 |
| 1392445389 | `UnityEngine.UI.Button` | `4e29b1a8efbd4b44bb3f3716e73f07ff` | 15 |
| 1679637790 | `UnityEngine.UI.LayoutElement` | `306cc8c2b49d7114eaa3623786fc2126` | 3 |
| 1741964061 | `UnityEngine.UI.ContentSizeFitter` | `3245ec927659c4140ac4f8d17403cc18` | 18 |
| 1980459831 | `UnityEngine.UI.CanvasScaler` | `0cd44c1031e13a943bb63640046fad76` | 2 |
| 2109663825 | `UnityEngine.UI.Toggle` | `9085046f02f69544eb97fd06b6048fe2` | 2 |
| -765806418 | `UnityEngine.UI.Image` | `fe87c0e1cc204ed48ad3b37840f39efc` | 34 |
| -405508275 | `UnityEngine.UI.HorizontalLayoutGroup` | `30649d3a9faa99c48a7b1166b86bf2a0` | 1 |
| -1200242548 | `UnityEngine.UI.Mask` | `31a19414c41e5ae4aae2af33fee712f6` | 1 |
| -2061169968 | `UnityEngine.UI.Scrollbar` | `2a4db7a114972834c8e4117be1d82ba3` | 2 |
| -1862395651 | `UnityEngine.EventSystems.EventTrigger` | `d0b148fe25e99eb48b9724523833bab1` | 2 |
| | **Total** | | **153** |

## 3. Reemplazos URP Core DebugUI — 42 componentes

Todas las clases de esta tabla pertenecen al namespace `UnityEngine.Rendering.UI`.

| Synthetic fileID | Clase real | GUID real | Cantidad |
|---:|---|---|---:|
| -1244478167 | `DebugUIHandlerContainer` | `2bd470ffc0c0fe54faddbf8d466bf519` | 9 |
| -1704656213 | `DebugUIHandlerVector4` | `3324982f72b9e2c468cca0fb7a753195` | 1 |
| 1584280941 | `UIFoldout` | `e4786b5477cac0a42855b21fdaa2242f` | 5 |
| -874900598 | `DebugUIHandlerIndirectFloatField` | `c42b71ff0e23e2d4a8a32a2bc85acac0` | 9 |
| 1740881597 | `DebugUIHandlerToggle` | `99811d558fd910d4b95f1fd7c0ba9ce9` | 1 |
| -1500305735 | `DebugUIHandlerIntField` | `3de67e2fb3c96a542b808862989985e0` | 1 |
| -1774521519 | `DebugUIHandlerVector3` | `cd072512faf9def4aab6bf02a353e37a` | 1 |
| -2094448278 | `DebugUIHandlerHBox` | `e8261e6f2e5fac44da64da2b23939e9a` | 1 |
| 1559174154 | `DebugUIHandlerUIntField` | `e4700d8d03bde1e4c9138b22dc84d06e` | 1 |
| 786239023 | `DebugUIHandlerValue` | `bc78ce7c3bda3b845b1e94eade19277f` | 1 |
| 1991480869 | `DebugUIHandlerGroup` | `c5d44b76204264d4eb90d4a92b067d7d` | 1 |
| 1896559392 | `DebugUIHandlerPanel` | `5f61540bb3be4c2409cf6d2f51435714` | 1 |
| -947882065 | `DebugUIHandlerFloatField` | `2c71addad67814c418e8376c7fabd008` | 1 |
| 473584849 | `DebugUIHandlerVector2` | `45cb393cffafe3e4292c35a3a3a94c26` | 1 |
| 1252061853 | `DebugUIHandlerEnumHistory` | `ecc0d22e5e3de604f9e4d3d8997e9122` | 1 |
| -604948099 | `DebugUIHandlerMessageBox` | `e25c98bed7eaeec4cb32c57a5280f85e` | 1 |
| -1593630288 | `DebugUIHandlerToggleHistory` | `5535c6474b864a44eb65121514d1edd2` | 1 |
| 908903843 | `DebugUIHandlerFoldout` | `4e5dc9f9bba5df14fbe439bcc4c67063` | 1 |
| -1009444461 | `DebugUIHandlerRow` | `4822e5675c12bf14d93b254d27ec8bd7` | 1 |
| -1326230830 | `DebugUIHandlerVBox` | `ee7ce141c3937674f8ac247bbcf63711` | 1 |
| -455843761 | `DebugUIHandlerCanvas` | `76db615e524a19c4990482d75a475543` | 1 |
| -1551053277 | `DebugUIHandlerPersistentCanvas` | `87177621604658d4e893f55be7cfae4a` | 1 |
| | **Total** | | **42** |

## 4. Exact serialized replacement

For each mapped MonoBehaviour, change only its `m_Script` reference. Example:

```yaml
m_Script: {fileID: 11500000, guid: <replacement-guid>, type: 3}
```

Preserve:

- The component anchor/fileID after `--- !u!114 &...`.
- `m_GameObject`, enabled state and all other serialized fields.
- All fileIDs in layout, navigation, parent/child, button and UnityEvent references.
- The custom font, sprites, colors, padding, spacing and canvas settings.

Do not replace whole prefabs with package originals: that would discard the local font and visual styling. Do not add empty MonoBehaviours or remove the Resources canvases.

## 5. Validation

`Tools/debugui-script-guid-map.json` and `Tools/debugui-script-remap-inventory.json` are the machine-readable source of truth. The inventory pins all 195 original prefab/component fileIDs so ordinary uGUI components that share replacement GUIDs are never counted as DebugUI migration targets. `Tools/audit_static.py` validates the exact targets before and after the remap; the report must contain 195 rows with status `ready-to-remap` or `already-mapped`, zero expected-count mismatches and zero unmapped components. `Tools/apply_unity_script_remaps.py` is idempotent and its dry-run reports 195/195 DebugUI components, 16/16 DebugUI AnimationClip bindings, 6/6 Light2D components and 42/42 Light2D AnimationClip bindings, with zero writes after application.

After the eventual asset repair, Unity Editor validation must confirm:

1. **PASS:** Zero Missing Scripts in all 17 widgets and both Resources canvases, confirmed by Unity 2022.3.62f3 Editor traversing all 250 prefabs and both scenes after remap.
2. Editor import and asset traversal completed; actual runtime instantiation of `DebugUICanvas` and `DebugUIPersistentCanvas` remains a Play Mode check.
3. Foldouts, buttons, fields, vector controls, scrollbars, panel navigation and persistent values remain a Play Mode check.
4. The patch changes only each target component's `m_Script` reference; local font, sprites, colors and layout values remain byte-for-byte unchanged in the YAML blocks.
5. A development build still needs to exercise the URP Debug UI without exceptions.

**Applied in the PR branch:** 195 DebugUI component references across 19 widgets/resources were remapped in 24 prefab files together with the six Light2D references. The 195 component anchors and all non-`m_Script` serialized properties were preserved. The static audit records 195/195 as `already-mapped`; Unity Editor now reports zero missing scripts.

## AnimationClip uGUI bindings repaired — 2026-12-23

A recursive scan found **16** remaining AnimationClip `script:` bindings using synthetic uGUI GUID `d3e719b59ab71ba3f6b398058c866280`, all with synthetic fileID `-765806418` (`UnityEngine.UI.Image`). They were in `BigWave`, `LastWave`, `LVStartEF` and `OverPanel`. The bindings cover Image color curves and the animated sprite/PPtr curve; leaving the synthetic GUID would prevent Unity from resolving the Image script for those curves even though the prefab components themselves had already been remapped.

Extended the deterministic remapper to resolve the exact `(synthetic GUID, fileID)` pair through `debugui-script-guid-map.json`, replacing it with `fileID: 11500000`, Image GUID `fe87c0e1cc204ed48ad3b37840f39efc`. It rejects unexpected synthetic fileIDs and does not perform a global GUID replacement. Curve values, paths, color channels, sprite PPtr keys and timing are preserved byte-for-byte. The dry-run now inventories 16/16 DebugUI animation bindings and the repeat dry-run is idempotent.

Unity import and visual verification of these four clips remains pending because the CI Editor audit has no `UNITY_LICENSE` secret. Static YAML tests validate exact fileID mapping, no unrelated curve changes and idempotency.


## 6. Validación automática completada

- Workflow: [run 49038159560](https://github.com/ale5is/pvzecopavo/actions/runs/49038159560), `success`.
- Artefacto: [16644455136](https://github.com/ale5is/pvzecopavo/actions/runs/49038159560/artifacts/16644455136).
- `27-debugui-script-remap.csv`: 195 filas; 195 `already-mapped`; 0 componentes inesperados; 0 discrepancias entre conteos.
- El dry-run repetido informa `DebugUI=195/195`, `Light2D=6/6` y `0 prefab files would be updated`.
- Unity 2022.3.62f3 Editor confirma `Missing scripts in inspected prefabs/scenes: 0`; las pruebas visuales y de interacción siguen pendientes.
