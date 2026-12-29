# Auditoría de compatibilidad GLES2 — PvZ EcoPavo

**Proyecto:** `ale5is/pvzecopavo`  
**Rama:** `refactor/architecture-audit`  
**Unity:** 2022.3.62f3  
**URP:** 14.0.12  
**Estado:** Renderer2D configurado; cinco shaders activos compilados en un Android GLES2 probe con Unity 2022.3.62f3 (0 errores). Falta validación visual en dispositivo GLES2 y Play Mode.

## 1. Resultado ejecutivo

La migración GLES2 es viable para investigarse sobre la versión actual de URP; no hay evidencia para descartar URP 14.0.12 como bloqueo absoluto. La documentación de URP 14 registra correcciones específicas para GLES2 (fallback de cascadas de sombras y prepass de profundidad en dispositivos GLES). Unity 2022.3 mantiene GLES2 como API Android obsoleta, por lo que debe tratarse como plataforma heredada y probarse en dispositivos reales.

El proyecto **todavía no tiene GLES2 habilitado**: Android está configurado con selección automática y las APIs Vulkan y OpenGLES3. La auditoría estática más reciente indexó 55 shaders: 9 con bloqueos estáticos, 43 que requieren revisión manual y 2 sin bloqueos detectados. Dos de los nueve (`LitPlantShader2` y `Shader Graphs_CausticEffect`) ya tienen fallback integrado y compilado; los otros siete siguen pendientes. El clasificador estático aún marca los dos integrados porque no interpreta el segundo SubShader como fallback validado.

El desajuste de renderer 2D ya está corregido en la rama: se creó `Assets/Settings/PvZ_Renderer2DData.asset`, se añadió como renderer secundario índice 1 a los seis perfiles URP y se asignó ese índice a la cámara de `level0`. `UniversalRenderer` permanece como renderer predeterminado índice 0. `ProjectAuditRunner` verifica esta configuración y el blend style Multiply que usan las luces existentes.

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

Los seis perfiles URP conservan `UniversalRendererData` en el índice 0 y comparten `Assets/Settings/PvZ_Renderer2DData.asset` en el índice 1. El renderer 2D no reemplaza el renderer forward predeterminado.

Sin embargo, el proyecto contiene:

- Componentes `Light2D` en `Star`, `Zombie_jackson`, portales y otros prefabs.
- `LitPlantShader2.shader` con pases `Universal2D` y `NormalsRendering`, además de un pase `UniversalForward` de fallback.
- Includes `Core2D.hlsl`, `LightingUtility.hlsl`, `CombinedShapeLightShared.hlsl` y `NormalsRenderingShared.hlsl`.

En URP 14, la clase `Light2D` se describe como una luz 2D que se usa con el 2D Renderer. El pase `Universal2D` de un shader es el que procesa contribuciones de luces 2D; un Universal Renderer no equivale a un Renderer 2D. Por ello, el proyecto no tiene configurado el renderer requerido para que sus luces 2D funcionen como están diseñadas. El pase `UniversalForward` de fallback puede seguir dibujando el objeto, pero no sustituye la iluminación 2D.

**Configuración aplicada:** `ConfigurePvZRenderer2D.Apply` creó el asset con el blend style Multiply por defecto, lo agregó a los seis perfiles y asignó renderer index 1 a la cámara de `level0`. `ProjectAuditRunner.AuditRenderer2DConfiguration` abrió la escena y comprobó los seis perfiles, el mismo asset compartido, el default index 0 y la cámara en index 1; resultado `0` fallos. Las pruebas visuales de `Star`, `SplitPea`, `GloomShroom`, `Zombie_jackson` y portales siguen pendientes.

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

1. **Cerrar renderer 2D:** **PASS en configuración de Editor**. Los seis perfiles comparten `Renderer2DData` en índice 1, `UniversalRenderer` queda en índice 0 y la cámara de `level0` selecciona índice 1. La validación visual/Play Mode sigue pendiente.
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
- La auditoría de Unity Editor estructural y el gate de configuración Renderer2D están registrados en `AuditReports/00-summary.md` y `ARCHITECTURE_AUDIT_CLOSURE.md`.
- Se modificaron seis URP assets y el renderer index de la cámara en `level0`; no se cambió la API gráfica Android del proyecto. No se ejecutaron todavía pruebas visuales ni dispositivo GLES2.

**Estado:** el análisis ya identifica los shaders usados que bloquean GLES2 y el desajuste de renderer. La migración no está lista para integrarse hasta resolver el renderer 2D, preparar los dos fallbacks usados y superar compilación y pruebas GLES2 reales.


## 7. Referencias oficiales

- [Unity 2022.3 — Android requirements and compatibility](https://docs.unity.cn/2022.3/Documentation/Manual/android-requirements-and-compatibility.html): OpenGL ES 2.0 figura como compatible; los proyectos nuevos no lo incluyen por defecto y se añade desactivando Auto Graphics API.
- [URP 14.0 — Changelog](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/changelog/CHANGELOG.html): incluye correcciones específicas de GLES2/GLES en la rama 14.x.
- [URP 14.0 — Light2D API](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/api/UnityEngine.Rendering.Universal.Light2D.html): define Light2D como luz 2D utilizada con el 2D Renderer.
- [URP 14.0 — 2D Renderer Data](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/2DRendererData-overview.html): configuración del renderer y de la iluminación 2D.


## 4.4 Contratos concretos de los dos shaders usados

### CausticEffect: fallback manual reproducible

Se inspeccionaron `CausticEffectMat.mat`, ambos prefabs consumidores y el shader generado:

- No hay archivo fuente `.shadergraph` en el repositorio; solo está `Assets/Shader/Shader Graphs_CausticEffect.shader`. No se puede editar el grafo original desde Shader Graph sin recuperar ese archivo.
- El material usa la textura `Assets/Texture2D/pool_caustic_effect.png` en la propiedad `_SampleTexture2D_d8d34466f5714a48a7a8cb8d46a4e209_Texture_1`. `_MainTex` está vacío y usa el default blanco.
- Valores de material que sí afectan al shader: `_WorldSpace=0`, `_FogSize=1.2`, `_FogColor=(0,0.67526317,1,1)`, `_Fog_Speed=(0.05,-0.05,0,0)`, `_Speed2=(0.05,-0.2,0,0)`, `_Scale=(1,0.6,0,0)`.
- Los objetos consumidores se llaman `pool_caustic_effect` y son `SpriteRenderer` en `BackYard.prefab` y `CustomYard.prefab`. Ambos usan el mismo material.
- El fragment shader solo muestra dos muestras 2D multiplicadas y tintadas; las propiedades `unity_Lightmaps`, `unity_LightmapsInd` y `unity_ShadowMasks` son declaraciones ocultas de arrays añadidas por el shader generado y no se muestrean en el fragment actual.

La sustitución preparada es un shader manual multi-API que conserve las propiedades visibles del material y dos subshaders: uno GLES2 con `#pragma target 2.0`, `#pragma only_renderers gles`, `sampler2D/tex2D` y sin declaraciones de arrays; otro para GLES3/Vulkan que conserve el shader actual de alta calidad. La lógica de fragment del fallback debe seguir este contrato (no cambiar UV ni velocidades):

```hlsl
float2 baseUV = lerp(
    input.uv * float2(_Scale.x, _Scale.y),
    input.positionWS.xz / max(abs(_FogSize), 0.001),
    saturate(_WorldSpace)
);
float time = _Time.y;
float2 uv1 = baseUV + _Fog_Speed.xy * time;
float2 uv2 = baseUV + _Speed2.xy * time;
half3 caustics =
    tex2D(_MainTex, uv1).rgb *
    tex2D(_SampleTexture2D_d8d34466f5714a48a7a8cb8d46a4e209_Texture_1, uv2).rgb;
return half4(caustics * _FogColor.rgb, 1.0);
```

El shader nuevo debe conservar `RenderPipeline=UniversalPipeline`, `Queue=Geometry`, `RenderType=Opaque`, `Cull Back`, `ZWrite On`, `ZTest LEqual` y un pase `UniversalForward`. Si los objetos se van a dibujar por Renderer2DData, debe agregarse también un pase compatible con ese renderer; no asumir que `UniversalForward` será suficiente allí. Al reemplazar el shader del material, conservar sus valores y la textura `pool_caustic_effect.png`; no asignar otra textura ni copiar valores de otro material.

### LitPlantShader2: límite de texturas y ruta GLES2

El pase `Universal2D` declara cuatro texturas propias (`_MainTex`, `_MaskTex`, `_EyeTex`, `_AlphaTex`) y el include `CombinedShapeLightShared.hlsl` aporta hasta cuatro texturas de blend style (`_ShapeLightTexture0..3`). El peor caso del pase iluminado es ocho unidades de textura, justo el mínimo GLES2; hay que verificar el número de unidades reales y las variantes activas en el dispositivo objetivo.

- El pase `NormalsRendering` usa `_MainTex` y `_NormalMap`; no suma las cuatro shape lights.
- El pase `UniversalForward` es fallback no iluminado y usa las texturas propias.
- No hay `UNITY_INSTANCING_BUFFER_START` ni `UNITY_ACCESS_INSTANCED_PROP`; las macros de instancia no transportan propiedades personalizadas. La variante GLES2 puede ser no instanciada, pero debe conservar el pase 2D y el pase de normales.
- Los cuatro `USE_SHAPE_LIGHT_TYPE_0..3` son variantes explícitas. Si el dispositivo queda corto de unidades, la cantidad de blend styles solo se puede reducir después de inventariar los `blendStyleIndex` de todas las luces y confirmar el aspecto; no desactivar estilos a ciegas.

La primera prueba de migración debe ser una variante GLES2 con target 2.0 y sin instancing, manteniendo el HLSL de iluminación 2D, máscaras, ojos, alpha externo y normal map. El target se debe validar con el compilador GLES20; si `CombinedShapeLightShared` o las unidades de textura impiden compilar, preparar una variante de menos blend styles con equivalencia visual documentada. No sustituir directamente por un shader unlit.



## 4.5 FlashTools/SWF: no certificar ni eliminar materiales antes de recuperar los clips

El subsistema `FTRuntime` no tiene sus datos de animación completos en el repositorio. `SwfClipAsset` existe como clase, pero no hay instancias ScriptableObject rastreables; los dos clips asignados a `Zombie_digger/Digger_rising_dirt` y `level0/New/Zombie_boss.fla._Stage_` apuntan a GUIDs ausentes. `DiggerZombie.MoveOut()` llama a `SwfClipController.GotoAndPlay(0)` sobre el renderer de `Digger_rising_dirt`, por lo que es una dependencia de gameplay, no un recurso decorativo prescindible.

`SwfClipAsset` almacena materiales por frame; `SwfClip` cambia `MeshRenderer.sharedMaterials` y aplica por `MaterialPropertyBlock` las propiedades `_Tint`, `_MainTex`, `_AlphaTex` y `_ExternalAlpha`. Los materiales de `Assets/Resources/materials/generated` tienen pocas o ninguna referencia directa en escena/prefab porque los clips que debían referenciarlos están ausentes. Mantener los 140 materiales generados hasta recuperar los clips y construir el mapa real material-por-frame.

Antes de certificar GLES2 para FlashTools:

- Restaurar los dos `SwfClipAsset` perdidos y resolver los campos nulos `DoomCloud`, `Fire`, `Spalsh` del prefab EFObj.
- Verificar que todos los shaders SWF conserven las cuatro propiedades del bloque y los modos de mezcla/máscara.
- Compilar `swfsimplegrabshader` y `swfmaskedgrabshader` con Opaque Texture activada (Medium ya la solicita).
- Compilar `swfincrmaskshader`, `swfdecrmaskshader` y `swfmaskedshader` y validar stencil, sorting y alpha split en un dispositivo GLES2.
- No concluir que un shader o material generado está sin uso solo porque no tenga una referencia serializada en escena/prefab mientras falten los assets de clip.


## Android Graphics API baseline (ProjectSettings cross-check)

`ProjectSettings/ProjectSettings.asset` has `m_BuildTargetGraphicsAPIs` for Android with automatic selection enabled and serialized API IDs `21` and `11` (Unity `GraphicsDeviceType.Vulkan` and `OpenGLES3`). `OpenGLES2` (ID `8`) is not present in the stored list. Therefore the shader audit is a **GLES2 compatibility target**, not proof that the current Android player is configured to launch on GLES2. If GLES2 support is required, explicitly enable it in Player Settings after resolving the shader blockers, then validate on an actual GLES2 device/emulator; do not infer runtime support from a static shader scan.


## 4.6 Refinamiento del presupuesto GLES2 de LitPlantShader2 y remapeo Light2D

Se contrastó el código HLSL con la fuente oficial de URP 14 en la rama Unity 2022.3:
- Core2D.hlsl solo añade las propiedades instanciadas del SpriteRenderer bajo UNITY_INSTANCING_ENABLED; no declara texturas array.
- LightingUtility.hlsl declara cada _ShapeLightTexture0..3 como TEXTURE2D + sampler separado.
- CombinedShapeLightShared.hlsl muestrea cada textura con SAMPLE_TEXTURE2D; no usa TEXTURE2D_ARRAY ni tex2Dlod.
- El GUID oficial de Light2D.cs.meta para URP 14/Unity 2022.3 es 073797afb82c5a1438f328866b10b3f0, que coincide con el destino del mapa de remapeo de los seis componentes.

Se inspeccionaron los seis componentes Light2D que el Editor había reportado como missing script: ambos portales, Star, dos luces de Zombie_jackson y una de Zombie_digger. Los seis tienen m_BlendStyleIndex: 0. Los scripts revisados (GobalLight, Lightning) cambian intensidad/efectos, no cambian el blend style. El pase Universal2D de LitPlantShader2 declara cuatro texturas propias (_MainTex, _MaskTex, _EyeTex, _AlphaTex) más las shape lights; con el único estilo observado, el uso efectivo de texturas sería cinco (4 material + 1 luz), en vez del peor caso de ocho (4+4). El pase NormalsRendering usa _MainTex y _NormalMap.

**Variante GLES2 candidata, pendiente de compilación real:**
- Mantener los tres pases Universal2D, NormalsRendering y UniversalForward.
- Cambiar #pragma target 3.0 a #pragma target 2.0 en cada pase GLES2.
- Omitir #pragma multi_compile_instancing en GLES2; no hay propiedades de material personalizadas instanciadas y Core2D solo usa instancing para color/flip del SpriteRenderer.
- Para el subshader GLES2, compilar solo USE_SHAPE_LIGHT_TYPE_0 después de verificar que no hay luces dinámicas con estilos 1–3. Mantener la variante de alta calidad de GLES3/Vulkan con los cuatro estilos si se desea.
- Conservar máscara, ojos, alpha externo, normal map, sorting, blend y todos los nombres/valores de material. No reemplazar por un shader unlit.

Esta reducción del presupuesto es una hipótesis de trabajo fundada en los seis Light2D serializados y los scripts de iluminación revisados; no es certificación. Antes de retirar variantes 1–3, un escaneo final debe recorrer prefabs/escenas cargadas y cualquier factory de luces en runtime. Después, compilar GLES20 y validar Star, Zombie_jackson, portales, SplitPea y GloomShroom en el Renderer2D real. La documentación de Unity confirma que las luces 2D y los renderers 2D no afectan a renderers 3D y requieren el 2D Renderer.


## 4.7 Separación de blockers activos frente a shaders bloqueantes sin uso demostrado

El CSV de uso de materiales se cruzó con los prefabs/escenas y el código de Fog/TMP. Los nueve resultados BLOCKER del escaneo no equivalen a nueve shaders que se dibujen en el juego:

| Shader marcado BLOCKER | Uso comprobado | Clasificación de migración |
|---|---|---|
| Shader Graphs/CausticEffect | CausticEffectMat está asignado a BackYard.prefab y CustomYard.prefab | RESUELTO: subshader GLES2 `SRPDefaultUnlit` integrado y compilado; GUID conservado |
| LitPlantShader2 | AMaterial_P2Lit2.mat está asignado a GloomShroom.prefab y SplitPea.prefab | RESUELTO EN COMPILACIÓN: fallback GLES2 con `Universal2D`, `NormalsRendering` y `UniversalForward` integrado; blend style 0 compilado; visual pendiente |
| LitPlantShader | 0 materiales, 0 refs de prefab/escena y ninguna referencia de código por nombre encontrada | Sin uso demostrado; no migrar hasta encontrar consumidor runtime |
| Shader Graphs/RollingFog | FogMaterial.mat lo referencia, pero ningún prefab/escena lo usa; Fog.cs crea SpriteRenderers y cambia alpha/sorting, no asigna ese material; subFog.prefab usa otro material | Sin uso demostrado; no migrar hasta encontrar consumidor runtime |
| TMP_SDF / TMP_SDF SSD / TMP_SDF-Surface-Mobile / TMP_SDF Overlay / TMP_SDF-Surface | 0 materiales directos | Copias desktop/surface sin uso demostrado; los materiales activos usan TMP_SDF-Mobile |

Se verificó el shader GUID activo de TextMeshPro: TMP_SDF-Mobile (GUID fe393ace9b354375a9cb14cdbbc28be4) está asignado a los materiales LiberationSans SDF - Drop Shadow y Outline; el primero se usa en level0.unity. Los shaders desktop que el escáner marcó BLOCKER no son los que usa ese material. No cambiar TMP a un shader desktop ni migrar esos cinco archivos por el mero resultado de target 3.0.

**Prioridad real:** los dos fallos que requieren una variante GLES2 con comportamiento preservado son CausticEffect y LitPlantShader2. Los otros siete se mantienen como candidatos de limpieza/confirmación de referencias, no como trabajo de migración activo. Antes de borrar un candidato, volver a buscar Shader.Find/Resources.Load y referencias indirectas en código o AssetBundles.

Los archivos de `Tools/MigrationDrafts` se conservan como fuentes reproducibles. Los dos fallbacks GLES2 y los tres pases unlit compatibles con Renderer2D ya están integrados en los shaders originales bajo `Assets/Shader`; sus archivos `.meta` y GUID no se reemplazaron.


### 4.8 Compatibilidad del pass CausticEffect con Renderer2D y UniversalRenderer

Se inspeccionó la lista de ShaderTagId de URP 14. La pasada de dibujo del Renderer2D acepta SRPDefaultUnlit y Universal2D; no acepta UniversalForward. El DrawObjectsPass del UniversalRenderer también acepta SRPDefaultUnlit junto con UniversalForward/UniversalForwardOnly. Como CausticEffect es un efecto opaco no iluminado (no usa Light2D), el draft cambia su único LightMode de UniversalForward a SRPDefaultUnlit en ambos subshaders: el original de alta calidad y el fallback GLES2. Así se puede dibujar con Renderer2D sin duplicar la lógica del fragment y se conserva compatibilidad con UniversalRenderer. El draft conserva Queue=Geometry, RenderType=Opaque, Cull Back, ZWrite On, ZTest LEqual y LOD 200.

No cambiar el pass a Universal2D: eso implicaría contrato de iluminación 2D que CausticEffect no usa. No dejarlo como UniversalForward si se selecciona Renderer2D, porque el Renderer2D no lo dibujaría. La selección de Renderer2D como renderer de la cámara sigue siendo una decisión separada y debe validarse junto con los prefabs/escena; el shader draft por sí solo no cambia el pipeline asset.


## 4.9 Shaders activos y compatibilidad con Renderer2D

La fuente oficial URP 14/Unity 2022.3 confirma que Render2DLightingPass usa los ShaderTagId SRPDefaultUnlit y Universal2D; no dibuja UniversalForward. DrawObjectsPass de UniversalRenderer sí acepta SRPDefaultUnlit y UniversalForward. Se revisaron los shaders que el inventario de materiales demuestra activos:

| Shader activo | Materiales | LightMode actual | Resultado si level0 pasa a Renderer2D |
|---|---:|---|---|
| MyBaseShader | 1 | SRPDefaultUnlit | Se dibuja en Renderer2D y UniversalRenderer; permanece unlit |
| LitBaseShader | 3 | SRPDefaultUnlit | Se dibuja en ambos renderers; permanece unlit y conserva propiedades serializadas de mask/normal |
| Unlit/GameUnitShader | 1 | SRPDefaultUnlit | Se dibuja en ambos renderers; target 2.0 explícito |
| LitPlantShader2 | 1 | Universal2D + NormalsRendering + UniversalForward | Compatible con Renderer2D por sus pases 2D; necesita el Renderer2D para recibir Light2D |
| CausticEffect | 1 | SRPDefaultUnlit | Integrado en los subshaders de alta calidad y GLES2; aceptado por ambos renderers |
| FlashTools/SwfSimpleGrab | 5 | UniversalForward | No se dibuja; además samplea _CameraOpaqueTexture |
| FlashTools/SwfMaskedGrab | 50 | UniversalForward | No se dibuja; además samplea _CameraOpaqueTexture |

Los shaders TMP y otros FlashTools sin LightMode explícito usan el pass por defecto SRPDefaultUnlit; se mantienen en la lista de prueba de SWF/TMP. RollingFog no tiene uso en escena/prefab demostrado y no debe condicionar el renderer.

### Por qué los dos shaders Grab necesitan una adaptación distinta

Renderer2DData no usa el CopyColor/opaque texture path de UniversalRenderer. Su captura específica se llama _CameraSortingLayerTexture y se activa con m_UseCameraSortingLayersTexture; m_CameraSortingLayersTextureBound define hasta qué sorting layer se copia. El código de Render2DLightingPass hace la copia en el límite de esa sorting layer. Por tanto, no basta con cambiar UniversalForward a SRPDefaultUnlit en SwfSimpleGrab/SwfMaskedGrab: también hay que reemplazar la lectura de _CameraOpaqueTexture por _CameraSortingLayerTexture y configurar el límite de sorting layer para que el fondo capturado sea el mismo que espera el efecto SWF.

### Estado de pipeline y decisión segura

- Los seis URP PipelineAsset conservan UniversalRenderer en index 0 y comparten `PvZ_Renderer2DData` en index 1.
- La cámara principal de `level0.unity` selecciona index 1; los menús y cámaras que no seleccionan índice continúan usando UniversalRenderer.
- Los seis Light2D serializados usan blend style 0; el Renderer2DData configura Multiply en ese índice. La iluminación real requiere prueba visual en Play Mode/dispositivo.

La cámara de gameplay ya usa Renderer2D y los tres shaders unlit activos fueron adaptados a `SRPDefaultUnlit`, que URP 14 acepta también en UniversalRenderer. Permanecen pendientes las rutas SWF Grab (`_CameraOpaqueTexture` frente a `_CameraSortingLayerTexture`), la recuperación de los clips SWF ausentes y la comparación visual de capas/UI/partículas. No se declara completa la migración de todo el contenido por haber compilado estos shaders.


**Aclaración de uso SWF:** los 5 materiales SwfSimpleGrab y 50 SwfMaskedGrab están en Resources, pero el inventario de referencias de assets no encuentra ningún asset serializado que apunte al GUID de SwfClipAsset (b81fe925196120246486013f4073d19b). Los dos clips SWF reportados por Unity están ausentes. FTRuntime recibe los materiales desde SwfClipAsset.Materials; no los busca por nombre en Resources. Por eso esos Grab shaders no se consideran uso activo demostrado hoy. Si se recuperan los clips originales o se importan SWF externos, entonces sí será obligatorio adaptar su captura a _CameraSortingLayerTexture antes de activar Renderer2D.


## 4.10 Explicit target 2.0 en los tres shaders unlit activos (13-12-2026)

La revisión de las fuentes originales detectó una diferencia que el primer generador no cubría: `MyBaseShader` y `LitBaseShader` ya declaran `#pragma target 2.0`, pero `Unlit_GameUnitShader` no declara target. Para no depender del target por defecto del compilador, el borrador `Unlit_GameUnitShader_SRPDefaultUnlit.shader` añade explícitamente `#pragma target 2.0` antes de `#pragma vertex`. No se agrega `only_renderers gles`: el mismo shader debe seguir disponible en GLES3/Vulkan y en el renderer 2D de dispositivos modernos.

Se actualizó `Tools/generate_unlit_renderer2d_drafts.py`:
- exige exactamente un tag `UniversalForward` y lo cambia a `SRPDefaultUnlit`;
- conserva un target existente solo si es exactamente 2.0;
- inserta target 2.0 cuando no existe;
- rechaza targets superiores o múltiples, y exige un único pragma vertex para insertar.

El test actualizado cubre fuentes con target existente, sin target, target 3.0 y tags ausentes/duplicados. El borrador continúa fuera de `Assets`; el shader original no se modificó. **La ejecución CI posterior al cambio está pendiente**, y aun cuando pase solo valida la transformación textual; falta compilación real del shader en Unity para GLES2/GLES3/Vulkan.


## 4.11 Renderer2D aplicado y probe GLES2 reproducible

La configuración de Renderer2D está aplicada mediante `Assets/Editor/ConfigurePvZRenderer2D.cs`:
1. crea `Assets/Settings/PvZ_Renderer2DData.asset` con blend style 0 `Multiply`;
2. añade el mismo asset en renderer index 1 a los seis perfiles URP;
3. conserva `UniversalRenderer` en index 0 y `m_DefaultRendererIndex == 0`;
4. cambia `m_RendererIndex` de la cámara de `level0` a 1;
5. aborta si encuentra un renderer inesperado en index 1 o un perfil que no coincide con los seis assets auditados.

`ProjectAuditRunner.AuditRenderer2DConfiguration` abre `level0`, verifica los seis perfiles, el blend style serializado y la cámara; resultado local: cero fallos. La suite Python cubre el configurador y el gate. La prueba visual de las luces 2D sigue pendiente.

El cambio de Android Graphics APIs continúa sin aplicarse al proyecto. Unity 2022.3 rechaza `OpenGLES2` con el espacio de color `Linear`; el probe usa `Gamma` solo durante el build y restaura el espacio de color original. También restaura la lista serializada de Graphics APIs aun cuando Auto Graphics API estaba activo. La última ejecución compiló cinco shaders activos con `BuildOptions.StrictMode`: `LitPlantShader2` (tres pases), `CausticEffect`, `MyBaseShader`, `LitBaseShader` y `Unlit/GameUnitShader`; resultado `Succeeded`, 0 errores y 18 warnings. Los temporales se eliminaron. El proyecto quedó en Linear y Vulkan/OpenGLES3.

**Orden de migración actual:**
1. Ejecutar Play Mode y validar iluminación blend style 0, normales, sorting layers, transparencias, UI, partículas, cámaras y escena Boot.
2. Ampliar la prueba de shaders a todas las variantes y materiales activos; el probe actual cubre cinco shaders y una luz global style 0.
4. Decidir el cambio de color space de Android a Gamma después de comparar visualmente con Linear en GLES3/Vulkan.
5. Añadir GLES2 a la lista Android solo después de aprobar shaders y color space; probar en un dispositivo GLES2 real.


## 4.12 Validación de borradores en CI (13-12-2026)

El run [49092150393](https://github.com/ale5is/pvzecopavo/actions/runs/49092150393) terminó `success` en el commit de código `f222b1465bc3e262ec6880c9b7f929fcadd26b97`. Pasaron:
- test estático del instalador opt-in Renderer2D/GLES2;
- test y dry-run del generador LitPlantShader2;
- test y dry-run del generador CausticEffect;
- test y dry-run de los tres shaders unlit, incluido target 2.0 explícito para GameUnit;
- validaciones Python de DTO, remapeos YAML, StatsManager y los 29 reportes del proyecto.

Artefacto estático: [16666572312](https://github.com/ale5is/pvzecopavo/actions/runs/49092150393/artifacts/16666572312). El resumen vuelve a contar 472 scripts, 58 shaders, 250 prefabs, 2 escenas, 6.597 metas y 17.304 referencias GUID.

**Alcance:** CI verifica las transformaciones y que los borradores coincidan con las fuentes; no compila los shaders en Unity, no crea Renderer2DData, no cambia APIs Android y no prueba GLES2/GLES3/Vulkan. Los shaders originales y los seis Light2D siguen sin cambios.


## 4.13 Barrido de carga dinámica de shaders/materiales: cero consumidores runtime encontrados

Se amplió el escáner a `Shader.Find`, `Resources.Load<Shader/Material>`, overloads con `typeof(Shader/Material)`, `Resources.LoadAll<Shader>`, Addressables y AssetBundle. El run [49092627317](https://github.com/ale5is/pvzecopavo/actions/runs/49092627317) produjo `30-shader-material-lookup-calls.csv` con **0 llamadas runtime**. Las dos únicas filas son del propio `ProjectAuditRunner.cs`, que usa `AssetDatabase.LoadAssetAtPath<Shader/Material>(path)` durante el diagnóstico Editor.

Se cotejó además el GUID de `Assets/Material/FogMaterial.mat` (`51462253da225bd4cb7a38a51b5f4eae`) contra las 17.304 referencias GUID del proyecto: cero assets lo referencian. El material no aparece en prefabs/escenas y no existe carga runtime de shader/material por código. Por tanto:
- `Shader Graphs/RollingFog` + `FogMaterial.mat`: material huérfano, sin uso runtime demostrado.
- `LitPlantShader`: cero materiales y cero carga runtime por nombre.
- Los cinco TMP desktop/surface marcados BLOCKER: cero materiales directos y cero carga runtime; los materiales activos usan los shaders TMP de categoría REVIEW.
- Los únicos dos blockers de shader con uso real confirmado siguen siendo `CausticEffect` y `LitPlantShader2`.

**Límite:** el barrido es estático por APIs conocidas; no demuestra ausencia de carga por reflexión, código nativo, plugins externos o AssetBundles descargados fuera del repositorio. No borrar los assets huérfanos sin decisión explícita de limpieza.


## 4.14 Instalador Renderer2D actualizado a APIs públicas URP

El borrador `ConfigureRenderer2DAndGLES2.cs` ahora valida `Renderer2DData.lightBlendStyles` por la propiedad pública y selecciona el renderer con `UniversalAdditionalCameraData.SetRenderer(1)`; mantiene la inspección serializada solo para verificar el índice actual y el array de renderers del pipeline. Así se evita depender del nombre interno `m_LightBlendStyles` para la comprobación del estilo.

El run [49092816251](https://github.com/ale5is/pvzecopavo/actions/runs/49092816251) terminó `success`: el test del instalador, los tres generadores unlit, los dos generadores GLES2 y las 30 salidas estáticas pasaron. Artefacto [16667058613](https://github.com/ale5is/pvzecopavo/actions/runs/49092816251/artifacts/16667058613). Sigue siendo una validación estructural Python; el C# Editor debe compilarse en Unity 2022.3.62f3 antes de ejecutar el menú.


## 4.15 FlashTools: shaders/materiales generados sin consumidor en el árbol actual

Se amplió la trazabilidad del subsistema SWF:
- `SwfClipAsset.cs.meta` tiene GUID `b81fe925196120246486013f4073d19b`; ese GUID aparece cero veces en el grafo de 17.304 referencias serializadas. No hay ningún ScriptableObject `SwfClipAsset` presente/referenciado en el proyecto actual.
- Los GUID de los materiales de `Assets/Resources/materials/generated` no aparecen como destino de referencias de otros assets. El informe registra 134 materiales de shaders FlashTools (7 SwfSimple, 5 SwfSimpleGrab, 50 SwfMaskedGrab, 1 SwfIncrMask, 1 SwfDecrMask y 70 SwfMasked).
- El informe 30 no encuentra `Resources.Load<Material>`, `Shader.Find`, Addressables ni AssetBundle runtime que los cargue. El inventario de llamadas `Resources.Load` solo encuentra GameConf y AudioConf.
- Las únicas dos referencias de `SwfClip._clip` en prefab/escena siguen siendo los dos GUID ausentes documentados en la sección 38.

**Conclusión:** los shaders/materiales FlashTools están huérfanos en el árbol actual; no se consideran parte de la ruta GLES2 activa ni se deben migrar a ciegas. La ausencia de los dos clips sigue siendo un bloqueo de recuperación/funcionalidad SWF, no una prueba de que el subsistema esté operativo. Si se recuperan clips originales, primero habrá que recuperar sus referencias/materiales y entonces auditar `SwfSimpleGrab/SwfMaskedGrab`, sorting-layer texture y stencil antes de habilitarlo.

No borrar los 134 materiales ni los shaders: pueden ser necesarios para restaurar los clips originales.


## 4.16 Dos shaders TMP activos con HLSL Texture/SamplerState: borradores GLES2 listos

La inspección de los assets y del grafo GUID distinguió dos copias activas de shaders TMP exportados (no confundirlas con los shaders oficiales de TextMeshPro):
- `Assets/Shader/TextMeshPro_Mobile_Distance Field.shader`: usado por los materiales enlazados a `LiberationSans SDF.asset` y al font asset fallback.
- `Assets/Shader/TextMeshPro_Sprite.shader`: usado por el material del sprite asset `EmojiOne.asset`, que está referenciado por `TMP_Settings.asset`.

Ambos archivos tienen una sola pasada HLSL con `Texture2D<float4> _MainTex`, `SamplerState sampler_MainTex` y `.Sample(...)`. Se añadieron borradores en `Tools/MigrationDrafts/TMP_Mobile_DistanceField_GLES2.shader` y `TMP_Sprite_GLES2.shader` que conservan el bloque Properties y la expresión de salida, y solo:
- sustituyen el par Texture2D/SamplerState por `sampler2D _MainTex`;
- sustituyen `.Sample` por `tex2D`;
- fijan `#pragma target 2.0`;
- etiquetan la pasada como `SRPDefaultUnlit` para el Renderer2D.

El generador `Tools/generate_tmp_gles2_drafts.py` exige una sola pasada, un único sample y nombres exactos; el test cubre mobile, sprite, target existente y rechazo de estructura inesperada. El workflow [49093273254](https://github.com/ale5is/pvzecopavo/actions/runs/49093273254) terminó `success`, incluyendo tests y verificación de que los dos borradores coinciden con sus fuentes.

**Diferenciar variantes:**
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader` es el shader oficial TMP separado; usa CGPROGRAM, `sampler2D/tex2D`, no arrays ni GrabPass, y el target por defecto de Unity es 2.5 (compatible con GLES2). Mantiene stencil para UI; validar máscara/clip en dispositivo.
- `Assets/Shader/TextMeshPro_Distance Field.shader` es una copia desktop con materiales huérfanos: sus materiales no tienen referencias entrantes y no se migra hasta que un font asset los vuelva a referenciar.

Los dos borradores TMP permanecen fuera de `Assets`; no se reemplazaron fuentes originales ni materiales.


## 4.17 Scanner GLES2 afinado: HLSL object samplers e instancing macro/variant separados

Se amplió `10-gles2-shader-compatibility.csv` con tres contadores: declaraciones `Texture2D/TextureCube`, `SamplerState` y llamadas `.Sample()`. También se separaron `#pragma multi_compile_instancing/instancing_options` de macros condicionales `UNITY_VERTEX_INPUT_INSTANCE_ID/SETUP...`; los macros solos no se etiquetan como variante GPU-instancing.

El run [49093429221](https://github.com/ale5is/pvzecopavo/actions/runs/49093429221) terminó `success` y validó los 30 informes. Artefacto [16667621333](https://github.com/ale5is/pvzecopavo/actions/runs/49093429221/artifacts/16667621333). Resultados relevantes:
- Los dos shaders TMP exportados activos quedan marcados con `hlsl-texture-sampler-object-syntax`; los dos borradores nuevos convierten esas llamadas a `sampler2D/tex2D`.
- `TextMeshPro_Distance Field.shader` también usa object samplers, pero sus cuatro materiales no tienen referencias entrantes; se mantiene como huérfano.
- El shader oficial `TMP_SDF-Mobile.shader` tiene 0 variantes `multi_compile_instancing` y 4 macros condicionales; por tanto el camino no instanciado existe. Sigue en REVIEW por stencil y target no explícito, no como bloqueo confirmado.
- El resto de los 5 borradores previos (LitPlantShader2, CausticEffect, MyBaseShader, LitBaseShader y Unlit_GameUnitShader) siguen validados por sus generadores.

El conjunto de borradores GLES2 activos asciende a **7 shaders**. No se modificaron los originales y no se ejecutó compilación Unity.


## 8. Fallback GLES2 de LitPlantShader2: compilación confirmada

La primera revisión clasificó el borrador como no aprobado porque conservaba dependencias URP/HLSL y solo había pasado transformaciones textuales. Esa clasificación queda supersedida por una compilación real de Unity 2022.3.62f3 para Android/OpenGLES2. El fallback conserva estas dependencias:
- `Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl`
- `Core2D.hlsl`, `LightingUtility.hlsl`
- `CombinedShapeLightShared.hlsl`
- `NormalsRenderingShared.hlsl`
- macros y tipos de URP/HLSL usados por los tres pases.

La compilación Android confirmó que esos includes y los tres pases se compilan para GLES2 en esta versión concreta de Unity/URP. El probe registró `Plant2D`, `NormalsRendering` y `PlantUnlitFallback` sin errores. Esto demuestra compilación del shader, pero no paridad visual ni selección correcta del pass en un dispositivo.

### Reemplazo real que falta

El trabajo pendiente es visual y de variantes:
1. Confirmar en dispositivo que `Universal2D` recibe Global/Point/Freeform Light2D y blend style 0 Multiply.
2. Probar normal maps con las animaciones de transformación de SplitPea y GloomShroom; el tangent basis personalizado con escala no uniforme merece una captura comparativa.
3. La variante GLES2 solo compila `USE_SHAPE_LIGHT_TYPE_0`; el inventario serializado actual usa style 0, pero los estilos 1–3 no están soportados por ese subshader si se crean luces dinámicas con otros índices.
4. Confirmar sorting, máscara, ojos, alpha externo, tintes y `_IsVisible` con los materiales originales.

Los fallbacks de `LitPlantShader2` y `CausticEffect` ya están integrados en sus archivos activos conservando GUID. Los shaders `MyBaseShader`, `LitBaseShader` y `Unlit/GameUnitShader` también usan `SRPDefaultUnlit` para que Renderer2D los dibuje sin perder compatibilidad con UniversalRenderer. El configurador está aplicado y auditado; la aprobación visual del renderer sigue pendiente.
## 4.18 Resultado reproducible del probe Android GLES2 (13-12-2026)

Se corrigió `Assets/Editor/GLES2ShaderBuildProbe.cs` y se ejecutó con Unity `2022.3.62f3` en batchmode sobre el checkout auditado. Resultado: **Build Succeeded**, `errors=0`, `warnings=17`. El probe compila siete shaders: `LitPlantShader2`, `CausticEffect`, `MyBaseShader`, `LitBaseShader`, `Unlit_GameUnitShader`, `TMP_SDF-Mobile` y `TMP_Sprite`. La escena temporal incluye TMP SDF base, `OUTLINE_ON`, `UNDERLAY_ON`, `UNDERLAY_INNER`, `RectMask2D`, `Mask` y un sprite TMP.

- APK: 152.367.160 bytes; SHA-256 `396300F057FBBBF1913077BAF062C334852C81638EC4742363E2DB5033282845`.
- Warning de shader identificado: `Hidden/Universal Render Pipeline/CopyDepth`, truncación implícita de vector en `CopyDepthPass.hlsl:55` bajo GLES. El total de 17 warnings incluye además avisos de build/paquetes; no hubo errores de compilación.
- Se corrigió el caso batchmode sin escena guardada: se crea la escena temporal en modo Single solo cuando la escena activa está vacía/no guardada y no dirty; una escena untitled dirty hace abortar sin descartarla. Si ya hay una escena guardada se conserva el flujo Additive.
- El shader TMP SDF incluye `TMPro_Properties.cginc` relativo; el probe ahora copia ese include junto al shader temporal.
- El APK se genera fuera de `Library`, se valida como ZIP y se hashea. El `finally` restaura APIs gráficas, color space y modo de exportación; elimina assets de prueba y el APK temporal. Se comprobó que `Assets/__GLES2ShaderProbe` y el APK temporal no quedan presentes tras la ejecución.
- `Tools/test_gles2_shader_build_probe.py` valida los siete shaders, las variantes TMP, la restauración de settings, el escenario sin escena guardada, el include y la limpieza.

Este resultado demuestra que las variantes incluidas en la escena del probe compilan para el backend GLES2 de Unity. No demuestra compatibilidad visual en hardware real, no ejecuta Play Mode, no prueba todos los shaders/materiales del juego y no sustituye un build Android completo del proyecto. El renderer real, luces, sorting, normal maps, máscara, clipping y comportamiento de TMP deben validarse en dispositivo/emulador GLES2.

## 4.19 Corrección de rutas TMP obsoletas en la validación CI (13-12-2026)

Las secciones 4.16–4.17 describen una pasada anterior y quedaron obsoletas después de retirar los assets DummyShaderTextExporter ubicados en `Assets/Shader/`. Los paths `Assets/Shader/TextMeshPro_Mobile_Distance Field.shader` y `Assets/Shader/TextMeshPro_Sprite.shader` ya no son fuentes activas; por tanto, su antiguo generador de borradores no debe ejecutarse ni tratarse como gate vigente.

Las fuentes TMP activas son `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader` y `TMP_Sprite.shader`. Ambas declaran explícitamente `#pragma target 2.0` y usan muestreo `tex2D`; SDF mantiene variantes `OUTLINE_ON`, `UNDERLAY_ON`, `UNDERLAY_INNER`, `UNITY_UI_CLIP_RECT` y `UNITY_UI_ALPHACLIP`, mientras Sprite conserva clipping y alpha clip. `Tools/test_tmp_shader_material_references.py` ahora verifica esas propiedades y los GUID de los materiales consumidores.

El workflow `pvz-static-audit.yml` se actualizó para ejecutar esa prueba sobre las fuentes reales y se retiró el generador/test/drafts cuyo origen ya no existe. Esto corrige una falla de CI causada por rutas obsoletas; no cambia los shaders activos ni amplía la afirmación de compatibilidad más allá de la compilación GLES2 ya documentada. La validación visual en dispositivo sigue pendiente.

## 4.20 Inspección del APK Android conservado y del emulador disponible (24-12-2026)

La inspección directa del APK existente confirma que no es todavía un artefacto de validación GLES2: `aapt dump badging` informa `uses-gl-es: 0x30000` (OpenGL ES 3.0). El APK fue generado el 21-12-2026, antes del HEAD actual, y contiene solo `arm64-v8a` y `armeabi-v7a`; no debe confundirse con una build del commit actual.

`ProjectSettings/ProjectSettings.asset` conserva Auto Graphics API (`m_Automatic: 1`) con Vulkan (ID 21) y OpenGLES3 (ID 11); OpenGLES2 (ID 8) sigue ausente. `BuildCI.BuildAndroid` no altera esta configuración. Por tanto, el probe de siete shaders GLES2 no equivale a compilar el juego completo para GLES2.

El único ADB target conectado es Android 5.1.1/API 22 x86, sin native bridge ARM/Houdini. SurfaceFlinger informa Google Android Emulator / SwiftShader, no Mali. No se instaló el APK porque carece de ABI x86 y no existe traducción ARM; ese emulador no puede validar el objetivo ARMv7/Mali-450.

El APK pasó `zipalign -c -v 4` y verificación de firma v1/v2, pero usa certificado Android Debug. Estos checks solo certifican integridad/alineación del artefacto inspeccionado, no compatibilidad ni comportamiento. SHA-256, metadatos, ABI y límites completos: `AuditReports/AndroidValidation/2026-12-24.md`.

## 4.21 Build completo GLES2 del proyecto y perfil reproducible (25-12-2026)

Se corrige explícitamente cualquier interpretación anterior de URP como bloqueo absoluto: **URP 14.0.12 sí mantiene soporte GLES2**. Unity 2022.3 incluye Android GLES2 en su tabla de compatibilidad; GLES2 está obsoleto, pero disponible. La retirada de GLES2 corresponde a URP 15.0.3. No se cambia a Built-in RP ni se sustituye el renderer de escritorio.

### BuildCI reproducible

`Assets/Editor/BuildCI.cs` ahora incluye `BuildAndroidGLES2()`:

- Desactiva Auto Graphics API solo durante el build y selecciona exclusivamente `GraphicsDeviceType.OpenGLES2` para Android.
- Cambia temporalmente el color space a Gamma, porque Unity 2022.3 requiere GLES3.0 o superior para rendering Linear en Android.
- Compila todas las escenas habilitadas con `BuildOptions.Development | BuildOptions.StrictMode`.
- Restaura en `finally` la lista original de APIs, Auto Graphics API, color space y `exportAsGoogleAndroidProject`. Los entry points normales `BuildWindows()` y `BuildAndroid()` permanecen sin cambios.

### Resultado de compilación completa

- Unity 2022.3.62f3; 11 escenas; IL2CPP; Android minSdk 22; ARMv7 + ARM64.
- `BuildPipeline.BuildPlayer`: **Succeeded**, 0 errores, 16 warnings; BuildSummary size 1,269,671,239 bytes.
- APK `PAVOPVZ-GLES2-validation.apk`: 164,676,769 bytes; SHA-256 `4F16B304E4D3E85A3706ED166245D1AB9FD071192AA85308F6D214C89B62107C`.
- Manifiesto: `com.DefaultCompany.PAVOPVZ`, `uses-gl-es=0x20000`, minSdk 22, targetSdk 36, compileSdk 36. Contiene las bibliotecas nativas ARMv7 y ARM64.
- `zipalign -c 4` y `apksigner verify` v1/v2: PASS. Certificado Android Debug; build Development, no release.
- El APK se conserva localmente bajo `Builds/Android/` (ignorado por Git) para una futura prueba en hardware. No se añadió al historial Git.

### Warnings y límite de color

- Las variantes URP Terrain generan avisos de incompatibilidad GLES2. No hay componentes `Terrain` serializados en ninguna escena o prefab del proyecto (0 referencias `!u!218`), por lo que estos avisos son de shaders de pipeline no usados en el contenido actual.
- URP `Hidden/Universal Render Pipeline/CopyDepth` genera un warning de truncamiento implícito de vector en `CopyDepthPass.hlsl:55`; no impidió la compilación, pero permanece pendiente de revisar contra la versión upstream de URP 14.0.12. No se modificó PackageCache.
- La fuente del proyecto continúa en Linear (`m_ActiveColorSpace: 1`). Unity documenta que Linear en Android requiere GLES3.0 o superior; por eso el build GLES2 usa Gamma temporalmente y restaura Linear al terminar. Gamma altera iluminación, blending y respuesta de color; se necesita comparación visual real antes de aprobar este perfil Android.
- El emulador disponible es x86/SwiftShader y ADB lo reporta offline; el APK solo contiene ARMv7/ARM64 y no hay traducción ARM. No se instaló ni se afirmó una prueba de ejecución.

**Estado:** full-project GLES2 build **PASS**; validación visual/runtime en ARMv7/GLES2 real **PENDIENTE**. La configuración de escritorio y el color space persistente Linear no fueron cambiados.

## 4.22 Clasificación del warning CopyDepth en GLES2 (25-12-2026)

Se inspeccionaron el log completo del build y las fuentes exactas de URP/Core 14.0.12 en el `Library/PackageCache` de la copia aislada que produjo el APK:

- El único warning de shader del build GLES2 aparece en `Hidden/Universal Render Pipeline/CopyDepth`, `Shaders/Utils/CopyDepthPass.hlsl:55`, durante la compilación de una variante con `_DEPTH_MSAA_4` y `_OUTPUT_DEPTH`.
- La línea usa `DEPTH_OP(LOAD(coord, i), outDepth)`. En `ShaderLibrary/API/GLES2.hlsl`, `LOAD_TEXTURE2D_MSAA(...)` se define deliberadamente como `half4(0, 0, 0, 0)` porque GLES2 no implementa la lectura de texturas MSAA de esa forma. El operador `min`/`max` produce un vector que se asigna a `float outDepth`; de ahí la advertencia de truncamiento implícito.
- El `CopyDepthPass.cs` de URP 14.0.12 comprueba `SystemInfo.supportsMultisampledTextures`; si devuelve `0`, fuerza `cameraSamples = 1` antes del `switch`, que desactiva `_DEPTH_MSAA_2`, `_DEPTH_MSAA_4` y `_DEPTH_MSAA_8`. La API de Unity define `0` como ausencia de soporte para texturas multisampleadas.
- El log registra una sola ocurrencia del warning CopyDepth. La compilación no reporta error. Esto clasifica el aviso como una variante MSAA de compilación cuyo stub GLES2 no debe usarse cuando el dispositivo informa que no soporta texturas multisampleadas; **no demuestra por sí solo el comportamiento del driver real**.

También se verificó la ruta de calidad que usa Android al arrancar: `ProjectSettings/QualitySettings.asset` selecciona el índice 2 (`Medium`) como calidad predeterminada Android. Ese `Medium_PipelineAsset` tiene `m_RequireDepthTexture: 0`; su renderer no tiene `m_RendererFeatures`; no hay llamadas runtime a `ConfigureInput(ScriptableRenderPassInput.Depth)` ni a `camera.depthTextureMode`; y la única cámara serializada con override de profundidad (`CameraPresentation`) tiene `m_RequiresDepthTexture: 0`. Por tanto, el perfil Android predeterminado no solicita explícitamente una textura de profundidad y el pass CopyDepth no debería formar parte de la ruta normal, aunque esto debe confirmarse en ejecución. `m_RequireOpaqueTexture` sí está activo en Medium; los únicos consumidores shader encontrados son dos shaders SWF de tipo Grab, cuyo uso runtime no está demostrado por el inventario actual de clips/loads.

No se modificó `Library/PackageCache`, no se parcheó el shader de URP y no se suprimió el warning. En el dispositivo ARMv7/GLES2 se debe registrar `SystemInfo.supportsMultisampledTextures`, verificar que el renderer desactiva las variantes MSAA cuando corresponde y comprobar la textura de profundidad/oclusiones. Si un driver GLES2 devuelve soporte distinto de cero, hay que investigar ese caso antes de aprobar el perfil.

Fuentes primarias: `Library/PackageCache/com.unity.render-pipelines.universal@14.0.12/Shaders/Utils/CopyDepthPass.hlsl:55`, `Library/PackageCache/com.unity.render-pipelines.core@14.0.12/ShaderLibrary/API/GLES2.hlsl:164` y `.../Runtime/Passes/CopyDepthPass.cs:129-158`, junto con el log `Logs/android-gles2-buildci.log:2760-2774` de la copia de validación.

## 4.23 Revalidación documental y ejecución GLES2 ARMv7 (29-12-2026)

### Compatibilidad oficial y límite de hardware

- Unity 2022.3 documenta Android 5.1/API 22 como mínimo soportado y GLES 2.0 como Graphics API Android compatible, aunque obsoleta. La guía indica que los proyectos nuevos no incluyen GLES2 por defecto; debe agregarse manualmente desactivando Auto Graphics API.
- La tabla de requisitos de Unity 2022.3 establece 1 GB+ de RAM para Android y advierte que los emuladores no son plataformas soportadas para validar el Player; la validación final requiere hardware Android real.
- ARM especifica Mali-450 MP con OpenGL ES 1.1/2.0. No ofrece GLES3 ni Vulkan. Por eso el target real del QM152E es el backend GLES2 y no se puede validar sustituyéndolo por GLES3.
- URP 14.0.12 conserva código y variantes GLES2. El changelog 14.x registra compilación GLES2, fallback de cascadas y correcciones GLES. La retirada explícita de GLES2 se registra en URP 15.0.3, no en URP 14.0.12. No migrar a Built-in ni actualizar a URP 15 para este objetivo sin rediseñar la compatibilidad.

Referencias primarias:
- https://docs.unity.cn/2022.3/Documentation/Manual/android-requirements-and-compatibility.html
- https://docs.unity.cn/2022.3/Documentation/Manual/system-requirements
- https://docs.unity.cn/Packages/com.unity.render-pipelines.universal@14.0/changelog/CHANGELOG.html
- https://docs.unity.cn/Packages/com.unity.render-pipelines.universal@15.0/changelog/CHANGELOG.html
- https://developer.arm.com/community/arm-community-blogs/b/mobile-graphics-and-gaming-blog/posts/arm-mali-450-overview

### Build de proyecto completo

- Unity 2022.3.62f3, URP 14.0.12, Android API 22, ABI armeabi-v7a, Graphics API OpenGLES2 (uses-gl-es=0x20000), target SDK 36.
- BuildPipeline.BuildPlayer: Succeeded, 0 errores, 17 warnings; BuildSummary size 1,056,304,822 bytes.
- APK: Builds/Android/Validation/PAVOPVZ-PhilipsQM152E-ARMv7-GLES2-validation.apk, 116,117,807 bytes; SHA-256 3C7C5162974736721EE335A1A17F8D2C318FD7ECDAE12653BA274D721922C67E.
- BuildCI.BuildAndroidGLES2Armv7 restauró las opciones temporales de API/color/arquitectura. ProjectSettings/ProjectSettings.asset no se modificó por esta ejecución. No se publicó el APK en Git.

### Ejecución en emulador ARMv7/API22

- El APK se instaló con adb install -r en emulator-5554; PackageManager informó Retaining data y actualizó lastUpdateTime, sin desinstalar ni borrar datos de usuario.
- El dispositivo reporta armeabi-v7a, Android 5.1.1/API22 y OpenGL ES 2.0, pero el renderer es Google Android Emulator / SwiftShader, no Mali-450. Es una comprobación de ejecución del backend GLES2 en emulación, no una prueba del driver del Philips.
- La aplicación inició y recorrió Boot, level0 y las cargas aditivas CoreServices, WorldRuntime, GameplayWorld, GameplayEffects y CameraPresentation. En el proceso observado: 0 FATAL EXCEPTION, 0 NullReferenceException y 0 excepciones UniversalRenderPipeline.SetupPerFrameShaderConstants.
- La pantalla continuó negra tras la carga. Persisten mensajes del emulador glDrawArrays: no data bound y advertencias JobTempAlloc; todavía no se ha aislado si el render vacío procede del renderer/cámara, de una ruta de shaders/materiales o de las limitaciones de SwiftShader.
- El CSV de esa ejecución contiene 24 filas, 14 muestras FPS, RSS de proceso 215.7–238.4 MiB, memoria Unity asignada 71.6–146.3 MiB y CPU muestreada 23.3–75.8%. Las muestras de arranque varían entre 0 y 14.3 FPS (mediana 6.7); no usar estas cifras como benchmark de hardware ni como prueba de rendimiento estable.
- Evidencia local: AuditReports/UnityEditor/2026-12-29-pvz-5554-urp14-gles2-current.png, 2026-12-29-pvz-5554-urp14-gles2-30s.png, 2026-12-29-pvz-5554-urp14-gles2-logcat.txt y 2026-12-29-pvz-5554-runlogs/.

### Corrección de configuración URP detectada durante la build

- Los perfiles High, Low, Very High y Very Low tenían m_LODCrossFadeDitheringType: 1 (Blue Noise) pero una referencia blueNoise64LTex vacía. Se conectó el asset Blue Noise de URP 14 (e3d24661c1e055f45a7560c033dbb837) en esos cuatro perfiles; Medium y Ultra ya tenían referencia.
- Se añadió una regresión estática a Tools/test_philips_android_quality_profile.py que exige textura Blue Noise válida en cada perfil cuyo dithering está en modo Blue Noise.
- La build completa GLES2 anterior se ejecutó después de esta corrección y terminó correctamente. La corrección de asset no resolvió por sí sola la pantalla negra; la validación visual sigue abierta.

**Conclusión:** Android 5.1/API22 + ARMv7 + GLES2 es una combinación admitida por Unity 2022.3 y el backend GLES2 de URP 14.0.12 no es un bloqueo absoluto. El APK completo ya compila y arranca en un emulador ARMv7 SwiftShader, pero no presenta imagen y no valida Mali-450. La siguiente investigación debe centrarse en la ruta de cámara/Renderer2D, los pases de shaders realmente activos y los mensajes de draw del backend; no en volver a cambiar a URP 15 ni en bajar indiscriminadamente todos los shader targets.
## 4.24 Diagnóstico del render bloqueado en SwiftShader (29-12-2026)

Se obtuvo un volcado nativo de hilos del proceso PvZ (PID 2945) sin cerrar la aplicación ni reiniciar el emulador:

- El hilo UnityMain (TID 2961) estaba dentro de libGLESv2_emulation.so!glGenTextures; la pila continúa por libGLESv2_enc.so y QemuPipeStream::readFully. Es una llamada de creación de texturas que espera respuesta del canal gráfico emulado.
- UnityChoreographer (TID 3006) estaba esperando en el Looper; el hilo principal Android también estaba esperando eventos. No se observó un ANR ni un cierre fatal.
- El CSV dejó de registrar muestras después de scene_loaded:GameplayUI:Additive; FrontendCatalog, Multiplayer y WorldLighting todavía no aparecían como cargadas en esa evidencia.
- La pantalla capturada seguía negra y logcat no mostraba errores de shader ni excepciones C# en el proceso. El emulador también emitía glDrawArrays: no data bound y EGL_BAD_ATTRIBUTE.

Esto acota la investigación: el render está atascado dentro de una operación GLES emulada al crear texturas, y el bootstrap aún no había registrado todas las escenas requeridas. No demuestra que Mali-450 tenga el mismo bloqueo ni descarta un segundo problema de carga de escenas. La siguiente comparación útil es ejecutar la misma APK GLES2 en otra instancia aislada con un backend gráfico distinto, manteniendo este emulador y sus datos intactos; después comparar si la carga de FrontendCatalog/Multiplayer/WorldLighting y el render progresan.

Evidencia local adicional: AuditReports/UnityEditor/2026-12-29-pvz-5554-native-thread-dump.txt y AuditReports/UnityEditor/2026-12-29-pvz-5554-after-full-startup.png.
## 4.25 Dependencias de texturas de FrontendCatalog y carga inicial (29-12-2026)

### Medición del catálogo

- FrontendCatalog.unity contiene ocho raíces activas: StartScenes, MoregameScene, AlmanacScence, StoreScence, CustomScence, AcvmentScence, AwardScene y Mailbox_table.
- La escena referencia 247 assets Sprite y, siguiendo las referencias de textura de esos Sprite, 245 PNG distintos.
- Las 245 imágenes son RGBA de 8 bits por canal, suman 44.28 megapíxeles y 36.55 MiB de PNG fuente. La estimación de memoria de imagen es 84.46 MiB en RGBA16 o 168.92 MiB en RGBA32, sin contar mipmaps, copias temporales, materiales ni otros recursos.
- No hay SpriteAtlas en Assets. Las texturas examinadas no tienen override Android; allowsAlphaSplitting está desactivado.
- El análisis YAML de las ocho raíces encontró 0 referencias directas entre raíces. Esto permite separarlas mecánicamente, pero los scripts sí usan singletons estáticos como AlmanacScence.Instance, StoreScence.Instance y CustomScence.Instance; la navegación debe adaptarse para cargar cada pantalla antes de usar su singleton.

### Interacción con ETC2 y GLES2

- BuildCI establece MobileTextureSubtarget.ETC y AndroidETC2Fallback.Quality16Bit.
- Unity 2022.3 documenta que ETC1 funciona en todos los dispositivos Android, pero no conserva alpha. ETC2 soporta RGBA, pero requiere GLES3; en GLES2 Unity descomprime ETC2 en CPU al formato de fallback configurado. Para sprites con alpha, Unity permite dividir RGB y alpha en dos texturas ETC1 desde SpriteAtlas.
- Como las 245 texturas del catálogo tienen alpha, el subtarget ETC no las convierte automáticamente en ETC1 RGB: en el objetivo GLES2 entran en la ruta ETC2 + descompresión de fallback. El fallback de 16 bits reduce memoria frente a RGBA32, pero mantiene coste de descompresión CPU y carga de 245 objetos de textura.
- Referencias primarias:
  - https://docs.unity.cn/2022.3/Documentation/ScriptReference/MobileTextureSubtarget.ETC.html
  - https://docs.unity.cn/2022.3/Documentation/Manual/class-TextureImporterOverride.html
  - https://docs.unity.cn/2022.3/Documentation/ScriptReference/TextureImporterPlatformSettings.html

### Relación con la pantalla negra

- CameraPresentation.Main Camera está en (0, -30, -10); la raíz StartScenes de FrontendCatalog está en (0, -30, 0). La cámara apunta exactamente al menú inicial que contiene esa raíz.
- FrontendCatalogSceneBootstrap carga primero CoreServices, WorldRuntime, GameplayWorld, GameplayEffects, CameraPresentation y GameplayUI; solo después empieza a cargar FrontendCatalog, Multiplayer y WorldLighting.
- En la ejecución 5554, RunLog se detuvo justo después de scene_loaded:GameplayUI:Additive; FrontendCatalog no llegó a registrarse como cargada. El volcado nativo mostró UnityMain esperando en glGenTextures dentro de GLES2 emulado.
- La combinación de 245 texturas RGBA, descompresión ETC2 de GLES2 y creación de muchas texturas durante la carga es una explicación probable del bloqueo observado en SwiftShader. Todavía no es una prueba de que el driver Mali-450 reproduzca el mismo bloqueo.

### Siguiente cambio recomendado

1. Separar StartScenes de las otras siete raíces para que el menú inicial pueda cargarse sin arrastrar todos los recursos de Almanac, Store, Custom, Achievements, Award y Mailbox.
2. Cargar las pantallas restantes de forma aditiva y bajo demanda desde sus botones/controladores, preservando sus singletons y datos de sesión.
3. Crear SpriteAtlas por grupos de pantallas y probar ETC1 con split alpha para las texturas RGBA, manteniendo la resolución original. Medir memoria, tiempo de carga y draw calls antes de ampliar el cambio.
4. Mantener el fallback Quality16Bit para recursos RGBA que no puedan dividirse sin cambios visuales; no forzar ETC2 como si fuera compatible con GLES2.

**Estado:** diagnóstico de carga más concreto; todavía no se aplicó la separación de escenas ni el atlas. No modificar masivamente los 245 metadatos de importación sin un prototipo y validación visual.