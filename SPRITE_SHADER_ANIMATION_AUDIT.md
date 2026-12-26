# Auditoría de shaders y animaciones: plantas, zombis y coleccionables

Fecha: 2026-12-23
Rama: `refactor/architecture-audit`

## Alcance y método

- Inventario estático de los 416 archivos `.anim` en `Assets/AnimationClip`.
- Cruce de propiedades `material.*` animadas con las propiedades declaradas por los shaders del proyecto.
- Inspección de `AMaterial_P2Lit`, `AMaterial_P2Lit2`, `AMaterialBaseLit`, `BaseUnitLitShaderMat` y materiales separados para coleccionables.
- Revisión de los prefabs de plantas y zombis que referencian los materiales compartidos.
- Revisión de historial Git: el commit `5387b7cf` cambió el shader de `AMaterial_P2Lit` de `LitPlantShader` a `LitBaseShader` para reparar las monedas, aunque el material también lo comparten plantas y zombis.

La primera pasada fue estática; después se ejecutó una validación de Editor en Unity 2022.3.62f3 en batch mode. No se declara prueba visual ni build del juego para los cambios de este turno.

## Hallazgo principal: unidades angulares incompatibles

Los clips guardan los ángulos en radianes. Se encontraron 60.276 valores de claves en curvas `material._AngleX` y `material._AngleY`, con valores desde `-6.28144` hasta `16.755161`. No se encontraron escrituras C# a esas propiedades en `Assets/Scripts`.

- `LitPlantShader` y `LitPlantShader2` usan `sin(_AngleX)` / `sin(_AngleY)` directamente; además incluyen los pases URP 2D (`Universal2D`, `NormalsRendering` y fallback `UniversalForward`).
- `LitBaseShader` convertía los valores con `radians(_AngleX)` / `radians(_AngleY)`. Eso convertía radianes ya serializados como si fueran grados y reducía de forma drástica la rotación animada.
- Las seis propiedades animadas principales (`_AngleX`, `_AngleY`, `_ScaleX`, `_ScaleY`, `_Alpha`, `_IsVisible`) están declaradas por los shaders de sprites examinados. El fallo detectado era de semántica angular y asignación de shader, no de ausencia de esos nombres de propiedad.

## Separación aplicada por grupo

| Grupo | Material | Shader | Motivo |
|---|---|---|---|
| Plantas y capas vegetales de zombis mixtos | `AMaterial_P2Lit` | `LitPlantShader` | Restaura el shader URP 2D original, con ángulos en radianes, máscaras, textura de ojos y normales 2D. |
| Variantes especiales | `AMaterial_P2Lit2` | `LitPlantShader2` | Se conserva; su shader también procesa los ángulos directamente como radianes. |
| Sprites base animados / zombis | `AMaterialBaseLit`, `BaseUnitLitShaderMat` | `LitBaseShaderRadians` | Conserva el render unlit/base de `LitBaseShader`, pero interpreta las curvas angulares como radianes. |
| Moneda de oro y plata | `CollectibleCoinLitRadians` | `LitBaseShaderRadians` | Material propio para no cambiar el shader compartido por plantas y zombis. |
| Sol | `CollectibleSunLitRadians` | `LitPlantShader2` | Material propio; conserva la rotación 3D en radianes y los pases URP 2D que necesita la `Light2D` del prefab. |

`LitBaseShaderRadians` es una variante explícita de `LitBaseShader`: solo cambia el nombre del shader y elimina la conversión `radians()` en las dos entradas angulares. Las monedas siguen usando el pase base unlit. El sol usa `LitPlantShader2`, que combina la transformación 3D en radianes con los pases de iluminación URP 2D; así su material no descarta la `Light2D` que conserva el prefab. Los clips, controladores, sprites y jerarquías no se modificaron.

Los prefabs híbridos mantienen tres grupos separados por `SpriteRenderer`: las capas `SUNFLOWER_*`, `CABBAGEPULT_*` y `PEASHOOTER_*` usan `AMaterial_P2Lit`; el cuerpo `Zombie_*` usa `AMaterialBaseLit`, salvo las capas `Zombie_seaweed_*` y `Zombie_Flag*`, que conservan el material 2D `Sprite-Lit-Default`. `AMaterial_P2Lit2` queda limitado a las capas especiales de `GloomShroom` y `SplitPea`. En `SunflowerZombie` se comprobaron 20 capas vegetales, 20 del cuerpo y 6 overlays 2D; en `CabbagepultZombie`, 18, 20 y 6 respectivamente. Cada renderer de esos grupos tiene una sola asignación de material.

## Archivos y referencias cambiados

- `Assets/Shader/LitBaseShaderRadians.shader` y `.meta`.
- `Assets/Material/CollectibleCoinLitRadians.mat` y `.meta`.
- `Assets/Material/CollectibleSunLitRadians.mat`: su shader dedicado quedó asignado a `LitPlantShader2` (GUID `5f08538bc3ba7c04d9dcc3c540ed7e38`); conserva el GUID del material para no romper referencias del prefab.
- `Assets/Material/AMaterial_P2Lit.mat`: referencia restaurada a GUID `0f8dde6799496db42ab8e8cd10c34d2e` (`LitPlantShader`).
- `Assets/Material/AMaterialBaseLit.mat` y `Assets/Material/BaseUnitLitShaderMat.mat`: asignados al GUID `a50d8f3bfde449f887071f620beb2d36` (`LitBaseShaderRadians`).
- `Goldcoin.prefab`, `Silvercoin.prefab` y `Sun.prefab`: conservan materiales propios de coleccionable; las tres piezas de `Sun` siguen independientes.

`AMaterial_P2Lit2` no se modificó. No se agruparon los shaders por nombre: se mantienen separados los shaders URP 2D iluminados y los shaders base unlit.

## Verificaciones realizadas

- 416 clips encontrados y escaneados.
- 171–180 clips por propiedad animada principal, según la curva (`_Alpha`, `_IsVisible`, `_AngleX`, `_AngleY`, `_ScaleX`, `_ScaleY`).
- 60.276 valores de claves de ángulos examinados; rango observado compatible con radianes y múltiples vueltas.
- No se encontraron escrituras C# de `_AngleX` / `_AngleY` bajo `Assets/Scripts`.
- Comparación del shader base y su variante: aparte del nombre, las únicas diferencias son las dos conversiones angulares.
- `git diff --check` sin errores para los archivos de materiales modificados.
- Unity batch: los seis materiales esperados resolvieron al shader correcto y declararon las seis propiedades; `LitPlantShader`, `LitPlantShader2` y `LitBaseShaderRadians` no reportaron errores mediante `ShaderUtil.ShaderHasError`.
- Unity batch: 416 clips cargados, 11.445 bindings de material y las seis propiedades animadas esperadas; resultado `errors=0`.
- Unity batch de seguimiento: `LitPlantShader2` compiló sin errores; las tres capas del prefab `Sun` usan el material dedicado y se conservaron las referencias `Sun`, `Light2D`, `Animator` y las curvas radianes de `SUN3`.
- El `ProjectAuditRunner.RunBatch` completo terminó con código 0 después de corregir la lectura del GUID del adaptador de Shovel para aceptar metadatos con finales de línea CRLF de Windows.
- Regresiones estáticas añadidas a CI: material y pases del sol (`test_collectible_sun_material.py`), separación de capas vegetales/cuerpo zombi en `SunflowerZombie` y `CabbagepultZombie` (`test_sprite_shader_material_groups.py`), y los contratos de Booty, ChatInput, LevelDisplay y Shovel.

## Pendiente antes de considerar la validación final

- Repetir la prueba visual del sol en el Editor: la ventana abrió la escena temporal, pero el área de visualización del Editor quedó en blanco y no permitió confirmar visualmente la iluminación/animación. No se presenta como prueba visual superada.
- Verificar una build de juego después de la prueba visual.

No se modificaron curvas para ocultar defectos ni se eliminaron assets originales. Los artefactos temporales usados para la comprobación se retiran después de validar; no se incluye ningún build APK en este cambio.
