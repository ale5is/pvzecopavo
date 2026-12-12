# Auditoría y reparación de compatibilidad de shaders y animaciones (soles y monedas)

## Alcance y seguridad

- Rama de partida: `repair/full-project-audit`.
- Rama secundaria: `repair/sun-coin-shader-animation-audit`.
- `main` no se modificó.
- No se ejecutaron compilaciones ni pruebas visuales en Unity.
- Este informe distingue reparación estática confirmada de validación visual pendiente.

## Reparación aplicada

### Material compartido por monedas de oro y plata

Se cambió en `Assets/Material/AMaterial_P2Lit.mat` la referencia de shader que apuntaba al GUID `0f8dde6799496db42ab8e8cd10c34d2e` (sin fuente shader correspondiente dentro de los shaders versionados del proyecto) para utilizar el shader existente `LitBaseShader`, GUID `88f3dbf9bf1f1bb468c2ba8e536c0fe0`.

La sustitución se eligió comparando las curvas reales de los clips con las propiedades que declara y procesa `LitBaseShader`; no fue una elección basada solo en el nombre del shader.

**Bindings comprobados:**
- Oro, `Assets/AnimationClip/normal_1.anim` (GUID `5829ac4f5e641144484b8e166d320d1f`): `material._ScaleX`, `material._ScaleY`, `material._IsVisible`, `material._Alpha`, `material._AngleX`, `material._AngleY` en `COINGLOW`, `COIN_BLACK_GOLD`, `COIN_GOLD_DOLLAR` y `COIN_SHADING`; además anima `m_LocalPosition.x/y/z` de las cuatro capas.
- Plata, `Assets/AnimationClip/normal_2.anim` (GUID `b717eaba296bcd64bb39f8031849d7f3`): las mismas propiedades de material en `COINGLOW`, `COIN_BLACK`, `COIN_SILVER_DOLLAR` y `COIN_SHADING`; además anima sus posiciones locales.
- `LitBaseShader` declara y usa `_ScaleX`, `_ScaleY`, `_AngleX`, `_AngleY`, `_Alpha` y `_IsVisible`. En el fragment shader, `clip(_IsVisible + 0.5)` aplica la visibilidad animada; el vertex shader aplica escalado y rotación. `_Alpha` controla la transparencia.

**Integridad de prefabs:**
- `Goldcoin.prefab` conserva sus cuatro SpriteRenderer/capas; los cuatro asignan el material `AMaterial_P2Lit`.
- `Silvercoin.prefab` conserva sus cuatro SpriteRenderer/capas; los cuatro asignan el mismo material.
- No se cambiaron sprites, jerarquías, sorting orders, clips ni controladores.

### Sol

- `Assets/GameObject/Sun.prefab` utiliza `BaseUnitLitShaderMat`, que ya referencia `LitBaseShader`.
- `Assets/AnimationClip/anim_idel.anim` (GUID `ee249398b00954e4ead51e329ec6b59a`) anima en `SUN1`, `SUN2` y `SUN3`: `material._AngleX`, `material._AngleY`, `material._ScaleX`, `material._ScaleY`, `material._IsVisible`, `material._Alpha`, además de `m_LocalPosition.x/y/z`.
- `LitBaseShader` ya implementa esos bindings, incluido `clip(_IsVisible + 0.5)`. No se cambió el material ni el clip del sol.
- El cambio preexistente de `LitBaseShader.shader` en la rama de auditoría evita multiplicar el RGB por mapas de máscara/normal que el pase unlit no utiliza como iluminación. No equivale a implementar iluminación 2D real.

## Inventario de compatibilidad verificado en este alcance

| Objeto | Clip/controlador | Propiedades animadas | Shader/material | Estado |
|---|---|---|---|---|
| Sol | `anim_idel` / `Sun_Controller` | Ángulos, escalas, alpha, visibilidad y posición | `BaseUnitLitShaderMat` → `LitBaseShader` | Contrato de propiedades compatible; sin prueba visual |
| Moneda oro | `normal_1` / `GoldCoin_Controller` | Ángulos, escalas, alpha, visibilidad y posición en 4 capas | `AMaterial_P2Lit` → `LitBaseShader` (reparado) | Referencia corregida; sin prueba visual |
| Moneda plata | `normal_2` / `SilverCoin_Controller` | Ángulos, escalas, alpha, visibilidad y posición en 4 capas | `AMaterial_P2Lit` → `LitBaseShader` (reparado) | Referencia corregida; sin prueba visual |

## Riesgos y límites restantes

1. La reparación del material es estáticamente coherente con las curvas y las propiedades del shader, pero requiere abrir el proyecto en Unity y comprobar visualmente giro, escala, desaparición, alpha y glow en Windows y Android.
2. No se ha terminado el inventario de todos los clips/materiales del juego (plantas, zombis, fuego, explosiones, partículas, luces, FX FlashTools y UI). No se debe interpretar esta tabla como una auditoría global del proyecto.
3. Los shaders FlashTools restaurados y sus variantes deben validarse por separado en URP; no se reasignaron a monedas ni soles.
4. No se alteraron las curvas originales ni se eliminaron capas para ocultar síntomas.

## Comparación con main

La comparación de referencias consultada anteriormente mostró `repair/full-project-audit` 1030 commits por delante y 0 detrás de `main`. Los prefabs y controladores de sol/monedas inspeccionados eran iguales entre las ramas. Esta rama secundaria contiene la reparación localizada del material de monedas y este informe; `main` permanece intacto.

## Estado final

**Reparación estática del shader de monedas aplicada; sol conservado con shader compatible.** Clips, controladores, jerarquías, sprites y cuatro capas por moneda permanecen sin cambios. La compilación y validación visual en Unity siguen pendientes y no se han simulado ni declarado exitosas.
