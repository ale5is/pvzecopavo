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
| Plantas y partes vegetales | `AMaterial_P2Lit` | `LitPlantShader` | Restaura el shader URP 2D original, con ángulos en radianes, máscaras, textura de ojos y normales 2D. |
| Variantes especiales | `AMaterial_P2Lit2` | `LitPlantShader2` | Se conserva; su shader también procesa los ángulos directamente como radianes. |
| Sprites base animados / zombis | `AMaterialBaseLit`, `BaseUnitLitShaderMat` | `LitBaseShaderRadians` | Conserva el render unlit/base de `LitBaseShader`, pero interpreta las curvas angulares como radianes. |
| Moneda de oro y plata | `CollectibleCoinLitRadians` | `LitBaseShaderRadians` | Material propio para no cambiar el shader compartido por plantas y zombis. |
| Sol | `CollectibleSunLitRadians` | `LitBaseShaderRadians` | Material propio; mantiene las tres partes del sol separadas y animadas. |

`LitBaseShaderRadians` es una variante explícita de `LitBaseShader`: solo cambia el nombre del shader y elimina la conversión `radians()` en las dos entradas angulares. No se mezclan los pases URP 2D de plantas con el pase unlit base. Los clips, controladores, sprites y jerarquías no se modificaron.

## Archivos y referencias cambiados

- `Assets/Shader/LitBaseShaderRadians.shader` y `.meta`.
- `Assets/Material/CollectibleCoinLitRadians.mat` y `.meta`.
- `Assets/Material/CollectibleSunLitRadians.mat` y `.meta`.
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

## Pendiente antes de considerar la validación final

- Prueba visual en Editor con plantas, zombis, moneda de oro, moneda de plata y sol; comprobar iluminación 2D, ojos, máscaras, giros, escalas, alpha y visibilidad.
- Ejecutar una prueba visual en escena con plantas, zombis, moneda de oro, moneda de plata y sol; comprobar iluminación 2D, ojos, máscaras, giros, escalas, alpha y visibilidad.
- Verificar una build de juego después de la prueba visual.

No se modificaron curvas para ocultar defectos ni se eliminaron assets originales. No se hizo commit ni push en esta fase de auditoría.
