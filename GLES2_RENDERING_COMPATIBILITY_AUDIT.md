# Auditoría de compatibilidad GLES2 — PvZ EcoPavo

**Proyecto:** `ale5is/pvzecopavo`  
**Rama:** `refactor/architecture-audit`  
**Unity:** 2022.3.62f3  
**URP:** 14.0.12  
**Estado:** auditoría estática ampliada y configuración inspeccionada; compilación GLES2 y prueba en dispositivo pendientes. No se modificaron shaders, materiales, escenas ni prefabs de gameplay.

## 1. Resultado ejecutivo

La migración GLES2 es viable para investigarse sobre la versión actual de URP; no hay evidencia para descartar URP 14.0.12 como bloqueo absoluto. La documentación de URP 14 registra correcciones específicas para GLES2 (fallback de cascadas de sombras y prepass de profundidad en dispositivos GLES). Unity 2022.3 mantiene GLES2 como API Android obsoleta, por lo que debe tratarse como plataforma heredada y probarse en dispositivos reales.

El proyecto **todavía no tiene GLES2 habilitado**: Android está configurado con selección automática y las APIs Vulkan y OpenGLES3. La auditoría nueva de los 58 shaders encontró 9 archivos con bloqueos estáticos, 47 que necesitan revisión/compilación y 2 sin bloqueos estáticos detectados. De esos 9, dos bloqueos están confirmados en materiales usados por prefabs del juego: `LitPlantShader2` y `Shader Graphs_CausticEffect`.

El otro hallazgo estructural importante es que los seis perfiles URP usan `UniversalRendererData`, aunque el proyecto conserva `Light2D` y shaders con pases `Universal2D`/iluminación 2D. No hay un asset `Renderer2DData` en `Assets`. La restauración de las luces y la migración GLES2 deben resolver primero qué renderer debe procesar el gameplay 2D.

## 2. Configuración Android y URP encontrada

### 2.1 API gráfica

En `ProjectSettings/ProjectSettings.asset`:

- `m_Automatic: 1`: Auto Graphics API está activado.
- `m_APIs: 150000000b000000`: lista serializada de IDs 21 y 11, Vulkan y OpenGLES3.
- No aparece el ID 8 (OpenGLES2).
- `AndroidMinSdkVersion: 22`.
- `m_ActiveColorSpace: 1` (Linear).

La enumeración de Unity identifica OpenGLES2, OpenGLES3 y Vulkan como APIs distintas. La tabla oficial de compatibilidad Android de Unity 2022.3 marca OpenGL ES 2.0 como compatible y explica que los proyectos nuevos no lo incluyen por defecto: hay que desactivar Auto Graphics API y añadir OpenGLES2 manualmente. La configuración actual no demuestra que el juego compile ni ejecute en GLES2.

### 2.2 Calidad Android efectiva

`ProjectSettings/QualitySettings.asset` define Android con calidad predeterminada índice 2 (`Medium`). `m_CurrentQuality: 5` es la calidad seleccionada para el Editor, no la calidad Android efectiva. `GraphicsSettings.asset` tiene un pipeline global `Ultra`, pero el override de calidad Android selecciona `Medium_PipelineAsset`.

El perfil Medium inspeccionado contiene:

| Propiedad | Valor serializado | Efecto |
|---|---:|---|
| Opaque Texture | 1 | Necesaria para los shaders SWF que leen `_CameraOpaqueTexture` |
| Depth Texture | 0 | No solicitada en este perfil |
| HDR | 0 | Desactivado |
| MSAA | 1 | Valor serializado; no reinterpretar sin enum/Editor |
| Render Scale | 1 | Escala 1.0 |
| Main Light Shadows | 1 | Activadas |
| Additional Lights Rendering Mode | 1 | Per Pixel en URP 14 |
| Additional Lights Per Object Limit | 1 | Máximo configurado por objeto |
| Additional Light Shadows | 1 | Activadas |
| Soft Shadows | 0 | Desactivadas |
| SRP Batcher | 1 | Activado |

Los seis perfiles (`Very Low`, `Low`, `Medium`, `High`, `Ultra`, `Very High`) mantienen Opaque Texture activada y HDR desactivado. No se deben modificar estos valores globalmente solo para resolver un shader: los efectos SWF dependen de la textura opaca.

## 3. Desajuste de renderer 2D

Los seis assets `*_PipelineAsset_ForwardRenderer.asset` usan el script GUID de `UniversalRendererData` (`de640fe3d0db1804a85f9fc8f5cadab6`). No se encontró un asset `Renderer2DData` dentro de `Assets`; tampoco hay Renderer Features configuradas en esos seis assets.

Sin embargo, el proyecto contiene:

- Componentes `Light2D` en `Star`, `Zombie_jackson`, portales y otros prefabs.
- `LitPlantShader2.shader` con pases `Universal2D` y `NormalsRendering`, además de un pase `UniversalForward` de fallback.
- Includes `Core2D.hlsl`, `LightingUtility.hlsl`, `CombinedShapeLightShared.hlsl` y `NormalsRenderingShared.hlsl`.

En URP 14, la clase `Light2D` se describe como una luz 2D que se usa con el 2D Renderer. El pase `Universal2D` de un shader es el que procesa contribuciones de luces 2D; un Universal Renderer no equivale a un Renderer 2D. Por ello, el proyecto no tiene configurado el renderer requerido para que sus luces 2D funcionen como están diseñadas. El pase `UniversalForward` de fallback puede seguir dibujando el objeto, pero no sustituye la iluminación 2D.

**Decisión pendiente antes de refactorizar:** comprobar en Editor el resultado actual de `Star`, `SplitPea`, `GloomShroom`, `Zombie_jackson` y portales. Si la iluminación 2D es requisito, crear y asignar `Renderer2DData` en los perfiles necesarios. Si el proyecto también necesita render 3D, conservar un Universal Renderer adicional y seleccionar renderer por cámara; no reemplazar todos los renderers sin auditar las escenas.

## 4. Auditoría de los 58 shaders

El nuevo informe generado por CI es `10-gles2-shader-compatibility.csv`. Clasificación estática:

| Estado | Cantidad | Interpretación |
|---|---:|---|
| BLOCKER | 9 | Target explícito 3.0+ o textura array/feature no disponible en GLES2 |
| REVIEW | 47 | Requiere revisión de renderer, stencil, instancing, textura opaca o compilación |
| NO-STATIC-BLOCKER-FOUND | 2 | No se encontró un bloqueo estático; no es certificación de compatibilidad |

### 4.1 Bloqueos confirmados en contenido usado

| Shader | Motivo | Material | Uso serializado |
|---|---|---|---|
| `LitPlantShader2.shader` | Tres pases con `#pragma target 3.0`; macros/variantes de instancing | `AMaterial_P2Lit2.mat` | `SplitPea.prefab`, `GloomShroom.prefab` |
| `Shader Graphs_CausticEffect.shader` | `#pragma target 3.5`; propiedades/uso de `Texture2DArray` | `CausticEffectMat.mat` | `BackYard.prefab`, `CustomYard.prefab` |

No basta con bajar el número del target: debe existir un camino GLES2 real que mantenga la apariencia y el contrato de propiedades.

**LitPlantShader2:** tiene pases `Universal2D`, `NormalsRendering` y `UniversalForward`. Para GLES2 necesita una variante no instanciada con target compatible, y el camino 2D debe ejecutarse en un Renderer2DData. Mantener propiedades y referencias del material: `_MainTex`, `_MaskTex`, `_NormalMap`, `_EyeTex`, `_UseEyeTex`, `_GrayScale`, `_Brightness`, `_OpenGray`, `_OpenSolid`, `_SolideColor`, `_Color`, `_RendererColor`, `_Flip`, `_AlphaTex`, `_EnableExternalAlpha`, `_AngleX`, `_AngleY`, `_ScaleX`, `_ScaleY` y `_Alpha`. No quitar normal maps, máscara, ojos ni control de visibilidad para conseguir que compile.

**CausticEffect:** requiere una variante GLES2 sin texturas 2D Array ni target 3.5. Preservar el efecto de agua/caústicas y las propiedades serializadas del material. Mantener el shader de alta calidad para GLES3/Vulkan si se desea; el fallback no debe reemplazarlo en todas las plataformas.

### 4.2 Bloqueos estáticos sin uso confirmado

| Shader | Evidencia | Tratamiento |
|---|---|---|
| `LitPlantShader.shader` | Tres pases target 3.0 e instancing; sin material ni referencia de prefab/escena encontrada | Candidato a huérfano; revisar `Shader.Find` y asignaciones dinámicas antes de retirar |
| `Shader Graphs_RollingFog.shader` | Target 3.5 y Texture2DArray; `FogMaterial.mat` no tiene referencia serializada en escena/prefab | Candidato a huérfano; no confundir con el CausticEffect usado |
| `TMP_SDF.shader` | Target 3.0; sin material directo | Comprobar TMP Settings/fallbacks |
| `TMP_SDF SSD.shader` | Target 3.0; sin material directo | Comprobar TMP Settings/fallbacks |
| `TMP_SDF-Surface-Mobile.shader` | Target 3.0; sin material directo | Comprobar TMP Settings/fallbacks |
| `TMP_SDF Overlay.shader` | Target 3.0; sin material directo | Comprobar TMP Settings/fallbacks |
| `TMP_SDF-Surface.shader` | Target 3.0; sin material directo | Comprobar TMP Settings/fallbacks |

La ausencia de referencias directas no prueba que un shader sea descartable: TMP, SWF y recursos pueden cargarse por código o desde `Resources`. No eliminar estos archivos hasta comprobar los caminos de carga.

### 4.3 Shaders usados que requieren compilación real

- `MyBaseShader.shader`: target 2.0; no se detectó bloqueo estático.
- `LitBaseShader.shader`: target 2.0; no se detectó bloqueo estático.
- `Unlit_GameUnitShader.shader`: sin target explícito; material `BaseUnitShader_Mat.mat` usado por `JellyShroom.prefab`.
- TextMeshPro: `TextMeshPro_Mobile_Distance Field.shader`, `TextMeshPro_Distance Field.shader`, `TextMeshPro_Sprite.shader` y `TMP_SDF-Mobile.shader` tienen materiales; varios usan stencil y/o macros de instancing. Los shaders sin target explícito siguen sin estar certificados.
- FlashTools/SWF: `swfsimpleshader`, `swfsimplegrabshader`, `swfmaskedgrabshader`, `swfincrmaskshader`, `swfdecrmaskshader` y `swfmaskedshader`. Los shaders Grab usan Opaque Texture; el perfil Medium ya la tiene activada. Los shaders de máscara usan stencil. Los materiales generados bajo `Assets/Resources/materials/generated` deben conservarse hasta auditar la carga dinámica de FTRuntime.

## 5. Ruta de remediación para una migración única

1. **Cerrar renderer 2D:** identificar qué cámaras/escenas requieren `Light2D` y `Universal2D`; crear `Renderer2DData` y asignarlo a las cámaras/perfiles adecuados. Mantener UniversalRenderer para contenido 3D si se necesita.
2. **Resolver shaders usados:** crear fallback GLES2 para `LitPlantShader2` y `CausticEffect`; conservar las variantes GLES3/Vulkan y los contratos de materiales. No modificar los materiales originales hasta que el fallback se haya validado.
3. **Revisar huérfanos:** `LitPlantShader`, `RollingFog` y los cinco TMP target 3.0. Comprobar TMP Settings, fallback fonts, `Shader.Find`, `Resources.Load` y carga de SWF antes de eliminar o excluir.
4. **Configurar API de prueba:** añadir OpenGLES2 (ID 8) como API Android de prueba junto a Vulkan/OpenGLES3; desactivar Auto Graphics API solo si el flujo de build lo requiere. No quitar GLES3/Vulkan durante la primera validación.
5. **Compilar shaders para GLES2:** obtener el log completo de ShaderCompilerPlatform GLES20, sin tratar warnings como éxito. Resolver todos los errores de shader, variantes faltantes y materiales magenta.
6. **Pruebas visuales/funcionales:** BackYard, CustomYard, SplitPea, GloomShroom, JellyShroom, SWF/FlashTools, TMP, máscaras/stencil, Opaque Texture, sombras, sorting layers y todas las luces 2D.
7. **Prueba en dispositivo GLES2 real:** validar límites de textura, stencil, precisión, memoria, rendimiento y diferencias visuales; registrar GPU/driver/API efectiva con `SystemInfo.graphicsDeviceType`.

## 6. Evidencia y límites

- Auditoría estática ampliada: [run 49036779776](https://github.com/ale5is/pvzecopavo/actions/runs/49036779776), conclusión `success`.
- Artefacto con 26 informes y `10-gles2-shader-compatibility.csv`: [artifact 16643590386](https://github.com/ale5is/pvzecopavo/actions/runs/49036779776/artifacts/16643590386).
- El informe nuevo incluye target, requires, renderer inclusions/exclusions, instancing, texture arrays, derivadas/LOD, opaque texture, stencil, material y assets que usan cada material.
- La auditoría de Unity Editor estructural está registrada en `ARCHITECTURE_AUDIT_CLOSURE.md`; no se ejecutó un build GLES2.
- No se cambió ningún shader, material, escena, prefab ni configuración gráfica de gameplay. No se ejecutaron pruebas visuales ni dispositivo GLES2.

**Estado:** el análisis ya identifica los shaders usados que bloquean GLES2 y el desajuste de renderer. La migración no está lista para integrarse hasta resolver el renderer 2D, preparar los dos fallbacks usados y superar compilación y pruebas GLES2 reales.


## 7. Referencias oficiales

- [Unity 2022.3 — Android requirements and compatibility](https://docs.unity.cn/2022.3/Documentation/Manual/android-requirements-and-compatibility.html): OpenGL ES 2.0 figura como compatible; los proyectos nuevos no lo incluyen por defecto y se añade desactivando Auto Graphics API.
- [URP 14.0 — Changelog](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/changelog/CHANGELOG.html): incluye correcciones específicas de GLES2/GLES en la rama 14.x.
- [URP 14.0 — Light2D API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/api/UnityEngine.Rendering.Universal.Light2D.html): define Light2D como luz 2D utilizada con el 2D Renderer.
- [URP 14.0 — 2D Renderer Data](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/2DRendererData-overview.html): configuración del renderer y de la iluminación 2D.
